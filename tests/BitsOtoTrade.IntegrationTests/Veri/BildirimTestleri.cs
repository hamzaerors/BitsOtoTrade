using BitsOtoTrade.Adapters.Simulation.Zaman;
using BitsOtoTrade.Analysis.Formasyonlar;
using BitsOtoTrade.Analysis.Uyarilar;
using BitsOtoTrade.Application.Bildirim;
using BitsOtoTrade.Domain.Piyasa;
using BitsOtoTrade.Infrastructure.Depolar;
using BitsOtoTrade.Infrastructure.Veri.Kayitlar;

namespace BitsOtoTrade.IntegrationTests.Veri;

[Collection(VeriTabaniKoleksiyonu.Ad)]
public sealed class BildirimTestleri(VeriTabaniOrtami ortam)
{
    private sealed class KayitKanali(string ad) : IBildirimKanali
    {
        public List<BildirimHedefi> Gonderilen { get; } = [];
        public string Ad => ad;
        public bool Hazir => true;
        public Task<GonderimSonucu> GonderAsync(BildirimHedefi hedef, BildirimMesaji mesaj, CancellationToken iptal)
        {
            Gonderilen.Add(hedef);
            return Task.FromResult(new GonderimSonucu(GonderimDurumu.Gonderildi));
        }
    }

    private static Sembol Rastgele() => new("B" + Guid.NewGuid().ToString("N")[..4].ToUpperInvariant().Replace('0', 'A'));

    private async Task<(Guid Kullanici, Guid Hesap, string EPosta)> KullaniciAsync(Sembol izlenen)
    {
        var h = new HesapDeposu(ortam.Fabrika);
        var ePosta = $"b-{Guid.NewGuid():N}@ornek.invalid";
        var k = await h.KullaniciOlusturAsync("B", ePosta, DateTimeOffset.UtcNow, default);
        var hesap = await h.HesapOlusturAsync(k, "Demo", HesapTuru.Demo, 1000m, DateTimeOffset.UtcNow, default);
        await h.IzlemeyeEkleAsync(hesap, izlenen, null, DateTimeOffset.UtcNow, default);
        return (k, hesap, ePosta);
    }

    [VeriTabaniFact]
    public async Task Izleme_listesi_degisince_bildirim_aboneligi_guncellenir()
    {
        var s = Rastgele();
        var (k, hesap, _) = await KullaniciAsync(s);
        var d = new BildirimDeposu(ortam.Fabrika);
        Assert.Equal([k], await d.PayiIzleyenlerAsync(s.Kod, default));
        await new HesapDeposu(ortam.Fabrika).IzlemedenCikarAsync(hesap, s, default);
        Assert.Empty(await d.PayiIzleyenlerAsync(s.Kod, default));
    }

    [VeriTabaniFact]
    public async Task Eposta_acik_kullaniciya_bir_kez_gider_kapali_olana_gitmez_gecikmis_bildirilmez()
    {
        var s = Rastgele();
        var (acikK, _, acikEPosta) = await KullaniciAsync(s);
        var (kapaliK, _, _) = await KullaniciAsync(s);
        var d = new BildirimDeposu(ortam.Fabrika);
        await d.TercihYazAsync(acikK, Kanal.EPosta, true, default);
        await d.TercihYazAsync(kapaliK, Kanal.EPosta, false, default);

        var an = DateTimeOffset.UtcNow;
        var uyarilar = new UyariDeposu(ortam.Fabrika);
        await uyarilar.KaydetAsync(Uyari(s, an.AddMinutes(-3)), gecikmis: false, an, default);
        await uyarilar.KaydetAsync(Uyari(s, an.AddMinutes(-2)), gecikmis: true, an, default);

        var eposta = new KayitKanali(Kanal.EPosta);
        var servis = new BildirimServisi(d, [eposta], new SanalSaat(an));
        await servis.IsleAsync(default);
        await servis.IsleAsync(default);

        Assert.Equal([acikEPosta], eposta.Gonderilen.Where(h => h.KullaniciId == acikK || h.KullaniciId == kapaliK).Select(h => h.Adres));
        var kuyruk = await d.KuyrukAsync(acikK, default);
        Assert.Equal((short)KuyrukDurumu.Gonderildi, Assert.Single(kuyruk).Durum);
        Assert.Empty(await d.KuyrukAsync(kapaliK, default));
    }

    [VeriTabaniFact]
    public async Task Tercihler_ve_abonelikler_kullaniciya_ozel()
    {
        var (a, _, _) = await KullaniciAsync(Rastgele());
        var (b, _, _) = await KullaniciAsync(Rastgele());
        var d = new BildirimDeposu(ortam.Fabrika);
        await d.TercihYazAsync(a, Kanal.Tarayici, true, default);
        await d.TarayiciAboneligiEkleAsync(a, $"https://push.ornek.invalid/{Guid.NewGuid():N}", "p", "a", DateTimeOffset.UtcNow, default);
        Assert.True((await d.TercihlerAsync(a, default))[Kanal.Tarayici]);
        Assert.False((await d.TercihlerAsync(b, default))[Kanal.Tarayici]);
        Assert.Single(await d.HedeflerAsync(a, default));
        Assert.Empty(await d.HedeflerAsync(b, default));
    }

    private static Uyari Uyari(Sembol s, DateTimeOffset mum) =>
        new(s, ZamanDilimi.BesDakika, Yon.Al, 0, mum, mum.AddMinutes(20), 70m, UyariGucu.Orta, [new UyariBileseni("Tetik", 30, 30, "x")], ["x"], 100m, 99m, 102m, []);
}
