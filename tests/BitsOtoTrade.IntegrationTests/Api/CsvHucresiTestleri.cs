using BitsOtoTrade.Api.Uclar;

namespace BitsOtoTrade.IntegrationTests.Api;

public sealed class CsvHucresiTestleri
{
    [Theory]
    [InlineData("AL uyarısı", "AL uyarısı")]
    [InlineData("=HYPERLINK(\"x\")", "\"'=HYPERLINK(\"\"x\"\")\"")]   // formül çalışmaz, tırnaklar kaçar
    [InlineData("+1", "'+1")]
    [InlineData("-5", "'-5")]
    [InlineData("@SUM(A1)", "'@SUM(A1)")]
    [InlineData("a;b", "\"a;b\"")]
    [InlineData("a\nb", "\"a\nb\"")]
    [InlineData(null, "")]
    public void Hucre_formul_ve_ayirici_korumasi(string? girdi, string beklenen) =>
        Assert.Equal(beklenen, DemoUclari.Csv(girdi));
}
