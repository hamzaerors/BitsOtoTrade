using BitsOtoTrade.Infrastructure.Veri;
using Microsoft.EntityFrameworkCore;

namespace BitsOtoTrade.IntegrationTests.Veri;

/// <summary>
/// Gerçek PostgreSQL testleri. Bağlantı ortam değişkenlerinden okunur (testing-rules; şifre repoda değil):
///   BITSOTO_TEST_DB        uygulama kullanıcısı (bitsoto_uygulama) bağlantısı — zorunlu
///   BITSOTO_TEST_DB_SAHIP  sahip kullanıcı bağlantısı — verilirse migration'lar test başında uygulanır
/// Tanımlı değilse testler atlanır ve "Skipped" olarak raporlanır; atlama geçti sayılmaz.
/// </summary>
public sealed class VeriTabaniFactAttribute : FactAttribute
{
    public VeriTabaniFactAttribute()
    {
        if (string.IsNullOrWhiteSpace(VeriTabaniOrtami.UygulamaBaglantisi))
            Skip = "BITSOTO_TEST_DB tanımlı değil; PostgreSQL entegrasyon testi atlandı.";
    }
}

public sealed class VeriTabaniOrtami
{
    public static string? UygulamaBaglantisi => Environment.GetEnvironmentVariable("BITSOTO_TEST_DB");
    public static string? SahipBaglantisi => Environment.GetEnvironmentVariable("BITSOTO_TEST_DB_SAHIP");

    public VeriTabaniFabrikasi Fabrika { get; }

    public VeriTabaniOrtami()
    {
        Fabrika = new VeriTabaniFabrikasi(UygulamaBaglantisi ?? "Host=yok");
        if (UygulamaBaglantisi is null || SahipBaglantisi is null) return;
        using var db = new VeriTabaniFabrikasi(SahipBaglantisi).AcPiyasa();
        db.Database.Migrate();
    }
}

[CollectionDefinition(Ad)]
public sealed class VeriTabaniKoleksiyonu : ICollectionFixture<VeriTabaniOrtami>
{
    public const string Ad = "VeriTabani";
}
