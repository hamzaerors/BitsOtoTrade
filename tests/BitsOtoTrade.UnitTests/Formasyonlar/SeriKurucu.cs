using BitsOtoTrade.Analysis.Formasyonlar;
using BitsOtoTrade.Domain.Piyasa;

namespace BitsOtoTrade.UnitTests.Formasyonlar;

/// <summary>Formasyon testleri için elle kurulan mum dizileri (5 dakikalık, ardışık).</summary>
internal sealed class SeriKurucu
{
    private static readonly Sembol Test = new("TEST");
    private static readonly DateTimeOffset Baslangic = new(2026, 11, 30, 7, 0, 0, TimeSpan.Zero);
    private readonly List<Mum> _mumlar = [];

    public decimal SonKapanis => _mumlar.Count == 0 ? 100m : _mumlar[^1].Kapanis;
    public int Sayi => _mumlar.Count;

    public SeriKurucu Mum(decimal acilis, decimal yuksek, decimal dusuk, decimal kapanis, long hacim = 1000)
    {
        _mumlar.Add(new Mum(Test, ZamanDilimi.BesDakika, Baslangic.AddMinutes(5 * _mumlar.Count), acilis, yuksek, dusuk, kapanis, hacim));
        return this;
    }

    /// <summary>Her mumda <paramref name="adim"/> kadar ilerleyen trend; aralık 1,0 (ATR ≈ 1).</summary>
    public SeriKurucu Trend(int adet, decimal adim, decimal baslangic = 100m)
    {
        var p = _mumlar.Count == 0 ? baslangic : SonKapanis;
        for (var i = 0; i < adet; i++)
        {
            var k = p + adim;
            Mum(p, Math.Max(p, k) + 0.2m, Math.Min(p, k) - 0.2m, k);
            p = k;
        }
        return this;
    }

    /// <summary>Yatay, küçük salınımlı mumlar.</summary>
    public SeriKurucu Yatay(int adet, decimal seviye, decimal genlik = 0.4m)
    {
        for (var i = 0; i < adet; i++)
        {
            var a = seviye + (i % 2 == 0 ? -genlik / 2 : genlik / 2);
            var k = seviye + (i % 2 == 0 ? genlik / 2 : -genlik / 2);
            Mum(a, Math.Max(a, k) + 0.3m, Math.Min(a, k) - 0.3m, k);
        }
        return this;
    }

    /// <summary>
    /// Kapanışı <paramref name="adet"/> mumda doğrusal olarak <paramref name="hedef"/>e götürür; her mumun fitili 0,15.
    /// Dönüş noktası, hedefe varan mumda pivot olur.
    /// </summary>
    public SeriKurucu Rota(int adet, decimal hedef, long hacim = 1000)
    {
        var p = SonKapanis;
        var adim = (hedef - p) / adet;
        for (var i = 1; i <= adet; i++)
        {
            var k = i == adet ? hedef : Math.Round(p + adim, 4);
            var a = SonKapanis;
            Mum(a, Math.Max(a, k) + 0.15m, Math.Min(a, k) - 0.15m, k, hacim);
            p = k;
        }
        return this;
    }

    public AnalizSerisi Seri(int? pivotK = null) => new([.. _mumlar], pivotK);
}
