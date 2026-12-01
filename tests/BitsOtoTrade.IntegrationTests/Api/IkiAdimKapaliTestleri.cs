using System.Net;
using System.Net.Http.Json;
using BitsOtoTrade.Contracts;
using BitsOtoTrade.Infrastructure.Isletim;
using BitsOtoTrade.IntegrationTests.Veri;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.Configuration;

namespace BitsOtoTrade.IntegrationTests.Api;

/// <summary>K-035: geliştirmede iki adımlı doğrulama kapalı; parolayla giriş; test kullanıcısı; üretimde kapatılamaz.</summary>
[Collection(VeriTabaniKoleksiyonu.Ad)]
public sealed class IkiAdimKapaliTestleri(VeriTabaniOrtami ortam) : IDisposable
{
    private readonly ApiFabrikasi _api = new(ikiAdim: false);
    public void Dispose() => _api.Dispose();

    /// <summary>Kurulumla oluşan, 2FA'yı henüz açmamış kullanıcı (doğrulayıcı onayı yok).</summary>
    private async Task<(string EPosta, string Parola)> YeniKullaniciAsync()
    {
        var ePosta = $"ikiadim-{Guid.NewGuid():N}@ornek.invalid";
        var girisBilgisi = "Uzun-ve-guclu-" + Guid.NewGuid().ToString("N")[..8];
        using var istemci = _api.CreateClient();
        istemci.DefaultRequestHeaders.Add("X-Kurulum-Anahtari", _api.KurulumAnahtari);
        (await istemci.PostAsJsonAsync("/api/v1/kurulum/kullanici", new KurulumIstegi("Test", ePosta, girisBilgisi, false))).EnsureSuccessStatusCode();
        return (ePosta, girisBilgisi);
    }

    private async Task<HttpStatusCode> GirisAsync(HttpClient istemci, string ePosta, string girisBilgisi, string kod = "") =>
        (await istemci.PostAsJsonAsync("/api/v1/oturum/giris", new GirisIstegi(ePosta, girisBilgisi, kod))).StatusCode;

    [VeriTabaniFact]
    public async Task Zorunlu_degilken_2fa_acmayan_parolayla_acan_kodla_girer()
    {
        _ = ortam;
        using var istemci = _api.CreateClient(new WebApplicationFactoryClientOptions { HandleCookies = true });
        Assert.False((await istemci.GetFromJsonAsync<OturumSecenekleriYaniti>("/api/v1/oturum/secenekler"))!.IkiAdimZorunlu);

        var (ePosta, girisBilgisi) = await YeniKullaniciAsync();                  // 2FA açmamış
        Assert.Equal(HttpStatusCode.Unauthorized, await GirisAsync(istemci, ePosta, girisBilgisi + "x"));
        Assert.Equal(HttpStatusCode.OK, await GirisAsync(istemci, ePosta, girisBilgisi));

        var k = await _api.KullaniciKurAsync();                                   // 2FA açık (onaylı)
        using var ikinci = _api.CreateClient(new WebApplicationFactoryClientOptions { HandleCookies = true });
        Assert.Equal(HttpStatusCode.Unauthorized, await GirisAsync(ikinci, k.EPosta, k.Parola));        // kod şart
        Assert.Equal(HttpStatusCode.OK, await GirisAsync(ikinci, k.EPosta, k.Parola, _api.YeniKod(k.Anahtar)));
    }

    [VeriTabaniFact]
    public async Task Kullanici_profilden_2fa_acar_ve_kapatir()
    {
        var (ePosta, girisBilgisi) = await YeniKullaniciAsync();
        using var web = _api.CreateClient(new WebApplicationFactoryClientOptions { HandleCookies = true });
        Assert.Equal(HttpStatusCode.OK, await GirisAsync(web, ePosta, girisBilgisi));
        var api = new ApiIstemcisi(web);
        Assert.Equal(new IkiAdimDurumuYaniti(false, false), await api.IkiAdimDurumuAsync());

        Assert.Equal(HttpStatusCode.BadRequest, (await web.PostAsJsonAsync("/api/v1/profil/iki-adim/baslat", new IkiAdimBaslatIstegi("yanlis-giris-bilgisi"))).StatusCode);
        var kurulum = (await api.IkiAdimBaslatAsync(girisBilgisi))!;
        Assert.StartsWith("otpauth://totp/", kurulum.KurulumAdresi);
        var anahtar = ApiFabrikasi.Base32Coz(kurulum.Anahtar);
        Assert.Equal(HttpStatusCode.BadRequest, (await web.PostAsJsonAsync("/api/v1/profil/iki-adim/onayla", new IkiAdimOnayIstegi("000000"))).StatusCode);
        await api.IkiAdimOnaylaAsync(_api.YeniKod(anahtar));
        Assert.True((await api.IkiAdimDurumuAsync())!.Acik);

        using var yeni = _api.CreateClient(new WebApplicationFactoryClientOptions { HandleCookies = true });
        Assert.Equal(HttpStatusCode.Unauthorized, await GirisAsync(yeni, ePosta, girisBilgisi));        // artık kod şart
        Assert.Equal(HttpStatusCode.OK, await GirisAsync(yeni, ePosta, girisBilgisi, _api.YeniKod(anahtar)));

        Assert.Equal(HttpStatusCode.BadRequest, (await web.PostAsJsonAsync("/api/v1/profil/iki-adim/kapat", new IkiAdimKapatIstegi(girisBilgisi, "000000"))).StatusCode);
        await api.IkiAdimKapatAsync(girisBilgisi, _api.YeniKod(anahtar));
        Assert.False((await api.IkiAdimDurumuAsync())!.Acik);
        using var son = _api.CreateClient(new WebApplicationFactoryClientOptions { HandleCookies = true });
        Assert.Equal(HttpStatusCode.OK, await GirisAsync(son, ePosta, girisBilgisi));
    }

    [VeriTabaniFact]
    public async Task Gelistirme_test_kullanicisi_acilista_olusur_ve_parolayla_girer()
    {
        using var istemci = _api.CreateClient(new WebApplicationFactoryClientOptions { HandleCookies = true });
        var ayar = new ConfigurationBuilder().AddJsonFile(ApiGelistirmeAyari()).Build();
        var ePosta = ayar["Gelistirme:TestKullanicisi:EPosta"]!;
        var girisBilgisi = ayar["Gelistirme:TestKullanicisi:Parola"]!;
        (await istemci.PostAsJsonAsync("/api/v1/oturum/giris", new GirisIstegi(ePosta, girisBilgisi, ""))).EnsureSuccessStatusCode();
        Assert.Equal(ePosta, (await istemci.GetFromJsonAsync<KullaniciYaniti>("/api/v1/kullanici/ben"))!.EPosta);
    }

    private static string ApiGelistirmeAyari([System.Runtime.CompilerServices.CallerFilePath] string yol = "") =>
        Path.GetFullPath(Path.Combine(Path.GetDirectoryName(yol)!, "../../../src/BitsOtoTrade.Api/appsettings.Development.json"));

    [VeriTabaniFact]
    public async Task Zorunluyken_2fa_kapatilamaz()
    {
        using var zorunlu = new ApiFabrikasi();                                   // varsayılan: zorunlu
        var k = await zorunlu.KullaniciKurAsync();
        using var web = await zorunlu.WebIstemcisiAsync(k);
        var api = new ApiIstemcisi(web);
        Assert.Equal(new IkiAdimDurumuYaniti(true, true), await api.IkiAdimDurumuAsync());
        var yanit = await web.PostAsJsonAsync("/api/v1/profil/iki-adim/kapat", new IkiAdimKapatIstegi(k.Parola, zorunlu.YeniKod(k.Anahtar)));
        Assert.Equal(HttpStatusCode.BadRequest, yanit.StatusCode);
        Assert.Contains("zorunlu", await yanit.Content.ReadAsStringAsync());
        Assert.True((await api.IkiAdimDurumuAsync())!.Acik);
    }

    [Fact]
    public void Uretimde_iki_adim_kapatilamaz_test_kullanicisi_tanimlanamaz()
    {
        var a = new ConfigurationBuilder().AddInMemoryCollection(new Dictionary<string, string?>
        {
            ["ConnectionStrings:BitsOto"] = "Host=localhost;Database=bitsoto;Username=bitsoto_uygulama",
            ["Guvenlik:IkiAdimZorunlu"] = "false",
            ["Gelistirme:TestKullanicisi:EPosta"] = "test@bitsoto.local",
        }).Build();
        var h = BaslangicDenetimi.Hatalar(a, BaslangicDenetimi.Bilesen.Api, gelistirme: false);
        Assert.Contains(h, x => x.Contains("IkiAdimZorunlu yalnız geliştirme"));
        Assert.Contains(h, x => x.Contains("TestKullanicisi yalnız geliştirme"));
        Assert.Empty(BaslangicDenetimi.Hatalar(a, BaslangicDenetimi.Bilesen.Api, gelistirme: true));
    }
}
