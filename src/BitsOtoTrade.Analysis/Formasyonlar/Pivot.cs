using BitsOtoTrade.Domain.Piyasa;

namespace BitsOtoTrade.Analysis.Formasyonlar;

public enum PivotTuru
{
    Tepe,
    Dip,
}

public sealed record Pivot(int Indeks, PivotTuru Tur, decimal Fiyat);

/// <summary>
/// Dönüm noktası: en yüksek değeri solundaki ve sağındaki k mumdan yüksek mum (tepe), en düşüğü düşük mum (dip).
/// Eşit değerlerde düzlüğün ilk mumu sayılır (sol taraf kesin büyük, sağ taraf büyük ya da eşit).
/// Pivot ancak sağındaki k mum kapanınca kesinleşir; bu yüzden <c>sonIndeks</c> verilirse yalnız
/// <c>indeks + k ≤ sonIndeks</c> olanlar döner (geleceğe bakılmaz).
/// </summary>
public static class PivotBulucu
{
    /// <summary>k: 5 dakika ve 1 saatte 3, günlükte 5.</summary>
    public static int VarsayilanK(ZamanDilimi dilim) => dilim == ZamanDilimi.BirGun ? 5 : 3;

    public static IReadOnlyList<Pivot> Bul(IReadOnlyList<Mum> mumlar, int k, int? sonIndeks = null)
    {
        ArgumentNullException.ThrowIfNull(mumlar);
        ArgumentOutOfRangeException.ThrowIfLessThan(k, 1);
        var son = Math.Min(sonIndeks ?? mumlar.Count - 1, mumlar.Count - 1);
        var liste = new List<Pivot>();
        for (var i = k; i + k <= son; i++)
        {
            if (TepeMi(mumlar, i, k)) liste.Add(new Pivot(i, PivotTuru.Tepe, mumlar[i].EnYuksek));
            if (DipMi(mumlar, i, k)) liste.Add(new Pivot(i, PivotTuru.Dip, mumlar[i].EnDusuk));
        }
        return liste;
    }

    private static bool TepeMi(IReadOnlyList<Mum> m, int i, int k)
    {
        for (var j = 1; j <= k; j++)
            if (m[i - j].EnYuksek >= m[i].EnYuksek || m[i + j].EnYuksek > m[i].EnYuksek) return false;
        return true;
    }

    private static bool DipMi(IReadOnlyList<Mum> m, int i, int k)
    {
        for (var j = 1; j <= k; j++)
            if (m[i - j].EnDusuk <= m[i].EnDusuk || m[i + j].EnDusuk < m[i].EnDusuk) return false;
        return true;
    }
}
