using System.Net;
using System.Net.Http.Json;
using BitsOtoTrade.Application.Rapor;
using BitsOtoTrade.Contracts;
using BitsOtoTrade.Domain.Islem;
using BitsOtoTrade.Infrastructure.Depolar;
using BitsOtoTrade.IntegrationTests.Veri;

namespace BitsOtoTrade.IntegrationTests.Api;

/// <summary>
/// PRJ-0004 T26: ekrandan geri test. API kaydeder, Worker (burada depo çağrılarıyla) çalıştırıp sonucu yazar; kullanıcı yalnız kendi
/// testini görür (RLS); kullanıcı başına tek bekleyen test; keşif tablosu yalnız bekleyenleri tutar.
/// </summary>
[Collection(VeriTabaniKoleksiyonu.Ad)]
public sealed class GeriTestApiTestleri(VeriTabaniOrtami ortam) : IDisposable
{
    private readonly ApiFabrikasi _api = new();
    public void Dispose() => _api.Dispose();

    private static readonly DateTimeOffset An = new(2026, 12, 2, 7, 25, 0, TimeSpan.Zero);

    private static GeriTestRaporu Rapor() => new("Yahoo Finance, gecikmeli", ["GARAN", "THYAO"], new DateOnly(2026, 11, 26), new DateOnly(2026, 12, 7), 8, 55,
        new PerformansOzeti(100_000m, 99_796.89m, -0.002m, 0.004m, 1, 0m, null, 0m, -203.11m, 19.81m, 8),
        [new GidisDonus("GARAN", An, 141.2m, An.AddMinutes(140), 139.9m, 141, -183.3m, 19.81m, -203.11m, "sat uyarısı", 1, 5)],
        [new GeriTestGerceklesmesi("GARAN", "al", 141, 141.2m, 9.9m, An, "AL uyarısı", 5), new GeriTestGerceklesmesi("GARAN", "sat", 141, 139.9m, 9.91m, An.AddMinutes(140), "sat uyarısı", null)],
        [new GeriTestOlayi(An, "AlimReddedildi", "THYAO", "üst dilim trendi SAT yönünde")],
        [new GeriTestMumu("GARAN", An, 141m, 141.5m, 140.9m, 141.2m, 1000), new GeriTestMumu("THYAO", An, 300m, 301m, 299m, 300m, 10)]);

    [VeriTabaniFact]
    public async Task Test_kaydedilir_worker_sonucu_yazar_ekran_sonucu_ve_mumlari_alir()
    {
        using var web = await _api.WebIstemcisiAsync(await _api.KullaniciKurAsync());
        var api = new ApiIstemcisi(web);
        var ben = (await web.GetFromJsonAsync<KullaniciYaniti>("/api/v1/kullanici/ben"))!.Id;

        var id = await api.GeriTestBaslatAsync(new GeriTestIstegi(["garan", "THYAO"], null, null, 100_000m));
        var liste = await api.GeriTestlerAsync();
        Assert.Equal(("bekliyor", 0.5m), (Assert.Single(liste).Durum, liste[0].AlimOrani));
        Assert.Equal(("gunici", "gelismis"), (liste[0].Ufuk, liste[0].Strateji));   // T27 varsayılan
        Assert.Equal(["GARAN", "THYAO"], liste[0].Paylar);
        // Kullanıcı başına tek bekleyen test.
        var ikinci = await web.PostAsJsonAsync("/api/v1/geri-testler", new GeriTestIstegi(["ASELS"], null, null, 100_000m));
        Assert.Equal(HttpStatusCode.Conflict, ikinci.StatusCode);
        Assert.Equal(HttpStatusCode.Conflict, (await web.GetAsync($"/api/v1/geri-testler/{id}")).StatusCode);   // henüz sonuç yok

        var depo = new GeriTestDeposu(ortam.Fabrika);
        Assert.Contains(new BekleyenGeriTest(id, ben), await depo.BekleyenlerAsync(default));
        var talep = await depo.BaslatAsync(ben, id, An, default);
        Assert.Equal(["GARAN", "THYAO"], talep!.Paylar.Select(p => p.Kod));
        Assert.Equal(0.5m, talep.AlimOrani);
        Assert.Equal(StratejiSecimi.Varsayilan, talep.Strateji);
        Assert.Equal("calisiyor", (await api.GeriTestlerAsync())[0].Durum);
        Assert.Equal(HttpStatusCode.NotFound, (await web.DeleteAsync($"/api/v1/geri-testler/{id}")).StatusCode);   // çalışan test silinmez
        Assert.Contains(new BekleyenGeriTest(id, ben), await depo.BekleyenlerAsync(default));                     // Worker yeniden başlarsa yine işler

        await depo.TamamlaAsync(ben, id, Rapor(), An.AddMinutes(1), default);
        Assert.DoesNotContain(await depo.BekleyenlerAsync(default), b => b.Id == id);
        var s = (await api.GeriTestAsync(id))!;
        Assert.Equal(("tamamlandi", new DateOnly(2026, 11, 26), new DateOnly(2026, 12, 7)), (s.Ozet.Durum, s.Ozet.Baslangic, s.Ozet.Bitis));
        Assert.Equal((8, 55, 99_796.89m), (s.IslemGunu, s.UyariSayisi, s.Performans.SonTutar));
        var i = Assert.Single(s.Islemler);
        Assert.Equal(("GARAN", -203.11m, "sat uyarısı", An), (i.Sembol, i.Net, i.CikisNedeni, i.Alis));
        Assert.Equal(["al", "sat"], s.Gerceklesmeler.Select(g => g.Yon));
        Assert.Equal("AlimReddedildi", Assert.Single(s.Olaylar).Tur);
        var mumlar = await api.GeriTestMumlariAsync(id, "garan");
        Assert.Equal(141.2m, Assert.Single(mumlar).Kapanis);
        Assert.Equal(HttpStatusCode.NotFound, (await web.GetAsync($"/api/v1/geri-testler/{id}/mumlar/ASELS")).StatusCode);

        // Bitince yeni test açılabilir; hata yazılan test listede açıklamasıyla görünür.
        var id2 = await api.GeriTestBaslatAsync(new GeriTestIstegi(["ASELS"], null, null, 50_000m, 0.3m, "aylik", "gelismis", BistFiltresi: false, GeceTasima: true, Moduller: "rejim;fren=3"));
        Assert.Equal(new StratejiSecimi(AnalizUfku.Aylik, StratejiProfili.Gelismis, false, true, new ModulAyarlari { RejimFiltresi = true, ZararFreni = true }), (await depo.BaslatAsync(ben, id2, An, default))!.Strateji);
        var secimli = (await api.GeriTestlerAsync())[0];
        Assert.Equal(("aylik", "gelismis", false, true), (secimli.Ufuk, secimli.Strateji, secimli.BistFiltresi, secimli.GeceTasima));
        Assert.Equal("rejim;fren=3", secimli.Moduller);
        await depo.HataYazAsync(ben, id2, "Yahoo'dan veri alınamadı: ASELS.", An, default);
        var son = await api.GeriTestlerAsync();
        Assert.Equal([id2, id], son.Select(t => t.Id));
        Assert.Equal(("hata", "Yahoo'dan veri alınamadı: ASELS."), (son[0].Durum, son[0].Hata));
        await api.GeriTestSilAsync(id2);
        Assert.Equal([id], (await api.GeriTestlerAsync()).Select(t => t.Id));
    }

    [VeriTabaniFact]
    public async Task Baskasinin_testi_gorunmez_ve_gecersiz_istek_reddedilir()
    {
        using var a = await _api.WebIstemcisiAsync(await _api.KullaniciKurAsync());
        using var b = await _api.WebIstemcisiAsync(await _api.KullaniciKurAsync());
        var aId = (await a.GetFromJsonAsync<KullaniciYaniti>("/api/v1/kullanici/ben"))!.Id;
        var id = await new ApiIstemcisi(a).GeriTestBaslatAsync(new GeriTestIstegi(["GARAN"], null, null, 100_000m));
        await new GeriTestDeposu(ortam.Fabrika).TamamlaAsync(aId, id, Rapor(), An, default);

        Assert.Empty(await new ApiIstemcisi(b).GeriTestlerAsync());
        Assert.Equal(HttpStatusCode.NotFound, (await b.GetAsync($"/api/v1/geri-testler/{id}")).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await b.GetAsync($"/api/v1/geri-testler/{id}/mumlar/GARAN")).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await b.DeleteAsync($"/api/v1/geri-testler/{id}")).StatusCode);
        Assert.Single(await new ApiIstemcisi(a).GeriTestlerAsync());
        // Başka kullanıcının kapsamıyla depo da bulamaz (RLS).
        var bId = (await b.GetFromJsonAsync<KullaniciYaniti>("/api/v1/kullanici/ben"))!.Id;
        Assert.Null(await new GeriTestDeposu(ortam.Fabrika).GetirAsync(bId, id, default));

        foreach (var istek in new[]
        {
            new GeriTestIstegi([], null, null, 100_000m),
            new GeriTestIstegi(["G4R@N"], null, null, 100_000m),
            new GeriTestIstegi(["GARAN"], null, null, 10m),
            new GeriTestIstegi(["GARAN"], new DateOnly(2026, 12, 5), new DateOnly(2026, 12, 1), 100_000m),
            new GeriTestIstegi(["GARAN"], null, null, 100_000m, 2m),
            new GeriTestIstegi(["GARAN"], null, null, 100_000m, null, "yillik"),
            new GeriTestIstegi(["GARAN"], null, null, 100_000m, null, null, "agresif"),
            new GeriTestIstegi(["GARAN"], null, null, 100_000m, Moduller: "balina"),
        })
        {
            var y = await b.PostAsJsonAsync("/api/v1/geri-testler", istek);
            Assert.Equal(HttpStatusCode.BadRequest, y.StatusCode);
            Assert.False(string.IsNullOrEmpty((await y.Content.ReadFromJsonAsync<HataYaniti>())!.Hata));
        }
        Assert.Equal(HttpStatusCode.Unauthorized, (await _api.CreateClient().GetAsync("/api/v1/geri-testler")).StatusCode);
    }
}
