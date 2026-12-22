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
    [InlineData(Pazar.YildizPazar, "90.00", "110.00")]   // fiilen uygulanan marj %10 (T30); prosedür Tablo-4: %20
    [InlineData(Pazar.AnaPazar, "90.00", "110.00")]      // Tablo-4: %15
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
        // Baz 23,46, %10: ham tavan 25,806 → aşağı adıma (0,02) 25,80; ham taban 21,114 → yukarı adıma 21,12.
        var limit = FiyatLimiti.Hesapla(23.46m, Pazar.YildizPazar);
        Assert.Equal(25.80m, limit.Tavan);
        Assert.Equal(21.12m, limit.Taban);
        Assert.True(limit.Tavan <= 23.46m * 1.10m);
        Assert.True(limit.Taban >= 23.46m * 0.90m);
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
    public void Yildiz_payda_yuzde_dokuz_bucuk_yukselen_fiyat_tavana_yakin()
    {
        // T30: marj %20 sanılırken 109,50 tavandan (120) uzak görünüyor ve otomatik alım yapılabiliyordu.
        Assert.True(FiyatLimiti.Hesapla(100m, Pazar.YildizPazar).TavanaYakinMi(109.50m));
        Assert.False(FiyatLimiti.Hesapla(100m, Pazar.YildizPazar).TavanaYakinMi(105m));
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
