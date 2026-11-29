namespace BitsOtoTrade.Analysis.Gostergeler;

/// <summary>
/// Bir mumdan ÖNCEKİ n mumun hacim ortalaması. Uyarı kuralı "tetik mumunun hacmi son 20 mum ortalamasının
/// en az 1,5 katı" der; tetik mumu ortalamaya katılsaydı kendi hacmi ölçütü yumuşatırdı, bu yüzden dışarıda.
/// İndeks i'deki değer i−n..i−1 mumlarından; ilk değer indeks n'de.
/// </summary>
public static class HacimOrtalamasi
{
    public static decimal?[] Hesapla(IReadOnlyList<long> hacimler, int periyot = 20)
    {
        ArgumentNullException.ThrowIfNull(hacimler);
        ArgumentOutOfRangeException.ThrowIfLessThan(periyot, 1);
        var sonuc = new decimal?[hacimler.Count];
        long toplam = 0;
        for (var i = 0; i < hacimler.Count; i++)
        {
            if (i >= periyot)
            {
                sonuc[i] = (decimal)toplam / periyot;
                toplam -= hacimler[i - periyot];
            }
            toplam += hacimler[i];
        }
        return sonuc;
    }

    /// <summary>Mumun hacmi önceki n mum ortalamasının en az <paramref name="kat"/> katı mı (ortalama yoksa false).</summary>
    public static bool HacimliMi(IReadOnlyList<long> hacimler, int indeks, decimal kat = 1.5m, int periyot = 20)
    {
        ArgumentNullException.ThrowIfNull(hacimler);
        if (indeks < periyot || indeks >= hacimler.Count) return false;
        long toplam = 0;
        for (var i = indeks - periyot; i < indeks; i++) toplam += hacimler[i];
        var ort = (decimal)toplam / periyot;
        return ort > 0 && hacimler[indeks] >= kat * ort;
    }
}
