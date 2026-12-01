using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Security.Claims;
using System.Text.Json;
using BitsOtoTrade.Api.Uclar;
using BitsOtoTrade.Contracts;
using BitsOtoTrade.IntegrationTests.Veri;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.BearerToken;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;

namespace BitsOtoTrade.IntegrationTests.Api;

/// <summary>PRJ-0004 T14: çıkışta oturum iptali (eski çerez, erişim ve yenileme belirteci 401), güvenli çerez.</summary>
[Collection(VeriTabaniKoleksiyonu.Ad)]
public sealed class OturumGuvenligiTestleri(VeriTabaniOrtami ortam) : IDisposable
{
    private readonly ApiFabrikasi _api = new();
    public void Dispose() => _api.Dispose();

    private async Task<(string Erisim, string Yenileme)> MobilGirisAsync((string EPosta, string Parola, byte[] Anahtar) k)
    {
        using var istemci = _api.CreateClient();
        var g = await (await istemci.PostAsJsonAsync("/api/v1/oturum/giris", new GirisIstegi(k.EPosta, k.Parola, _api.YeniKod(k.Anahtar), "mobil")))
            .EnsureSuccessStatusCode().Content.ReadFromJsonAsync<JsonElement>();
        return (g.GetProperty("accessToken").GetString()!, g.GetProperty("refreshToken").GetString()!);
    }

    private async Task<HttpStatusCode> BelirtecleAsync(string erisim, string yol = "/api/v1/hesaplar")
    {
        using var istemci = _api.CreateClient();
        istemci.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", erisim);
        return (await istemci.GetAsync(yol)).StatusCode;
    }

    private async Task<HttpStatusCode> YenileAsync(string yenileme)
    {
        using var istemci = _api.CreateClient();
        return (await istemci.PostAsJsonAsync("/api/v1/oturum/yenile", new YenilemeIstegi(yenileme))).StatusCode;
    }

    [VeriTabaniFact]
    public async Task Mobil_cikistan_sonra_eski_erisim_ve_yenileme_belirteci_401()
    {
        _ = ortam;
        var k = await _api.KullaniciKurAsync();
        var (erisim, yenileme) = await MobilGirisAsync(k);
        Assert.Equal(HttpStatusCode.OK, await BelirtecleAsync(erisim));
        Assert.Equal(HttpStatusCode.OK, await YenileAsync(yenileme));             // çıkıştan önce yenilenir

        using (var istemci = _api.CreateClient())
        {
            istemci.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", erisim);
            Assert.Equal(HttpStatusCode.NoContent, (await istemci.PostAsync("/api/v1/oturum/cikis", null)).StatusCode);
        }
        Assert.Equal(HttpStatusCode.Unauthorized, await YenileAsync(yenileme));
        Assert.Equal(HttpStatusCode.Unauthorized, await BelirtecleAsync(erisim));
        Assert.Equal(HttpStatusCode.OK, await BelirtecleAsync(erisim, "/api/v1/saglik/canli"));   // anonim uç etkilenmez
    }

    [VeriTabaniFact]
    public async Task Web_cikisi_mobil_oturumu_dusurmez_tumu_hepsini_kapatir()
    {
        var k = await _api.KullaniciKurAsync();
        var (erisim, yenileme) = await MobilGirisAsync(k);

        // Ham istemci: çerezi elle taşır; çıkıştan sonra aynı (çalınmış gibi) çerez yeniden denenir.
        using var web = _api.CreateClient(new WebApplicationFactoryClientOptions { HandleCookies = false });
        var giris = await web.PostAsJsonAsync("/api/v1/oturum/giris", new GirisIstegi(k.EPosta, k.Parola, _api.YeniKod(k.Anahtar)));
        giris.EnsureSuccessStatusCode();
        var cerez = giris.Headers.GetValues("Set-Cookie").Single(c => c.StartsWith("bitsoto=", StringComparison.Ordinal)).Split(';')[0];
        async Task<HttpStatusCode> CerezleAsync(HttpMethod yontem, string yol)
        {
            using var istek = new HttpRequestMessage(yontem, yol);
            istek.Headers.Add("Cookie", cerez);
            return (await web.SendAsync(istek)).StatusCode;
        }
        Assert.Equal(HttpStatusCode.OK, await CerezleAsync(HttpMethod.Get, "/api/v1/hesaplar"));
        Assert.Equal(HttpStatusCode.NoContent, await CerezleAsync(HttpMethod.Post, "/api/v1/oturum/cikis"));
        Assert.Equal(HttpStatusCode.Unauthorized, await CerezleAsync(HttpMethod.Get, "/api/v1/hesaplar"));   // eski çerez işe yaramaz
        Assert.Equal(HttpStatusCode.OK, await BelirtecleAsync(erisim));            // mobil oturum sürer

        using var web2 = await _api.WebIstemcisiAsync(k);
        (await web2.PostAsync("/api/v1/oturum/cikis?tumu=true", null)).EnsureSuccessStatusCode();
        Assert.Equal(HttpStatusCode.Unauthorized, await BelirtecleAsync(erisim));
        Assert.Equal(HttpStatusCode.Unauthorized, await YenileAsync(yenileme));
        Assert.Equal(HttpStatusCode.Unauthorized, (await web2.GetAsync("/api/v1/hesaplar")).StatusCode);
    }

    [VeriTabaniFact]
    public async Task Oturum_kimligi_olmayan_eski_belirtec_reddedilir()
    {
        var k = await _api.KullaniciKurAsync();
        using var web = await _api.WebIstemcisiAsync(k);
        var id = (await web.GetFromJsonAsync<KullaniciYaniti>("/api/v1/kullanici/ben"))!.Id;
        var secenek = _api.Server.Services.GetRequiredService<IOptionsMonitor<BearerTokenOptions>>().Get(Uclar.BelirtecSemasi);
        var eski = new ClaimsPrincipal(new ClaimsIdentity([new Claim(ClaimTypes.NameIdentifier, id.ToString())], Uclar.BelirtecSemasi));
        var bilet = new AuthenticationTicket(eski, new AuthenticationProperties { ExpiresUtc = DateTimeOffset.UtcNow.AddMinutes(10) }, Uclar.BelirtecSemasi);
        Assert.Equal(HttpStatusCode.Unauthorized, await BelirtecleAsync(secenek.BearerTokenProtector.Protect(bilet)));
        Assert.Equal(HttpStatusCode.Unauthorized, await YenileAsync(secenek.RefreshTokenProtector.Protect(bilet)));
    }

    [Fact]
    public void Gelistirme_disinda_cerez_yalniz_https()
    {
        using var uretim = new WebApplicationFactory<Program>().WithWebHostBuilder(b =>
        {
            b.UseEnvironment("Production");
            b.UseSetting("ConnectionStrings:BitsOto", new Npgsql.NpgsqlConnectionStringBuilder { Host = "localhost", Username = "bitsoto_uygulama" }.ConnectionString);
            b.UseSetting("Guvenlik:AnahtarKlasoru", Path.Combine(Path.GetTempPath(), "bitsoto-test-" + Guid.NewGuid().ToString("N")));
        });
        Assert.Equal(CookieSecurePolicy.Always, uretim.Services.GetRequiredService<IOptionsMonitor<CookieAuthenticationOptions>>().Get(Uclar.CerezSemasi).Cookie.SecurePolicy);
        using var gelistirme = new WebApplicationFactory<Program>();
        Assert.Equal(CookieSecurePolicy.SameAsRequest, gelistirme.Services.GetRequiredService<IOptionsMonitor<CookieAuthenticationOptions>>().Get(Uclar.CerezSemasi).Cookie.SecurePolicy);
    }
}
