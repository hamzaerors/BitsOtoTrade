using BitsOtoTrade.Domain.Piyasa;

namespace BitsOtoTrade.UnitTests.Domain;

/// <summary>Pay Piyasası Prosedürü 5.1.11 ve 5.3.4 ile fiilen uygulanan marj ve devre kesici oranları (T30).</summary>
public sealed class PiyasaKurallariTestleri
{
    [Theory]
    [InlineData(Pazar.YildizPazar, "0.05")]
    [InlineData(Pazar.AnaPazar, "0.05")]
    [InlineData(Pazar.AltPazar, "0.05")]
    public void Devre_kesici_tetikleme_oranlari(Pazar pazar, string oran) =>
        Assert.Equal(decimal.Parse(oran, Kultur), PazarKurallari.DevreKesiciOrani(pazar));

    [Theory]
    [InlineData(Pazar.YakinIzlemePazari)]
    [InlineData(Pazar.PiyasaOncesiIslemPlatformu)]
    public void Tek_fiyatli_pazarda_devre_kesici_yok(Pazar pazar) => Assert.Null(PazarKurallari.DevreKesiciOrani(pazar));

    [Fact]
    public void Endeks_devre_kesici_ve_kapanis_marji() =>
        Assert.Equal((0.06m, 0.03m), (PazarKurallari.EndeksDevreKesiciDususu, PazarKurallari.KapanisSeansiMarji));

    [Fact]
    public void Kapanis_seansi_araligi_son_fiyatin_yuzde_ucu()
    {
        var gunluk = FiyatLimiti.Hesapla(100m, Pazar.YildizPazar); // 90–110
        var kapanis = gunluk.KapanisSeansiAraligi(105m);                // ham 101,85–108,15; adım 0,10 içeri
        Assert.Equal(new FiyatLimiti(101.90m, 108.10m), kapanis);
    }

    [Fact]
    public void Kapanis_seansi_araligi_gunluk_limiti_asmaz()
    {
        var gunluk = FiyatLimiti.Hesapla(100m, Pazar.AltPazar); // 90–110
        var kapanis = gunluk.KapanisSeansiAraligi(109m);         // ham üst 112,27 → tavan 110
        Assert.Equal(110m, kapanis.Tavan);
        // 109 × 0,97 = 105,73; 100–250 TL seviyesinde adım 0,10 olduğu için yukarı adıma 105,80.
        Assert.Equal(105.80m, kapanis.Taban);
    }

    [Fact]
    public void Tavana_yakinlik_esigi()
    {
        var limit = new FiyatLimiti(90m, 110m);
        Assert.True(limit.TavanaYakinMi(109.00m));  // %0,92
        Assert.False(limit.TavanaYakinMi(108.00m)); // %1,85
        Assert.True(limit.TavanaYakinMi(108.00m, esik: 0.02m));
    }

    [Theory]
    [InlineData(SiraDurumu.SurekliIslem, true)]
    [InlineData(SiraDurumu.DevreKesici, false)]
    [InlineData(SiraDurumu.Durduruldu, false)]
    [InlineData(SiraDurumu.TekFiyatSeansi, false)]
    [InlineData(SiraDurumu.Kapali, false)]
    [InlineData(SiraDurumu.Bilinmiyor, false)]
    public void Yeni_alim_yalniz_surekli_islemde(SiraDurumu durum, bool acik) // K-024, karar ilkesi 2
    {
        Assert.Equal(acik, durum.YeniAlimaAcik());
        Assert.Equal(acik, durum.EmirDolabilir());
    }

    private static readonly System.Globalization.CultureInfo Kultur = System.Globalization.CultureInfo.InvariantCulture;
}
