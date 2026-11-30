using BitsOtoTrade.Analysis.Formasyonlar;
using BitsOtoTrade.Domain.Piyasa;

namespace BitsOtoTrade.UnitTests.Formasyonlar;

public sealed class PivotTestleri
{
    private static IReadOnlyList<Mum> Yuksekler(params decimal[] y)
    {
        var k = new SeriKurucu();
        foreach (var v in y) k.Mum(v - 0.5m, v, v - 1m, v - 0.5m);
        return k.Seri().Mumlar;
    }

    [Fact]
    public void Tepe_ve_dip_bulunur()
    {
        var m = Yuksekler(10, 11, 12, 15, 12, 11, 10, 9, 8, 11, 12, 13);
        var p = PivotBulucu.Bul(m, 3);
        Assert.Contains(p, x => x.Indeks == 3 && x.Tur == PivotTuru.Tepe && x.Fiyat == 15m);
        Assert.Contains(p, x => x.Indeks == 8 && x.Tur == PivotTuru.Dip && x.Fiyat == 7m);
    }

    [Fact]
    public void Sagdaki_k_mum_kapanmadan_pivot_kesinlesmez()
    {
        var m = Yuksekler(10, 11, 12, 15, 12, 11, 10);
        Assert.Contains(PivotBulucu.Bul(m, 3), x => x.Indeks == 3);
        Assert.DoesNotContain(PivotBulucu.Bul(m, 3, sonIndeks: 5), x => x.Indeks == 3);
    }

    [Fact]
    public void Duzlukte_ilk_mum_sayilir()
    {
        var m = Yuksekler(10, 11, 12, 15, 15, 12, 11, 10);
        var tepeler = PivotBulucu.Bul(m, 3).Where(x => x.Tur == PivotTuru.Tepe).ToList();
        Assert.Equal(3, Assert.Single(tepeler).Indeks);
    }

    [Fact]
    public void Gunluk_k_5_gun_ici_k_3()
    {
        Assert.Equal(5, PivotBulucu.VarsayilanK(ZamanDilimi.BirGun));
        Assert.Equal(3, PivotBulucu.VarsayilanK(ZamanDilimi.BesDakika));
        Assert.Equal(3, PivotBulucu.VarsayilanK(ZamanDilimi.BirSaat));
    }
}
