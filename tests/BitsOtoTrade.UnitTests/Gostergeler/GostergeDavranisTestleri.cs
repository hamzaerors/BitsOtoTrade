using BitsOtoTrade.Analysis.Gostergeler;
using BitsOtoTrade.Domain.Piyasa;

namespace BitsOtoTrade.UnitTests.Gostergeler;

/// <summary>Sınır durumları ve ısınma: referans serinin göstermediği davranışlar.</summary>
public sealed class GostergeDavranisTestleri
{
    private static readonly DateTimeOffset An = new(2026, 1, 1, 7, 0, 0, TimeSpan.Zero);

    [Fact]
    public void Sabit_seride_ema_sabit_macd_sifir()
    {
        var sabit = Enumerable.Repeat(42.5m, 60).ToList();
        Assert.All(Ema.Hesapla(sabit, 20).Skip(19), d => Assert.Equal(42.5m, d));
        var macd = Macd.Hesapla(sabit);
        Assert.Equal(0m, macd.Histogram[^1]);
        Assert.Equal(50m, Rsi.Hesapla(sabit)[^1]); // hiç hareket yok
    }

    [Fact]
    public void Surekli_yukseliste_rsi_100_surekli_duseste_0()
    {
        var yukselen = Enumerable.Range(1, 30).Select(i => (decimal)i).ToList();
        Assert.Equal(100m, Rsi.Hesapla(yukselen)[^1]);
        Assert.Equal(0m, Rsi.Hesapla(yukselen.AsEnumerable().Reverse().ToList())[^1]);
    }

    [Fact]
    public void Yetersiz_veride_deger_yok()
    {
        var kisa = Enumerable.Range(1, 10).Select(i => (decimal)i).ToList();
        Assert.All(Ema.Hesapla(kisa, 50), d => Assert.Null(d));
        Assert.All(Rsi.Hesapla(kisa), d => Assert.Null(d));
        Assert.All(Macd.Hesapla(kisa).Histogram, d => Assert.Null(d));
        Assert.Empty(Ema.Hesapla([], 5));
    }

    [Fact]
    public void Degerin_basladigi_indeksler()
    {
        var seri = Enumerable.Range(1, 80).Select(i => 100m + i % 7).ToList();
        Assert.Equal(49, Array.FindIndex(Ema.Hesapla(seri, 50), d => d.HasValue));
        Assert.Equal(14, Array.FindIndex(Rsi.Hesapla(seri), d => d.HasValue));
        var macd = Macd.Hesapla(seri);
        Assert.Equal(25, Array.FindIndex(macd.Macd, d => d.HasValue));
        Assert.Equal(33, Array.FindIndex(macd.Histogram, d => d.HasValue));
    }

    [Fact]
    public void Isinma_esikleri()
    {
        Assert.Equal((200, 50, 60, 15, 21), (Isinma.Ema(200), Isinma.Rsi14, Isinma.Macd, Isinma.Atr14, Isinma.HacimOrtalamasi20));
        var seri = Enumerable.Range(1, 80).Select(i => 100m + i % 7).ToList();
        var rsi = Rsi.Hesapla(seri);
        Assert.False(Isinma.Isindi(rsi, 14, Isinma.Rsi14)); // değer var ama ısınmadı
        Assert.True(Isinma.Isindi(rsi, 49, Isinma.Rsi14));
        Assert.False(Isinma.Isindi(rsi, 80, Isinma.Rsi14)); // seri dışı
    }

    [Fact]
    public void Gercek_aralik_bosluklu_mumda_onceki_kapanisi_kullanir()
    {
        var s = new Sembol("TEST");
        var mum = new Mum(s, ZamanDilimi.BirGun, An, 110m, 112m, 109m, 111m, 1); // önceki kapanış 100: yukarı boşluk
        Assert.Equal(12m, Atr.GercekAralik(mum, 100m));
        Assert.Equal(3m, Atr.GercekAralik(mum, 110m));
    }

    [Fact]
    public void Hacimli_mum_onceki_20_mumun_ortalamasina_gore()
    {
        var hacimler = Enumerable.Repeat(1000L, 20).Append(1500L).Append(1499L).ToList();
        Assert.True(HacimOrtalamasi.HacimliMi(hacimler, 20));   // 1500 ≥ 1,5 × 1000
        Assert.False(HacimOrtalamasi.HacimliMi(hacimler, 21));  // ortalama artık 1025; 1499 < 1537,5
        Assert.False(HacimOrtalamasi.HacimliMi(hacimler, 19));  // önceki 20 mum yok
    }

    [Fact]
    public void Gecersiz_parametreler()
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => Ema.Hesapla([1m], 0));
        Assert.Throws<ArgumentException>(() => Macd.Hesapla([1m], 26, 12));
    }
}
