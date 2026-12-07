using BitsOtoTrade.Infrastructure.Veri;
using Microsoft.EntityFrameworkCore;

namespace BitsOtoTrade.Infrastructure.Isletim;

/// <summary>
/// Veritabanındaki piyasa verisinin kaynağı (PRJ-0004 T25, kırmızı çizgi 7). Worker başlarken kaynağını servis durumu tablosuna
/// ("veri-kaynagi") yazar; farklı kaynaktan mum içeren veritabanında başlamaz, böylece yapay ve gerçek (gecikmeli) mumlar karışmaz.
/// API ekrandaki "yapay veri" etiketini kendi ayarından değil buradan okur: Worker'ın gerçekte yazdığı veri neyse o gösterilir.
/// </summary>
public sealed class VeriKaynagiBilgisi(VeriTabaniFabrikasi fabrika)
{
    public const string ServisAdi = "veri-kaynagi";

    /// <summary>Gerçek fiyat içeren kaynaklar. Listede olmayan (ya da bilinmeyen) kaynak yapay sayılır: güvenli taraf.</summary>
    public static readonly IReadOnlyList<string> GercekKaynaklar = ["yahoo"];

    private static readonly TimeSpan Onbellek = TimeSpan.FromSeconds(30);
    private (string Kaynak, DateTimeOffset Zaman)? _son;

    public static bool YapayMi(string kaynak) => !GercekKaynaklar.Contains(kaynak);

    public async Task<string> KaynakAsync(CancellationToken iptal)
    {
        if (_son is { } s && DateTimeOffset.UtcNow - s.Zaman < Onbellek) return s.Kaynak;
        string kaynak;
        try { kaynak = await KayitliAsync(fabrika, iptal) ?? "yapay"; }
        catch (Exception e) when (e is Npgsql.NpgsqlException or InvalidOperationException) { kaynak = "yapay"; }
        _son = (kaynak, DateTimeOffset.UtcNow);
        return kaynak;
    }

    public async Task<bool> YapayMiAsync(CancellationToken iptal) => YapayMi(await KaynakAsync(iptal));

    public static async Task<string?> KayitliAsync(VeriTabaniFabrikasi fabrika, CancellationToken iptal)
    {
        await using var db = fabrika.AcPiyasa();
        return await db.ServisDurumu.AsNoTracking().Where(x => x.Ad == ServisAdi).Select(x => x.Durum).SingleOrDefaultAsync(iptal);
    }

    /// <summary>
    /// Worker başlangıcı: kayıtlı kaynak yoksa ve tabloda mum varsa bu mumlar yapaydır (T25 öncesi tek kaynak). Kaynak farklıysa
    /// hata fırlatır (Worker açılmaz); uyumluysa kaydeder.
    /// </summary>
    public static async Task DogrulaVeKaydetAsync(VeriTabaniFabrikasi fabrika, string kaynak, DateTimeOffset simdi, CancellationToken iptal)
    {
        var kayitli = await KayitliAsync(fabrika, iptal);
        if (kayitli is null)
        {
            await using var db = fabrika.AcPiyasa();
            if (await db.Mumlar.AnyAsync(iptal)) kayitli = "yapay";
        }
        if (kayitli is not null && kayitli != kaynak)
            throw new InvalidOperationException(
                $"Veritabanında '{kayitli}' kaynaklı piyasa verisi var; '{kaynak}' verisiyle karışmasın diye Worker başlatılmadı. " +
                "Ayrı (boş) bir veritabanı kullanın (KURULUM.md: Yahoo verisiyle çalıştırma) ya da Veri:Kaynak ayarını geri alın.");
        await using var yaz = fabrika.AcPiyasa();
        await yaz.Database.ExecuteSqlInterpolatedAsync($"""
            INSERT INTO servis_durumu (ad, son_mum, son_calisma, durum) VALUES ({ServisAdi}, {(DateTimeOffset?)null}, {simdi}, {kaynak})
            ON CONFLICT (ad) DO UPDATE SET son_calisma = EXCLUDED.son_calisma, durum = EXCLUDED.durum
            """, iptal);
    }
}
