namespace BitsOtoTrade.Domain.Islem;

/// <summary>Modül görüşlerinin nasıl birleştirileceği (T32).</summary>
public enum KoordinasyonKurali
{
    /// <summary>Açık modüllerin hepsi onaylamalı.</summary>
    Hepsi,

    /// <summary>Oy veren modüllerden en az <see cref="ModulAyarlari.EnAzOnay"/> tanesi onaylamalı; rejim vetosu yine geçerli.</summary>
    Oylama,
}

/// <summary>Bir modülün alım hakkındaki görüşü.</summary>
/// <param name="Veto">Olumsuzsa oylamaya bakılmadan alımı durdurur (piyasa rejimi, zarar freni, maliyet).</param>
/// <param name="Aciklama">Onayda ölçülen değer, redde gerekçe.</param>
public sealed record ModulGorusu(string Modul, bool Onay, string Aciklama, bool Veto = false);

/// <param name="Ret">null ise alım koordinasyondan geçti; değilse gerekçe.</param>
/// <param name="Ozet">Alım kaydına eklenen metin; açık modül yoksa boş.</param>
public sealed record KoordinasyonKarari(string? Ret, IReadOnlyList<ModulGorusu> Gorusler, string Ozet)
{
    public bool Izin => Ret is null;
}

/// <summary>
/// Koordinasyon merkezi (PRJ-0004 T32). Seçimli modüllerin (T31) görüşlerini toplar, tek karara indirir ve gerekçesini yazar.
/// Yetkisi yalnız alımı REDDETMEKTİR: alım başlatamaz, boyutu artıramaz, stopu ya da risk kuralını (R-01–R-15, K-032) geçersiz
/// kılamaz. Piyasa rejimi, zarar freni ve maliyet (T33) oy vermez, veto eder. Verisi olmayan modül onay vermemiş sayılır. Durumu yoktur: aynı girdi aynı karar.
/// </summary>
public static class KoordinasyonMerkezi
{
    private static readonly System.Globalization.CultureInfo Tr = System.Globalization.CultureInfo.GetCultureInfo("tr-TR");
    private static string M(FormattableString f) => f.ToString(Tr);

    public static KoordinasyonKarari Degerlendir(ModulAyarlari m, EndeksDurumu? endeks, ModulOlcumu? olcum)
    {
        if (!m.AcikVar) return new(null, [], "");
        var gorusler = Topla(m, endeks, olcum);
        var oylar = gorusler.Where(g => !g.Veto).ToList();
        var onay = oylar.Count(g => g.Onay);

        var ret = gorusler.FirstOrDefault(g => g.Veto && !g.Onay)?.Aciklama;
        if (ret is null && m.Koordinasyon == KoordinasyonKurali.Hepsi) ret = oylar.FirstOrDefault(g => !g.Onay)?.Aciklama;
        else if (ret is null && onay < m.EnAzOnay)
            ret = $"koordinasyon: {onay}/{oylar.Count} onay, en az {m.EnAzOnay} gerekli ({string.Join("; ", oylar.Where(g => !g.Onay).Select(g => g.Aciklama))})";

        var parcalar = new List<string>();
        parcalar.AddRange(gorusler.Where(g => g.Veto).Select(g => $" {g.Modul}: {g.Aciklama}."));
        if (oylar.Count > 0) parcalar.Add($" Koordinasyon: {onay}/{oylar.Count} onay ({string.Join("; ", oylar.Select(g => $"{(g.Onay ? "+" : "−")} {g.Aciklama}"))}).");
        return new(ret, gorusler, string.Concat(parcalar));
    }

    private static List<ModulGorusu> Topla(ModulAyarlari m, EndeksDurumu? endeks, ModulOlcumu? o)
    {
        var liste = new List<ModulGorusu>();
        if (m.RejimFiltresi) liste.Add(Rejim(endeks?.Rejim));
        if (m.ZararFreni) liste.Add(Fren(o?.ArdisikZarar ?? 0, m.EnCokArdisikZarar));
        if (m.MaliyetFiltresi) liste.Add(Maliyet(o?.MaliyetR, m.EnCokMaliyetR));
        if (m.TrendGucu) liste.Add(Trend(o, m.EnAzAdx));
        if (m.GoreceliGuc) liste.Add(GoreceliGuc(o?.GoreceliGuc));
        if (m.OlaganDisiHacim) liste.Add(Hacim(o?.GoreceliHacim, m.HacimKati));
        return liste;
    }

    private static ModulGorusu Rejim(PiyasaRejimi? r) => r switch
    {
        null => new("Rejim", false, "piyasa rejimi bilinmiyor (veri yetersiz)", Veto: true),
        PiyasaRejimi.SertDusus => new("Rejim", false, "piyasa rejimi sert düşüş", Veto: true),
        PiyasaRejimi.Yatay => new("Rejim", true, "yatay", Veto: true),
        PiyasaRejimi.Gergin => new("Rejim", true, "gergin", Veto: true),
        _ => new("Rejim", true, "sakin", Veto: true),
    };

    private static ModulGorusu Fren(int zarar, int enCok) => zarar >= enCok
        ? new("Zarar freni", false, $"zarar freni: bugün üst üste {zarar} zarar, yeni alım yok", Veto: true)
        : new("Zarar freni", true, $"üst üste {zarar} zarar", Veto: true);

    private static ModulGorusu Maliyet(decimal? r, decimal enCok) => r is not { } x
        ? new("Maliyet", false, "işlem maliyeti hesaplanamadı (stop girişin altında değil)", Veto: true)
        : x > enCok ? new("Maliyet", false, M($"maliyet yüksek ({x:0.00} R > {enCok:0.00} R)"), Veto: true) : new("Maliyet", true, M($"{x:0.00} R"), Veto: true);

    private static ModulGorusu Trend(ModulOlcumu? o, decimal enAz)
    {
        const string ad = "Trend gücü";
        if (o?.Adx is not { } adx || o.TrendYukari is not { } yukari) return new(ad, false, "trend gücü (ADX) bilinmiyor (veri yetersiz)");
        if (!yukari) return new(ad, false, "saatlik trend yönü yukarı değil (+DI ≤ −DI)");
        return adx < enAz ? new(ad, false, M($"trend zayıf (ADX {adx:0.#} < {enAz:0.#})")) : new(ad, true, M($"trend yukarı (ADX {adx:0.#})"));
    }

    private static ModulGorusu GoreceliGuc(decimal? fark)
    {
        const string ad = "Göreceli güç";
        if (fark is not { } f) return new(ad, false, "BIST 100'e göre güç bilinmiyor (veri yetersiz)");
        return f <= 0 ? new(ad, false, M($"pay 20 günde BIST 100'den zayıf ({f * 100:+0.0;-0.0;0} puan)")) : new(ad, true, M($"BIST 100'den güçlü ({f * 100:+0.0} puan)"));
    }

    private static ModulGorusu Hacim(decimal? kat, decimal enAz)
    {
        const string ad = "Hacim";
        if (kat is not { } k) return new(ad, false, "olağan hacim bilinmiyor (veri yetersiz)");
        return k < enAz ? new(ad, false, M($"hacim olağan ({k:0.0} kat < {enAz:0.0})")) : new(ad, true, M($"hacim {k:0.0} kat"));
    }
}
