using System.Net;
using BitsOtoTrade.Contracts;
using BitsOtoTrade.Ui.Bilesenler;
using BitsOtoTrade.Ui.Sayfalar;
using BitsOtoTrade.Ui.Servisler;
using Bunit;
using Microsoft.Extensions.DependencyInjection;
using MudBlazor.Services;

namespace BitsOtoTrade.UnitTests.Ui;

/// <remarks>MudBlazor servisleri yalnız asenkron kapatılabildiği için her test kendi bağlamını <c>await using</c> ile açar.</remarks>
public sealed class BilesenTestleri
{
    private static readonly DateTimeOffset An = new(2026, 11, 30, 7, 0, 0, TimeSpan.Zero);

    private static BunitContext Baglam()
    {
        var b = new BunitContext();
        b.JSInterop.Mode = JSRuntimeMode.Loose;
        b.Services.AddMudServices();
        return b;
    }

    private static UyariYaniti Uyari(string yon, bool gecikmis = false, string guc = "orta") =>
        new(1, "THYAO", "5dk", yon, An, An.AddMinutes(20), 72.4m, guc, [], ["MACD sinyal çizgisini yukarı kesti"], 287.5m, 283.2m, 296.1m, gecikmis);

    [Fact]
    public async Task Uyari_listesi_yon_puan_ve_seviyeleri_gosterir()
    {
        await using var b = Baglam();
        var k = b.Render<UyariListesi>(p => p.Add(x => x.Uyarilar, [Uyari("al", guc: "guclu"), Uyari("sat")]));
        var satirlar = k.FindAll("[data-test=uyari]");
        Assert.Equal(2, satirlar.Count);
        Assert.Contains("AL", satirlar[0].TextContent);
        Assert.Contains("72,4 puan · güçlü", satirlar[0].TextContent);
        Assert.Contains("10:00", satirlar[0].TextContent);              // İstanbul saati
        Assert.Contains("283,20", satirlar[0].TextContent);                // stop
        Assert.Contains("296,10", satirlar[0].TextContent);                // ilk hedef
        Assert.Contains("SAT", satirlar[1].TextContent);
        Assert.Empty(k.FindAll("[data-test=gecikmis]"));
    }

    [Fact]
    public async Task Gecikmis_uyari_etiketlenir_bos_liste_mesaji()
    {
        await using var b = Baglam();
        Assert.Single(b.Render<UyariListesi>(p => p.Add(x => x.Uyarilar, [Uyari("al", gecikmis: true)])).FindAll("[data-test=gecikmis]"));
        Assert.NotNull(b.Render<UyariListesi>(p => p.Add(x => x.Uyarilar, [])).Find("[data-test=uyari-yok]"));
    }

    [Fact]
    public async Task Servis_gecikmedeyse_uyari_bandi_gorunur()
    {
        await using var b = Baglam();
        var gecikmede = b.Render<ServisBandi>(p => p.Add(x => x.Durum, new ServisDurumuYaniti("analiz", An, An, "çalışıyor", true)));
        Assert.Contains("gecikmede", gecikmede.Find("[data-test=servis-gecikme]").TextContent);
        var normal = b.Render<ServisBandi>(p => p.Add(x => x.Durum, new ServisDurumuYaniti("analiz", An, An, "çalışıyor", false)));
        Assert.Empty(normal.FindAll("[data-test=servis-gecikme]"));
    }

    [Fact]
    public async Task Hatali_giris_mesaji_gosterilir()
    {
        await using var b = Baglam();
        var api = new SahteApi().Yanit("POST api/v1/oturum/giris", HttpStatusCode.Unauthorized, new HataYaniti("E-posta, parola ya da kod hatalı."));
        b.Services.AddSingleton(api.Istemci());
        b.Services.AddSingleton<OturumDurumu>();
        var k = b.Render<Giris>();
        k.Find("input[data-test=eposta]").Change("ben@ornek.invalid");
        k.Find("input[data-test=parola]").Change("cok-gizli-parola");
        k.Find("input[data-test=kod]").Change("123456");
        k.Find("form").Submit();
        k.WaitForAssertion(() => Assert.Contains("hatalı", k.Find("[data-test=giris-hata]").TextContent));
        Assert.Single(api.Istekler, i => i.Method == HttpMethod.Post);
    }

    [Fact]
    public async Task Basarili_giriste_oturum_yuklenir()
    {
        await using var b = Baglam();
        var api = new SahteApi()
            .Yanit("POST api/v1/oturum/giris", HttpStatusCode.OK)
            .Yanit("GET api/v1/kullanici/ben", HttpStatusCode.OK, new KullaniciYaniti(Guid.NewGuid(), "Hamza", "ben@ornek.invalid"))
            .Yanit("GET api/v1/hesaplar", HttpStatusCode.OK, new[] { new HesapYaniti(Guid.NewGuid(), "Demo", "demo", 100_000m, An) });
        b.Services.AddSingleton(api.Istemci());
        b.Services.AddSingleton<OturumDurumu>();
        var k = b.Render<Giris>();
        k.Find("input[data-test=eposta]").Change("ben@ornek.invalid");
        k.Find("input[data-test=parola]").Change("cok-gizli-parola");
        k.Find("input[data-test=kod]").Change("123456");
        k.Find("form").Submit();
        var oturum = b.Services.GetRequiredService<OturumDurumu>();
        k.WaitForAssertion(() => Assert.Equal("Hamza", oturum.Kullanici?.Ad));
        Assert.Equal("demo", oturum.SeciliHesap?.Tur);
    }

    [Theory]
    [InlineData("yahoo", false, "gecikmeli-bandi", "yapay-bandi")]
    [InlineData("yapay", true, "yapay-bandi", "gecikmeli-bandi")]
    public async Task Pano_veri_kaynagina_gore_bant_gosterir(string kaynak, bool yapay, string gorunen, string gorunmeyen)
    {
        // T25: Yahoo verisi gerçek ama gecikmeli; "yapay" denmez, gecikmeli olduğu söylenir.
        await using var b = Baglam();
        var api = new SahteApi()
            .Yanit("GET api/v1/kullanici/ben", HttpStatusCode.OK, new KullaniciYaniti(Guid.NewGuid(), "Hamza", "ben@ornek.invalid"))
            .Yanit("GET api/v1/hesaplar", HttpStatusCode.OK, Array.Empty<HesapYaniti>())
            .Yanit("GET api/v1/uyarilar", HttpStatusCode.OK, Array.Empty<UyariYaniti>())
            .Yanit("GET api/v1/servis", HttpStatusCode.OK, new ServisDurumuYaniti("analiz", An, An, "çalışıyor", false))
            .Yanit("GET api/v1/ortam", HttpStatusCode.OK, new OrtamYaniti(kaynak, yapay))
            .Yanit("GET api/v1/profil/uyari-filtresi", HttpStatusCode.OK, new UyariFiltresiYaniti(70m, true, ["5dk", "1s"], 60m, 75m));
        b.Services.AddSingleton(api.Istemci());
        b.Services.AddSingleton<OturumDurumu>();
        b.Services.AddSingleton(new CanliUyariServisi(new Uri("http://test/hub")));
        await b.Services.GetRequiredService<OturumDurumu>().YukleAsync();
        var k = b.Render<Pano>();
        k.WaitForAssertion(() => Assert.NotNull(k.Find($"[data-test={gorunen}]")));
        Assert.Empty(k.FindAll($"[data-test={gorunmeyen}]"));
    }

    [Fact]
    public async Task Pano_yapay_veri_ve_demo_etiketini_gosterir()
    {
        await using var b = Baglam();
        var hesap = new HesapYaniti(Guid.NewGuid(), "Demo", "demo", 100_000m, An);
        var api = new SahteApi()
            .Yanit("GET api/v1/kullanici/ben", HttpStatusCode.OK, new KullaniciYaniti(Guid.NewGuid(), "Hamza", "ben@ornek.invalid"))
            .Yanit("GET api/v1/hesaplar", HttpStatusCode.OK, new[] { hesap })
            .Yanit($"GET api/v1/hesaplar/{hesap.Id}/izleme", HttpStatusCode.OK, new[] { new IzlemeYaniti("THYAO", 0.3m, An, 287.5m, 0.0125m, new SonUyariOzetiYaniti(1, "al", 72.4m, "orta", An)) })
            .Yanit("GET api/v1/uyarilar", HttpStatusCode.OK, new[] { Uyari("al") })
            .Yanit("GET api/v1/servis", HttpStatusCode.OK, new ServisDurumuYaniti("analiz", An, An, "çalışıyor", false))
            .Yanit("GET api/v1/ortam", HttpStatusCode.OK, new OrtamYaniti("yapay", true))
            .Yanit("GET api/v1/profil/uyari-filtresi", HttpStatusCode.OK, new UyariFiltresiYaniti(70m, true, ["5dk", "1s"], 60m, 75m));
        b.Services.AddSingleton(api.Istemci());
        b.Services.AddSingleton<OturumDurumu>();
        b.Services.AddSingleton(new CanliUyariServisi(new Uri("http://test/hub")));
        await b.Services.GetRequiredService<OturumDurumu>().YukleAsync();
        var k = b.Render<Pano>();
        k.WaitForAssertion(() => Assert.NotNull(k.Find("[data-test=yapay-bandi]")));
        // Pano verileri sırayla yüklenir (servis, ortam, filtre, uyarılar, izleme): bant göründüğünde liste henüz gelmemiş olabilir.
        k.WaitForAssertion(() => Assert.Single(k.FindAll("[data-test=izlenen]")));
        Assert.NotNull(k.Find("[data-test=demo-etiketi]"));
        Assert.Single(k.FindAll("[data-test=izlenen]"));
        Assert.Single(k.FindAll("[data-test=uyari]"));
        Assert.Equal("287,50", k.Find("[data-test=son-fiyat]").TextContent.Trim());
        Assert.Equal("+1,25%", k.Find("[data-test=degisim]").TextContent.Trim());
        Assert.Contains("72,4 · 30.11 10:00", k.Find("[data-test=son-uyari]").TextContent);
        Assert.Equal("filtre: ≥ 70 puan · yalnız güçlü · 5 dk, 1 saat", k.Find("[data-test=filtre-ozeti]").TextContent.Trim());
    }

    [Fact]
    public async Task Bicimler_turkce()
    {
        await using var b = Baglam();
        Assert.Equal("1.234,50", Bicim.Fiyat(1234.5m));
        Assert.Equal("—", Bicim.Fiyat(null));
        Assert.Equal("30.11 10:00", Bicim.Saat(An));
        Assert.Equal("Günlük", Bicim.Dilim("1g"));
    }
}
