using System.Text.Json;
using BitsOtoTrade.Infrastructure.Veri;
using BitsOtoTrade.Infrastructure.Veri.Kayitlar;
using Microsoft.EntityFrameworkCore;

namespace BitsOtoTrade.Infrastructure.Depolar;

/// <summary>Kullanıcıya ait ayarlar; her değişiklik eski ve yeni değerle geçmişe yazılır (aynı değer yeniden yazılmaz).</summary>
public sealed class KullaniciAyarDeposu(VeriTabaniFabrikasi fabrika)
{
    public async Task YazAsync<T>(Guid kullanici, string anahtar, T deger, DateTimeOffset an, CancellationToken iptal)
    {
        var json = JsonSerializer.Serialize(deger);
        await using var db = fabrika.Ac(HesapKapsami.KullaniciIcin(kullanici));
        await using var islem = await db.Database.BeginTransactionAsync(iptal);
        var kayit = await db.KullaniciAyarlari.SingleOrDefaultAsync(a => a.KullaniciId == kullanici && a.Anahtar == anahtar, iptal);
        var eski = kayit?.Deger;
        if (eski is not null && JsonEsit(eski, json)) return;
        if (kayit is null) db.KullaniciAyarlari.Add(new KullaniciAyarKaydi { KullaniciId = kullanici, Anahtar = anahtar, Deger = json, Guncelleme = an });
        else { kayit.Deger = json; kayit.Guncelleme = an; }
        db.KullaniciAyarGecmisi.Add(new KullaniciAyarGecmisiKaydi { KullaniciId = kullanici, Anahtar = anahtar, EskiDeger = eski, YeniDeger = json, Zaman = an });
        await db.SaveChangesAsync(iptal);
        await islem.CommitAsync(iptal);
    }

    public async Task<T?> OkuAsync<T>(Guid kullanici, string anahtar, CancellationToken iptal)
    {
        await using var db = fabrika.Ac(HesapKapsami.KullaniciIcin(kullanici));
        var kayit = await db.KullaniciAyarlari.AsNoTracking().SingleOrDefaultAsync(a => a.KullaniciId == kullanici && a.Anahtar == anahtar, iptal);
        return kayit is null ? default : JsonSerializer.Deserialize<T>(kayit.Deger);
    }

    public async Task<IReadOnlyList<KullaniciAyarGecmisiKaydi>> GecmisAsync(Guid kullanici, string anahtar, int adet, CancellationToken iptal)
    {
        await using var db = fabrika.Ac(HesapKapsami.KullaniciIcin(kullanici));
        return await db.KullaniciAyarGecmisi.AsNoTracking().Where(a => a.KullaniciId == kullanici && a.Anahtar == anahtar)
            .OrderByDescending(a => a.Id).Take(adet).ToListAsync(iptal);
    }

    private static bool JsonEsit(string a, string b) =>
        JsonElement.DeepEquals(JsonDocument.Parse(a).RootElement, JsonDocument.Parse(b).RootElement);
}
