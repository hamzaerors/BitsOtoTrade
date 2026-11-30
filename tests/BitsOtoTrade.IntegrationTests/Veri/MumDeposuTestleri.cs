using BitsOtoTrade.Domain.Piyasa;
using BitsOtoTrade.Infrastructure.Depolar;

namespace BitsOtoTrade.IntegrationTests.Veri;

[Collection(VeriTabaniKoleksiyonu.Ad)]
public sealed class MumDeposuTestleri(VeriTabaniOrtami ortam)
{
    // Her test kendi rastgele sembolüyle çalışır; başka testlerin ya da gerçek verinin satırlarına dokunmaz.
    private static Sembol RastgeleSembol() => new("T" + Guid.NewGuid().ToString("N")[..4].ToUpperInvariant().Replace('0', 'A'));

    [VeriTabaniFact]
    public async Task Mumlar_yazilir_okunur_ve_duzeltme_ustune_yazar()
    {
        var s = RastgeleSembol();
        var t = new DateTimeOffset(2026, 11, 30, 7, 0, 0, TimeSpan.Zero);
        var depo = new MumDeposu(ortam.Fabrika);
        await depo.KaydetAsync([
            new Mum(s, ZamanDilimi.BesDakika, t, 10m, 11m, 9m, 10.5m, 100),
            new Mum(s, ZamanDilimi.BesDakika, t.AddMinutes(5), 10.5m, 10.8m, 10.1m, 10.2m, 200),
            new Mum(s, ZamanDilimi.BesDakika, new DateTimeOffset(2026, 12, 1, 7, 0, 0, TimeSpan.Zero), 10.2m, 10.4m, 10.0m, 10.3m, 50),
        ], default);
        await depo.KaydetAsync([new Mum(s, ZamanDilimi.BesDakika, t.AddMinutes(5), 10.5m, 10.9m, 10.1m, 10.6m, 250)], default);

        var okunan = await depo.OkuAsync(s, ZamanDilimi.BesDakika, t, t.AddDays(10), default);
        Assert.Equal(3, okunan.Count);                         // iki ayın bölümü de kullanıldı
        Assert.Equal(10.6m, okunan[1].Kapanis);                // düzeltme üstüne yazdı
        Assert.Equal(250, okunan[1].Hacim);
        Assert.Equal(t, okunan[0].Baslangic);

        var son2 = await depo.SonMumlarAsync(s, ZamanDilimi.BesDakika, 2, t.AddDays(10), default);
        Assert.Equal([t.AddMinutes(5), new DateTimeOffset(2026, 12, 1, 7, 0, 0, TimeSpan.Zero)], son2.Select(m => m.Baslangic));
    }
}
