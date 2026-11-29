namespace BitsOtoTrade.Domain.Piyasa;

/// <summary>
/// Bir payın işlem sırasının o anki durumu. Veri kaynağından okunur (GAP-004); bilinmiyorsa
/// <see cref="Bilinmiyor"/> kabul edilir ve otomatik alım yapılmaz (karar ilkesi 2: emin değilsen alım yapma).
/// </summary>
public enum SiraDurumu
{
    Bilinmiyor,

    /// <summary>Sürekli işlem: normal alım-satım.</summary>
    SurekliIslem,

    /// <summary>Pay bazında devre kesici sonrası tek fiyat emir toplama ve eşleştirme.</summary>
    DevreKesici,

    /// <summary>Endekse bağlı devre kesici (EBDKS) ya da borsa kararıyla işlemler geçici durduruldu.</summary>
    Durduruldu,

    /// <summary>Açılış, kapanış ya da tek fiyat seansı; sürekli işlem yok.</summary>
    TekFiyatSeansi,

    /// <summary>Seans dışı ya da sıra kapalı.</summary>
    Kapali,
}

public static class SiraDurumuUzantilari
{
    /// <summary>Otomatik yeni alım bu durumda yapılabilir mi (K-024: devre kesici ve durdurmada alım yok).</summary>
    public static bool YeniAlimaAcik(this SiraDurumu durum) => durum == SiraDurumu.SurekliIslem;

    /// <summary>
    /// Bu durumda emir dolması beklenebilir mi. Değilse açık pozisyonun stopu dolmayabilir; pozisyon kayıp
    /// hesabında son fiyatla izlenir.
    /// </summary>
    public static bool EmirDolabilir(this SiraDurumu durum) => durum == SiraDurumu.SurekliIslem;
}
