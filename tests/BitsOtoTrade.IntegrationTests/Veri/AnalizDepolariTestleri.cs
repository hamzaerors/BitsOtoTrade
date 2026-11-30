using BitsOtoTrade.Analysis.Formasyonlar;
using BitsOtoTrade.Analysis.Uyarilar;
using BitsOtoTrade.Application.Analiz;
using BitsOtoTrade.Domain.Piyasa;
using BitsOtoTrade.Infrastructure.Depolar;
using BitsOtoTrade.Infrastructure.Veri.Kayitlar;

namespace BitsOtoTrade.IntegrationTests.Veri;

[Collection(VeriTabaniKoleksiyonu.Ad)]
public sealed class AnalizDepolariTestleri(VeriTabaniOrtami ortam)
{
    private static readonly DateTimeOffset An = new(2026, 11, 30, 7, 0, 0, TimeSpan.Zero);
    private static Sembol Rastgele() => new("U" + Guid.NewGuid().ToString("N")[..4].ToUpperInvariant().Replace('0', 'A'));

    [VeriTabaniFact]
    public async Task Uyari_bir_kez_kaydedilir_ve_okunur()
    {
        var s = Rastgele();
        var u = new Uyari(s, ZamanDilimi.BesDakika, Yon.Al, 10, An, An.AddMinutes(20), 72.5m, UyariGucu.Orta,
            [new UyariBileseni("Tetik", 30, 30, "MACD")], ["MACD sinyal çizgisini yukarı kesti"], 100m, 98.5m, 103m, []);
        var depo = new UyariDeposu(ortam.Fabrika);
        Assert.True(await depo.KaydetAsync(u, false, An, default));
        Assert.False(await depo.KaydetAsync(u, false, An, default));
        var ozet = (await depo.SonrakilerAsync(An.AddSeconds(-1), default)).Where(x => x.Sembol == s).ToList();
        Assert.Equal(new UyariOzeti(s, ZamanDilimi.BesDakika, Yon.Al, An), Assert.Single(ozet));
    }

    [VeriTabaniFact]
    public async Task Formasyon_bir_kez_kaydedilir()
    {
        var s = Rastgele();
        var t = new FormasyonTespiti(FormasyonTuru.IkiliDip, s, ZamanDilimi.BirSaat, 40, An, new GuvenBilesenleri(0.8m, 0.6m, 1m),
            [new CizimNoktasi("D1", An.AddHours(-20), 99.5m), new CizimNoktasi("Kırılım", An, 103.2m)], 106m, 99.5m, 103m);
        var depo = new FormasyonDeposu(ortam.Fabrika);
        await depo.KaydetAsync([t, t], default);
        var okunan = Assert.Single(await depo.OkuAsync(s, ZamanDilimi.BirSaat, An.AddDays(-1), default));
        Assert.Equal(t.Guven.Toplam, okunan.Guven);
        Assert.Contains("Kırılım", okunan.Noktalar);
    }

    [VeriTabaniFact]
    public async Task Servis_durumu_ustune_yazilir()
    {
        var depo = new ServisDurumuDeposu(ortam.Fabrika);
        var ad = "test-" + Guid.NewGuid().ToString("N")[..6];
        await depo.YazAsync(new ServisDurumu(ad, An, An, "çalışıyor"), default);
        await depo.YazAsync(new ServisDurumu(ad, An.AddMinutes(5), An.AddMinutes(5), "çalışıyor"), default);
        Assert.Equal(An.AddMinutes(5), (await depo.OkuAsync(ad, default))!.SonMum);
    }

    [VeriTabaniFact]
    public async Task Izlenen_semboller_hesap_bilgisi_olmadan_okunur()
    {
        var hesaplar = new HesapDeposu(ortam.Fabrika);
        var k = await hesaplar.KullaniciOlusturAsync("T", $"i-{Guid.NewGuid():N}@ornek.invalid", An, default);
        var a = await hesaplar.HesapOlusturAsync(k, "A", HesapTuru.Demo, 1000m, An, default);
        var b = await hesaplar.HesapOlusturAsync(k, "B", HesapTuru.Demo, 1000m, An, default);
        var s = Rastgele();
        var izlenen = new IzlenenSemboller(ortam.Fabrika);

        await hesaplar.IzlemeyeEkleAsync(a, s, null, An, default);
        await hesaplar.IzlemeyeEkleAsync(b, s, null, An, default);
        Assert.Contains(s, await izlenen.OkuAsync(default));
        await hesaplar.IzlemedenCikarAsync(a, s, default);
        Assert.Contains(s, await izlenen.OkuAsync(default));        // B hâlâ izliyor
        await hesaplar.IzlemedenCikarAsync(b, s, default);
        Assert.DoesNotContain(s, await izlenen.OkuAsync(default));
    }
}
