using System.Reflection;
using BitsOtoTrade.Application.Zaman;
using BitsOtoTrade.Infrastructure.Veri;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;

namespace BitsOtoTrade.Infrastructure.Isletim;

/// <summary>Uygulama sürümü: "0.4.0+3f7e047" (Directory.Build.props).</summary>
public static class UygulamaSurumu
{
    // Bütün projeler aynı sürüm ve commit'le derlenir (Directory.Build.props); giriş derlemesi testte test çalıştırıcısıdır.
    public static string Metin { get; } =
        typeof(UygulamaSurumu).Assembly.GetCustomAttribute<AssemblyInformationalVersionAttribute>()?.InformationalVersion ?? "bilinmiyor";
}

public enum KontrolDurumu { Iyi, Uyari, Hata }

public sealed record SaglikKontrolu(string Ad, KontrolDurumu Durum, string Aciklama);

/// <summary>
/// Saat sapması (PRJ-0004 T12). Mum zamanları ve gecikme kararı (5 dk) saate bağlıdır: uygulama saati veritabanı saatinden
/// sapıyorsa geç mum "zamanında", zamanında mum "geç" sayılabilir.
/// </summary>
public static class SaatSapmasi
{
    public static readonly TimeSpan UyariSiniri = TimeSpan.FromSeconds(5);
    public static readonly TimeSpan HataSiniri = TimeSpan.FromSeconds(60);

    public static SaglikKontrolu Degerlendir(TimeSpan sapma)
    {
        var mutlak = sapma.Duration();
        var durum = mutlak > HataSiniri ? KontrolDurumu.Hata : mutlak > UyariSiniri ? KontrolDurumu.Uyari : KontrolDurumu.Iyi;
        return new("saat", durum, $"veritabanı saatine göre sapma {sapma.TotalSeconds:+0.0;-0.0;0} sn" +
            (durum == KontrolDurumu.Iyi ? "" : " (sistem saatini NTP ile eşitleyin)"));
    }
}

/// <summary>Hazırlık denetimi: veritabanı bağlantısı, bekleyen migration ve saat sapması.</summary>
public sealed class HazirlikDenetimi(VeriTabaniFabrikasi fabrika, ISaat saat, ILogger<HazirlikDenetimi>? log = null)
{
    public async Task<IReadOnlyList<SaglikKontrolu>> CalistirAsync(CancellationToken iptal)
    {
        var sonuc = new List<SaglikKontrolu>();
        await using var db = fabrika.AcPiyasa();
        DateTimeOffset once, sonra, dbSaati;
        try
        {
            // Bağlantı önce açılır (ilk açılış ve kapsam ayarı ölçüme girmesin); now() işlem başını verdiği için clock_timestamp().
            await db.Database.OpenConnectionAsync(iptal);
            once = saat.SimdiUtc;
            dbSaati = await db.Database.SqlQuery<DateTimeOffset>($"SELECT clock_timestamp() AS \"Value\"").SingleAsync(iptal);
            sonra = saat.SimdiUtc;
            sonuc.Add(new("veritabani", KontrolDurumu.Iyi, "bağlantı kuruldu"));
        }
        catch (Exception e) when (e is not OperationCanceledException || !iptal.IsCancellationRequested)
        {
            // Ayrıntı yalnız loga; yanıtta bağlantı dizesi ya da sunucu adı yok.
            log?.LogError(e, "Hazırlık: veritabanına bağlanılamadı");
            sonuc.Add(new("veritabani", KontrolDurumu.Hata, "bağlantı kurulamadı"));
            return sonuc;
        }
        try
        {
            var bekleyen = (await db.Database.GetPendingMigrationsAsync(iptal)).ToList();
            sonuc.Add(bekleyen.Count == 0
                ? new("migration", KontrolDurumu.Iyi, "şema güncel")
                : new("migration", KontrolDurumu.Hata, $"{bekleyen.Count} migration uygulanmamış (dotnet ef database update)"));
        }
        catch (Exception e) when (e is not OperationCanceledException || !iptal.IsCancellationRequested)
        {
            log?.LogError(e, "Hazırlık: şema sürümü okunamadı");
            sonuc.Add(new("migration", KontrolDurumu.Hata, "şema sürümü okunamadı"));
        }
        // Sorgu süresinin yarısı kadar düzeltme: ağ gecikmesi sapma sayılmaz.
        sonuc.Add(SaatSapmasi.Degerlendir(once + (sonra - once) / 2 - dbSaati));
        return sonuc;
    }
}
