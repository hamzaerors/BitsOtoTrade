using BitsOtoTrade.Contracts;

namespace BitsOtoTrade.Ui.Servisler;

/// <summary>İşlem grafiği işareti (islem-grafigi.js zamanı İstanbul saatine kaydırır). Konum: belowBar/aboveBar; şekil: arrowUp/arrowDown.</summary>
public sealed record IslemIsareti(DateTimeOffset Zaman, string Konum, string Renk, string Sekil, string Metin);

/// <summary>
/// Geriye dönük test grafiğinin alış/satış işaretleri (T26). Numara, işlem hareketleri tablosundaki sırayla aynıdır; kısmi satışlar
/// aynı numarayı taşır, kapanmamış pozisyon "açık" yazar. Aynı mumda aynı yöndeki işaretler tek etikette birleşir.
/// </summary>
public static class IslemIsaretleri
{
    public static IReadOnlyList<IslemIsareti> Olustur(IReadOnlyList<GidisDonusYaniti> islemler, IReadOnlyList<IslemYaniti> gerceklesmeler, string sembol, bool koyu = false)
    {
        var (al, sat) = koyu ? ("#22ab94", "#f7525f") : ("#089981", "#e1353f");
        var birlesik = new SortedDictionary<(DateTimeOffset, string), List<string>>();
        foreach (var g in gerceklesmeler.Where(g => g.Sembol == sembol).OrderBy(g => g.Zaman))
        {
            var no = Numara(islemler, g);
            var metin = $"{(g.Yon == "al" ? "AL" : "SAT")}{(no is { } n ? $" #{n}" : "")} {Bicim.Fiyat(g.Fiyat)}";
            if (no is null) metin += " (açık)";
            else if (g.Yon == "sat" && islemler[no.Value - 1] is { SatisSayisi: > 1 } i && g.Zaman != i.Satis) metin += " (kısmi)";
            var anahtar = (g.Zaman, g.Yon);
            if (!birlesik.TryGetValue(anahtar, out var liste)) birlesik[anahtar] = liste = [];
            liste.Add(metin);
        }
        return [.. birlesik.Select(x => x.Key.Item2 == "al"
            ? new IslemIsareti(x.Key.Item1, "belowBar", al, "arrowUp", string.Join(" · ", x.Value))
            : new IslemIsareti(x.Key.Item1, "aboveBar", sat, "arrowDown", string.Join(" · ", x.Value)))];
    }

    /// <summary>Gerçekleşmenin ait olduğu gidiş-dönüşün 1 tabanlı sırası; kapanmamış pozisyondaysa null.</summary>
    private static int? Numara(IReadOnlyList<GidisDonusYaniti> islemler, IslemYaniti g)
    {
        for (var i = 0; i < islemler.Count; i++)
            if (islemler[i].Sembol == g.Sembol && g.Zaman >= islemler[i].Alis && g.Zaman <= islemler[i].Satis) return i + 1;
        return null;
    }

    public static string CikisNedeni(string neden) => neden switch
    {
        "sat uyarısı" => "Ters (SAT) uyarısı",
        "gün sonu" => "Gün sonu kapatma",
        _ => neden.Length > 0 ? char.ToUpper(neden[0], Bicim.Tr) + neden[1..] : neden,
    };

    public static string Sure(DateTimeOffset alis, DateTimeOffset satis)
    {
        var d = (int)(satis - alis).TotalMinutes;
        return d >= 60 ? $"{d / 60} sa {d % 60} dk" : $"{d} dk";
    }
}
