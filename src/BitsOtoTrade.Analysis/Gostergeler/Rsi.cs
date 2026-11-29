namespace BitsOtoTrade.Analysis.Gostergeler;

/// <summary>
/// Göreli güç endeksi, Wilder yöntemi. İlk ortalama kazanç/kayıp ilk n değişimin basit ortalaması
/// (indeks n); sonra ort = (önceki × (n−1) + yeni) / n. Kayıp sıfırsa RSI 100; hiç hareket yoksa 50.
/// </summary>
public static class Rsi
{
    public static decimal?[] Hesapla(IReadOnlyList<decimal> kapanislar, int periyot = 14)
    {
        ArgumentNullException.ThrowIfNull(kapanislar);
        ArgumentOutOfRangeException.ThrowIfLessThan(periyot, 1);
        var sonuc = new decimal?[kapanislar.Count];
        if (kapanislar.Count <= periyot) return sonuc;

        decimal kazanc = 0, kayip = 0;
        for (var i = 1; i <= periyot; i++)
        {
            var fark = kapanislar[i] - kapanislar[i - 1];
            if (fark > 0) kazanc += fark; else kayip -= fark;
        }
        kazanc /= periyot;
        kayip /= periyot;
        sonuc[periyot] = Deger(kazanc, kayip);

        for (var i = periyot + 1; i < kapanislar.Count; i++)
        {
            var fark = kapanislar[i] - kapanislar[i - 1];
            kazanc = (kazanc * (periyot - 1) + Math.Max(fark, 0)) / periyot;
            kayip = (kayip * (periyot - 1) + Math.Max(-fark, 0)) / periyot;
            sonuc[i] = Deger(kazanc, kayip);
        }
        return sonuc;
    }

    private static decimal Deger(decimal ortKazanc, decimal ortKayip)
    {
        if (ortKayip == 0) return ortKazanc == 0 ? 50m : 100m;
        return 100m - 100m / (1 + ortKazanc / ortKayip);
    }
}
