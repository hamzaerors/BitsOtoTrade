using BitsOtoTrade.Contracts;

namespace BitsOtoTrade.Ui.Servisler;

/// <summary>Lightweight Charts işaretçisi (alan adları kütüphanenin beklediği biçimde, JSON'da küçük harf).</summary>
public sealed record GrafikIsareti(long Time, string Position, string Color, string Shape, string Text, decimal Size = 1);

/// <summary>
/// Grafikteki formasyon ve uyarı işaretleri (G-08, P3-1). Aynı mumda aynı tarafa düşen etiketler tek işarette birleşir;
/// böylece birden çok formasyon ya da formasyon + uyarı üst üste binmez. Formasyon katmanı kapatılabilir; uyarılar her zaman görünür.
/// </summary>
public static class GrafikIsaretleri
{
    public static IReadOnlyList<GrafikIsareti> Olustur(IReadOnlyList<FormasyonYaniti> formasyonlar, IReadOnlyList<UyariYaniti> uyarilar,
        IReadOnlyCollection<DateTimeOffset> mumZamanlari, bool formasyonKatmani, bool koyu = false)
    {
        // Koyu zeminde koyu yeşil/kırmızı okunmaz: tema başına renk takımı.
        var (alUyari, satUyari, alF, satF, nokta) = koyu
            ? ("#66bb6a", "#ef5350", "#81c784", "#e57373", "#bdbdbd")
            : ("#1b5e20", "#b71c1c", "#2e7d32", "#c62828", "#9e9e9e");
        var sinir = mumZamanlari.Select(Zaman).ToHashSet();
        var noktalar = new List<GrafikIsareti>();
        // (zaman, konum) → etiketler; uyarı varsa işaretin şekli ve rengi uyarıdan gelir (karar veren odur).
        var etiketli = new SortedDictionary<(long, string), (List<string> Metin, string Renk, string Sekil, bool Uyari)>();

        void Ekle(long t, string konum, string metin, string renk, string sekil, bool uyari)
        {
            if (!etiketli.TryGetValue((t, konum), out var e)) e = ([], renk, sekil, uyari);
            if (!e.Metin.Contains(metin)) e.Metin.Add(metin);
            if (uyari && !e.Uyari) e = (e.Metin, renk, sekil, true);
            etiketli[(t, konum)] = e;
        }

        if (formasyonKatmani)
            foreach (var f in formasyonlar)
            {
                var konum = Konum(f.Yon);
                // Formasyon noktaları yazısız küçük daire; ad yalnız tamamlanma işaretinde.
                foreach (var n in f.Noktalar)
                    noktalar.Add(new GrafikIsareti(Zaman(n.Zaman), konum, nokta, "circle", "", 0.5m));
                Ekle(Zaman(f.Tamamlanma), konum, Bicim.Formasyon(f.Tur), f.Yon == "al" ? alF : satF, f.Yon == "al" ? "arrowUp" : "arrowDown", false);
            }
        foreach (var u in uyarilar)
            Ekle(Zaman(u.MumBaslangici), Konum(u.Yon), $"{Bicim.Yon(u.Yon)} {Math.Round(u.Puan)}", u.Yon == "al" ? alUyari : satUyari, u.Yon == "al" ? "arrowUp" : "arrowDown", true);

        var sonuc = noktalar.Where(n => !etiketli.ContainsKey((n.Time, n.Position)))
            .DistinctBy(n => (n.Time, n.Position))
            .Concat(etiketli.Select(e => new GrafikIsareti(e.Key.Item1, e.Key.Item2, e.Value.Renk, e.Value.Sekil, string.Join(" · ", e.Value.Metin))))
            .Where(i => sinir.Contains(i.Time))
            .OrderBy(i => i.Time).ThenBy(i => i.Position, StringComparer.Ordinal)
            .ToList();
        return sonuc;
    }

    private static string Konum(string yon) => yon == "al" ? "belowBar" : "aboveBar";
    private static long Zaman(DateTimeOffset t) => t.ToUnixTimeSeconds();
}
