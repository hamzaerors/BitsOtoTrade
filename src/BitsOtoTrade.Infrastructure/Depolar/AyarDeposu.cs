using System.Text.Json;
using BitsOtoTrade.Infrastructure.Veri;
using BitsOtoTrade.Infrastructure.Veri.Kayitlar;
using Microsoft.EntityFrameworkCore;

namespace BitsOtoTrade.Infrastructure.Depolar;

/// <summary>Hesap ayarları (jsonb). Her değişiklik geçmişe yazılır: hangi kararın hangi ayarla verildiği izlenir.</summary>
public sealed class AyarDeposu(VeriTabaniFabrikasi fabrika)
{
    public async Task YazAsync<T>(Guid hesapId, string anahtar, T deger, DateTimeOffset an, CancellationToken iptal)
    {
        var json = JsonSerializer.Serialize(deger);
        await using var db = fabrika.Ac(HesapKapsami.Tek(hesapId));
        await using var islem = await db.Database.BeginTransactionAsync(iptal);
        var kayit = await db.Ayarlar.SingleOrDefaultAsync(a => a.HesapId == hesapId && a.Anahtar == anahtar, iptal);
        var eski = kayit?.Deger;
        if (eski is not null && JsonEsit(eski, json)) return;
        if (kayit is null) db.Ayarlar.Add(new AyarKaydi { HesapId = hesapId, Anahtar = anahtar, Deger = json, Guncelleme = an });
        else { kayit.Deger = json; kayit.Guncelleme = an; }
        db.AyarGecmisi.Add(new AyarGecmisiKaydi { HesapId = hesapId, Anahtar = anahtar, EskiDeger = eski, YeniDeger = json, Zaman = an });
        await db.SaveChangesAsync(iptal);
        await islem.CommitAsync(iptal);
    }

    public async Task<T?> OkuAsync<T>(Guid hesapId, string anahtar, CancellationToken iptal)
    {
        await using var db = fabrika.Ac(HesapKapsami.Tek(hesapId));
        var kayit = await db.Ayarlar.AsNoTracking().SingleOrDefaultAsync(a => a.HesapId == hesapId && a.Anahtar == anahtar, iptal);
        return kayit is null ? default : JsonSerializer.Deserialize<T>(kayit.Deger);
    }

    public async Task<IReadOnlyList<AyarGecmisiKaydi>> GecmisAsync(Guid hesapId, string anahtar, CancellationToken iptal)
    {
        await using var db = fabrika.Ac(HesapKapsami.Tek(hesapId));
        return await db.AyarGecmisi.AsNoTracking().Where(a => a.HesapId == hesapId && a.Anahtar == anahtar).OrderBy(a => a.Id).ToListAsync(iptal);
    }

    private static bool JsonEsit(string a, string b) =>
        JsonElement.DeepEquals(JsonDocument.Parse(a).RootElement, JsonDocument.Parse(b).RootElement);
}
