namespace BitsOtoTrade.Domain.Seans;

/// <summary>Bir işlem gününün 5 dakikalık ve saatlik mum aralıkları (İstanbul saati).</summary>
public static class SeansDilimleri
{
    private static readonly TimeSpan BesDakika = TimeSpan.FromMinutes(5);
    private static readonly TimeSpan BirSaat = TimeSpan.FromHours(1);

    /// <summary>Sürekli işlemdeki 5 dakikalık mumların başlangıçları: tam gün 96, yarım gün 30.</summary>
    public static IReadOnlyList<TimeOnly> BesDakikalikBaslangiclar(SeansSaatleri s)
    {
        var liste = new List<TimeOnly>();
        for (var t = s.SurekliIslemBaslangic; t < s.SurekliIslemBitis; t = t.Add(BesDakika))
            liste.Add(t);
        return liste;
    }

    /// <summary>
    /// Saatlik mum aralıkları: 10:00–11:00 … 17:00–18:00. Son aralık sürekli işlemin bitişinde kesilir
    /// (yarım günde 12:00–12:30).
    /// </summary>
    public static IReadOnlyList<(TimeOnly Baslangic, TimeOnly Bitis)> SaatlikAraliklar(SeansSaatleri s)
    {
        var liste = new List<(TimeOnly, TimeOnly)>();
        for (var t = s.SurekliIslemBaslangic; t < s.SurekliIslemBitis; t = t.Add(BirSaat))
        {
            var bitis = t.Add(BirSaat);
            liste.Add((t, bitis > s.SurekliIslemBitis || bitis < t ? s.SurekliIslemBitis : bitis));
        }
        return liste;
    }

    /// <summary>5 dakikalık bir mumun ait olduğu saatlik aralığın başlangıcı.</summary>
    public static TimeOnly SaatlikAralikBaslangici(SeansSaatleri s, TimeOnly besDakikaBaslangici)
    {
        if (!s.SurekliIslemde(besDakikaBaslangici))
            throw new ArgumentOutOfRangeException(nameof(besDakikaBaslangici), besDakikaBaslangici, "Sürekli işlem dışında.");
        var fark = besDakikaBaslangici - s.SurekliIslemBaslangic;
        return s.SurekliIslemBaslangic.Add(TimeSpan.FromHours(Math.Floor(fark.TotalHours)));
    }

    /// <summary>Başlangıç zamanı 5 dakikalık ızgaraya oturuyor mu.</summary>
    public static bool BesDakikayaHizali(TimeOnly t) => t.Minute % 5 == 0 && t.Second == 0 && t.Millisecond == 0;
}
