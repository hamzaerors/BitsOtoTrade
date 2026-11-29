namespace BitsOtoTrade.Analysis.Gostergeler;

/// <summary>
/// Üssel hareketli ortalama. İlk değer ilk n değerin basit ortalamasıdır (indeks n−1); sonra
/// EMA = önceki + α × (değer − önceki), α = 2 / (n + 1). Önceki indeksler null.
/// </summary>
public static class Ema
{
    public static decimal?[] Hesapla(IReadOnlyList<decimal> degerler, int periyot)
    {
        ArgumentNullException.ThrowIfNull(degerler);
        ArgumentOutOfRangeException.ThrowIfLessThan(periyot, 1);
        var sonuc = new decimal?[degerler.Count];
        if (degerler.Count < periyot) return sonuc;

        var alfa = 2m / (periyot + 1);
        decimal toplam = 0;
        for (var i = 0; i < periyot; i++) toplam += degerler[i];
        var ema = toplam / periyot;
        sonuc[periyot - 1] = ema;
        for (var i = periyot; i < degerler.Count; i++)
        {
            ema += alfa * (degerler[i] - ema);
            sonuc[i] = ema;
        }
        return sonuc;
    }

    /// <summary>Başında null olan bir serinin (ör. MACD çizgisi) EMA'sı: ilk dolu değerden itibaren hesaplanır.</summary>
    internal static decimal?[] SeyrekSeridenHesapla(decimal?[] seri, int periyot)
    {
        var ilk = Array.FindIndex(seri, d => d.HasValue);
        var sonuc = new decimal?[seri.Length];
        if (ilk < 0) return sonuc;
        var dolu = new List<decimal>(seri.Length - ilk);
        for (var i = ilk; i < seri.Length; i++)
            dolu.Add(seri[i] ?? throw new ArgumentException("Seri ilk değerden sonra boşluk içeremez.", nameof(seri)));
        var ema = Hesapla(dolu, periyot);
        Array.Copy(ema, 0, sonuc, ilk, ema.Length);
        return sonuc;
    }
}
