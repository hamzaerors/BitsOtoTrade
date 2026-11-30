using System.Security.Cryptography;
using System.Text;
using System.Text.Json;

namespace BitsOtoTrade.Adapters.Notifications.Tarayici;

/// <summary>
/// VAPID (RFC 8292): push servisine gönderenin kimliğini kanıtlayan ES256 imzalı JWT. Özel anahtar yalnız arka plan
/// servisinde (user-secrets / ortam değişkeni) durur; açık anahtar tarayıcı aboneliğinde kullanılır.
/// </summary>
public sealed class Vapid(ECDsa ozelAnahtar, string iletisim)
{
    public static Vapid Yukle(string ozelAnahtarBase64Url, string iletisim)
    {
        var d = Base64Url.Coz(ozelAnahtarBase64Url);
        var ec = ECDsa.Create(new ECParameters { Curve = ECCurve.NamedCurves.nistP256, D = d });
        return new Vapid(ec, iletisim);
    }

    /// <summary>Yeni anahtar çifti (base64url): özel anahtar user-secrets'a, açık anahtar API ayarına.</summary>
    public static (string Ozel, string Acik) AnahtarUret()
    {
        using var ec = ECDsa.Create(ECCurve.NamedCurves.nistP256);
        var p = ec.ExportParameters(true);
        return (Base64Url.Kodla(p.D!), Base64Url.Kodla(WebPushSifreleme.Birlestir([0x04], p.Q.X!, p.Q.Y!)));
    }

    public string AcikAnahtar
    {
        get
        {
            var p = ozelAnahtar.ExportParameters(false);
            return Base64Url.Kodla(WebPushSifreleme.Birlestir([0x04], p.Q.X!, p.Q.Y!));
        }
    }

    /// <summary>Authorization başlığı: "vapid t=&lt;jwt&gt;, k=&lt;açık anahtar&gt;". aud, push servisinin kökenidir; süre en çok 24 saat.</summary>
    public string Baslik(Uri pushAdresi, DateTimeOffset simdi)
    {
        var baslik = Base64Url.Kodla(Encoding.UTF8.GetBytes("""{"typ":"JWT","alg":"ES256"}"""));
        var iddialar = Base64Url.Kodla(JsonSerializer.SerializeToUtf8Bytes(new Dictionary<string, object>
        {
            ["aud"] = pushAdresi.GetLeftPart(UriPartial.Authority),
            ["exp"] = simdi.AddHours(12).ToUnixTimeSeconds(),
            ["sub"] = iletisim,
        }));
        var imzalanan = Encoding.ASCII.GetBytes($"{baslik}.{iddialar}");
        var imza = Base64Url.Kodla(ozelAnahtar.SignData(imzalanan, HashAlgorithmName.SHA256, DSASignatureFormat.IeeeP1363FixedFieldConcatenation));
        return $"vapid t={baslik}.{iddialar}.{imza}, k={AcikAnahtar}";
    }
}
