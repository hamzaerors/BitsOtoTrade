using System.Net;
using System.Net.Http.Json;
using BitsOtoTrade.Contracts;
using BitsOtoTrade.IntegrationTests.Veri;

namespace BitsOtoTrade.IntegrationTests.Api;

[Collection(VeriTabaniKoleksiyonu.Ad)]
public sealed class DemoApiTestleri(VeriTabaniOrtami ortam) : IDisposable
{
    private readonly ApiFabrikasi _api = new();
    public void Dispose() => _api.Dispose();

    private static async Task<HesapYaniti> HesapAsync(HttpClient web) =>
        (await (await web.PostAsJsonAsync("/api/v1/hesaplar", new HesapIstegi("Demo", "demo", 100_000m))).EnsureSuccessStatusCode()
            .Content.ReadFromJsonAsync<HesapYaniti>())!;

    [VeriTabaniFact]
    public async Task Sahip_icin_sure_sinirsiz_demo_baslar_para_hareketi_ve_durdurma_calisir()
    {
        _ = ortam;
        using var web = await _api.WebIstemcisiAsync(await _api.KullaniciKurAsync());
        var hesap = await HesapAsync(web);
        var api = new ApiIstemcisi(web);
        Assert.Null(await api.DemoDurumuAsync(hesap.Id));

        await api.DemoBaslatAsync(hesap.Id, 50_000m);
        var d = (await api.DemoDurumuAsync(hesap.Id))!;
        Assert.True(d.Calisiyor);
        Assert.Null(d.Oturum.BitisSiniri);                     // sistem sahibi: süre sınırı yok
        Assert.Equal(50_000m, d.Tutar);
        Assert.True(d.YapayVeri);
        var tekrar = await web.PostAsJsonAsync($"/api/v1/hesaplar/{hesap.Id}/demo", new DemoBaslatIstegi(10_000m));
        Assert.Equal(HttpStatusCode.Conflict, tekrar.StatusCode);

        await api.DemoParaHareketiAsync(hesap.Id, -20_000m);   // R-15
        d = (await api.DemoDurumuAsync(hesap.Id))!;
        Assert.Equal((30_000m, 30_000m, 30_000m), (d.Tutar, d.Zirve, d.YatirimTutari));
        var fazla = await web.PostAsJsonAsync($"/api/v1/hesaplar/{hesap.Id}/demo/para", new ParaHareketiIstegi(-1_000_000m));
        Assert.Equal(HttpStatusCode.BadRequest, fazla.StatusCode);
        var durmamis = await web.PostAsync($"/api/v1/hesaplar/{hesap.Id}/demo/yeniden-baslat", null);
        Assert.Equal(HttpStatusCode.BadRequest, durmamis.StatusCode); // R-04 tetiklenmeden yeniden başlatma yok

        await api.DemoDurdurAsync(hesap.Id);
        d = (await api.DemoDurumuAsync(hesap.Id))!;
        Assert.False(d.Calisiyor);
        Assert.Equal(30_000m, d.Oturum.SonucTutari);
        Assert.Equal("kullanıcı durdurdu", d.Oturum.BitisNedeni);
        Assert.Contains(await api.DemoOlaylariAsync(hesap.Id), o => o.Tur == "ParaHareketi");
        Assert.Single(await api.DemoOturumlariAsync(hesap.Id));
        Assert.Empty(await api.DemoIslemleriAsync(hesap.Id));

        await api.DemoBaslatAsync(hesap.Id, 10_000m);           // sıfırdan yeni deneme
        Assert.Equal(2, (await api.DemoOturumlariAsync(hesap.Id)).Count);
    }

    [VeriTabaniFact]
    public async Task Son_kullanici_icin_7_gun_siniri_ve_tutar_dogrulamasi()
    {
        using var web = await _api.WebIstemcisiAsync(await _api.KullaniciKurAsync(sistemSahibi: false));
        var hesap = await HesapAsync(web);
        var api = new ApiIstemcisi(web);
        var kucuk = await web.PostAsJsonAsync($"/api/v1/hesaplar/{hesap.Id}/demo", new DemoBaslatIstegi(10m));
        Assert.Equal(HttpStatusCode.BadRequest, kucuk.StatusCode);
        var once = _api.Saat.SimdiUtc;
        await api.DemoBaslatAsync(hesap.Id, 25_000m);
        var d = (await api.DemoDurumuAsync(hesap.Id))!;
        Assert.NotNull(d.Oturum.BitisSiniri);
        Assert.InRange(d.Oturum.BitisSiniri!.Value - once, TimeSpan.FromDays(7) - TimeSpan.FromMinutes(1), TimeSpan.FromDays(7) + TimeSpan.FromMinutes(1));
    }

    [VeriTabaniFact]
    public async Task Demoda_elde_ya_da_emirde_olan_pay_izleme_listesinden_cikarilamaz()
    {
        using var web = await _api.WebIstemcisiAsync(await _api.KullaniciKurAsync());
        var hesap = await HesapAsync(web);
        var api = new ApiIstemcisi(web);
        foreach (var s in new[] { "THYAO", "GARAN", "ASELS" }) await api.IzlemeyeEkleAsync(hesap.Id, s, 0.2m);
        await api.DemoBaslatAsync(hesap.Id, 100_000m);
        var depo = new Infrastructure.Depolar.IslemDeposu(ortam.Fabrika);
        var thy = new Domain.Piyasa.Sembol("THYAO");
        await depo.GuncelleAsync(hesap.Id, (_, d) =>
        {
            d.Pozisyonlar[thy] = new Domain.Islem.Pozisyon { Sembol = thy, Adet = 10, OrtalamaMaliyet = 100m, SonFiyat = 100m, Stop = 98m, IlkStop = 98m };
            d.Bekleyenler.Add(new Domain.Islem.BekleyenEmir { IstemciEmirKimligi = Guid.NewGuid(), Sembol = new("GARAN"), Yon = Domain.Islem.IslemYonu.Al,
                Adet = 5, LimitFiyat = 50m, Stop = 49m, Verilis = DateTimeOffset.UtcNow, Neden = "AL uyarısı" });
            return new Application.Islem.IslemKaydi([], []);
        }, default);

        var elde = await web.DeleteAsync($"/api/v1/hesaplar/{hesap.Id}/izleme/THYAO");
        Assert.Equal(HttpStatusCode.Conflict, elde.StatusCode);
        Assert.Contains("THYAO", (await elde.Content.ReadFromJsonAsync<HataYaniti>())!.Hata);
        Assert.Equal(HttpStatusCode.Conflict, (await web.DeleteAsync($"/api/v1/hesaplar/{hesap.Id}/izleme/GARAN")).StatusCode);
        Assert.Equal(HttpStatusCode.NoContent, (await web.DeleteAsync($"/api/v1/hesaplar/{hesap.Id}/izleme/ASELS")).StatusCode);
        Assert.Equal(["GARAN", "THYAO"], (await api.IzlemeAsync(hesap.Id)).Select(i => i.Sembol));

        await api.DemoDurdurAsync(hesap.Id);                    // Demo bitince serbest
        Assert.Equal(HttpStatusCode.NoContent, (await web.DeleteAsync($"/api/v1/hesaplar/{hesap.Id}/izleme/THYAO")).StatusCode);
        Assert.Contains(await api.DemoOlaylariAsync(hesap.Id), o => o.Tur == "DemoBitti");
    }

    [VeriTabaniFact]
    public async Task Durdurma_secenekleri_alim_durdur_ac_ve_hepsini_sat()
    {
        using var web = await _api.WebIstemcisiAsync(await _api.KullaniciKurAsync());
        var hesap = await HesapAsync(web);
        var api = new ApiIstemcisi(web);
        await api.DemoBaslatAsync(hesap.Id, 50_000m);

        await api.DemoAlimDurdurAsync(hesap.Id);
        var d = (await api.DemoDurumuAsync(hesap.Id))!;
        Assert.True(d.AlimDurduruldu);                              // kayda yazıldı ve geri okundu
        Assert.True(d.Calisiyor);
        await api.DemoAlimAcAsync(hesap.Id);
        Assert.False((await api.DemoDurumuAsync(hesap.Id))!.AlimDurduruldu);
        Assert.Equal(HttpStatusCode.BadRequest, (await web.PostAsync($"/api/v1/hesaplar/{hesap.Id}/demo/alim-ac", null)).StatusCode);

        await api.DemoHepsiniSatAsync(hesap.Id);                   // pozisyon yok: deneme hemen biter
        d = (await api.DemoDurumuAsync(hesap.Id))!;
        Assert.False(d.Calisiyor);
        Assert.Equal("kullanıcı: hepsi satıldı ve durduruldu", d.Oturum.BitisNedeni);
        var olaylar = await api.DemoOlaylariAsync(hesap.Id);
        Assert.Contains(olaylar, o => o.Tur == "AlimDurduruldu");
        Assert.Contains(olaylar, o => o.Tur == "AlimAcildi");
        Assert.Contains(olaylar, o => o.Tur == "KapatmaIstendi");
    }

    [VeriTabaniFact]
    public async Task Basari_kapisi_dort_olcutu_doner_baskasinin_hesabi_404()
    {
        using var web = await _api.WebIstemcisiAsync(await _api.KullaniciKurAsync());
        var hesap = await HesapAsync(web);
        var api = new ApiIstemcisi(web);
        await api.DemoBaslatAsync(hesap.Id, 50_000m);
        var kapi = (await api.BasariKapisiAsync(hesap.Id))!;
        Assert.Equal(["uyari-sayisi", "beklenen-deger", "dusus", "ihlal"], kapi.Kriterler.Select(k => k.Kod));
        Assert.Equal("veri-yetersiz", kapi.Genel);                  // yeni deneme: veri yok
        Assert.True(kapi.YapayVeri);
        using var yabanci = await _api.WebIstemcisiAsync(await _api.KullaniciKurAsync());
        Assert.Equal(HttpStatusCode.NotFound, (await yabanci.GetAsync($"/api/v1/rapor/basari-kapisi?hesap={hesap.Id}")).StatusCode);
    }

    [VeriTabaniFact]
    public async Task Performans_ve_csv_disa_aktarma_doner_baskasinin_hesabi_404()
    {
        using var web = await _api.WebIstemcisiAsync(await _api.KullaniciKurAsync());
        var hesap = await HesapAsync(web);
        var api = new ApiIstemcisi(web);
        Assert.Equal(HttpStatusCode.NotFound, (await web.GetAsync($"/api/v1/hesaplar/{hesap.Id}/demo/performans")).StatusCode);  // oturum yok
        await api.DemoBaslatAsync(hesap.Id, 50_000m);

        var pf = (await api.DemoPerformansAsync(hesap.Id))!;
        Assert.Equal(50_000m, pf.BaslangicTutari);
        Assert.Equal((0, 0), (pf.IslemSayisi, pf.GunSayisi));

        var yanit = await web.GetAsync($"/api/v1/hesaplar/{hesap.Id}/demo/disa-aktar/islemler.csv");
        Assert.Equal("text/csv", yanit.Content.Headers.ContentType!.MediaType);
        var baytlar = await yanit.Content.ReadAsByteArrayAsync();
        Assert.Equal(System.Text.Encoding.UTF8.GetPreamble(), baytlar[..3]);                       // Excel Türkçe karakterler için BOM
        Assert.Equal("zaman;sembol;yon;adet;fiyat;komisyon;tutar;neden;uyari\n", System.Text.Encoding.UTF8.GetString(baytlar[3..]));
        var olaylar = System.Text.Encoding.UTF8.GetString(await api.DemoDisaAktarAsync(hesap.Id, "olaylar"));
        Assert.Contains("zaman;tur;sembol;aciklama;tutar;sinir", olaylar);
        Assert.Contains(";DemoBasladi;", olaylar);

        using var yabanci = await _api.WebIstemcisiAsync(await _api.KullaniciKurAsync());
        Assert.Equal(HttpStatusCode.NotFound, (await yabanci.GetAsync($"/api/v1/hesaplar/{hesap.Id}/demo/performans")).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await yabanci.GetAsync($"/api/v1/hesaplar/{hesap.Id}/demo/disa-aktar/olaylar.csv")).StatusCode);
    }

    [VeriTabaniFact]
    public async Task Baskasinin_hesabinda_demo_uclari_404()
    {
        using var sahip = await _api.WebIstemcisiAsync(await _api.KullaniciKurAsync());
        var hesap = await HesapAsync(sahip);
        await new ApiIstemcisi(sahip).DemoBaslatAsync(hesap.Id, 10_000m);
        using var yabanci = await _api.WebIstemcisiAsync(await _api.KullaniciKurAsync());
        Assert.Equal(HttpStatusCode.NotFound, (await yabanci.GetAsync($"/api/v1/hesaplar/{hesap.Id}/demo")).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await yabanci.PostAsync($"/api/v1/hesaplar/{hesap.Id}/demo/durdur", null)).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await yabanci.GetAsync($"/api/v1/hesaplar/{hesap.Id}/demo/islemler")).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await yabanci.PostAsJsonAsync($"/api/v1/hesaplar/{hesap.Id}/demo/para", new ParaHareketiIstegi(1m))).StatusCode);
        Assert.True((await new ApiIstemcisi(sahip).DemoDurumuAsync(hesap.Id))!.Calisiyor);
    }
}
