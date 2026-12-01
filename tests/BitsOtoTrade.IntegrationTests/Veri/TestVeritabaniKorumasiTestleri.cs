namespace BitsOtoTrade.IntegrationTests.Veri;

/// <summary>PRJ-0004 T15: entegrasyon testleri canlı veritabanında çalışmaz.</summary>
public sealed class TestVeritabaniKorumasiTestleri
{
    [Theory]
    [InlineData("Host=localhost;Database=bitsoto;Username=bitsoto_uygulama")]
    [InlineData("Host=localhost;Database=borsa;Username=bitsoto_uygulama")]
    [InlineData("Host=localhost;Username=bitsoto_uygulama")]
    public void Canli_ya_da_adsiz_veritabani_reddedilir(string baglanti)
    {
        var e = Assert.Throws<InvalidOperationException>(() => VeriTabaniOrtami.TestVeritabaniOlmali(baglanti, "BITSOTO_TEST_DB"));
        Assert.Contains("ayrı veritabanında", e.Message);
    }

    [Theory]
    [InlineData("Host=localhost;Database=bitsoto_test;Username=bitsoto_uygulama")]
    [InlineData("Host=localhost;Database=bitsoto_TEST_ci;Username=bitsoto_uygulama")]
    public void Test_veritabani_kabul_edilir(string baglanti) => VeriTabaniOrtami.TestVeritabaniOlmali(baglanti, "BITSOTO_TEST_DB");
}
