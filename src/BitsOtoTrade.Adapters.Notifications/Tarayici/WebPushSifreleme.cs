using System.Buffers.Binary;
using System.Security.Cryptography;
using System.Text;

namespace BitsOtoTrade.Adapters.Notifications.Tarayici;

/// <summary>
/// Web Push mesaj şifrelemesi (RFC 8291, "aes128gcm" içerik kodlaması, RFC 8188). Bildirim içeriği yalnız
/// tarayıcının (abonelik anahtarları) çözebileceği biçimde şifrelenir; push servisi içeriği göremez.
/// </summary>
public static class WebPushSifreleme
{
    private const int KayitBoyutu = 4096;

    /// <param name="aboneAcik">Tarayıcının P-256 açık anahtarı (65 bayt, sıkıştırılmamış; abonelikteki "p256dh").</param>
    /// <param name="aboneKimlik">Abonelikteki "auth" (16 bayt).</param>
    /// <param name="sunucuAnahtari">Bu mesaj için üretilen geçici ECDH anahtarı (test için verilebilir).</param>
    /// <param name="tuz">16 bayt rastgele tuz (test için verilebilir).</param>
    public static byte[] Sifrele(byte[] icerik, byte[] aboneAcik, byte[] aboneKimlik, ECDiffieHellman? sunucuAnahtari = null, byte[]? tuz = null)
    {
        ArgumentNullException.ThrowIfNull(icerik);
        if (aboneAcik.Length != 65 || aboneAcik[0] != 0x04) throw new ArgumentException("Abone açık anahtarı 65 bayt sıkıştırılmamış P-256 olmalı.", nameof(aboneAcik));
        if (aboneKimlik.Length != 16) throw new ArgumentException("Abone kimlik sırrı 16 bayt olmalı.", nameof(aboneKimlik));
        if (icerik.Length > KayitBoyutu - 17 - 86) throw new ArgumentException("Bildirim içeriği tek kayda sığmalı.", nameof(icerik));

        using var geciciAnahtar = sunucuAnahtari is null ? ECDiffieHellman.Create(ECCurve.NamedCurves.nistP256) : null;
        var sunucu = sunucuAnahtari ?? geciciAnahtar!;
        tuz ??= RandomNumberGenerator.GetBytes(16);
        var sunucuAcik = AcikAnahtar(sunucu);

        using var abone = ECDiffieHellman.Create(new ECParameters
        {
            Curve = ECCurve.NamedCurves.nistP256,
            Q = new ECPoint { X = aboneAcik[1..33], Y = aboneAcik[33..65] },
        });
        var ortakSir = sunucu.DeriveRawSecretAgreement(abone.PublicKey);

        // RFC 8291 §3.4: IKM, abone kimlik sırrıyla ve iki açık anahtarla bağlanır.
        var anahtarBilgisi = Birlestir(Encoding.ASCII.GetBytes("WebPush: info\0"), aboneAcik, sunucuAcik);
        var ikm = HKDF.DeriveKey(HashAlgorithmName.SHA256, ortakSir, 32, aboneKimlik, anahtarBilgisi);
        var cek = HKDF.DeriveKey(HashAlgorithmName.SHA256, ikm, 16, tuz, Encoding.ASCII.GetBytes("Content-Encoding: aes128gcm\0"));
        var nonce = HKDF.DeriveKey(HashAlgorithmName.SHA256, ikm, 12, tuz, Encoding.ASCII.GetBytes("Content-Encoding: nonce\0"));

        // Tek kayıt: içerik + 0x02 (son kayıt ayıracı), AES-128-GCM.
        var duz = Birlestir(icerik, [0x02]);
        var sifreli = new byte[duz.Length];
        var etiket = new byte[16];
        using (var aes = new AesGcm(cek, 16)) aes.Encrypt(nonce, duz, sifreli, etiket);

        var baslik = new byte[16 + 4 + 1 + sunucuAcik.Length];
        tuz.CopyTo(baslik, 0);
        BinaryPrimitives.WriteUInt32BigEndian(baslik.AsSpan(16), KayitBoyutu);
        baslik[20] = (byte)sunucuAcik.Length;
        sunucuAcik.CopyTo(baslik, 21);
        return Birlestir(baslik, sifreli, etiket);
    }

    /// <summary>P-256 açık anahtarı sıkıştırılmamış biçimde (0x04 || X || Y).</summary>
    public static byte[] AcikAnahtar(ECDiffieHellman anahtar)
    {
        var p = anahtar.ExportParameters(false);
        return Birlestir([0x04], p.Q.X!, p.Q.Y!);
    }

    internal static byte[] Birlestir(params byte[][] parcalar)
    {
        var sonuc = new byte[parcalar.Sum(p => p.Length)];
        var i = 0;
        foreach (var p in parcalar) { p.CopyTo(sonuc, i); i += p.Length; }
        return sonuc;
    }
}

/// <summary>base64url (RFC 4648 §5), dolgusuz.</summary>
public static class Base64Url
{
    public static string Kodla(byte[] veri) => Convert.ToBase64String(veri).TrimEnd('=').Replace('+', '-').Replace('/', '_');

    public static byte[] Coz(string metin)
    {
        var s = metin.Replace('-', '+').Replace('_', '/');
        return Convert.FromBase64String(s.PadRight(s.Length + (4 - s.Length % 4) % 4, '='));
    }
}
