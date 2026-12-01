using BitsOtoTrade.Adapters.Simulation.Veri;
using BitsOtoTrade.Adapters.Simulation.Zaman;
using BitsOtoTrade.Application.Analiz;
using BitsOtoTrade.Application.Bildirim;
using BitsOtoTrade.Application.Isletim;
using BitsOtoTrade.Application.Veri;
using BitsOtoTrade.Domain.Piyasa;
using BitsOtoTrade.Domain.Seans;
using BitsOtoTrade.UnitTests.Veri;
using BitsOtoTrade.Adapters.Simulation.Islem;
using BitsOtoTrade.Application.Islem;
using BitsOtoTrade.Application.Mumlar;
using BitsOtoTrade.Domain.Islem;
using static BitsOtoTrade.UnitTests.Bildirim.BildirimServisiTestleri;
using BellekIslemDeposu = BitsOtoTrade.UnitTests.Islem.DemoServisiTestleri.BellekIslemDeposu;

namespace BitsOtoTrade.UnitTests.Analiz;

/// <summary>Metrikler süreç geneldir: bu testler başka testlerle paralel çalışmaz (sayaçlar karışmasın).</summary>
[CollectionDefinition(Ad, DisableParallelization = true)]
public sealed class MetrikKoleksiyonu
{
    public const string Ad = "Metrik";
}

/// <summary>PRJ-0004 T16: analiz, uyarı ve bildirim metrikleri.</summary>
[Collection(MetrikKoleksiyonu.Ad)]
public sealed class MetrikTestleri
{
    private static readonly DateOnly Pazartesi = new(2026, 11, 30);
    private static readonly Sembol Thy = new("THYAO");

    [Fact]
    public async Task Analiz_mum_suresi_gecikme_ve_uyari_sayilarini_olcer()
    {
        using var ozet = new MetrikOzeti();
        var takvim = new SeansTakvimi([], []);
        var saat = new SanalSaat(IstanbulSaati.Utc(Pazartesi, new TimeOnly(9, 0)));
        var mumlar = new BellekMumDeposu();
        var uyarilar = new BellekUyariDeposu();
        var veri = new YapayPiyasaVerisi(takvim, saat);
        await new GecmisYukleyici(veri, mumlar, takvim, saat).YukleAsync(Thy, default);
        var dongu = new AnalizDongusu(mumlar, new BellekFormasyonDeposu(), uyarilar, new BellekServisDurumu(), takvim, saat);
        await dongu.BaslatAsync([Thy], default);
        var gunSonu = new YapayPiyasaVerisi(takvim, new SanalSaat(IstanbulSaati.Utc(Pazartesi, new TimeOnly(19, 0))));
        var gun = await gunSonu.GecmisMumlarAsync(Thy, ZamanDilimi.BesDakika, IstanbulSaati.Utc(Pazartesi, TimeOnly.MinValue), IstanbulSaati.Utc(Pazartesi, new TimeOnly(19, 0)), default);

        for (var n = 0; n < gun.Count; n++)
        {
            saat.Ayarla(gun[n].Baslangic.AddMinutes(5).AddSeconds(3));  // her mum kapanıştan 3 sn sonra işlenir
            await dongu.IsleAsync(gun[n], default);
            if (n == 10) await dongu.IsleAsync(gun[n], default);        // gün ortasında aynı mum tekrar
        }

        var tani = ozet.OzetVeSifirlamadan();
        Assert.True(ozet.Sayac("bitsoto.mum.islenen") == gun.Count + 1, tani);
        Assert.True(ozet.Sayac("bitsoto.mum.islenen", "durum=AyniTekrar") == 1, tani);
        Assert.Equal(1, ozet.Sayac("bitsoto.mum.islenen", "durum=AyniTekrar"));
        var (adet, _, enCok) = ozet.Dagilim("bitsoto.mum.gecikme");
        Assert.Equal(gun.Count, adet);                              // tekrar mum işlenmediği için süre/gecikme yazılmaz
        Assert.Equal(3, enCok, precision: 3);
        Assert.Equal(gun.Count, ozet.Dagilim("bitsoto.mum.isleme_suresi").Adet);
        Assert.Equal(uyarilar.Kayitlar.Count, ozet.Sayac("bitsoto.uyari.uretilen"));
        Assert.NotEqual(0, ozet.Sayac("bitsoto.uyari.uretilen", "gecikmis=False"));
        Assert.Contains("bitsoto.mum.islenen{durum=AyniTekrar}=1", ozet.OzetVeSifirla());
        Assert.Equal("ölçüm yok", ozet.OzetVeSifirla());            // aralık başına sıfırlanır
    }

    [Fact]
    public async Task Demo_yalniz_yazilan_gerceklesme_ve_olaylari_sayar_hatayi_ayri_sayar()
    {
        using var ozet = new MetrikOzeti();
        var gun = new DateOnly(2026, 12, 1);
        var takvim = new SeansTakvimi([], []);
        var saat = new SanalSaat(IstanbulSaati.Utc(gun, new TimeOnly(11, 0)));
        var durum = HesapDurumu.Yeni(Guid.NewGuid(), 100_000m);
        durum.Nakit -= 10_000m;
        durum.Pozisyonlar[Thy] = new Pozisyon { Sembol = Thy, Adet = 100, OrtalamaMaliyet = 100m, SonFiyat = 100m, Stop = 98m, IlkStop = 98m };
        durum.Bekleyenler.Add(new BekleyenEmir { IstemciEmirKimligi = Guid.NewGuid(), Sembol = Thy, Yon = IslemYonu.Sat, Adet = 100,
            Verilis = IstanbulSaati.Utc(gun, new TimeOnly(10, 55)), Neden = "stop (R-10)" });
        var depo = new BellekIslemDeposu(durum, new Dictionary<Sembol, decimal?> { [Thy] = 0.2m });
        var demo = new DemoServisi(depo, new SanalAraciKurum(), new YapayPiyasaVerisi(takvim, saat), new BellekMumDeposu(), new BellekUyariDeposu(), takvim);
        Mum M(int dk) => new(Thy, ZamanDilimi.BesDakika, IstanbulSaati.Utc(gun, new TimeOnly(11, dk)), 99m, 99.5m, 98.5m, 99m, 1000);
        var sonuc = new AnalizSonucu(MumKabulDurumu.Yeni, [], [], [], false);

        depo.KayitHatasi = true;
        await demo.MumKapandiAsync(M(0), sonuc, default);          // satış doldu ama kayıt geri alındı
        Assert.Equal((1L, 0L, 0L), (ozet.Sayac("bitsoto.demo.hata"), ozet.Sayac("bitsoto.demo.gerceklesme"), ozet.Sayac("bitsoto.demo.islenen")));
        depo.KayitHatasi = false;
        await demo.MumKapandiAsync(M(5), sonuc, default);
        Assert.Equal(1, ozet.Sayac("bitsoto.demo.gerceklesme", "yon=Sat"));
        Assert.Equal(1, ozet.Sayac("bitsoto.demo.islenen"));
        Assert.Equal(ozet.Sayac("bitsoto.demo.risk_olayi"), ozet.Sayac("bitsoto.demo.risk_olayi", "tur="));
    }

    [Fact]
    public async Task Bildirim_gonderimleri_kanal_ve_sonucla_sayilir()
    {
        using var ozet = new MetrikOzeti();
        var an = new DateTimeOffset(2026, 11, 30, 8, 0, 0, TimeSpan.Zero);
        var ali = Guid.NewGuid();
        var d = new SahteDepo();
        d.Izleyenler["THYAO"] = [ali];
        d.Hedefler[ali] = [new(ali, Kanal.EPosta, "ali@ornek.invalid"), new(ali, Kanal.Tarayici, "https://push.ornek/1", "p", "a")];
        d.Uyarilar.Add(new BildirilecekUyari(1, "THYAO", "5dk", "al", 72m, "orta", 1m, 1m, 1m, an.AddMinutes(-5)));
        var eposta = new SahteKanal(Kanal.EPosta);
        var tarayici = new SahteKanal(Kanal.Tarayici, _ => new GonderimSonucu(GonderimDurumu.GeciciHata, "zaman aşımı"));
        await new BildirimServisi(d, [eposta, tarayici], new SanalSaat(an)).IsleAsync(default);
        Assert.Equal(1, ozet.Sayac("bitsoto.bildirim.gonderim", "kanal=eposta,sonuc=Gonderildi"));
        Assert.Equal(1, ozet.Sayac("bitsoto.bildirim.gonderim", "kanal=tarayici,sonuc=GeciciHata"));
    }
}
