using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using BitsOtoTrade.Analysis.Formasyonlar;
using BitsOtoTrade.Analysis.Uyarilar;
using BitsOtoTrade.Application.Guvenlik;
using BitsOtoTrade.Contracts;
using BitsOtoTrade.Domain.Piyasa;
using BitsOtoTrade.Infrastructure.Depolar;
using BitsOtoTrade.IntegrationTests.Veri;
using Microsoft.AspNetCore.Http.Connections;
using Microsoft.AspNetCore.SignalR.Client;

namespace BitsOtoTrade.IntegrationTests.Api;

[Collection(VeriTabaniKoleksiyonu.Ad)]
public sealed class ApiTestleri(VeriTabaniOrtami ortam) : IDisposable
{
    private readonly ApiFabrikasi _api = new();
    private static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web);

    public void Dispose() => _api.Dispose();

    [VeriTabaniFact]
    public async Task Kurulum_anahtarsiz_kapali()
    {
        using var istemci = _api.CreateClient();
        var yanit = await istemci.PostAsJsonAsync("/api/v1/kurulum/kullanici", new KurulumIstegi("X", "x@ornek.invalid", "cok-uzun-bir-parola"));
        Assert.Equal(HttpStatusCode.NotFound, yanit.StatusCode);
    }

    [VeriTabaniFact]
    public async Task Kisa_parola_reddedilir()
    {
        using var istemci = _api.CreateClient();
        istemci.DefaultRequestHeaders.Add("X-Kurulum-Anahtari", _api.KurulumAnahtari);
        var yanit = await istemci.PostAsJsonAsync("/api/v1/kurulum/kullanici", new KurulumIstegi("X", $"k-{Guid.NewGuid():N}@ornek.invalid", "kisa"));
        Assert.Equal(HttpStatusCode.BadRequest, yanit.StatusCode);
    }

    [VeriTabaniFact]
    public async Task Onaysiz_2fa_ve_hatali_kod_ile_giris_yapilamaz()
    {
        using var istemci = _api.CreateClient();
        istemci.DefaultRequestHeaders.Add("X-Kurulum-Anahtari", _api.KurulumAnahtari);
        var ePosta = $"o-{Guid.NewGuid():N}@ornek.invalid";
        var kur = await (await istemci.PostAsJsonAsync("/api/v1/kurulum/kullanici", new KurulumIstegi("T", ePosta, "Yeterince-uzun-parola"))).Content.ReadFromJsonAsync<KurulumYaniti>();
        var anahtar = ApiFabrikasi.Base32Coz(kur!.TotpKurulumAdresi.Split("secret=")[1].Split('&')[0]);

        var onaysiz = await istemci.PostAsJsonAsync("/api/v1/oturum/giris", new GirisIstegi(ePosta, "Yeterince-uzun-parola", _api.YeniKod(anahtar)));
        Assert.Equal(HttpStatusCode.Unauthorized, onaysiz.StatusCode);

        (await istemci.PostAsJsonAsync("/api/v1/kurulum/totp-onay", new TotpOnayIstegi(ePosta, "Yeterince-uzun-parola", _api.YeniKod(anahtar)))).EnsureSuccessStatusCode();
        var hataliKod = await istemci.PostAsJsonAsync("/api/v1/oturum/giris", new GirisIstegi(ePosta, "Yeterince-uzun-parola", "000000"));
        var yanlisGirisYaniti = await istemci.PostAsJsonAsync("/api/v1/oturum/giris", new GirisIstegi(ePosta, "Yanlis-parola-xxxx", _api.YeniKod(anahtar)));
        Assert.Equal(HttpStatusCode.Unauthorized, hataliKod.StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, yanlisGirisYaniti.StatusCode);
        Assert.Equal(await hataliKod.Content.ReadAsStringAsync(), await yanlisGirisYaniti.Content.ReadAsStringAsync()); // hangisinin yanlış olduğu söylenmez
    }

    [VeriTabaniFact]
    public async Task Ayni_2fa_kodu_ikinci_kez_kullanilamaz()
    {
        var k = await _api.KullaniciKurAsync();
        using var istemci = _api.CreateClient();
        var kod = _api.YeniKod(k.Anahtar);
        var ilk = await istemci.PostAsJsonAsync("/api/v1/oturum/giris", new GirisIstegi(k.EPosta, k.Parola, kod));
        var tekrar = await istemci.PostAsJsonAsync("/api/v1/oturum/giris", new GirisIstegi(k.EPosta, k.Parola, kod));
        Assert.Equal(HttpStatusCode.OK, ilk.StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, tekrar.StatusCode);
        // Bir önceki adımın kodu da (hâlâ ±30 sn penceresinde olsa) kabul edilmez.
        var onceki = Totp.Kod(k.Anahtar, _api.Saat.SimdiUtc.AddSeconds(-Totp.Adim));
        Assert.Equal(HttpStatusCode.Unauthorized, (await istemci.PostAsJsonAsync("/api/v1/oturum/giris", new GirisIstegi(k.EPosta, k.Parola, onceki))).StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await istemci.PostAsJsonAsync("/api/v1/oturum/giris", new GirisIstegi(k.EPosta, k.Parola, _api.YeniKod(k.Anahtar)))).StatusCode);
    }

    [VeriTabaniFact]
    public async Task Oturumsuz_istek_401()
    {
        using var istemci = _api.CreateClient();
        Assert.Equal(HttpStatusCode.Unauthorized, (await istemci.GetAsync("/api/v1/hesaplar")).StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, (await istemci.GetAsync("/api/v1/uyarilar")).StatusCode);
    }

    [VeriTabaniFact]
    public async Task Web_akisi_hesap_izleme_uyari_ve_cikis()
    {
        var k = await _api.KullaniciKurAsync();
        using var web = await _api.WebIstemcisiAsync(k);
        Assert.Equal(k.EPosta, (await web.GetFromJsonAsync<KullaniciYaniti>("/api/v1/kullanici/ben"))!.EPosta);

        var hesap = await (await web.PostAsJsonAsync("/api/v1/hesaplar", new HesapIstegi("Demo 1", "demo", 100_000m))).EnsureSuccessStatusCode().Content.ReadFromJsonAsync<HesapYaniti>();
        var sembol = "W" + Guid.NewGuid().ToString("N")[..4].ToUpperInvariant().Replace('0', 'A');
        (await web.PutAsJsonAsync($"/api/v1/hesaplar/{hesap!.Id}/izleme/{sembol}", new IzlemeIstegi(0.25m))).EnsureSuccessStatusCode();
        var izleme = await web.GetFromJsonAsync<List<IzlemeYaniti>>($"/api/v1/hesaplar/{hesap.Id}/izleme");
        Assert.Equal(0.25m, Assert.Single(izleme!).AlimOrani);

        // İzlenen payın uyarısı listede, izlenmeyeninki yok.
        var an = DateTimeOffset.UtcNow.AddMinutes(-Random.Shared.Next(1, 100_000));
        var depo = new UyariDeposu(ortam.Fabrika);
        await depo.KaydetAsync(OrnekUyari(new Sembol(sembol), an), false, an, default);
        await depo.KaydetAsync(OrnekUyari(new Sembol("ZZZZZ"), an), false, an, default);
        var uyarilar = await web.GetFromJsonAsync<List<UyariYaniti>>("/api/v1/uyarilar");
        Assert.Equal(sembol, Assert.Single(uyarilar!).Sembol);
        Assert.Equal("al", uyarilar![0].Yon);

        // İzleme satırı (P3-1): son fiyat, önceki İstanbul gününün kapanışına göre değişim, paydaki en son uyarı.
        await depo.KaydetAsync(OrnekUyari(new Sembol(sembol), an.AddMinutes(-30)), false, an, default);
        var gun = DateTimeOffset.UtcNow.Date;
        await new MumDeposu(ortam.Fabrika).KaydetAsync([
            new Mum(new Sembol(sembol), ZamanDilimi.BesDakika, new DateTimeOffset(gun.AddDays(-3).AddHours(14).AddMinutes(55), TimeSpan.Zero), 200m, 200m, 200m, 200m, 10),
            new Mum(new Sembol(sembol), ZamanDilimi.BesDakika, new DateTimeOffset(gun.AddDays(-2).AddHours(7), TimeSpan.Zero), 210m, 210m, 210m, 210m, 10)], default);
        var satir = Assert.Single((await web.GetFromJsonAsync<List<IzlemeYaniti>>($"/api/v1/hesaplar/{hesap.Id}/izleme"))!);
        Assert.Equal((210m, 0.05m), (satir.SonFiyat, satir.GunlukDegisim));
        Assert.Equal(uyarilar[0].MumBaslangici, satir.SonUyari!.MumBaslangici);
        Assert.Equal("al", satir.SonUyari.Yon);

        (await web.PostAsync("/api/v1/oturum/cikis", null)).EnsureSuccessStatusCode();
        Assert.Equal(HttpStatusCode.Unauthorized, (await web.GetAsync("/api/v1/hesaplar")).StatusCode);
    }

    [VeriTabaniFact]
    public async Task Gercek_hesap_api_den_acilmaz()
    {
        using var web = await _api.WebIstemcisiAsync(await _api.KullaniciKurAsync());
        Assert.Equal(HttpStatusCode.BadRequest, (await web.PostAsJsonAsync("/api/v1/hesaplar", new HesapIstegi("Gerçek", "gercek", 1000m))).StatusCode);
    }

    [VeriTabaniFact]
    public async Task Baskasinin_hesabina_erisilemez()
    {
        using var a = await _api.WebIstemcisiAsync(await _api.KullaniciKurAsync());
        using var b = await _api.WebIstemcisiAsync(await _api.KullaniciKurAsync());
        var hesapA = await (await a.PostAsJsonAsync("/api/v1/hesaplar", new HesapIstegi("A", "demo", 1000m))).Content.ReadFromJsonAsync<HesapYaniti>();
        Assert.Equal(HttpStatusCode.NotFound, (await b.GetAsync($"/api/v1/hesaplar/{hesapA!.Id}/izleme")).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await b.PutAsJsonAsync($"/api/v1/hesaplar/{hesapA.Id}/izleme/THYAO", new IzlemeIstegi(null))).StatusCode);
        Assert.Empty((await b.GetFromJsonAsync<List<HesapYaniti>>("/api/v1/hesaplar"))!);
    }

    [VeriTabaniFact]
    public async Task Mobil_belirtec_ve_yenileme()
    {
        var k = await _api.KullaniciKurAsync();
        using var istemci = _api.CreateClient();
        var giris = await (await istemci.PostAsJsonAsync("/api/v1/oturum/giris", new GirisIstegi(k.EPosta, k.Parola, _api.YeniKod(k.Anahtar), "mobil")))
            .EnsureSuccessStatusCode().Content.ReadFromJsonAsync<JsonElement>();
        var erisim = giris.GetProperty("accessToken").GetString();
        var yenileme = giris.GetProperty("refreshToken").GetString()!;

        istemci.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", erisim);
        Assert.Equal(HttpStatusCode.OK, (await istemci.GetAsync("/api/v1/hesaplar")).StatusCode);

        istemci.DefaultRequestHeaders.Authorization = null;
        var yeni = await (await istemci.PostAsJsonAsync("/api/v1/oturum/yenile", new YenilemeIstegi(yenileme))).EnsureSuccessStatusCode().Content.ReadFromJsonAsync<JsonElement>();
        istemci.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", yeni.GetProperty("accessToken").GetString());
        Assert.Equal(HttpStatusCode.OK, (await istemci.GetAsync("/api/v1/hesaplar")).StatusCode);

        istemci.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", "gecersiz");
        Assert.Equal(HttpStatusCode.Unauthorized, (await istemci.GetAsync("/api/v1/hesaplar")).StatusCode);
        istemci.DefaultRequestHeaders.Authorization = null;
        Assert.Equal(HttpStatusCode.Unauthorized, (await istemci.PostAsJsonAsync("/api/v1/oturum/yenile", new YenilemeIstegi("bozuk"))).StatusCode);
    }

    [VeriTabaniFact]
    public async Task Giris_hiz_siniri_429()
    {
        using var sinirli = new ApiFabrikasi(girisSiniri: 3);
        using var istemci = sinirli.CreateClient();
        var kodlar = new List<HttpStatusCode>();
        for (var n = 0; n < 4; n++)
            kodlar.Add((await istemci.PostAsJsonAsync("/api/v1/oturum/giris", new GirisIstegi("yok@ornek.invalid", "parola-parola-1", "123456"))).StatusCode);
        Assert.Equal([HttpStatusCode.Unauthorized, HttpStatusCode.Unauthorized, HttpStatusCode.Unauthorized, HttpStatusCode.TooManyRequests], kodlar);
    }

    [VeriTabaniFact]
    public async Task Yeni_uyari_signalr_ile_izleyene_iletilir()
    {
        var k = await _api.KullaniciKurAsync();
        using var istemci = _api.CreateClient();
        var giris = await (await istemci.PostAsJsonAsync("/api/v1/oturum/giris", new GirisIstegi(k.EPosta, k.Parola, _api.YeniKod(k.Anahtar), "mobil")))
            .Content.ReadFromJsonAsync<JsonElement>();
        var belirtec = giris.GetProperty("accessToken").GetString();
        istemci.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", belirtec);
        var hesap = await (await istemci.PostAsJsonAsync("/api/v1/hesaplar", new HesapIstegi("H", "demo", 1000m))).Content.ReadFromJsonAsync<HesapYaniti>();
        var sembol = "S" + Guid.NewGuid().ToString("N")[..4].ToUpperInvariant().Replace('0', 'A');
        (await istemci.PutAsJsonAsync($"/api/v1/hesaplar/{hesap!.Id}/izleme/{sembol}", new IzlemeIstegi(null))).EnsureSuccessStatusCode();

        var gelen = new TaskCompletionSource<UyariYaniti>(TaskCreationOptions.RunContinuationsAsynchronously);
        await using var hub = new HubConnectionBuilder()
            .WithUrl(new Uri(_api.Server.BaseAddress, CanliHub.Yol), o =>
            {
                o.Transports = HttpTransportType.LongPolling;
                o.HttpMessageHandlerFactory = _ => _api.Server.CreateHandler();
                o.AccessTokenProvider = () => Task.FromResult(belirtec);
            }).Build();
        hub.On<UyariYaniti>(CanliHub.YeniUyari, u => gelen.TrySetResult(u));
        await hub.StartAsync();
        await Task.Delay(500); // dinleyicinin LISTEN'e başlaması

        var an = DateTimeOffset.UtcNow;
        await new UyariDeposu(ortam.Fabrika).KaydetAsync(OrnekUyari(new Sembol(sembol), an), false, an, default);
        var uyari = await gelen.Task.WaitAsync(TimeSpan.FromSeconds(10));
        Assert.Equal(sembol, uyari.Sembol);
    }

    [VeriTabaniFact]
    public async Task OpenApi_belgesi_v1_uclarini_icerir()
    {
        using var istemci = _api.CreateClient();
        var belge = await istemci.GetStringAsync("/openapi/v1.json");
        Assert.Contains("/api/v1/hesaplar", belge);
        Assert.Contains("/api/v1/oturum/giris", belge);
    }

    [VeriTabaniFact]
    public async Task Mumlar_ve_ozet_ucu()
    {
        using var web = await _api.WebIstemcisiAsync(await _api.KullaniciKurAsync());
        var s = new Sembol("M" + Guid.NewGuid().ToString("N")[..4].ToUpperInvariant().Replace('0', 'A'));
        var t0 = DateTimeOffset.UtcNow.Date.AddDays(-300);
        await new MumDeposu(ortam.Fabrika).KaydetAsync([.. Enumerable.Range(0, 260).Select(n =>
            new Mum(s, ZamanDilimi.BirGun, t0.AddDays(n), 100m + n * 0.1m, 101m + n * 0.1m, 99m + n * 0.1m, 100.5m + n * 0.1m, 1000))], default);
        var mumlar = await web.GetFromJsonAsync<List<MumYaniti>>($"/api/v1/paylar/{s.Kod}/mumlar?dilim=1g&adet=50");
        Assert.Equal(50, mumlar!.Count);
        var ozet = await web.GetFromJsonAsync<GenelDurumYaniti>($"/api/v1/paylar/{s.Kod}/ozet?dilim=1g");
        Assert.Equal("Yukselis", ozet!.Trend);
        Assert.True(ozet.YapayVeri);
        Assert.Equal(HttpStatusCode.BadRequest, (await web.GetAsync($"/api/v1/paylar/{s.Kod}/mumlar?dilim=2dk")).StatusCode);
    }

    [VeriTabaniFact]
    public async Task Parola_ve_kod_loglara_yazilmaz()
    {
        var k = await _api.KullaniciKurAsync();
        using var web = await _api.WebIstemcisiAsync(k);
        Assert.NotEmpty(_api.Loglar);
        Assert.DoesNotContain(_api.Loglar, l => l.Contains(k.Parola, StringComparison.Ordinal));
        Assert.DoesNotContain(_api.Loglar, l => l.Contains(Totp.Base32Kodla(k.Anahtar), StringComparison.Ordinal));
    }

    [VeriTabaniFact]
    public async Task Bildirim_tercihleri_profilden_degisir_sms_acilamaz()
    {
        using var web = await _api.WebIstemcisiAsync(await _api.KullaniciKurAsync());
        var ilk = await web.GetFromJsonAsync<BildirimTercihleriYaniti>("/api/v1/profil/bildirim");
        Assert.All(ilk!.Kanallar.Values, Assert.False);                   // varsayılan kapalı (G-07)
        (await web.PutAsJsonAsync("/api/v1/profil/bildirim/eposta", new TercihIstegi(true))).EnsureSuccessStatusCode();
        Assert.True((await web.GetFromJsonAsync<BildirimTercihleriYaniti>("/api/v1/profil/bildirim"))!.Kanallar["eposta"]);
        Assert.Equal(HttpStatusCode.BadRequest, (await web.PutAsJsonAsync("/api/v1/profil/bildirim/sms", new TercihIstegi(true))).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await web.PutAsJsonAsync("/api/v1/profil/bildirim/guvercin", new TercihIstegi(true))).StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, (await web.PostAsJsonAsync("/api/v1/profil/tarayici-aboneligi", new TarayiciAboneligiIstegi("http://guvensiz.invalid/x", "p", "a"))).StatusCode);
        // Anahtarı bozuk abonelik kaydedilmez (gönderimde bildirim döngüsünü bozardı).
        var bozuk = await web.PostAsJsonAsync("/api/v1/profil/tarayici-aboneligi", new TarayiciAboneligiIstegi($"https://push.ornek.invalid/{Guid.NewGuid():N}", "p", "a"));
        Assert.Equal(HttpStatusCode.BadRequest, bozuk.StatusCode);
        Assert.Contains("p256dh", (await bozuk.Content.ReadFromJsonAsync<HataYaniti>())!.Hata);
        var adres = $"https://push.ornek.invalid/{Guid.NewGuid():N}";
        (await web.PostAsJsonAsync("/api/v1/profil/tarayici-aboneligi", GecerliAbonelik(adres))).EnsureSuccessStatusCode();

        // Aynı tarayıcıyı (aynı adres) başka kullanıcı da kaydedebilir (paylaşılan cihaz); önceden 500 veriyordu.
        using var baska = await _api.WebIstemcisiAsync(await _api.KullaniciKurAsync());
        Assert.Equal(HttpStatusCode.NoContent, (await baska.PostAsJsonAsync("/api/v1/profil/tarayici-aboneligi", GecerliAbonelik(adres))).StatusCode);
        Assert.Equal(HttpStatusCode.NoContent, (await baska.DeleteAsync($"/api/v1/profil/tarayici-aboneligi?adres={Uri.EscapeDataString(adres)}")).StatusCode);
    }

    private static TarayiciAboneligiIstegi GecerliAbonelik(string adres)
    {
        using var anahtar = System.Security.Cryptography.ECDiffieHellman.Create(System.Security.Cryptography.ECCurve.NamedCurves.nistP256);
        var q = anahtar.ExportParameters(false).Q;
        static string B64(byte[] v) => Convert.ToBase64String(v).TrimEnd('=').Replace('+', '-').Replace('/', '_');
        return new TarayiciAboneligiIstegi(adres, B64([0x04, .. q.X!, .. q.Y!]), B64(new byte[16]));
    }

    [VeriTabaniFact]
    public async Task Canli_uyari_baglantisi_ilk_denemede_kurulamazsa_yeniden_denenir()
    {
        var k = await _api.KullaniciKurAsync();
        using var istemci = _api.CreateClient();
        var belirtec = (await (await istemci.PostAsJsonAsync("/api/v1/oturum/giris", new GirisIstegi(k.EPosta, k.Parola, _api.YeniKod(k.Anahtar), "mobil")))
            .Content.ReadFromJsonAsync<JsonElement>()).GetProperty("accessToken").GetString();
        var hata = 2;   // ilk iki bağlantı denemesi ağ hatası verir (API kapalı gibi)
        var servis = new BitsOtoTrade.Ui.Servisler.CanliUyariServisi(new Uri(_api.Server.BaseAddress, CanliHub.Yol),
            _ => new AraHata(() => hata-- > 0, belirtec!, _api.Server.CreateHandler()))
        { YenidenDenemeAraligi = TimeSpan.FromMilliseconds(200), Tasimalar = HttpTransportType.LongPolling };
        await using var _ = servis;
        await servis.BaslatAsync();
        Assert.False(servis.Bagli);
        var bekle = DateTime.UtcNow.AddSeconds(15);
        while (!servis.Bagli && DateTime.UtcNow < bekle) await Task.Delay(100);
        Assert.True(servis.Bagli);
    }

    /// <summary>Koşul doğruysa ağ hatası veren işleyici (bağlantı kurulamaması).</summary>
    private sealed class AraHata(Func<bool> hataVer, string belirtec, HttpMessageHandler ic) : DelegatingHandler(ic)
    {
        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage istek, CancellationToken iptal)
        {
            if (hataVer()) throw new HttpRequestException("bağlantı kurulamadı");
            istek.Headers.Authorization = new AuthenticationHeaderValue("Bearer", belirtec);
            return base.SendAsync(istek, iptal);
        }
    }

    internal static Uyari OrnekUyari(Sembol s, DateTimeOffset an) =>
        new(s, ZamanDilimi.BesDakika, Yon.Al, 0, an, an.AddMinutes(20), 70m, UyariGucu.Orta,
            [new UyariBileseni("Tetik", 30, 30, "test")], ["test"], 100m, 99m, 102m, []);
}
