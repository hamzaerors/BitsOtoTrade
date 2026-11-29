namespace BitsOtoTrade.Domain.Piyasa;

/// <summary>Borsa İstanbul pay piyasası pazarları (Pay Piyasası Prosedürü, Tablo-4).</summary>
public enum Pazar
{
    YildizPazar,
    AnaPazar,
    AltPazar,
    YakinIzlemePazari,
    PiyasaOncesiIslemPlatformu,
}

/// <summary>Pazarların işlem esasları. Değerler prosedür revizyon 54'ten (knowledge/domain/bist-piyasa-kurallari.md).</summary>
public static class PazarKurallari
{
    /// <summary>Baz fiyattan günlük en çok değişim oranı (fiyat marjı).</summary>
    public static decimal FiyatMarji(Pazar pazar) => pazar switch
    {
        Pazar.YildizPazar => 0.20m,
        Pazar.AnaPazar => 0.15m,
        Pazar.AltPazar or Pazar.YakinIzlemePazari or Pazar.PiyasaOncesiIslemPlatformu => 0.10m,
        _ => throw new ArgumentOutOfRangeException(nameof(pazar), pazar, "Bilinmeyen pazar"),
    };

    /// <summary>Sürekli işlem yöntemiyle mi işlem görüyor (YİP ve PÖİP günde 5 kez tek fiyat).</summary>
    public static bool SurekliIslem(Pazar pazar) => pazar is Pazar.YildizPazar or Pazar.AnaPazar or Pazar.AltPazar;

    /// <summary>Brüt takas uygulanıyor mu (gün içi alım-satım netleşmez).</summary>
    public static bool BrutTakas(Pazar pazar) => !(pazar is Pazar.YildizPazar or Pazar.AnaPazar);

    /// <summary>Otomatik alıma uygun mu. K-024: yalnız Yıldız ve Ana Pazar; diğerlerinde yalnız uyarı.</summary>
    public static bool OtomatikAlimaUygun(Pazar pazar) => pazar is Pazar.YildizPazar or Pazar.AnaPazar;

    /// <summary>
    /// Pay bazında devre kesicinin tetiklendiği fiyat değişimi (referans fiyattan). Tek fiyatla işlem gören
    /// YİP ve PÖİP'te devre kesici yoktur (null).
    /// </summary>
    public static decimal? DevreKesiciOrani(Pazar pazar) => pazar switch
    {
        Pazar.YildizPazar => 0.10m,
        Pazar.AnaPazar => 0.075m,
        Pazar.AltPazar => 0.05m,
        Pazar.YakinIzlemePazari or Pazar.PiyasaOncesiIslemPlatformu => null,
        _ => throw new ArgumentOutOfRangeException(nameof(pazar), pazar, "Bilinmeyen pazar"),
    };

    /// <summary>Kapanış seansında sürekli işlemdeki son fiyata uygulanan marj (±%3).</summary>
    public const decimal KapanisSeansiMarji = 0.03m;

    /// <summary>
    /// Endekse bağlı devre kesici (EBDKS): BIST 100 önceki kapanışa göre bu oranda ya da daha fazla düşerse
    /// pay piyasasında işlemler geçici olarak durur.
    /// </summary>
    public const decimal EndeksDevreKesiciDususu = 0.06m;
}
