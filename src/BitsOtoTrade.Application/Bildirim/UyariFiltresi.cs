namespace BitsOtoTrade.Application.Bildirim;

/// <summary>
/// Kullanıcının uyarı filtresi (P2-5, PRJ-0004 T11): panoda ve bildirimlerde hangi uyarıların görüneceği. Yalnız gösterim ve
/// bildirimi süzer; uyarı üretimini, Demo kararlarını ve risk kurallarını değiştirmez.
/// </summary>
/// <param name="EnDusukPuan">0–100; uyarı eşiği zaten 60 olduğundan 60 altı bir şey süzmez.</param>
/// <param name="YalnizGuclu">Yalnız güçlü (puan ≥ güçlü eşiği) uyarılar.</param>
/// <param name="Dilimler">Görülecek zaman dilimleri ("5dk", "1s", "1g"); boş liste geçersizdir.</param>
public sealed record UyariFiltresi(decimal EnDusukPuan, bool YalnizGuclu, IReadOnlyList<string> Dilimler)
{
    public const string Anahtar = "uyari-filtresi";
    public static readonly IReadOnlyList<string> TumDilimler = ["5dk", "1s", "1g"];
    public static UyariFiltresi Varsayilan { get; } = new(0m, false, TumDilimler);

    public bool Gecer(decimal puan, string guc, string dilim) =>
        puan >= EnDusukPuan && (!YalnizGuclu || guc == "guclu") && Dilimler.Contains(dilim);

    /// <summary>Kaydetmeden önce doğrulama; hata metni kullanıcıya gösterilir.</summary>
    public bool GecerliMi(out string? hata)
    {
        hata = EnDusukPuan is < 0 or > 100 ? "En düşük puan 0 ile 100 arasında olmalı."
            : Dilimler is null || Dilimler.Count == 0 ? "En az bir zaman dilimi seçilmeli."
            : Dilimler.Any(d => !TumDilimler.Contains(d)) ? "Geçersiz zaman dilimi."
            : null;
        return hata is null;
    }
}
