using BitsOtoTrade.Infrastructure.Veri;
using Microsoft.EntityFrameworkCore;

namespace BitsOtoTrade.IntegrationTests.Veri;

/// <summary>
/// Gerçek PostgreSQL testleri. Bağlantı ortam değişkenlerinden okunur (testing-rules; şifre repoda değil):
///   BITSOTO_TEST_DB        uygulama kullanıcısı (bitsoto_uygulama) bağlantısı — zorunlu
///   BITSOTO_TEST_DB_SAHIP  sahip kullanıcı bağlantısı — verilirse migration'lar test başında uygulanır
/// Tanımlı değilse testler atlanır ve "Skipped" olarak raporlanır; atlama geçti sayılmaz.
/// Testler kullanıcı, hesap ve yapay mum yazar: veritabanı adı "test" içermeli (ör. bitsoto_test). Canlı veritabanı adı
/// verilirse testler çalışmaz, hata verir (PRJ-0004 T15).
/// </summary>
public sealed class VeriTabaniFactAttribute : FactAttribute
{
    public VeriTabaniFactAttribute()
    {
        if (string.IsNullOrWhiteSpace(VeriTabaniOrtami.UygulamaBaglantisi))
            Skip = "BITSOTO_TEST_DB tanımlı değil; PostgreSQL entegrasyon testi atlandı.";
    }
}

public sealed partial class VeriTabaniOrtami
{
    public static string? UygulamaBaglantisi => Environment.GetEnvironmentVariable("BITSOTO_TEST_DB");
    public static string? SahipBaglantisi => Environment.GetEnvironmentVariable("BITSOTO_TEST_DB_SAHIP");

    public VeriTabaniFabrikasi Fabrika { get; }

    public VeriTabaniOrtami()
    {
        Fabrika = new VeriTabaniFabrikasi(UygulamaBaglantisi ?? "Host=yok");
        if (UygulamaBaglantisi is null) return;
        TestVeritabaniOlmali(UygulamaBaglantisi, "BITSOTO_TEST_DB");
        if (SahipBaglantisi is null) return;
        TestVeritabaniOlmali(SahipBaglantisi, "BITSOTO_TEST_DB_SAHIP");
        using var db = new VeriTabaniFabrikasi(SahipBaglantisi).AcPiyasa();
        db.Database.Migrate();
    }
}

public sealed partial class VeriTabaniOrtami
{
    /// <summary>Veritabanı adı "test" içermiyorsa durur: testler canlı veriyi kirletmez.</summary>
    public static void TestVeritabaniOlmali(string baglanti, string degisken)
    {
        var ad = new Npgsql.NpgsqlConnectionStringBuilder(baglanti).Database;
        if (ad is null || !ad.Contains("test", StringComparison.OrdinalIgnoreCase))
            throw new InvalidOperationException(
                $"{degisken} '{ad ?? "(boş)"}' veritabanını gösteriyor. Entegrasyon testleri yalnız adında \"test\" geçen ayrı veritabanında çalışır " +
                "(ör. bitsoto_test; KURULUM.md 4. adım). Canlı veritabanı kullanılmaz.");
    }
}

[CollectionDefinition(Ad)]
public sealed class VeriTabaniKoleksiyonu : ICollectionFixture<VeriTabaniOrtami>
{
    public const string Ad = "VeriTabani";
}
