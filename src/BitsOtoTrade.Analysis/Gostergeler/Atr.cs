using BitsOtoTrade.Domain.Piyasa;

namespace BitsOtoTrade.Analysis.Gostergeler;

/// <summary>
/// Ortalama gerçek aralık, Wilder yöntemi. Gerçek aralık = en büyüğü(yüksek − düşük, |yüksek − önceki kapanış|,
/// |düşük − önceki kapanış|). İlk ATR, indeks 1..n gerçek aralıklarının basit ortalaması (indeks n, yani n+1 mum);
/// sonra ATR = (önceki × (n−1) + gerçek aralık) / n. Stop mesafesi bununla hesaplanır (R-10).
/// </summary>
public static class Atr
{
    public static decimal?[] Hesapla(IReadOnlyList<Mum> mumlar, int periyot = 14)
    {
        ArgumentNullException.ThrowIfNull(mumlar);
        ArgumentOutOfRangeException.ThrowIfLessThan(periyot, 1);
        var sonuc = new decimal?[mumlar.Count];
        if (mumlar.Count <= periyot) return sonuc;

        decimal toplam = 0;
        for (var i = 1; i <= periyot; i++) toplam += GercekAralik(mumlar[i], mumlar[i - 1].Kapanis);
        var atr = toplam / periyot;
        sonuc[periyot] = atr;
        for (var i = periyot + 1; i < mumlar.Count; i++)
        {
            atr = (atr * (periyot - 1) + GercekAralik(mumlar[i], mumlar[i - 1].Kapanis)) / periyot;
            sonuc[i] = atr;
        }
        return sonuc;
    }

    public static decimal GercekAralik(Mum mum, decimal oncekiKapanis) =>
        Math.Max(mum.Aralik, Math.Max(Math.Abs(mum.EnYuksek - oncekiKapanis), Math.Abs(mum.EnDusuk - oncekiKapanis)));
}
