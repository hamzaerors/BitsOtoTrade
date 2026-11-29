using BitsOtoTrade.Domain.Piyasa;

namespace BitsOtoTrade.UnitTests.Mumlar;

public sealed class MumBirlestiriciTestleri
{
    private static readonly Sembol Thyao = new("THYAO");
    private static readonly DateTimeOffset An = new(2026, 11, 30, 7, 0, 0, TimeSpan.Zero);

    private static Mum M(int dakika, decimal a, decimal y, decimal d, decimal k, long h, bool duz = true) =>
        new(Thyao, ZamanDilimi.BesDakika, An.AddMinutes(dakika), a, y, d, k, h, duz);

    [Fact]
    public void Acilis_seansi_ilk_muma_katilir()
    {
        // 09:55 eşleşme fiyatı 98, 500 lot; ilk mum 100'den açılıp 99 en düşük gördü.
        var sonuc = MumBirlestirici.AcilisIslemiKat(M(0, 100m, 101m, 99m, 100.5m, 1000), new SeansIslemi(98m, 500));
        Assert.Equal(98m, sonuc.Acilis);
        Assert.Equal(98m, sonuc.EnDusuk);
        Assert.Equal(101m, sonuc.EnYuksek);
        Assert.Equal(100.5m, sonuc.Kapanis);
        Assert.Equal(1500, sonuc.Hacim);
    }

    [Fact]
    public void Kapanis_seansi_son_muma_katilir()
    {
        var sonuc = MumBirlestirici.KapanisIslemiKat(M(475, 100m, 101m, 99m, 100.5m, 1000), new SeansIslemi(102m, 3000));
        Assert.Equal(102m, sonuc.Kapanis);
        Assert.Equal(102m, sonuc.EnYuksek);
        Assert.Equal(100m, sonuc.Acilis);
        Assert.Equal(4000, sonuc.Hacim);
    }

    [Fact]
    public void Duzeltilmemis_parca_sonucu_duzeltilmemis_yapar()
    {
        var sonuc = MumBirlestirici.Birlestir([M(0, 1m, 1m, 1m, 1m, 1), M(5, 1m, 1m, 1m, 1m, 1, duz: false)], ZamanDilimi.BirSaat, An);
        Assert.False(sonuc.Duzeltilmis);
    }

    [Fact]
    public void Siralanmamis_ya_da_karisik_parcalar_reddedilir()
    {
        Assert.Throws<ArgumentException>(() => MumBirlestirici.Birlestir([M(5, 1m, 1m, 1m, 1m, 1), M(0, 1m, 1m, 1m, 1m, 1)], ZamanDilimi.BirSaat, An));
        var garan = new Mum(new Sembol("GARAN"), ZamanDilimi.BesDakika, An.AddMinutes(5), 1m, 1m, 1m, 1m, 1);
        Assert.Throws<ArgumentException>(() => MumBirlestirici.Birlestir([M(0, 1m, 1m, 1m, 1m, 1), garan], ZamanDilimi.BirSaat, An));
        Assert.Throws<ArgumentException>(() => MumBirlestirici.Birlestir([], ZamanDilimi.BirSaat, An));
    }

    [Fact]
    public void Gecersiz_seans_islemi_reddedilir() =>
        Assert.Throws<ArgumentOutOfRangeException>(() => MumBirlestirici.AcilisIslemiKat(M(0, 1m, 1m, 1m, 1m, 1), new SeansIslemi(0m, 1)));
}
