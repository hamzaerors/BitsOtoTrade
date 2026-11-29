using BitsOtoTrade.Domain.Piyasa;

namespace BitsOtoTrade.UnitTests.Domain;

public sealed class PayVeMumTestleri
{
    private static readonly Sembol Thyao = new("THYAO");
    private static readonly DateTimeOffset An = new(2026, 11, 30, 7, 0, 0, TimeSpan.Zero);

    [Theory]
    [InlineData("thyao", "THYAO")]
    [InlineData(" GARAN ", "GARAN")]
    [InlineData("A1CAP", "A1CAP")]
    public void Sembol_buyuk_harfe_cevrilir(string girdi, string beklenen) => Assert.Equal(beklenen, new Sembol(girdi).Kod);

    [Theory]
    [InlineData("")]
    [InlineData("AB")]
    [InlineData("1ABC")]
    [InlineData("THYAO.E")]
    [InlineData("ABCDEFG")]
    public void Gecersiz_sembol_reddedilir(string girdi) => Assert.Throws<ArgumentException>(() => new Sembol(girdi));

    [Theory]
    [InlineData(Pazar.YildizPazar, true)]
    [InlineData(Pazar.AnaPazar, true)]
    [InlineData(Pazar.AltPazar, false)]
    [InlineData(Pazar.YakinIzlemePazari, false)]
    [InlineData(Pazar.PiyasaOncesiIslemPlatformu, false)]
    public void Otomatik_alim_yalniz_yildiz_ve_ana_pazarda(Pazar pazar, bool beklenen) // K-024
        => Assert.Equal(beklenen, new Pay(Thyao, pazar).OtomatikAlimaUygun);

    [Fact]
    public void Tedbirli_pay_otomatik_alima_uygun_degil()
    {
        var pay = new Pay(Thyao, Pazar.YildizPazar, PayTedbiri.BrutTakas | PayTedbiri.KrediliIslemYasagi);
        Assert.True(pay.TedbirliMi);
        Assert.False(pay.OtomatikAlimaUygun);
    }

    [Fact]
    public void Pazar_islem_esaslari()
    {
        Assert.True(PazarKurallari.SurekliIslem(Pazar.AltPazar));
        Assert.False(PazarKurallari.SurekliIslem(Pazar.YakinIzlemePazari));
        Assert.True(PazarKurallari.BrutTakas(Pazar.AltPazar));
        Assert.False(PazarKurallari.BrutTakas(Pazar.AnaPazar));
    }

    [Fact]
    public void Mum_olculeri()
    {
        // Çekiç benzeri: açılış 100, kapanış 101, en düşük 96, en yüksek 101,2.
        var mum = new Mum(Thyao, ZamanDilimi.BesDakika, An, 100m, 101.2m, 96m, 101m, 1500);
        Assert.Equal(1m, mum.Govde);
        Assert.Equal(5.2m, mum.Aralik);
        Assert.Equal(4m, mum.AltFitil);
        Assert.Equal(0.2m, mum.UstFitil);
        Assert.True(mum.YukselenMi);
        Assert.True(mum.Duzeltilmis);
    }

    [Fact]
    public void Tutarsiz_mum_reddedilir()
    {
        Assert.Throws<ArgumentException>(() => new Mum(Thyao, ZamanDilimi.BesDakika, An, 100m, 99m, 98m, 99.5m, 10));
        Assert.Throws<ArgumentException>(() => new Mum(Thyao, ZamanDilimi.BesDakika, An, 100m, 101m, 100.5m, 100.8m, 10));
        Assert.Throws<ArgumentOutOfRangeException>(() => new Mum(Thyao, ZamanDilimi.BesDakika, An, 1m, 1m, 0m, 1m, 10));
        Assert.Throws<ArgumentOutOfRangeException>(() => new Mum(Thyao, ZamanDilimi.BesDakika, An, 1m, 1m, 1m, 1m, -1));
    }

    [Fact]
    public void Mum_baslangici_utc_saklanir()
    {
        var yerel = new DateTimeOffset(2026, 11, 30, 10, 0, 0, TimeSpan.FromHours(3));
        var mum = new Mum(Thyao, ZamanDilimi.BesDakika, yerel, 1m, 1m, 1m, 1m, 0);
        Assert.Equal(TimeSpan.Zero, mum.Baslangic.Offset);
        Assert.Equal(7, mum.Baslangic.Hour);
    }

    [Fact]
    public void Zaman_dilimleri()
    {
        Assert.Equal(TimeSpan.FromMinutes(5), ZamanDilimi.BesDakika.GunIciSure());
        Assert.Equal(TimeSpan.FromHours(1), ZamanDilimi.BirSaat.GunIciSure());
        Assert.Throws<InvalidOperationException>(() => ZamanDilimi.BirGun.GunIciSure());
        Assert.Equal(ZamanDilimi.BirSaat, ZamanDilimi.BesDakika.UstDilim());
        Assert.Equal(ZamanDilimi.BirGun, ZamanDilimi.BirSaat.UstDilim());
        Assert.Null(ZamanDilimi.BirGun.UstDilim());
    }
}
