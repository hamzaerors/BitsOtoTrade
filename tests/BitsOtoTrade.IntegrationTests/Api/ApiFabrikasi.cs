using System.Collections.Concurrent;
using System.Net.Http.Json;
using BitsOtoTrade.Adapters.Simulation.Zaman;
using BitsOtoTrade.Application.Guvenlik;
using BitsOtoTrade.Application.Zaman;
using BitsOtoTrade.Contracts;
using BitsOtoTrade.IntegrationTests.Veri;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;

namespace BitsOtoTrade.IntegrationTests.Api;

/// <summary>
/// Gerçek veritabanına bağlı API. Ayarlar ortam değişkeniyle verilir (Program bunları kurulum anında okur).
/// Kurulum anahtarı ve Data Protection klasörü her fabrikada rastgele/geçicidir; sır repoda değildir.
/// </summary>
public sealed class ApiFabrikasi : WebApplicationFactory<Program>
{
    public string KurulumAnahtari { get; } = Guid.NewGuid().ToString("N");
    public ConcurrentQueue<string> Loglar { get; } = new();
    private readonly string _anahtarKlasoru = Path.Combine(Path.GetTempPath(), "bitsoto-test-" + Guid.NewGuid().ToString("N"));

    /// <param name="ikiAdim">Varsayılan açık: testler G-17 davranışını denetler. Kapalı (geliştirme ayarı, K-035) ayrı testte.</param>
    public ApiFabrikasi(int girisSiniri = 1000, bool ikiAdim = true)
    {
        Environment.SetEnvironmentVariable("Guvenlik__IkiAdimZorunlu", ikiAdim ? "true" : "false");
        Environment.SetEnvironmentVariable("ConnectionStrings__BitsOto", VeriTabaniOrtami.UygulamaBaglantisi);
        Environment.SetEnvironmentVariable("Kurulum__Anahtar", KurulumAnahtari);
        Environment.SetEnvironmentVariable("Guvenlik__AnahtarKlasoru", _anahtarKlasoru);
        Environment.SetEnvironmentVariable("Guvenlik__GirisSiniri", girisSiniri.ToString());
        _ = Server; // ayarlar okunurken ortam değişkenleri bu fabrikanınki olsun
        foreach (var d in new[] { "ConnectionStrings__BitsOto", "Kurulum__Anahtar", "Guvenlik__AnahtarKlasoru", "Guvenlik__GirisSiniri", "Guvenlik__IkiAdimZorunlu" })
            Environment.SetEnvironmentVariable(d, null);
    }

    /// <summary>
    /// API'nin saati. 2FA kodu tekrar kullanılamadığı için (RFC 6238 §5.2) her yeni kod için saat 30 sn ilerletilir;
    /// gerçek kullanıcı da bir sonraki kodu bekler.
    /// </summary>
    public SanalSaat Saat { get; } = new(DateTimeOffset.UtcNow);

    /// <summary>Yeni (daha önce kullanılmamış) 2FA kodu: saati bir adım ilerletir.</summary>
    public string YeniKod(byte[] anahtar)
    {
        Saat.Ilerlet(TimeSpan.FromSeconds(Totp.Adim));
        return Totp.Kod(anahtar, Saat.SimdiUtc);
    }

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.ConfigureLogging(l => l.AddProvider(new ToplayiciLogSaglayici(Loglar)));
        builder.ConfigureTestServices(s => s.AddSingleton<ISaat>(Saat));
    }

    protected override void Dispose(bool disposing)
    {
        base.Dispose(disposing);
        try { Directory.Delete(_anahtarKlasoru, true); } catch (IOException) { /* geçici klasör */ }
    }

    /// <summary>Kullanıcı kurar, 2FA'yı onaylar; e-posta, uretilenGiris ve TOTP anahtarını döner.</summary>
    public async Task<(string EPosta, string Parola, byte[] Anahtar)> KullaniciKurAsync(bool sistemSahibi = true)
    {
        var ePosta = $"api-{Guid.NewGuid():N}@ornek.invalid";
        var uretilenGiris = "Uzun-ve-guclu-" + Guid.NewGuid().ToString("N")[..8];
        using var istemci = CreateClient();
        istemci.DefaultRequestHeaders.Add("X-Kurulum-Anahtari", KurulumAnahtari);
        var yanit = await (await istemci.PostAsJsonAsync("/api/v1/kurulum/kullanici", new KurulumIstegi("Test", ePosta, uretilenGiris, sistemSahibi))).EnsureSuccessStatusCode()
            .Content.ReadFromJsonAsync<KurulumYaniti>();
        var anahtar = Base32Coz(new Uri(yanit!.TotpKurulumAdresi).Query.Split('&').Single(p => p.TrimStart('?').StartsWith("secret=")).Split('=')[1]);
        (await istemci.PostAsJsonAsync("/api/v1/kurulum/totp-onay", new TotpOnayIstegi(ePosta, uretilenGiris, YeniKod(anahtar)))).EnsureSuccessStatusCode();
        return (ePosta, uretilenGiris, anahtar);
    }

    /// <summary>Çerezle oturum açmış istemci.</summary>
    public async Task<HttpClient> WebIstemcisiAsync((string EPosta, string Parola, byte[] Anahtar) k)
    {
        var istemci = CreateClient(new WebApplicationFactoryClientOptions { HandleCookies = true });
        (await istemci.PostAsJsonAsync("/api/v1/oturum/giris", new GirisIstegi(k.EPosta, k.Parola, YeniKod(k.Anahtar)))).EnsureSuccessStatusCode();
        return istemci;
    }

    public static byte[] Base32Coz(string metin)
    {
        const string alfabe = "ABCDEFGHIJKLMNOPQRSTUVWXYZ234567";
        var cikti = new List<byte>();
        int tampon = 0, bit = 0;
        foreach (var c in metin.TrimEnd('='))
        {
            tampon = (tampon << 5) | alfabe.IndexOf(c);
            bit += 5;
            if (bit >= 8) { cikti.Add((byte)(tampon >> (bit - 8))); bit -= 8; }
        }
        return [.. cikti];
    }

    private sealed class ToplayiciLogSaglayici(ConcurrentQueue<string> kuyruk) : ILoggerProvider
    {
        public ILogger CreateLogger(string categoryName) => new Toplayici(kuyruk);
        public void Dispose() { }

        private sealed class Toplayici(ConcurrentQueue<string> kuyruk) : ILogger
        {
            public IDisposable? BeginScope<TState>(TState state) where TState : notnull => null;
            public bool IsEnabled(LogLevel logLevel) => true;
            public void Log<TState>(LogLevel logLevel, EventId eventId, TState state, Exception? exception, Func<TState, Exception?, string> formatter) =>
                kuyruk.Enqueue(formatter(state, exception) + exception);
        }
    }
}
