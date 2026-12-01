using BitsOtoTrade.Adapters.Simulation.Veri;
using BitsOtoTrade.Adapters.Simulation.Zaman;
using BitsOtoTrade.Application.Veri;
using BitsOtoTrade.Domain.Piyasa;
using BitsOtoTrade.Domain.Seans;

namespace BitsOtoTrade.UnitTests.Veri;

public sealed class YapayVeriTestleri
{
    private static readonly Sembol Thyao = new("THYAO");
    private static readonly DateOnly Pazartesi = new(2026, 11, 30);
    private static SeansTakvimi Takvim() => new([new DateOnly(2026, 12, 1)], [new DateOnly(2026, 12, 2)]);

    [Fact]
    public async Task Ayni_tohum_ayni_seri_farkli_tohum_farkli_seri()
    {
        var saat = new SanalSaat(IstanbulSaati.Utc(Pazartesi, new TimeOnly(19, 0)));
        var bas = IstanbulSaati.Utc(Pazartesi, TimeOnly.MinValue);
        var a = await new YapayPiyasaVerisi(Takvim(), saat).GecmisMumlarAsync(Thyao, ZamanDilimi.BesDakika, bas, saat.SimdiUtc, default);
        var b = await new YapayPiyasaVerisi(Takvim(), saat).GecmisMumlarAsync(Thyao, ZamanDilimi.BesDakika, bas, saat.SimdiUtc, default);
        var c = await new YapayPiyasaVerisi(Takvim(), saat, tohum: 7).GecmisMumlarAsync(Thyao, ZamanDilimi.BesDakika, bas, saat.SimdiUtc, default);
        Assert.Equal(a, b);
        Assert.NotEqual(a.Select(m => m.Kapanis), c.Select(m => m.Kapanis));
    }

    [Fact]
    public async Task Tam_gun_96_yarim_gun_30_tatil_0_mum_ve_hepsi_fiyat_adiminda()
    {
        var saat = new SanalSaat(IstanbulSaati.Utc(new DateOnly(2026, 12, 3), new TimeOnly(9, 0)));
        var veri = new YapayPiyasaVerisi(Takvim(), saat);
        var mumlar = await veri.GecmisMumlarAsync(Thyao, ZamanDilimi.BesDakika, IstanbulSaati.Utc(Pazartesi, TimeOnly.MinValue), saat.SimdiUtc, default);
        var gunlere = mumlar.GroupBy(m => IstanbulSaati.TarihVeSaat(m.Baslangic).Tarih).ToDictionary(g => g.Key, g => g.Count());
        Assert.Equal(96, gunlere[Pazartesi]);
        Assert.False(gunlere.ContainsKey(new DateOnly(2026, 12, 1)));
        Assert.Equal(30, gunlere[new DateOnly(2026, 12, 2)]);
        Assert.All(mumlar, m => Assert.True(FiyatAdimi.GecerliMi(m.Kapanis) && FiyatAdimi.GecerliMi(m.EnYuksek) && FiyatAdimi.GecerliMi(m.EnDusuk)));
    }

    [Fact]
    public async Task Kapanmamis_mum_verilmez()
    {
        var saat = new SanalSaat(IstanbulSaati.Utc(Pazartesi, new TimeOnly(10, 7)));
        var mumlar = await new YapayPiyasaVerisi(Takvim(), saat).GecmisMumlarAsync(Thyao, ZamanDilimi.BesDakika, IstanbulSaati.Utc(Pazartesi, TimeOnly.MinValue), saat.SimdiUtc.AddHours(5), default);
        Assert.Single(mumlar);   // yalnız 10:00 mumu kapandı
        var gunluk = await new YapayPiyasaVerisi(Takvim(), saat).GecmisMumlarAsync(Thyao, ZamanDilimi.BirGun, IstanbulSaati.Utc(Pazartesi, TimeOnly.MinValue), saat.SimdiUtc, default);
        Assert.Empty(gunluk);    // gün kapanmadı
    }

    [Fact]
    public async Task Canli_akis_sanal_saat_ilerledikce_mum_verir()
    {
        var saat = new SanalSaat(IstanbulSaati.Utc(Pazartesi, new TimeOnly(10, 0)));
        var veri = new YapayPiyasaVerisi(Takvim(), saat);
        using var iptal = new CancellationTokenSource(TimeSpan.FromSeconds(5));
        var alinan = new List<Mum>();
        var gorev = Task.Run(async () =>
        {
            await foreach (var m in veri.CanliMumlarAsync([Thyao], saat.SimdiUtc, iptal.Token))
            {
                alinan.Add(m);
                if (alinan.Count == 3) break;
            }
        });
        for (var n = 0; n < 3; n++) { await Task.Delay(120); saat.Ilerlet(TimeSpan.FromMinutes(5)); }
        await gorev;
        Assert.Equal([10, 10, 10], alinan.Select(m => IstanbulSaati.TarihVeSaat(m.Baslangic).Saat.Hour));
        Assert.Equal([0, 5, 10], alinan.Select(m => IstanbulSaati.TarihVeSaat(m.Baslangic).Saat.Minute));
    }

    [Fact]
    public async Task Akis_yeniden_kurulurken_ve_kesintide_mum_kaybolmaz()
    {
        // Worker gibi: akış kurulur, açıkken saat birkaç adım ilerler, akış kapatılır; kapalıyken de saat ilerler (kesinti);
        // yeni akış son alınan mumdan sonrasını ister. "Şu andan" başlayan eski tasarımda bu senaryoda mumlar kayboluyordu.
        var saat = new SanalSaat(IstanbulSaati.Utc(Pazartesi, new TimeOnly(9, 59)));
        var veri = new YapayPiyasaVerisi(Takvim(), saat);
        var alinan = new List<DateTimeOffset>();
        var sonra = saat.SimdiUtc;
        var bitis = IstanbulSaati.Utc(Pazartesi, new TimeOnly(18, 1));
        var r = new Random(7);
        while (saat.SimdiUtc < bitis)
        {
            using var iptal = new CancellationTokenSource();
            var okuma = Task.Run(async () =>
            {
                try { await foreach (var m in veri.CanliMumlarAsync([Thyao], sonra, iptal.Token)) lock (alinan) alinan.Add(m.Baslangic); }
                catch (OperationCanceledException) { }
            });
            for (var n = 0; n < 3; n++) { saat.Ilerlet(TimeSpan.FromSeconds(r.Next(20, 120))); await Task.Delay(70); }
            iptal.Cancel();
            await okuma;
            lock (alinan) sonra = alinan.Count > 0 ? alinan.Max().AddMinutes(5) : sonra;
            saat.Ilerlet(TimeSpan.FromSeconds(r.Next(0, 400)));   // akış kapalıyken geçen süre (kesinti)
        }
        // Son kesintiden sonra akış bir kez daha açılır: kesintide kapanan mumlar önce gelir.
        using (var son = new CancellationTokenSource(TimeSpan.FromMilliseconds(300)))
        {
            try { await foreach (var m in veri.CanliMumlarAsync([Thyao], sonra, son.Token)) alinan.Add(m.Baslangic); }
            catch (OperationCanceledException) { }
        }
        var beklenen = (await new YapayPiyasaVerisi(Takvim(), saat).GecmisMumlarAsync(Thyao, ZamanDilimi.BesDakika,
            IstanbulSaati.Utc(Pazartesi, TimeOnly.MinValue), bitis, default)).Select(m => m.Baslangic).ToList();
        Assert.Equal(96, beklenen.Count);
        Assert.Equal(beklenen, alinan.Distinct().Order().ToList());
    }

    [Fact]
    public async Task Gecmis_yukleyici_isinma_icin_yeterli_mum_yukler()
    {
        var saat = new SanalSaat(IstanbulSaati.Utc(Pazartesi, new TimeOnly(9, 0)));
        var depo = new BellekMumDeposu();
        var sonuc = await new GecmisYukleyici(new YapayPiyasaVerisi(Takvim(), saat), depo, Takvim(), saat).YukleAsync(Thyao, default);
        Assert.True(sonuc.Gunluk >= GecmisYukleyici.GerekenGunluk, $"günlük {sonuc.Gunluk}");
        Assert.True(sonuc.Saatlik >= GecmisYukleyici.GerekenSaatlik, $"saatlik {sonuc.Saatlik}");
        Assert.True(sonuc.BesDakikalik >= 3 * 96);
        Assert.Equal(sonuc.Gunluk + sonuc.Saatlik + sonuc.BesDakikalik, depo.Tumu.Count);
        Assert.All(depo.Tumu.Where(m => m.Dilim == ZamanDilimi.BirSaat), m => Assert.Equal(0, IstanbulSaati.TarihVeSaat(m.Baslangic).Saat.Minute));
    }
}
