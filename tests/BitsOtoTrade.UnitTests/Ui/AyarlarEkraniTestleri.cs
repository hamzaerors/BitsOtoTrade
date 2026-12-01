using System.Net;
using System.Text.Json;
using BitsOtoTrade.Contracts;
using BitsOtoTrade.Ui.Sayfalar;
using BitsOtoTrade.Ui.Servisler;
using Bunit;
using Microsoft.Extensions.DependencyInjection;
using MudBlazor.Services;

namespace BitsOtoTrade.UnitTests.Ui;

/// <summary>PRJ-0004 T11: ayarlar ekranı ve panoda uyarı filtresi.</summary>
public sealed class AyarlarEkraniTestleri
{
    private static readonly DateTimeOffset An = new(2026, 12, 1, 7, 0, 0, TimeSpan.Zero);

    private static BunitContext Baglam(SahteApi api)
    {
        var b = new BunitContext();
        b.JSInterop.Mode = JSRuntimeMode.Loose;
        b.Services.AddMudServices();
        b.Services.AddSingleton(api.Istemci());
        return b;
    }

    private static UyariYaniti U(decimal puan, string guc, string dilim) =>
        new(1, "THYAO", dilim, "al", An, An.AddMinutes(20), puan, guc, [], [], 100m, 98m, 104m, false);

    [Fact]
    public async Task Filtre_duzenlenir_kaydedilir_risk_parametreleri_salt_okunur()
    {
        var api = new SahteApi()
            .Yanit("GET api/v1/profil/uyari-filtresi", HttpStatusCode.OK, new UyariFiltresiYaniti(0m, false, ["5dk", "1s", "1g"], 60m, 75m))
            .Yanit("PUT api/v1/profil/uyari-filtresi", HttpStatusCode.OK, new UyariFiltresiYaniti(70m, true, ["5dk", "1g"], 60m, 75m))
            .Yanit("GET api/v1/profil/uyari-filtresi/gecmis", HttpStatusCode.OK, new[] { new AyarDegisikligiYaniti(An, null, "en düşük 70 · yalnız güçlü · 5dk, 1g") })
            .Yanit("GET api/v1/ayarlar/parametreler", HttpStatusCode.OK, new[]
            {
                new ParametreYaniti("risk", "R-03", "Günlük kayıp sınırı", 0.05m, "oran"),
                new ParametreYaniti("risk", "Piyasa", "Likidite", 25_000_000m, "tl"),
                new ParametreYaniti("analiz", "Uyarı", "Uyarı üretim eşiği", 60m, "puan"),
            });
        await using var b = Baglam(api);
        var k = b.Render<Ayarlar>();
        k.WaitForAssertion(() => Assert.Equal(3, k.FindAll("[data-test=parametre]").Count));
        Assert.Contains("5%", k.Find("[data-test=parametreler-risk]").TextContent);
        Assert.Contains("25.000.000 ₺", k.Find("[data-test=parametreler-risk]").TextContent);
        Assert.Equal(2, k.FindAll("[data-test=salt-okunur]").Count);
        Assert.Empty(k.Find("[data-test=parametreler-risk]").QuerySelectorAll("input"));   // değiştirilemez

        k.Find("input[data-test=en-dusuk-puan], [data-test=en-dusuk-puan] input").Change("70");
        k.Find("input[data-test=yalniz-guclu], [data-test=yalniz-guclu] input").Change(true);
        k.Find("input[data-test=dilim-1s], [data-test=dilim-1s] input").Change(false);
        k.Find("[data-test=filtre-kaydet]").Click();
        k.WaitForAssertion(() => Assert.Contains(api.Istekler, i => i.Method == HttpMethod.Put));
        var govde = await api.Istekler.Single(i => i.Method == HttpMethod.Put).Content!.ReadAsStringAsync();
        var istek = JsonSerializer.Deserialize<UyariFiltresiIstegi>(govde, JsonSerializerOptions.Web)!;
        Assert.Equal((70m, true), (istek.EnDusukPuan, istek.YalnizGuclu));
        Assert.Equal(["5dk", "1g"], istek.Dilimler);
        k.WaitForAssertion(() => Assert.Contains("yalnız güçlü", k.Find("[data-test=filtre-gecmis]").TextContent));
    }

    [Fact]
    public async Task Hic_dilim_secilmezse_kaydet_kapali()
    {
        var api = new SahteApi().Yanit("GET api/v1/profil/uyari-filtresi", HttpStatusCode.OK, new UyariFiltresiYaniti(0m, false, ["5dk"], 60m, 75m));
        await using var b = Baglam(api);
        var k = b.Render<Ayarlar>();
        k.WaitForAssertion(() => Assert.NotNull(k.Find("[data-test=filtre-kaydet]")));
        k.Find("input[data-test=dilim-5dk], [data-test=dilim-5dk] input").Change(false);
        Assert.True(k.Find("[data-test=filtre-kaydet]").HasAttribute("disabled"));
    }

    [Fact]
    public async Task Tum_cihazlardan_cikis_tumu_parametresiyle_istenir()
    {
        var api = new SahteApi()
            .Yanit("GET api/v1/kullanici/ben", HttpStatusCode.OK, new KullaniciYaniti(Guid.NewGuid(), "Hamza", "ben@ornek.invalid"))
            .Yanit("GET api/v1/hesaplar", HttpStatusCode.OK, Array.Empty<HesapYaniti>())
            .Yanit("GET api/v1/profil/bildirim", HttpStatusCode.OK, new BildirimTercihleriYaniti(new Dictionary<string, bool>(), null, false))
            .Yanit("POST api/v1/oturum/cikis", HttpStatusCode.NoContent);
        await using var b = Baglam(api);
        b.Services.AddSingleton<OturumDurumu>();
        await b.Services.GetRequiredService<OturumDurumu>().YukleAsync();
        var k = b.Render<Profil>();
        k.WaitForAssertion(() => Assert.NotNull(k.Find("[data-test=tum-cihazlardan-cik]")));
        k.Find("[data-test=tum-cihazlardan-cik]").Click();
        k.WaitForAssertion(() => Assert.Contains(api.Istekler, i => i.Method == HttpMethod.Post && i.RequestUri!.PathAndQuery == "/api/v1/oturum/cikis?tumu=true"));
        Assert.Null(b.Services.GetRequiredService<OturumDurumu>().Kullanici);
    }

    [Fact]
    public async Task Profilde_2fa_etkinlestirme_anahtar_gosterir_ve_kodla_onaylar()
    {
        var api = new SahteApi()
            .Yanit("GET api/v1/profil/bildirim", HttpStatusCode.OK, new BildirimTercihleriYaniti(new Dictionary<string, bool>(), null, false))
            .Yanit("GET api/v1/profil/iki-adim", HttpStatusCode.OK, new IkiAdimDurumuYaniti(false, false))
            .Yanit("POST api/v1/profil/iki-adim/baslat", HttpStatusCode.OK, new IkiAdimKurulumYaniti("otpauth://totp/BitsOtoTrade:x?secret=ABC", "ABCDEFGH"))
            .Yanit("POST api/v1/profil/iki-adim/onayla", HttpStatusCode.NoContent);
        await using var b = Baglam(api);
        b.Services.AddSingleton<OturumDurumu>();
        var k = b.Render<Profil>();
        k.WaitForAssertion(() => Assert.Equal("Kapalı", k.Find("[data-test=iki-adim-durum]").TextContent.Trim()));
        k.Find("input[data-test=iki-adim-parola], [data-test=iki-adim-parola] input").Change("parola-girdisi");
        k.Find("[data-test=iki-adim-baslat]").Click();
        k.WaitForAssertion(() => Assert.Equal("ABCDEFGH", k.Find("[data-test=iki-adim-anahtar]").TextContent.Trim()));
        k.Find("input[data-test=iki-adim-kod], [data-test=iki-adim-kod] input").Change("123456");
        k.Find("[data-test=iki-adim-onayla]").Click();
        k.WaitForAssertion(() => Assert.Contains(api.Istekler, i => i.RequestUri!.AbsolutePath == "/api/v1/profil/iki-adim/onayla"));
    }

    [Fact]
    public async Task Zorunluyken_profilde_kapatma_dugmesi_yok_giriste_kod_zorunlu_degilse_uyari_var()
    {
        var api = new SahteApi()
            .Yanit("GET api/v1/profil/bildirim", HttpStatusCode.OK, new BildirimTercihleriYaniti(new Dictionary<string, bool>(), null, false))
            .Yanit("GET api/v1/profil/iki-adim", HttpStatusCode.OK, new IkiAdimDurumuYaniti(true, true))
            .Yanit("GET api/v1/oturum/secenekler", HttpStatusCode.OK, new OturumSecenekleriYaniti(false));
        await using var b = Baglam(api);
        b.Services.AddSingleton<OturumDurumu>();
        var k = b.Render<Profil>();
        k.WaitForAssertion(() => Assert.Equal("Açık", k.Find("[data-test=iki-adim-durum]").TextContent.Trim()));
        Assert.Empty(k.FindAll("[data-test=iki-adim-kapat]"));
        var g = b.Render<Giris>();
        g.WaitForAssertion(() => Assert.NotNull(g.Find("[data-test=iki-adim-kapali]")));
        Assert.Contains("açtıysanız", g.Markup);
    }

    [Fact]
    public void Canli_uyariya_da_ayni_filtre_uygulanir()
    {
        var f = new UyariFiltresiYaniti(70m, true, ["5dk"], 60m, 75m);
        Assert.True(Pano.FiltredenGecer(f, U(80m, "guclu", "5dk")));
        Assert.False(Pano.FiltredenGecer(f, U(72m, "orta", "5dk")));      // güçlü değil
        Assert.False(Pano.FiltredenGecer(f, U(80m, "guclu", "1s")));      // dilim
        Assert.False(Pano.FiltredenGecer(f with { YalnizGuclu = false }, U(69m, "orta", "5dk")));
        Assert.True(Pano.FiltredenGecer(null, U(61m, "orta", "1g")));     // filtre okunamadıysa hepsi
    }

    [Fact]
    public void Parametre_degerleri_birimine_gore_bicimlenir()
    {
        Assert.Equal("1,5 ×", Ayarlar.Deger(new("analiz", "", "", 1.5m, "kat")));
        Assert.Equal("2 mum", Ayarlar.Deger(new("risk", "", "", 2m, "mum")));
        Assert.Equal("0,05%", Ayarlar.Deger(new("risk", "", "", 0.0005m, "oran")));
        Assert.Equal("4", Ayarlar.Deger(new("risk", "", "", 4m, "adet")));
    }
}
