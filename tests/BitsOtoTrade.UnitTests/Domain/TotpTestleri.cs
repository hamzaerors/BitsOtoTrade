using System.Text;
using BitsOtoTrade.Application.Guvenlik;

namespace BitsOtoTrade.UnitTests.Domain;

public sealed class TotpTestleri
{
    // RFC 6238 Ek B test değerleri (SHA1, anahtar "12345678901234567890", 8 hane).
    private static readonly byte[] RfcAnahtari = Encoding.ASCII.GetBytes("12345678901234567890");

    [Theory]
    [InlineData(59, "94287082")]
    [InlineData(1111111109, "07081804")]
    [InlineData(1111111111, "14050471")]
    [InlineData(1234567890, "89005924")]
    [InlineData(2000000000, "69279037")]
    [InlineData(20000000000, "65353130")]
    public void Rfc6238_test_degerleri(long saniye, string beklenen) =>
        Assert.Equal(beklenen, Totp.Kod(RfcAnahtari, DateTimeOffset.FromUnixTimeSeconds(saniye), hane: 8));

    [Fact]
    public void Bir_adim_kayma_kabul_iki_adim_kabul_edilmez()
    {
        var an = DateTimeOffset.FromUnixTimeSeconds(1_800_000_000);
        var kod = Totp.Kod(RfcAnahtari, an);
        Assert.True(Totp.Dogrula(RfcAnahtari, kod, an));
        Assert.True(Totp.Dogrula(RfcAnahtari, kod, an.AddSeconds(30)));
        Assert.True(Totp.Dogrula(RfcAnahtari, kod, an.AddSeconds(-30)));
        Assert.False(Totp.Dogrula(RfcAnahtari, kod, an.AddSeconds(90)));
        Assert.False(Totp.Dogrula(RfcAnahtari, null, an));
        Assert.False(Totp.Dogrula(RfcAnahtari, "12a456", an));
        Assert.False(Totp.Dogrula(RfcAnahtari, "1234567", an));
    }

    [Fact]
    public void Base32_ve_kurulum_adresi()
    {
        Assert.Equal("GEZDGNBVGY3TQOJQGEZDGNBVGY3TQOJQ", Totp.Base32Kodla(RfcAnahtari)); // RFC 4648 kodlaması
        var adres = Totp.KurulumAdresi(RfcAnahtari, "ben@ornek.invalid");
        Assert.StartsWith("otpauth://totp/BitsOtoTrade:ben%40ornek.invalid?", adres);
        Assert.Contains(Totp.Base32Kodla(RfcAnahtari), adres);
        Assert.Equal(20, Totp.YeniAnahtar().Length);
    }
}
