using BitsOtoTrade.Infrastructure.Veri;
using BitsOtoTrade.Infrastructure.Veri.Kayitlar;
using Microsoft.EntityFrameworkCore;

namespace BitsOtoTrade.Infrastructure.Depolar;

/// <summary>Oturumlar (PRJ-0004 T14), kullanıcı kapsamında (RLS).</summary>
public sealed class OturumDeposu(VeriTabaniFabrikasi fabrika)
{
    /// <summary>Bu kadar eski oturum satırları yeni girişte silinir (en uzun yenileme belirteci 14 gün).</summary>
    public static readonly TimeSpan Saklama = TimeSpan.FromDays(30);

    public async Task<Guid> AcAsync(Guid kullanici, string istemci, DateTimeOffset an, CancellationToken iptal)
    {
        await using var db = fabrika.Ac(HesapKapsami.KullaniciIcin(kullanici));
        await db.Oturumlar.Where(o => o.KullaniciId == kullanici && o.SonYenileme < an - Saklama).ExecuteDeleteAsync(iptal);
        var o = new OturumKaydi { Id = Guid.NewGuid(), KullaniciId = kullanici, Istemci = istemci, Olusturma = an, SonYenileme = an };
        db.Oturumlar.Add(o);
        await db.SaveChangesAsync(iptal);
        return o.Id;
    }

    public async Task<bool> AktifMiAsync(Guid kullanici, Guid oturum, CancellationToken iptal)
    {
        await using var db = fabrika.Ac(HesapKapsami.KullaniciIcin(kullanici));
        return await db.Oturumlar.AnyAsync(o => o.Id == oturum && o.KullaniciId == kullanici && o.Iptal == null, iptal);
    }

    /// <summary>Yenilemede son kullanım güncellenir; oturum iptalse false.</summary>
    public async Task<bool> YenileAsync(Guid kullanici, Guid oturum, DateTimeOffset an, CancellationToken iptal)
    {
        await using var db = fabrika.Ac(HesapKapsami.KullaniciIcin(kullanici));
        return await db.Oturumlar.Where(o => o.Id == oturum && o.KullaniciId == kullanici && o.Iptal == null)
            .ExecuteUpdateAsync(s => s.SetProperty(o => o.SonYenileme, an), iptal) == 1;
    }

    /// <summary>Tek oturumu ya da (<paramref name="oturum"/> boşsa) kullanıcının bütün açık oturumlarını iptal eder; iptal edilenleri döner.</summary>
    public async Task<IReadOnlyList<Guid>> IptalAsync(Guid kullanici, Guid? oturum, DateTimeOffset an, CancellationToken iptal)
    {
        await using var db = fabrika.Ac(HesapKapsami.KullaniciIcin(kullanici));
        var q = db.Oturumlar.Where(o => o.KullaniciId == kullanici && o.Iptal == null);
        if (oturum is { } id) q = q.Where(o => o.Id == id);
        var idler = await q.Select(o => o.Id).ToListAsync(iptal);
        await q.ExecuteUpdateAsync(s => s.SetProperty(o => o.Iptal, an), iptal);
        return idler;
    }
}
