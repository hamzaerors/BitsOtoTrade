using BitsOtoTrade.Domain.Piyasa;

namespace BitsOtoTrade.UnitTests.Domain;

public sealed class FiyatLimitiTestleri
{
    [Fact]
    public void Prosedur_ornegi_bir_lira_yuzde_on()
    {
        // Pay Piyasası Prosedürü: baz 1,00 TL, marj %10 → 0,90 ve 1,10.
        var limit = FiyatLimiti.Hesapla(1.00m, Pazar.AltPazar);
        Assert.Equal(new FiyatLimiti(0.90m, 1.10m), limit);
    }

    [Theory]
    [InlineData(Pazar.YildizPazar, "80.00", "120.00")]
    [InlineData(Pazar.AnaPazar, "85.00", "115.00")]
    [InlineData(Pazar.AltPazar, "90.00", "110.00")]
    [InlineData(Pazar.YakinIzlemePazari, "90.00", "110.00")]
    [InlineData(Pazar.PiyasaOncesiIslemPlatformu, "90.00", "110.00")]
    public void Pazara_gore_marj(Pazar pazar, string taban, string tavan)
    {
        var limit = FiyatLimiti.Hesapla(100.00m, pazar);
        Assert.Equal(decimal.Parse(taban, Kultur), limit.Taban);
        Assert.Equal(decimal.Parse(tavan, Kultur), limit.Tavan);
    }

    [Fact]
    public void Yuvarlama_iceri_dogru()
    {
        // Baz 23,46, Yıldız %20: ham tavan 28,152 → aşağı adıma 28,14; ham taban 18,768 → yukarı adıma 18,77.
        var limit = FiyatLimiti.Hesapla(23.46m, Pazar.YildizPazar);
        Assert.Equal(28.14m, limit.Tavan);
        Assert.Equal(18.77m, limit.Taban);
        Assert.True(limit.Tavan <= 23.46m * 1.20m);
        Assert.True(limit.Taban >= 23.46m * 0.80m);
    }

    [Fact]
    public void Limitler_gecerli_fiyat_adiminda()
    {
        foreach (var baz in new[] { 0.37m, 4.21m, 19.99m, 47.30m, 99.95m, 248.70m, 731.50m, 2487.00m })
        foreach (var pazar in Enum.GetValues<Pazar>())
        {
            var limit = FiyatLimiti.Hesapla(baz, pazar);
            Assert.True(FiyatAdimi.GecerliMi(limit.Tavan), $"{baz} {pazar} tavan {limit.Tavan}");
            Assert.True(FiyatAdimi.GecerliMi(limit.Taban), $"{baz} {pazar} taban {limit.Taban}");
            Assert.True(limit.Taban < baz && baz < limit.Tavan);
        }
    }

    [Fact]
    public void Tavana_uzaklik()
    {
        var limit = new FiyatLimiti(90m, 110m);
        Assert.Equal(0.10m, limit.TavanaUzaklik(100m));
        Assert.True(limit.TavanaUzaklik(109.00m) < 0.01m); // %1'den yakın: otomatik alım yok
        Assert.True(limit.IcindeMi(110m));
        Assert.False(limit.IcindeMi(110.01m));
    }

    private static readonly System.Globalization.CultureInfo Kultur = System.Globalization.CultureInfo.InvariantCulture;
}
