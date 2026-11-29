namespace BitsOtoTrade.Domain.Piyasa;

/// <summary>Paya uygulanan tedbirler. Herhangi biri varsa otomatik alım yapılmaz, uyarı "tedbirli" etiketiyle gösterilir.</summary>
[Flags]
public enum PayTedbiri
{
    Yok = 0,
    BrutTakas = 1,
    TekFiyat = 2,
    KrediliIslemYasagi = 4,
    AcigaSatisYasagi = 8,
    /// <summary>Veri kaynağının bildirdiği, yukarıdakilere girmeyen tedbir.</summary>
    Diger = 16,
}
