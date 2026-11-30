using System.Security.Cryptography;

namespace BitsOtoTrade.Application.Guvenlik;

/// <summary>
/// Zaman tabanlı tek kullanımlık kod (RFC 6238, HMAC-SHA1, 30 sn, 6 hane): iki adımlı doğrulama (G-17).
/// Doğrulamada saat kayması için bir önceki ve bir sonraki adım da kabul edilir.
/// </summary>
public static class Totp
{
    public const int Adim = 30;
    public const int Hane = 6;
    private const string Base32 = "ABCDEFGHIJKLMNOPQRSTUVWXYZ234567";

    public static byte[] YeniAnahtar() => RandomNumberGenerator.GetBytes(20);

    public static string Kod(byte[] anahtar, DateTimeOffset an, int hane = Hane, int adim = Adim)
    {
        var sayac = an.ToUnixTimeSeconds() / adim;
        Span<byte> mesaj = stackalloc byte[8];
        for (var i = 7; i >= 0; i--) { mesaj[i] = (byte)(sayac & 0xFF); sayac >>= 8; }
        var ozet = HMACSHA1.HashData(anahtar, mesaj);
        var kaydir = ozet[^1] & 0x0F;
        var ikili = ((ozet[kaydir] & 0x7F) << 24) | (ozet[kaydir + 1] << 16) | (ozet[kaydir + 2] << 8) | ozet[kaydir + 3];
        var mod = (int)Math.Pow(10, hane);
        return (ikili % mod).ToString().PadLeft(hane, '0');
    }

    /// <summary>Kod geçerli mi (±1 adım). Karşılaştırma sabit sürelidir (zamanlama saldırısına karşı).</summary>
    public static bool Dogrula(byte[] anahtar, string? kod, DateTimeOffset an) => EslesenAdim(anahtar, kod, an) is not null;

    /// <summary>
    /// Kodun eşleştiği zaman adımı (±1 adım); eşleşmezse null. Aynı kodun tekrar kullanılmasını engellemek için çağıran,
    /// kabul ettiği son adımı saklar ve aynı ya da daha eski adımı reddeder (RFC 6238 §5.2).
    /// </summary>
    public static long? EslesenAdim(byte[] anahtar, string? kod, DateTimeOffset an)
    {
        if (kod is null || kod.Length != Hane || !kod.All(char.IsAsciiDigit)) return null;
        long? adim = null;
        foreach (var kayma in new[] { -Adim, 0, Adim })
        {
            var t = an.AddSeconds(kayma);
            if (CryptographicOperations.FixedTimeEquals(System.Text.Encoding.ASCII.GetBytes(Kod(anahtar, t)), System.Text.Encoding.ASCII.GetBytes(kod)))
                adim ??= t.ToUnixTimeSeconds() / Adim;
        }
        return adim;
    }

    /// <summary>Doğrulayıcı uygulamalarına (Google Authenticator vb.) eklenecek adres.</summary>
    public static string KurulumAdresi(byte[] anahtar, string hesap, string yayinci = "BitsOtoTrade") =>
        $"otpauth://totp/{Uri.EscapeDataString(yayinci)}:{Uri.EscapeDataString(hesap)}?secret={Base32Kodla(anahtar)}&issuer={Uri.EscapeDataString(yayinci)}&digits={Hane}&period={Adim}";

    public static string Base32Kodla(byte[] veri)
    {
        var sb = new System.Text.StringBuilder((veri.Length * 8 + 4) / 5);
        int tampon = 0, bit = 0;
        foreach (var b in veri)
        {
            tampon = (tampon << 8) | b;
            bit += 8;
            while (bit >= 5) { sb.Append(Base32[(tampon >> (bit - 5)) & 31]); bit -= 5; }
        }
        if (bit > 0) sb.Append(Base32[(tampon << (5 - bit)) & 31]);
        return sb.ToString();
    }
}
