namespace BitsOtoTrade.Domain.Seans;

/// <summary>UTC ile Borsa İstanbul yerel saati arasında çeviri. Veritabanında UTC saklanır.</summary>
public static class IstanbulSaati
{
    public static TimeZoneInfo SaatDilimi { get; } = Bul();

    public static DateTimeOffset YereleCevir(DateTimeOffset an) => TimeZoneInfo.ConvertTime(an, SaatDilimi);

    public static (DateOnly Tarih, TimeOnly Saat) TarihVeSaat(DateTimeOffset an)
    {
        var yerel = YereleCevir(an);
        return (DateOnly.FromDateTime(yerel.DateTime), TimeOnly.FromDateTime(yerel.DateTime));
    }

    /// <summary>İstanbul yerel tarih ve saatinden UTC an.</summary>
    public static DateTimeOffset Utc(DateOnly tarih, TimeOnly saat)
    {
        var yerel = tarih.ToDateTime(saat, DateTimeKind.Unspecified);
        return new DateTimeOffset(yerel, SaatDilimi.GetUtcOffset(yerel)).ToUniversalTime();
    }

    private static TimeZoneInfo Bul()
    {
        // IANA kimliği Linux'ta ve ICU'lu Windows'ta çalışır; eski Windows için Windows kimliği yedek.
        foreach (var kimlik in new[] { "Europe/Istanbul", "Turkey Standard Time" })
        {
            if (TimeZoneInfo.TryFindSystemTimeZoneById(kimlik, out var dilim))
                return dilim;
        }
        throw new InvalidOperationException("İstanbul saat dilimi bu sistemde bulunamadı.");
    }
}
