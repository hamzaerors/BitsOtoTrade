namespace BitsOtoTrade.Domain.Islem;

/// <summary>
/// Demo oturumu kuralları (G-10): son kullanıcı için en fazla 7 takvim günü; dolunca durur, sonuçları saklanır,
/// kullanıcı sıfırdan yeni deneme başlatabilir. Sistem sahibi için süre sınırı yok.
/// </summary>
public static class DemoKurallari
{
    public static readonly TimeSpan EnUzunSure = TimeSpan.FromDays(7);

    /// <summary>Sanal tutar: en az 1.000 ₺, en çok 100 milyon ₺ (yanlış girişe karşı).</summary>
    public const decimal EnAzTutar = 1_000m;
    public const decimal EnCokTutar = 100_000_000m;

    public static DateTimeOffset? BitisSiniri(DateTimeOffset baslangic, bool sistemSahibi) =>
        sistemSahibi ? null : baslangic + EnUzunSure;

    public static bool SuresiDoldu(DateTimeOffset? bitisSiniri, DateTimeOffset an) => bitisSiniri is { } b && an >= b;

    public static void TutariDogrula(decimal tutar)
    {
        if (tutar < EnAzTutar || tutar > EnCokTutar)
            throw new ArgumentOutOfRangeException(nameof(tutar), tutar, $"Sanal tutar {EnAzTutar:N0} ₺ ile {EnCokTutar:N0} ₺ arasında olmalı.");
    }
}
