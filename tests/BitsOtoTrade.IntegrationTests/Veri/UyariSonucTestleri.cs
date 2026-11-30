using BitsOtoTrade.Adapters.Simulation.Zaman;
using BitsOtoTrade.Analysis.Formasyonlar;
using BitsOtoTrade.Analysis.Uyarilar;
using BitsOtoTrade.Application.Analiz;
using BitsOtoTrade.Domain.Piyasa;
using BitsOtoTrade.Domain.Seans;
using BitsOtoTrade.Infrastructure.Depolar;

namespace BitsOtoTrade.IntegrationTests.Veri;

[Collection(VeriTabaniKoleksiyonu.Ad)]
public sealed class UyariSonucTestleri(VeriTabaniOrtami ortam)
{
    [VeriTabaniFact]
    public async Task Acik_uyari_kayitli_mumlarla_sonuclanir_bir_kez_yazilir_rapora_girer()
    {
        var s = new Sembol("R" + Guid.NewGuid().ToString("N")[..4].ToUpperInvariant().Replace('0', 'A'));
        var gun = new DateOnly(2026, 12, 2);
        DateTimeOffset T(int i) => IstanbulSaati.Utc(gun, new TimeOnly(10, 0)).AddMinutes(5 * i);
        var mumlar = new MumDeposu(ortam.Fabrika);
        await mumlar.KaydetAsync([
            new Mum(s, ZamanDilimi.BesDakika, T(0), 99m, 100m, 99m, 100m, 1000),
            new Mum(s, ZamanDilimi.BesDakika, T(1), 100m, 101m, 99.5m, 100.5m, 1000),
            new Mum(s, ZamanDilimi.BesDakika, T(2), 100.5m, 104.2m, 100.5m, 104m, 1000),
        ], default);
        var uyarilar = new UyariDeposu(ortam.Fabrika);
        Assert.True(await uyarilar.KaydetAsync(new Uyari(s, ZamanDilimi.BesDakika, Yon.Al, 0, T(0), T(4), 71m, UyariGucu.Orta, [], ["MACD sinyal çizgisini yukarı kesti"],
            100m, 98m, 104m, []), false, T(1), default));

        var depo = new UyariSonucDeposu(ortam.Fabrika);
        var saat = new SanalSaat(T(2));                          // ikinci mum henüz kapanmadı: değerlendirilmez
        var servis = new UyariSonucServisi(depo, mumlar, new SeansTakvimi([], []), saat);
        await servis.SonuclandirAsync(default);
        Assert.Equal(1, (await depo.RaporVerisiAsync([s.Kod], T(-1), default)).Acik);

        saat.Ayarla(T(3));
        await servis.SonuclandirAsync(default);
        var (sonuclanan, acik) = await depo.RaporVerisiAsync([s.Kod], T(-1), default);
        Assert.Equal(0, acik);
        var u = Assert.Single(sonuclanan);
        Assert.Equal((UyariSonucTuru.Hedef, 2m, 0.04m), (u.Sonuc.Tur, u.Sonuc.RKati, u.Sonuc.Getiri));
        Assert.Equal(["MACD sinyal çizgisini yukarı kesti"], u.Tetikler);

        // Sonuç bir kez yazılır: sonradan farklı sonuç gelse de değişmez.
        await depo.YazAsync((await uyarilar.SonUyarilarAsync([s.Kod], 1, default))[0].Id, new UyariSonucu(UyariSonucTuru.Stop, T(5), -0.02m, -1m), default);
        Assert.Equal(UyariSonucTuru.Hedef, Assert.Single((await depo.RaporVerisiAsync([s.Kod], T(-1), default)).Sonuclanan).Sonuc.Tur);
    }
}
