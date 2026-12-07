using System.Net;
using System.Net.Http.Json;
using BitsOtoTrade.Contracts;
using BitsOtoTrade.Infrastructure.Isletim;
using BitsOtoTrade.IntegrationTests.Veri;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.Configuration;

namespace BitsOtoTrade.IntegrationTests.Api;

/// <summary>PRJ-0004 T12: başlangıç ayar doğrulaması, saat sapması, sağlık uçları, sürüm.</summary>
public sealed class BaslangicDenetimiTestleri
{
    private static IConfiguration Ayar(params (string Anahtar, string? Deger)[] degerler) =>
        new ConfigurationBuilder().AddInMemoryCollection(degerler.Select(d => new KeyValuePair<string, string?>(d.Anahtar, d.Deger))).Build();

    // Bağlantı dizeleri çalışma anında, rastgele parolayla kurulur (repoda parola biçimli metin yok).
    private static readonly string ornekDeger = Guid.NewGuid().ToString("N");
    private static string Baglanti(string kullanici, string host = "localhost", int port = 5432, int? zamanAsimi = null) =>
        new Npgsql.NpgsqlConnectionStringBuilder { Host = host, Port = port, Database = "bitsoto", Username = kullanici, Password = ornekDeger, Timeout = zamanAsimi ?? 15 }.ConnectionString;
    private static readonly string Uygulama = Baglanti("bitsoto_uygulama");

    [Fact]
    public void Dogru_ayar_hatasiz()
    {
        Assert.Empty(BaslangicDenetimi.Hatalar(Ayar(("ConnectionStrings:BitsOto", Uygulama), ("Seans:Tatiller:0", "2026-10-29"),
            ("Guvenlik:IzinliKaynaklar:0", "http://localhost:5090"), ("Kurulum:Anahtar", new string('a', 32))), BaslangicDenetimi.Bilesen.Api, gelistirme: false));
        Assert.Empty(BaslangicDenetimi.Hatalar(Ayar(("ConnectionStrings:BitsOto", Uygulama), ("Smtp:Sunucu", "smtp.ornek.invalid"), ("Smtp:Port", "587"),
            ("Smtp:Gonderen", "bot@ornek.invalid"), ("Bakim:Saat", "02:30")), BaslangicDenetimi.Bilesen.Worker, gelistirme: false));
        // API geliştirmede veritabanısız açılabilir (yalnız sağlık ucu).
        Assert.Empty(BaslangicDenetimi.Hatalar(Ayar(), BaslangicDenetimi.Bilesen.Api, gelistirme: true));
    }

    [Theory]
    [InlineData("ConnectionStrings:BitsOto", "sahip", "'bitsoto_sahip' kullanıcısıyla")]
    [InlineData("ConnectionStrings:BitsOto", "yonetici", "'postgres' kullanıcısıyla")]
    [InlineData("Veri:Kaynak", "canli-borsa", "Veri:Kaynak 'canli-borsa' bilinmiyor")]
    [InlineData("Seans:Tatiller:0", "29.10.2026", "Seans:Tatiller")]
    [InlineData("Gunluk:SaklamaGun", "0", "Gunluk:SaklamaGun 1–3650")]
    [InlineData("Guvenlik:GirisSiniri", "beş", "Guvenlik:GirisSiniri")]
    [InlineData("Kurulum:Anahtar", "kisa", "en az 16 karakter")]
    [InlineData("Guvenlik:IzinliKaynaklar:0", "localhost:5090/panel", "geçerli bir köken değil")]
    [InlineData("Guvenlik:GuvenilenVekiller:0", "nginx", "geçerli bir IP ya da ağ değil")]
    public void Hatali_api_ayari_tek_tek_soylenir(string anahtar, string deger, string beklenen)
    {
        var ayar = anahtar.StartsWith("ConnectionStrings", StringComparison.Ordinal)
            ? Ayar((anahtar, Baglanti(deger == "sahip" ? "bitsoto_sahip" : "postgres")))
            : Ayar(("ConnectionStrings:BitsOto", Uygulama), (anahtar, deger));
        var h = Assert.Single(BaslangicDenetimi.Hatalar(ayar, BaslangicDenetimi.Bilesen.Api, gelistirme: false));
        Assert.Contains(beklenen, h);
        Assert.DoesNotContain(ornekDeger, h);                      // parola hata metnine yazılmaz
    }

    [Fact]
    public void Yahoo_kaynagi_ve_ayarlari_denetlenir()
    {
        // T25: "yahoo" bilinen kaynak; yoklama aralığı ve pazar adları denetlenir.
        Assert.Empty(BaslangicDenetimi.Hatalar(Ayar(("ConnectionStrings:BitsOto", Uygulama), ("Veri:Kaynak", "yahoo"), ("Veri:Yahoo:YoklamaSaniye", "60"),
            ("Veri:Yahoo:Pazarlar:THYAO", "YildizPazar")), BaslangicDenetimi.Bilesen.Worker, gelistirme: false));
        var h = BaslangicDenetimi.Hatalar(Ayar(("ConnectionStrings:BitsOto", Uygulama), ("Veri:Kaynak", "yahoo"), ("Veri:Yahoo:YoklamaSaniye", "5"),
            ("Veri:Yahoo:Pazarlar:THYAO", "Yildiz")), BaslangicDenetimi.Bilesen.Worker, gelistirme: false);
        Assert.Equal(2, h.Count);
        Assert.Contains(h, x => x.Contains("Veri:Yahoo:YoklamaSaniye 15–600", StringComparison.Ordinal));
        Assert.Contains(h, x => x.Contains("Veri:Yahoo:Pazarlar:THYAO 'Yildiz'", StringComparison.Ordinal));
    }

    [Fact]
    public void Worker_baglantisiz_ve_hatali_bildirim_ayariyla_acilmaz()
    {
        var h = BaslangicDenetimi.Hatalar(Ayar(("Smtp:Sunucu", "smtp"), ("Smtp:Port", "70000"), ("Smtp:Gonderen", "adres-degil"),
            ("Bildirim:VapidOzel", "x"), ("Bildirim:Iletisim", "ben@ornek"), ("Bakim:Saat", "25:99"), ("Bakim:BesDakikalikSaklamaAy", "0")), BaslangicDenetimi.Bilesen.Worker, gelistirme: true);
        Assert.Equal(6, h.Count);
        Assert.Contains(h, x => x.Contains("ConnectionStrings:BitsOto tanımlı değil"));
        var e = Assert.Throws<InvalidOperationException>(() => BaslangicDenetimi.Dogrula(Ayar(), BaslangicDenetimi.Bilesen.Worker, true));
        Assert.Contains("Worker başlatılmadı", e.Message);
    }

    [Theory]
    [InlineData(0.4, "Iyi")]
    [InlineData(-5, "Iyi")]
    [InlineData(5.1, "Uyari")]
    [InlineData(-61, "Hata")]
    public void Saat_sapmasi_esikleri(double saniye, string beklenen)
    {
        var k = SaatSapmasi.Degerlendir(TimeSpan.FromSeconds(saniye));
        Assert.Equal(beklenen, k.Durum.ToString());
        Assert.Contains("sapma", k.Aciklama);
    }

    [Fact]
    public void Surum_commit_kisaltmasi_tasir()
    {
        Assert.Matches(@"^0\.4\.0(\+[0-9a-f]{7,})?$", UygulamaSurumu.Metin);
    }

    [Fact]
    public void Uretimde_hatali_ayarla_api_acilmaz()
    {
        using var f = new WebApplicationFactory<Program>().WithWebHostBuilder(b =>
        {
            b.UseEnvironment("Production");
            b.UseSetting("ConnectionStrings:BitsOto", new Npgsql.NpgsqlConnectionStringBuilder { Host = "localhost", Username = "bitsoto_sahip" }.ConnectionString);
        });
        var e = Assert.ThrowsAny<Exception>(() => f.CreateClient());
        Assert.Contains("Ayarlar hatalı", e.ToString());
    }
}

[Collection(VeriTabaniKoleksiyonu.Ad)]
public sealed class SaglikUcuTestleri(VeriTabaniOrtami ortam) : IDisposable
{
    private readonly ApiFabrikasi _api = new();
    public void Dispose() => _api.Dispose();

    [Fact]
    public async Task Canli_ucu_veritabanisiz_da_surumle_doner()
    {
        using var f = new WebApplicationFactory<Program>();
        var y = (await f.CreateClient().GetFromJsonAsync<CanlilikYaniti>("/api/v1/saglik/canli"))!;
        Assert.Equal("canli", y.Durum);
        Assert.StartsWith("0.4.0", y.Surum);
    }

    [VeriTabaniFact]
    public async Task Hazir_ucu_veritabani_sema_ve_saati_denetler()
    {
        _ = ortam;
        using var istemci = _api.CreateClient();                                  // anonim
        var yanit = await istemci.GetAsync("/api/v1/saglik/hazir");
        var y = (await yanit.Content.ReadFromJsonAsync<HazirlikYaniti>())!;
        Assert.Equal(HttpStatusCode.OK, yanit.StatusCode);
        Assert.Equal(["veritabani", "migration", "saat"], y.Kontroller.Select(k => k.Ad));
        Assert.All(y.Kontroller, k => Assert.Equal("iyi", k.Durum));
        Assert.Equal("hazir", y.Durum);
    }

    [Fact]
    public async Task Veritabani_yoksa_hazir_degil_503_ve_baglanti_bilgisi_sizmaz()
    {
        var ornekDeger2 = Guid.NewGuid().ToString("N");
        var baglanti = new Npgsql.NpgsqlConnectionStringBuilder { Host = "127.0.0.1", Port = 1, Database = "yok", Username = "bitsoto_uygulama", Password = ornekDeger2, Timeout = 2 }.ConnectionString;
        using var f = new WebApplicationFactory<Program>().WithWebHostBuilder(b => b.UseSetting("ConnectionStrings:BitsOto", baglanti));
        var yanit = await f.CreateClient().GetAsync("/api/v1/saglik/hazir");
        Assert.Equal(HttpStatusCode.ServiceUnavailable, yanit.StatusCode);
        var metin = await yanit.Content.ReadAsStringAsync();
        Assert.Contains("hazir-degil", metin);
        Assert.DoesNotContain(ornekDeger2, metin);
        Assert.DoesNotContain("127.0.0.1", metin);
    }
}
