using System.Security.Cryptography;

namespace BitsOtoTrade.Application.Bildirim;

/// <summary>
/// Tarayıcı (Web Push) aboneliğinin anahtarlarını doğrular: <c>p256dh</c> 65 baytlık sıkıştırılmamış, eğri üzerinde geçerli bir
/// P-256 açık anahtarı; <c>auth</c> 16 bayt (RFC 8291). Geçersiz abonelik kaydedilmez; gönderimde de kalıcı hata sayılır.
/// </summary>
public static class AbonelikDogrulama
{
    public static bool GecerliMi(string? p256dh, string? auth, out string? hata)
    {
        hata = null;
        if (Coz(p256dh) is not { Length: 65 } acik || acik[0] != 0x04) { hata = "p256dh 65 baytlık P-256 açık anahtarı olmalı."; return false; }
        if (Coz(auth) is not { Length: 16 }) { hata = "auth 16 bayt olmalı."; return false; }
        try
        {
            using var _ = ECDiffieHellman.Create(new ECParameters
            {
                Curve = ECCurve.NamedCurves.nistP256,
                Q = new ECPoint { X = acik[1..33], Y = acik[33..65] },
            });
            return true;
        }
        catch (CryptographicException)
        {
            hata = "p256dh eğri üzerinde geçerli bir nokta değil.";
            return false;
        }
    }

    /// <summary>base64url (dolgusuz) çözer; geçersizse null.</summary>
    public static byte[]? Coz(string? metin)
    {
        if (string.IsNullOrEmpty(metin) || metin.Length > 200) return null;
        var s = metin.Replace('-', '+').Replace('_', '/');
        try { return Convert.FromBase64String(s.PadRight(s.Length + (4 - s.Length % 4) % 4, '=')); }
        catch (FormatException) { return null; }
    }
}
