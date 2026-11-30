using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using BitsOtoTrade.Adapters.Notifications.Tarayici;

namespace BitsOtoTrade.UnitTests.Bildirim;

public sealed class WebPushTestleri
{
    // RFC 8291 §5 örneği: tüm anahtarlar, tuz ve beklenen şifreli gövde.
    private const string SunucuOzel = "yfWPiYE-n46HLnH0KqZOF1fJJU3MYrct3AELtAQ-oRw";
    private const string SunucuAcik = "BP4z9KsN6nGRTbVYI_c7VJSPQTBtkgcy27mlmlMoZIIgDll6e3vCYLocInmYWAmS6TlzAC8wEqKK6PBru3jl7A8";
    private const string AboneAcik = "BCVxsr7N_eNgVRqvHtD0zTZsEc6-VV-JvLexhqUzORcxaOzi6-AYWXvTBHm4bjyPjs7Vd8pZGH6SRpkNtoIAiw4";
    private const string AboneKimlik = "BTBZMqHH6r4Tts7J_aSIgg";
    private const string Tuz = "DGv6ra1nlYgDCS1FRnbzlw";
    private const string Beklenen =
        "DGv6ra1nlYgDCS1FRnbzlwAAEABBBP4z9KsN6nGRTbVYI_c7VJSPQTBtkgcy27mlmlMoZIIgDll6e3vCYLocInmYWAmS6TlzAC8wEqKK6PBru3jl7A_yl95bQpu6cVPTpK4Mqgkf1CXztLVBSt2Ks3oZwbuwXPXLWyouBWLVWGNWQexSgSxsj_Qulcy4a-fN";

    [Fact]
    public void Rfc8291_ornegiyle_birebir()
    {
        var acik = Base64Url.Coz(SunucuAcik);
        using var sunucu = ECDiffieHellman.Create(new ECParameters
        {
            Curve = ECCurve.NamedCurves.nistP256,
            D = Base64Url.Coz(SunucuOzel),
            Q = new ECPoint { X = acik[1..33], Y = acik[33..65] },
        });
        var govde = WebPushSifreleme.Sifrele(Encoding.UTF8.GetBytes("When I grow up, I want to be a watermelon"),
            Base64Url.Coz(AboneAcik), Base64Url.Coz(AboneKimlik), sunucu, Base64Url.Coz(Tuz));
        Assert.Equal(Beklenen, Base64Url.Kodla(govde));
    }

    [Fact]
    public void Her_mesaj_farkli_tuz_ve_anahtarla_sifrelenir()
    {
        var a = WebPushSifreleme.Sifrele([1, 2, 3], Base64Url.Coz(AboneAcik), Base64Url.Coz(AboneKimlik));
        var b = WebPushSifreleme.Sifrele([1, 2, 3], Base64Url.Coz(AboneAcik), Base64Url.Coz(AboneKimlik));
        Assert.NotEqual(a, b);
        Assert.Throws<ArgumentException>(() => WebPushSifreleme.Sifrele([1], [1, 2], Base64Url.Coz(AboneKimlik)));
    }

    [Fact]
    public void Vapid_basligi_imzali_ve_dogru_iddialarla()
    {
        var (ozel, acik) = Vapid.AnahtarUret();
        var v = Vapid.Yukle(ozel, "mailto:ben@ornek.invalid");
        Assert.Equal(acik, v.AcikAnahtar);
        var an = new DateTimeOffset(2026, 11, 30, 7, 0, 0, TimeSpan.Zero);
        var baslik = v.Baslik(new Uri("https://fcm.googleapis.com/fcm/send/abc"), an);

        Assert.StartsWith("vapid t=", baslik);
        var jwt = baslik["vapid t=".Length..baslik.IndexOf(',')];
        Assert.EndsWith($"k={acik}", baslik);
        var parca = jwt.Split('.');
        var iddia = JsonDocument.Parse(Base64Url.Coz(parca[1])).RootElement;
        Assert.Equal("https://fcm.googleapis.com", iddia.GetProperty("aud").GetString());
        Assert.Equal(an.AddHours(12).ToUnixTimeSeconds(), iddia.GetProperty("exp").GetInt64());

        var acikBayt = Base64Url.Coz(acik);
        using var dogrulayici = ECDsa.Create(new ECParameters { Curve = ECCurve.NamedCurves.nistP256, Q = new ECPoint { X = acikBayt[1..33], Y = acikBayt[33..65] } });
        Assert.True(dogrulayici.VerifyData(Encoding.ASCII.GetBytes($"{parca[0]}.{parca[1]}"), Base64Url.Coz(parca[2]), HashAlgorithmName.SHA256, DSASignatureFormat.IeeeP1363FixedFieldConcatenation));
    }
}
