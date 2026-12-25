using BitsOtoTrade.Domain.Piyasa;

namespace BitsOtoTrade.Analysis.Gostergeler;

/// <summary>ADX (trend gücü, 0–100) ve yön çizgileri: +DI &gt; −DI yukarı trend, tersi aşağı trend.</summary>
public sealed record AdxSonucu(decimal?[] Adx, decimal?[] ArtiDi, decimal?[] EksiDi);

/// <summary>
/// Ortalama yön endeksi, Wilder yöntemi (TA-Lib ile aynı başlangıç: ilk toplam n−1 mumdan). ADX yalnız trendin gücünü söyler, yönünü
/// değil; bu yüzden yön çizgileriyle birlikte kullanılır. DI ilk kez indeks n'de, ADX indeks 2n−1'de hesaplanır.
/// </summary>
public static class Adx
{
    public static AdxSonucu Hesapla(IReadOnlyList<Mum> mumlar, int periyot = 14)
    {
        ArgumentNullException.ThrowIfNull(mumlar);
        ArgumentOutOfRangeException.ThrowIfLessThan(periyot, 2);
        var (adx, arti, eksi) = (new decimal?[mumlar.Count], new decimal?[mumlar.Count], new decimal?[mumlar.Count]);
        decimal tr = 0, dmArti = 0, dmEksi = 0, dxToplam = 0, dx = 0;
        for (var i = 1; i < mumlar.Count; i++)
        {
            var (m, o) = (mumlar[i], mumlar[i - 1]);
            var (yukari, asagi) = (m.EnYuksek - o.EnYuksek, o.EnDusuk - m.EnDusuk);
            var a = yukari > 0 && yukari > asagi ? yukari : 0;
            var e = asagi > 0 && asagi > yukari ? asagi : 0;
            var g = Atr.GercekAralik(m, o.Kapanis);
            if (i < periyot)
            {
                (tr, dmArti, dmEksi) = (tr + g, dmArti + a, dmEksi + e);
                continue;
            }
            (tr, dmArti, dmEksi) = (tr - tr / periyot + g, dmArti - dmArti / periyot + a, dmEksi - dmEksi / periyot + e);
            var (dA, dE) = tr > 0 ? (100 * dmArti / tr, 100 * dmEksi / tr) : (0m, 0m);
            (arti[i], eksi[i]) = (dA, dE);
            if (dA + dE > 0) dx = 100 * Math.Abs(dA - dE) / (dA + dE);       // hareketsiz seride önceki değer korunur
            if (i < 2 * periyot) dxToplam += dx;
            if (i == 2 * periyot - 1) adx[i] = dxToplam / periyot;
            else if (i >= 2 * periyot) adx[i] = (adx[i - 1]!.Value * (periyot - 1) + dx) / periyot;
        }
        return new AdxSonucu(adx, arti, eksi);
    }
}
