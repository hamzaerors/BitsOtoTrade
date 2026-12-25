using System.Globalization;

namespace BitsOtoTrade.Ui.Servisler;

/// <summary>Ekrandaki modül seçimi (T33). <see cref="Kod"/> API'nin beklediği metindir (ör. <c>rejim;adx=20;onay=2</c>).</summary>
public sealed class ModulSecimi
{
    public bool Rejim { get; set; }
    public bool Trend { get; set; }
    public bool Goreceli { get; set; }
    public bool Hacim { get; set; }
    public bool Fren { get; set; }
    public bool Maliyet { get; set; }

    /// <summary>0: oy veren açık modüllerin hepsi onaylamalı; N: en az N onay.</summary>
    public int Onay { get; set; }

    public int OySayisi => (Trend ? 1 : 0) + (Goreceli ? 1 : 0) + (Hacim ? 1 : 0);

    public string Kod => string.Join(';', new[]
    {
        Rejim ? "rejim" : null, Trend ? "adx=20" : null, Goreceli ? "goreceli" : null, Hacim ? "hacim=2" : null, Fren ? "fren=3" : null,
        Maliyet ? "maliyet=0.25" : null, Onay > 0 && Onay < OySayisi ? string.Create(CultureInfo.InvariantCulture, $"onay={Onay}") : null,
    }.OfType<string>());

    /// <summary>Kaydedilmiş kodun kısa ekran adı; modül yoksa boş.</summary>
    public static string Ozet(string? kod)
    {
        var adlar = (kod ?? "").Split(';', StringSplitOptions.RemoveEmptyEntries).Select(p => p.Split('=') is [var ad, .. var deger] ? (ad, deger.FirstOrDefault()?.Replace('.', ',')) : default)
            .Select(x => x.ad switch
            {
                "rejim" => "rejim", "adx" => $"trend ≥ {x.Item2}", "goreceli" => "göreceli güç", "hacim" => $"hacim ≥ {x.Item2} kat", "fren" => $"zarar freni {x.Item2}",
                "maliyet" => $"maliyet ≤ {x.Item2} R", "onay" => $"en az {x.Item2} onay", var b => b,
            }).ToList();
        return adlar.Count == 0 ? "" : " · modüller: " + string.Join(", ", adlar);
    }
}
