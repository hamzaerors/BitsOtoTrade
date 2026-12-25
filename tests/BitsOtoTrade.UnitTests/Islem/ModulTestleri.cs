using BitsOtoTrade.Adapters.Simulation.GeriTest;
using BitsOtoTrade.Adapters.Simulation.Islem;
using BitsOtoTrade.Adapters.Simulation.Veri;
using BitsOtoTrade.Adapters.Simulation.Zaman;
using BitsOtoTrade.Analysis.Uyarilar;
using BitsOtoTrade.Application.Analiz;
using BitsOtoTrade.Application.Islem;
using BitsOtoTrade.Application.Mumlar;
using BitsOtoTrade.Domain.Islem;
using BitsOtoTrade.Domain.Piyasa;
using BitsOtoTrade.Domain.Seans;

namespace BitsOtoTrade.UnitTests.Islem;

/// <summary>PRJ-0004 T31: seçimli modüller. Kapalı gelir, yalnız alımı zorlaştırır, verisi yoksa alım yaptırmaz.</summary>
public sealed class ModulTestleri
{
    private static readonly Sembol Xu = new("XU100"), Thy = new("THYAO");

    private static IslemSenaryosu Dene(ModulAyarlari m, EndeksDurumu? endeks = null, ModulOlcumu? olcum = null)
    {
        var s = new IslemSenaryosu(strateji: StratejiAyarlari.Klasik with { Moduller = m }) { Endeks = endeks, Moduller = olcum };
        s.Mum(11, 0, 100m, IslemYonu.Al, stop: 98m);
        return s;
    }

    private static EndeksDurumu Endeks(PiyasaRejimi? r) => new(10_000m, null, 9_900m, null, r);

    [Fact]
    public void Moduller_kapali_gelir_ve_alimi_etkilemez()
    {
        Assert.False(StratejiAyarlari.Varsayilan.Moduller.AcikVar);
        Assert.False(StratejiSecimi.Varsayilan.Ayarlar.Moduller.AcikVar);
        Assert.Single(Dene(ModulAyarlari.Kapali, Endeks(PiyasaRejimi.SertDusus), new ModulOlcumu(5m, false, -0.5m, 0.1m)).Emirler);
    }

    [Theory]
    [InlineData(PiyasaRejimi.Sakin, true)]
    [InlineData(PiyasaRejimi.Yatay, true)]
    [InlineData(PiyasaRejimi.Gergin, true)]
    [InlineData(PiyasaRejimi.SertDusus, false)]
    public void Rejim_yalniz_sert_dususte_alimi_durdurur(PiyasaRejimi rejim, bool alir)
    {
        var s = Dene(new ModulAyarlari { RejimFiltresi = true }, Endeks(rejim));
        Assert.Equal(alir ? 1 : 0, s.Emirler.Count);
        if (alir) Assert.Contains("Rejim: ", s.Son(RiskOlayiTuru.AlimEmri)!.Aciklama);
        else Assert.Equal("piyasa rejimi sert düşüş", s.Ret);
    }

    [Fact]
    public void Trend_gucu_yon_ve_esik_ister()
    {
        var m = new ModulAyarlari { TrendGucu = true, EnAzAdx = 20m };
        Assert.Single(Dene(m, olcum: new(Adx: 20m, TrendYukari: true)).Emirler);
        Assert.Contains("trend zayıf (ADX 19,9", Dene(m, olcum: new(Adx: 19.9m, TrendYukari: true)).Ret);
        Assert.Contains("yönü yukarı değil", Dene(m, olcum: new(Adx: 45m, TrendYukari: false)).Ret);     // güçlü ama aşağı trend
    }

    [Fact]
    public void Goreceli_guc_ve_hacim_esikleri()
    {
        var g = new ModulAyarlari { GoreceliGuc = true };
        Assert.Single(Dene(g, olcum: new(GoreceliGuc: 0.01m)).Emirler);
        Assert.Contains("BIST 100'den zayıf (-3,0 puan)", Dene(g, olcum: new(GoreceliGuc: -0.03m)).Ret);
        var h = new ModulAyarlari { OlaganDisiHacim = true, HacimKati = 2m };
        Assert.Single(Dene(h, olcum: new(GoreceliHacim: 2m)).Emirler);
        Assert.Contains("hacim olağan (1,9 kat", Dene(h, olcum: new(GoreceliHacim: 1.9m)).Ret);
    }

    [Fact]
    public void Acik_modulun_verisi_yoksa_alim_yok()
    {
        foreach (var m in new[] { new ModulAyarlari { RejimFiltresi = true }, new() { TrendGucu = true }, new() { GoreceliGuc = true }, new() { OlaganDisiHacim = true } })
        {
            Assert.Contains("bilinmiyor", Dene(m).Ret);
            Assert.Contains("bilinmiyor", Dene(m, Endeks(null), new ModulOlcumu()).Ret);
        }
    }

    [Fact]
    public void Modul_stop_satisini_engellemez()
    {
        var s = new IslemSenaryosu(strateji: StratejiAyarlari.Klasik with { Moduller = new() { RejimFiltresi = true, TrendGucu = true, GoreceliGuc = true, OlaganDisiHacim = true } })
        { Endeks = Endeks(PiyasaRejimi.SertDusus) };
        s.PozisyonKur(Thy, 100, 100m, 98m);
        s.Mum(11, 0, 97m);
        Assert.NotNull(s.Son(RiskOlayiTuru.StopTetiklendi));
    }

    [Fact]
    public void Gecersiz_ayar_reddedilir()
    {
        Assert.NotNull(new ModulAyarlari { EnAzAdx = 0 }.Dogrula());
        Assert.NotNull(new ModulAyarlari { HacimKati = 1m }.Dogrula());
        Assert.NotNull((StratejiAyarlari.Varsayilan with { Moduller = new() { HacimKati = 1m } }).Dogrula());
        Assert.Null(ModulAyarlari.Kapali.Dogrula());
    }

    // ---- Ölçüler ----

    /// <summary>Günlük seri: kapanışlar verilir, gün içi aralık kapanışın <paramref name="aralik"/> katı.</summary>
    private static List<Mum> Gunluk(IEnumerable<decimal> kapanislar, decimal aralik = 0.02m, Sembol? s = null)
    {
        var gun = new DateOnly(2026, 1, 5);
        return [.. kapanislar.Select((k, i) => new Mum(s ?? Xu, ZamanDilimi.BirGun, IstanbulSaati.Utc(gun.AddDays(i), TimeOnly.MinValue),
            k, k * (1 + aralik / 2), k * (1 - aralik / 2), k, 1000))];
    }

    private static IEnumerable<decimal> Yukselen(int n) => Enumerable.Range(0, n).Select(i => 10_000m + i * 100m);
    private static IEnumerable<decimal> Zikzak(int n) => Enumerable.Range(0, n).Select(i => i % 2 == 0 ? 10_000m : 10_050m);

    [Fact]
    public void Rejim_dort_durumu_ayirir()
    {
        var yukselen = Gunluk(Yukselen(150));
        var son = yukselen[^1].Kapanis;
        Assert.Equal(PiyasaRejimi.Sakin, PiyasaRejimiTespiti.Hesapla(yukselen, son));
        Assert.Equal(PiyasaRejimi.SertDusus, PiyasaRejimiTespiti.Hesapla(yukselen, son * 0.97m));       // bugün −%3
        Assert.Equal(PiyasaRejimi.Sakin, PiyasaRejimiTespiti.Hesapla(yukselen, son * 0.975m));
        Assert.Equal(PiyasaRejimi.Yatay, PiyasaRejimiTespiti.Hesapla(Gunluk(Zikzak(150)), 10_000m));
        // Son 20 gün gün içi aralık üç katına çıkar.
        var gergin = Gunluk(Yukselen(130)).Concat(Gunluk(Yukselen(150), 0.06m).Skip(130)).ToList();
        Assert.Equal(PiyasaRejimi.Gergin, PiyasaRejimiTespiti.Hesapla(gergin, son));
    }

    [Fact]
    public void Rejim_yavas_sert_dususu_bes_gunde_yakalar_kisa_veride_bilinmez()
    {
        // Her gün −%2: tek günde eşik aşılmaz, beş günde ≈ −%9,6.
        var k = Yukselen(140).ToList();
        for (var i = 0; i < 4; i++) k.Add(k[^1] * 0.98m);
        Assert.Equal(PiyasaRejimi.SertDusus, PiyasaRejimiTespiti.Hesapla(Gunluk(k), k[^1] * 0.98m));
        Assert.Null(PiyasaRejimiTespiti.Hesapla(Gunluk(Yukselen(60)), 15_900m));
        Assert.Null(PiyasaRejimiTespiti.Hesapla([], 10_000m));
    }

    [Fact]
    public void Trend_gucu_asagi_trendi_guclu_ama_asagi_bildirir()
    {
        var yukari = ModulOlculeri.TrendGucu(Gunluk(Yukselen(60)))!.Value;
        var asagi = ModulOlculeri.TrendGucu(Gunluk(Yukselen(60).Reverse()))!.Value;
        Assert.True(yukari.Yukari && yukari.Adx > 20m);
        Assert.True(!asagi.Yukari && asagi.Adx > 20m);
        Assert.Null(ModulOlculeri.TrendGucu(Gunluk(Yukselen(49))));
    }

    [Fact]
    public void Goreceli_guc_ortak_gunlerin_getiri_farki()
    {
        var pay = Gunluk(Enumerable.Range(0, 21).Select(i => 100m + i), s: Thy);          // +%20
        var endeks = Gunluk(Enumerable.Range(0, 21).Select(i => 10_000m + i * 50m));      // +%10
        Assert.Equal(0.10m, ModulOlculeri.GoreceliGuc(pay, endeks));
        Assert.Equal(-0.10m, ModulOlculeri.GoreceliGuc(endeks, pay));
        Assert.Null(ModulOlculeri.GoreceliGuc(pay, endeks.Skip(1)));                       // 20 ortak gün yetmez (21 gerekir)
    }

    private static IEnumerable<Mum> HacimGunu(DateOnly gun, long hacim, TimeOnly bit)
    {
        for (var t = new TimeOnly(10, 0); t <= bit; t = t.AddMinutes(5))
            yield return new Mum(Thy, ZamanDilimi.BesDakika, IstanbulSaati.Utc(gun, t), 100m, 100m, 100m, 100m, t.Hour == 10 ? hacim * 5 : hacim);
    }

    [Fact]
    public void Goreceli_hacim_ayni_saatle_karsilastirir_yarim_gunu_saymaz()
    {
        var gun = new DateOnly(2026, 11, 2);
        var gecmis = Enumerable.Range(0, 9).SelectMany(i => HacimGunu(gun.AddDays(i), 1000, new TimeOnly(17, 55))).ToList();
        var bugun = gun.AddDays(20);
        // 10:20'de hacim gün ortasının 5 katı ama o saat için olağan.
        Assert.Equal(1m, ModulOlculeri.GoreceliHacim([.. gecmis, .. HacimGunu(bugun, 1000, new TimeOnly(10, 20))]));
        Assert.Equal(1m, ModulOlculeri.GoreceliHacim([.. gecmis, .. HacimGunu(bugun, 1000, new TimeOnly(10, 0))]));
        Assert.Equal(3m, ModulOlculeri.GoreceliHacim([.. gecmis, .. HacimGunu(bugun, 3000, new TimeOnly(14, 0))]));
        // Yarım günler öğleden sonraki ortalamayı düşürmez.
        var yarim = Enumerable.Range(9, 3).SelectMany(i => HacimGunu(gun.AddDays(i), 1000, new TimeOnly(12, 25)));
        Assert.Equal(3m, ModulOlculeri.GoreceliHacim([.. gecmis, .. yarim, .. HacimGunu(bugun, 3000, new TimeOnly(14, 0))]));
        Assert.Null(ModulOlculeri.GoreceliHacim([.. gecmis.Where(m => m.Baslangic < IstanbulSaati.Utc(gun.AddDays(7), TimeOnly.MinValue)), .. HacimGunu(bugun, 3000, new TimeOnly(14, 0))]));
    }

    // ---- Uçtan uca ----

    [Fact]
    public async Task Hacim_uyarisi_gunde_bir_kez_yazilir_modul_kapaliyken_yazilmaz()
    {
        foreach (var acik in new[] { true, false })
        {
            var gun = new DateOnly(2026, 12, 2);
            var takvim = new SeansTakvimi([], []);
            var depo = new BellekIslemDeposu(HesapDurumu.Yeni(Guid.Empty, 100_000m), new Dictionary<Sembol, decimal?> { [Thy] = 0.2m });
            var mumlar = new BellekMumDeposu();
            await mumlar.KaydetAsync([.. Enumerable.Range(1, 9).SelectMany(i => HacimGunu(gun.AddDays(-i), 1000, new TimeOnly(17, 55)))], default);
            var bugun = HacimGunu(gun, 5000, new TimeOnly(11, 30)).ToList();
            var demo = new DemoServisi(depo, new SanalAraciKurum(), new YapayPiyasaVerisi(takvim, new SanalSaat(IstanbulSaati.Utc(gun, new TimeOnly(11, 35)))),
                mumlar, new BellekUyariDeposu(), takvim, moduller: new ModulAyarlari { OlaganDisiHacim = acik });
            foreach (var m in bugun)
            {
                await mumlar.KaydetAsync([m], default);
                await demo.MumKapandiAsync(m, new AnalizSonucu(MumKabulDurumu.Yeni, [], [], [], false), default);
            }
            Assert.Equal(0, demo.Hatalar);
            Assert.Equal(acik ? 1 : 0, depo.Olaylar.Count(o => o.Tur == RiskOlayiTuru.HacimUyarisi));
        }
    }

    [Fact]
    public async Task Geri_testte_her_modul_yalniz_alim_azaltir_ve_kendi_gerekcesiyle_reddeder()
    {
        var takvim = new SeansTakvimi([], []);
        var bit = new DateOnly(2026, 9, 25);
        async Task<GeriTestSonucu> Calistir(ModulAyarlari m) => await GeriTestMotoru.CalistirAsync(
            new YapayPiyasaVerisi(takvim, new SanalSaat(IstanbulSaati.Utc(bit.AddDays(1), new TimeOnly(19, 0)))), takvim,
            new GeriTestAyarlari([new("SISE"), new("BIMAS"), new("ASELS")], new DateOnly(2026, 9, 14), bit, 100_000m, 0.3m, Strateji: StratejiAyarlari.Klasik with { Moduller = m }));
        static int Alim(GeriTestSonucu s) => s.Olaylar.Count(o => o.Tur == RiskOlayiTuru.AlimEmri);

        var taban = await Calistir(ModulAyarlari.Kapali);
        Assert.True(Alim(taban) > 0);
        foreach (var (m, gerekce) in new (ModulAyarlari, string)[]
                 {
                     (new() { TrendGucu = true, EnAzAdx = 60m }, "trend"),
                     (new() { GoreceliGuc = true }, "BIST 100'den zayıf"),
                     (new() { OlaganDisiHacim = true, HacimKati = 20m }, "hacim olağan"),
                 })
        {
            var s = await Calistir(m);
            Assert.True(Alim(s) < Alim(taban), $"{gerekce}: {Alim(s)} / {Alim(taban)}");
            Assert.Contains(s.Olaylar, o => o.Tur == RiskOlayiTuru.AlimReddedildi && o.Aciklama.Contains(gerekce));
            Assert.DoesNotContain(s.Olaylar, o => o.Aciklama.Contains("bilinmiyor (veri yetersiz)"));    // ölçüler gerçekten hesaplandı
            Assert.Contains("modül: ", GeriTestMotoru.RaporMarkdown(s));
        }
        var rejim = await Calistir(new() { RejimFiltresi = true });
        Assert.DoesNotContain(rejim.Olaylar, o => o.Aciklama.Contains("rejimi bilinmiyor") || o.Aciklama.Contains("Rejim: bilinmiyor"));
    }
}
