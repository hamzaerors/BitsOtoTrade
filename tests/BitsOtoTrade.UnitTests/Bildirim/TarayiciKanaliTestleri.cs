using System.Net;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using BitsOtoTrade.Adapters.Notifications.Tarayici;
using BitsOtoTrade.Adapters.Simulation.Zaman;
using BitsOtoTrade.Application.Bildirim;

namespace BitsOtoTrade.UnitTests.Bildirim;

public sealed class TarayiciKanaliTestleri
{
    private sealed class SahtePushServisi(HttpStatusCode durum) : HttpMessageHandler
    {
        public HttpRequestMessage? Istek { get; private set; }
        public byte[] Govde { get; private set; } = [];
        protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage istek, CancellationToken iptal)
        {
            Istek = istek;
            Govde = await istek.Content!.ReadAsByteArrayAsync(iptal);
            return new HttpResponseMessage(durum);
        }
    }

    /// <summary>Tarayıcı tarafı (abone): RFC 8291 çözümü, gönderilen mesajın gerçekten okunabildiğini kanıtlar.</summary>
    private static byte[] Coz(byte[] govde, ECDiffieHellman abone, byte[] kimlik)
    {
        var tuz = govde[..16];
        var anahtarBoyu = govde[20];
        var sunucuAcik = govde[21..(21 + anahtarBoyu)];
        var sifreli = govde[(21 + anahtarBoyu)..];
        using var sunucu = ECDiffieHellman.Create(new ECParameters { Curve = ECCurve.NamedCurves.nistP256, Q = new ECPoint { X = sunucuAcik[1..33], Y = sunucuAcik[33..65] } });
        var ortak = abone.DeriveRawSecretAgreement(sunucu.PublicKey);
        var aboneAcik = WebPushSifreleme.AcikAnahtar(abone);
        var ikm = HKDF.DeriveKey(HashAlgorithmName.SHA256, ortak, 32, kimlik, [.. Encoding.ASCII.GetBytes("WebPush: info\0"), .. aboneAcik, .. sunucuAcik]);
        var cek = HKDF.DeriveKey(HashAlgorithmName.SHA256, ikm, 16, tuz, Encoding.ASCII.GetBytes("Content-Encoding: aes128gcm\0"));
        var nonce = HKDF.DeriveKey(HashAlgorithmName.SHA256, ikm, 12, tuz, Encoding.ASCII.GetBytes("Content-Encoding: nonce\0"));
        var duz = new byte[sifreli.Length - 16];
        using var aes = new AesGcm(cek, 16);
        aes.Decrypt(nonce, sifreli[..^16], sifreli[^16..], duz);
        Assert.Equal(0x02, duz[^1]);
        return duz[..^1];
    }

    [Fact]
    public async Task Mesaj_sifreli_imzali_gonderilir_ve_abone_cozebilir()
    {
        using var abone = ECDiffieHellman.Create(ECCurve.NamedCurves.nistP256);
        var kimlik = RandomNumberGenerator.GetBytes(16);
        var servis = new SahtePushServisi(HttpStatusCode.Created);
        var (ozel, _) = Vapid.AnahtarUret();
        var kanal = new TarayiciKanali(new HttpClient(servis), Vapid.Yukle(ozel, "mailto:ben@ornek.invalid"), new SanalSaat(DateTimeOffset.UtcNow));
        var hedef = new BildirimHedefi(Guid.NewGuid(), Kanal.Tarayici, "https://push.ornek.invalid/abc",
            Base64Url.Kodla(WebPushSifreleme.AcikAnahtar(abone)), Base64Url.Kodla(kimlik));

        var sonuc = await kanal.GonderAsync(hedef, new BildirimMesaji("AL THYAO", "Giriş 287,50", "/hisse/THYAO"), default);

        Assert.Equal(GonderimDurumu.Gonderildi, sonuc.Durum);
        Assert.Equal("aes128gcm", Assert.Single(servis.Istek!.Content!.Headers.ContentEncoding));
        Assert.StartsWith("vapid t=", servis.Istek.Headers.GetValues("Authorization").Single());
        Assert.Equal("900", servis.Istek.Headers.GetValues("TTL").Single());
        var icerik = JsonDocument.Parse(Coz(servis.Govde, abone, kimlik)).RootElement;
        Assert.Equal("AL THYAO", icerik.GetProperty("baslik").GetString());
        Assert.Equal("/hisse/THYAO", icerik.GetProperty("baglanti").GetString());
    }

    [Theory]
    [InlineData(HttpStatusCode.Gone, GonderimDurumu.KaliciHata)]
    [InlineData(HttpStatusCode.NotFound, GonderimDurumu.KaliciHata)]
    [InlineData(HttpStatusCode.TooManyRequests, GonderimDurumu.GeciciHata)]
    public async Task Push_servisi_yanitina_gore_sonuc(HttpStatusCode durum, GonderimDurumu beklenen)
    {
        using var abone = ECDiffieHellman.Create(ECCurve.NamedCurves.nistP256);
        var (ozel, _) = Vapid.AnahtarUret();
        var kanal = new TarayiciKanali(new HttpClient(new SahtePushServisi(durum)), Vapid.Yukle(ozel, "mailto:x@ornek.invalid"), new SanalSaat(DateTimeOffset.UtcNow));
        var hedef = new BildirimHedefi(Guid.NewGuid(), Kanal.Tarayici, "https://push.ornek.invalid/x", Base64Url.Kodla(WebPushSifreleme.AcikAnahtar(abone)), Base64Url.Kodla(new byte[16]));
        Assert.Equal(beklenen, (await kanal.GonderAsync(hedef, new BildirimMesaji("a", "b", "/"), default)).Durum);
    }

    [Fact]
    public async Task Vapid_yoksa_hazir_degil_https_olmayan_adres_reddedilir()
    {
        var hazirDegil = new TarayiciKanali(new HttpClient(), null, new SanalSaat(DateTimeOffset.UtcNow));
        Assert.False(hazirDegil.Hazir);
        var (ozel, _) = Vapid.AnahtarUret();
        var kanal = new TarayiciKanali(new HttpClient(), Vapid.Yukle(ozel, "mailto:x@ornek.invalid"), new SanalSaat(DateTimeOffset.UtcNow));
        var sonuc = await kanal.GonderAsync(new BildirimHedefi(Guid.NewGuid(), Kanal.Tarayici, "http://push.ornek.invalid/x", "a", "b"), new BildirimMesaji("a", "b", "/"), default);
        Assert.Equal(GonderimDurumu.KaliciHata, sonuc.Durum);
    }
}
