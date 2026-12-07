using System.Threading.RateLimiting;
using BitsOtoTrade.Api.Canli;
using BitsOtoTrade.Api.Guvenlik;
using BitsOtoTrade.Api.Uclar;
using BitsOtoTrade.Application.Analiz;
using BitsOtoTrade.Application.Veri;
using BitsOtoTrade.Application.Zaman;
using BitsOtoTrade.Contracts;
using BitsOtoTrade.Domain.Seans;
using BitsOtoTrade.Infrastructure.Depolar;
using BitsOtoTrade.Infrastructure.Veri;
using BitsOtoTrade.Infrastructure.Zaman;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.DataProtection;

var builder = WebApplication.CreateBuilder(args);
var ayar = builder.Configuration;
// Hatalı ayarla açılmaz (PRJ-0004 T12).
BitsOtoTrade.Infrastructure.Isletim.BaslangicDenetimi.Dogrula(ayar, BitsOtoTrade.Infrastructure.Isletim.BaslangicDenetimi.Bilesen.Api, builder.Environment.IsDevelopment());
// Yapılandırılmış log dosyası (N-09), 90 gün.
builder.Logging.AddProvider(new BitsOtoTrade.Infrastructure.Gunluk.DosyaGunlukSaglayici(
    ayar["Gunluk:Klasor"] ?? Path.Combine(AppContext.BaseDirectory, "loglar"), "api", ayar.GetValue("Gunluk:SaklamaGun", 90)));

// ---- Veri ----
// Bağlantı dizesi user-secrets ya da ConnectionStrings__BitsOto ile; repoda yok. Yoksa yalnız sağlık ucu çalışır.
var baglanti = ayar.GetConnectionString("BitsOto");
builder.Services.AddSingleton(new VeriTabaniFabrikasi(baglanti ?? "Host=tanimsiz"));
builder.Services.AddSingleton<BitsOtoTrade.Infrastructure.Isletim.VeriKaynagiBilgisi>();
builder.Services.AddSingleton<ISaat>(new SistemSaati());
builder.Services.AddSingleton(_ => new SeansTakvimi(ayar.GetSection("Seans:Tatiller").Get<DateOnly[]>() ?? [], ayar.GetSection("Seans:YarimGunler").Get<DateOnly[]>() ?? []));
builder.Services.AddSingleton<HesapDeposu>();
builder.Services.AddSingleton<KimlikDeposu>();
builder.Services.AddSingleton<MumDeposu>();
builder.Services.AddSingleton<IMumDeposu>(sp => sp.GetRequiredService<MumDeposu>());
builder.Services.AddSingleton<FormasyonDeposu>();
builder.Services.AddSingleton<UyariDeposu>();
builder.Services.AddSingleton<KullaniciAyarDeposu>();
builder.Services.AddSingleton<IServisDurumuDeposu, ServisDurumuDeposu>();
builder.Services.AddSingleton<KimlikServisi>();
builder.Services.AddSingleton<BildirimDeposu>();
builder.Services.AddSingleton<IslemDeposu>();
builder.Services.AddSingleton<GeriTestDeposu>();
builder.Services.AddSingleton<UyariSonucDeposu>();
builder.Services.AddSingleton(BitsOtoTrade.Domain.Islem.RiskAyarlari.Varsayilan);
builder.Services.AddSingleton<BitsOtoTrade.Infrastructure.Isletim.HazirlikDenetimi>();
builder.Services.AddSingleton<OturumDeposu>();
builder.Services.AddMemoryCache();
builder.Services.AddSingleton<OturumDenetimi>();
if (!string.IsNullOrEmpty(baglanti)) builder.Services.AddHostedService<GelistirmeTestKullanicisi>();

// ---- Güvenlik ----
// Data Protection anahtarları veritabanı dışında, ayrı klasörde; Windows'ta DPAPI ile korunur (security-rules).
var anahtarKlasoru = ayar["Guvenlik:AnahtarKlasoru"]
    ?? Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "BitsOtoTrade", "anahtarlar");
var dp = builder.Services.AddDataProtection().SetApplicationName("BitsOtoTrade").PersistKeysToFileSystem(new DirectoryInfo(anahtarKlasoru));
if (OperatingSystem.IsWindows()) dp.ProtectKeysWithDpapi();

builder.Services.AddAuthentication(o =>
    {
        o.DefaultScheme = "Karma";
        o.DefaultChallengeScheme = "Karma";
    })
    .AddPolicyScheme("Karma", "Çerez ya da belirteç", o => o.ForwardDefaultSelector = h =>
        h.Request.Headers.Authorization.ToString().StartsWith("Bearer ", StringComparison.Ordinal) ? Uclar.BelirtecSemasi : Uclar.CerezSemasi)
    .AddCookie(Uclar.CerezSemasi, o =>
    {
        o.Cookie.Name = "bitsoto";
        o.Cookie.HttpOnly = true;
        o.Cookie.SameSite = SameSiteMode.Strict;
        // Development dışında çerez yalnız HTTPS ile gönderilir (PRJ-0004 T14); tarayıcılar localhost'u güvenli sayar.
        o.Cookie.SecurePolicy = builder.Environment.IsDevelopment() ? CookieSecurePolicy.SameAsRequest : CookieSecurePolicy.Always;
        o.ExpireTimeSpan = TimeSpan.FromHours(8);
        o.SlidingExpiration = true;
        // API'de yönlendirme yok: oturum yoksa 401, yetki yoksa 403.
        o.Events.OnRedirectToLogin = h => { h.Response.StatusCode = StatusCodes.Status401Unauthorized; return Task.CompletedTask; };
        o.Events.OnRedirectToAccessDenied = h => { h.Response.StatusCode = StatusCodes.Status403Forbidden; return Task.CompletedTask; };
    })
    .AddBearerToken(Uclar.BelirtecSemasi, o =>
    {
        o.BearerTokenExpiration = TimeSpan.FromMinutes(30);
        o.RefreshTokenExpiration = TimeSpan.FromDays(14);
        // SignalR WebSocket bağlantısında belirteç sorgu dizesiyle gelir.
        o.Events.OnMessageReceived = m =>
        {
            if (m.Request.Path.StartsWithSegments(CanliHub.Yol) && m.Request.Query["access_token"] is { Count: > 0 } t) m.Token = t;
            return Task.CompletedTask;
        };
    });
builder.Services.AddAuthorization();

// Giriş ve kurulum uçları IP başına dakikada 5 istekle sınırlı (kaba kuvvete karşı).
builder.Services.AddRateLimiter(o =>
{
    o.RejectionStatusCode = StatusCodes.Status429TooManyRequests;
    o.AddPolicy(Uclar.GirisSiniri, h => RateLimitPartition.GetFixedWindowLimiter(h.Connection.RemoteIpAddress?.ToString() ?? "bilinmiyor",
        _ => new FixedWindowRateLimiterOptions { PermitLimit = ayar.GetValue("Guvenlik:GirisSiniri", 5), Window = TimeSpan.FromMinutes(1), QueueLimit = 0 }));
});

// Ters vekil (nginx) arkasında gerçek istemci IP'si ve şeması (PRJ-0004 T17): yalnız güvenilen vekil ağlarından gelen
// X-Forwarded-* başlıkları kabul edilir; en sağdaki girdi alınır (istemcinin eklediği sahte değer kullanılmaz). Yoksa
// giriş hız sınırı herkes için tek IP'ye (vekile) düşer.
var vekiller = ayar.GetSection("Guvenlik:GuvenilenVekiller").Get<string[]>() ?? [];
if (vekiller.Length > 0)
    builder.Services.Configure<Microsoft.AspNetCore.Builder.ForwardedHeadersOptions>(o =>
    {
        o.ForwardedHeaders = Microsoft.AspNetCore.HttpOverrides.ForwardedHeaders.XForwardedFor | Microsoft.AspNetCore.HttpOverrides.ForwardedHeaders.XForwardedProto;
        o.ForwardLimit = 1;
        o.KnownIPNetworks.Clear();
        o.KnownProxies.Clear();
        foreach (var v in vekiller) o.KnownIPNetworks.Add(System.Net.IPNetwork.Parse(v.Contains('/') ? v : v + (v.Contains(':') ? "/128" : "/32")));
    });

var izinliKaynaklar = ayar.GetSection("Guvenlik:IzinliKaynaklar").Get<string[]>() ?? [];
builder.Services.AddCors(o => o.AddDefaultPolicy(p => p.WithOrigins(izinliKaynaklar).AllowAnyHeader().AllowAnyMethod().AllowCredentials()));

builder.Services.AddOpenApi("v1");
builder.Services.AddSignalR();
if (!string.IsNullOrEmpty(baglanti)) builder.Services.AddHostedService<UyariDinleyici>();

var app = builder.Build();
app.Logger.LogInformation("BitsOtoTrade API {Surum} başladı ({Ortam})", BitsOtoTrade.Infrastructure.Isletim.UygulamaSurumu.Metin, app.Environment.EnvironmentName);
if (!app.Services.GetRequiredService<KimlikServisi>().IkiAdimZorunlu)
    app.Logger.LogWarning("İki adımlı doğrulama herkes için zorunlu değil (yalnız geliştirme, K-035); kullanıcılar Profil'den açar. Üretimde zorunludur.");

if (vekiller.Length > 0) app.UseForwardedHeaders();
if (!app.Environment.IsDevelopment()) app.UseHsts();
app.UseCors();
app.UseRateLimiter();
app.UseAuthentication();
app.Use(OturumDenetimi.AraKatman);
app.UseAuthorization();

app.MapOpenApi("/openapi/{documentName}.json");
Uclar.Esle(app);
app.MapHub<CanliHubu>(CanliHub.Yol);

app.Run();

/// <summary>Entegrasyon testlerinde WebApplicationFactory için görünür giriş noktası.</summary>
public partial class Program;
