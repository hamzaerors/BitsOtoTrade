using BitsOtoTrade.Domain.Piyasa;

namespace BitsOtoTrade.UnitTests.Domain;

public sealed class FiyatAdimiTestleri
{
    // Tablo-7'nin her seviyesinin alt ve üst ucu.
    [Theory]
    [InlineData("0.01", "0.01")]
    [InlineData("19.99", "0.01")]
    [InlineData("20.00", "0.02")]
    [InlineData("49.98", "0.02")]
    [InlineData("50.00", "0.05")]
    [InlineData("99.95", "0.05")]
    [InlineData("100.00", "0.10")]
    [InlineData("249.90", "0.10")]
    [InlineData("250.00", "0.25")]
    [InlineData("499.75", "0.25")]
    [InlineData("500.00", "0.50")]
    [InlineData("999.50", "0.50")]
    [InlineData("1000.00", "1.00")]
    [InlineData("2499.00", "1.00")]
    [InlineData("2500.00", "2.50")]
    [InlineData("10000.00", "2.50")]
    public void Her_seviyede_dogru_adim(string fiyat, string beklenen) =>
        Assert.Equal(decimal.Parse(beklenen, Kultur), FiyatAdimi.Bul(decimal.Parse(fiyat, Kultur)));

    [Fact]
    public void Sifir_ve_negatif_fiyat_reddedilir()
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => FiyatAdimi.Bul(0m));
        Assert.Throws<ArgumentOutOfRangeException>(() => FiyatAdimi.Bul(-1m));
    }

    [Theory]
    [InlineData("19.97", true)]
    [InlineData("20.01", false)] // 20,00'dan sonra adım 2 kuruş (prosedürdeki örnek)
    [InlineData("20.02", true)]
    [InlineData("50.03", false)]
    [InlineData("250.25", true)]
    [InlineData("250.10", false)]
    public void Gecerli_fiyat_kontrolu(string fiyat, bool beklenen) =>
        Assert.Equal(beklenen, FiyatAdimi.GecerliMi(decimal.Parse(fiyat, Kultur)));

    [Theory]
    [InlineData("20.03", YuvarlamaYonu.Asagi, "20.02")]
    [InlineData("20.03", YuvarlamaYonu.Yukari, "20.04")]
    [InlineData("49.99", YuvarlamaYonu.Yukari, "50.00")]
    [InlineData("100.07", YuvarlamaYonu.Asagi, "100.00")]
    [InlineData("100.07", YuvarlamaYonu.Yukari, "100.10")]
    [InlineData("2501.00", YuvarlamaYonu.Asagi, "2500.00")]
    [InlineData("15.00", YuvarlamaYonu.Asagi, "15.00")]
    public void Yuvarlama_gecerli_adima_tasir(string fiyat, YuvarlamaYonu yon, string beklenen)
    {
        var sonuc = FiyatAdimi.Yuvarla(decimal.Parse(fiyat, Kultur), yon);
        Assert.Equal(decimal.Parse(beklenen, Kultur), sonuc);
        Assert.True(FiyatAdimi.GecerliMi(sonuc));
    }

    private static readonly System.Globalization.CultureInfo Kultur = System.Globalization.CultureInfo.InvariantCulture;
}
