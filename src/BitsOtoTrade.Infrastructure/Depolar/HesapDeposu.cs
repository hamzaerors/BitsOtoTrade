using BitsOtoTrade.Domain.Piyasa;
using BitsOtoTrade.Infrastructure.Veri;
using BitsOtoTrade.Infrastructure.Veri.Kayitlar;
using Microsoft.EntityFrameworkCore;

namespace BitsOtoTrade.Infrastructure.Depolar;

/// <summary>Kullanıcı, hesap ve izleme listesi. Her işlem yalnız verilen hesabın kapsamında çalışır (RLS).</summary>
public sealed class HesapDeposu(VeriTabaniFabrikasi fabrika)
{
    /// <summary>İzleme listesinde en çok pay (piyasa kuralları).</summary>
    public const int IzlemeListesiSiniri = 50;

    public async Task<Guid> KullaniciOlusturAsync(string ad, string ePosta, DateTimeOffset an, CancellationToken iptal, bool sistemSahibi = false)
    {
        var id = Guid.NewGuid();
        await using var db = fabrika.Ac(HesapKapsami.KullaniciIcin(id));
        var k = new KullaniciKaydi { Id = id, Ad = ad, EPosta = ePosta.Trim().ToLowerInvariant(), Olusturma = an, SistemSahibi = sistemSahibi };
        db.Kullanicilar.Add(k);
        await db.SaveChangesAsync(iptal);
        return k.Id;
    }

    public async Task<Guid> HesapOlusturAsync(Guid kullaniciId, string ad, HesapTuru tur, decimal yatirimTutari, DateTimeOffset an, CancellationToken iptal)
    {
        if (yatirimTutari < 0) throw new ArgumentOutOfRangeException(nameof(yatirimTutari), yatirimTutari, "Yatırım tutarı negatif olamaz.");
        var id = Guid.NewGuid();
        await using var db = fabrika.Ac(HesapKapsami.Tek(id));
        db.Hesaplar.Add(new HesapKaydi { Id = id, KullaniciId = kullaniciId, Ad = ad, Tur = tur, YatirimTutari = yatirimTutari, Olusturma = an });
        await db.SaveChangesAsync(iptal);
        return id;
    }

    /// <summary>Kullanıcının hesapları (girişten sonra kapsamı kurmak için).</summary>
    public async Task<IReadOnlyList<HesapKaydi>> KullanicininHesaplariAsync(Guid kullaniciId, CancellationToken iptal)
    {
        await using var db = fabrika.Ac(HesapKapsami.KullaniciIcin(kullaniciId));
        return await db.Hesaplar.AsNoTracking().Where(h => h.KullaniciId == kullaniciId).OrderBy(h => h.Olusturma).ToListAsync(iptal);
    }

    public async Task<HesapKaydi?> HesapAsync(Guid hesapId, CancellationToken iptal)
    {
        await using var db = fabrika.Ac(HesapKapsami.Tek(hesapId));
        return await db.Hesaplar.AsNoTracking().SingleOrDefaultAsync(h => h.Id == hesapId, iptal);
    }

    public async Task IzlemeyeEkleAsync(Guid hesapId, Sembol sembol, decimal? alimOrani, DateTimeOffset an, CancellationToken iptal)
    {
        if (alimOrani is < 0 or > 1) throw new ArgumentOutOfRangeException(nameof(alimOrani), alimOrani, "Alım oranı 0 ile 1 arasında olmalı.");
        await using var db = fabrika.Ac(HesapKapsami.Tek(hesapId));
        var mevcut = await db.IzlemeListesi.Where(x => x.HesapId == hesapId).ToListAsync(iptal);
        var kayit = mevcut.SingleOrDefault(x => x.Sembol == sembol.Kod);
        if (kayit is null)
        {
            if (mevcut.Count >= IzlemeListesiSiniri)
                throw new InvalidOperationException($"İzleme listesinde en çok {IzlemeListesiSiniri} pay olabilir.");
            db.IzlemeListesi.Add(new IzlemeKaydi { HesapId = hesapId, Sembol = sembol.Kod, AlimOrani = alimOrani, Eklenme = an });
        }
        else kayit.AlimOrani = alimOrani;

        // R-12: hisse alım oranlarının toplamı yatırım tutarını (oran 1) aşamaz.
        var toplam = mevcut.Where(x => x.Sembol != sembol.Kod).Sum(x => x.AlimOrani ?? 0) + (alimOrani ?? 0);
        if (toplam > 1) throw new InvalidOperationException($"Alım oranlarının toplamı %{toplam * 100:0.##}; %100'ü aşamaz.");
        await db.SaveChangesAsync(iptal);
    }

    public async Task IzlemedenCikarAsync(Guid hesapId, Sembol sembol, CancellationToken iptal)
    {
        await using var db = fabrika.Ac(HesapKapsami.Tek(hesapId));
        await db.IzlemeListesi.Where(x => x.HesapId == hesapId && x.Sembol == sembol.Kod).ExecuteDeleteAsync(iptal);
    }

    public async Task<IReadOnlyList<IzlemeKaydi>> IzlemeListesiAsync(Guid hesapId, CancellationToken iptal)
    {
        await using var db = fabrika.Ac(HesapKapsami.Tek(hesapId));
        return await db.IzlemeListesi.AsNoTracking().Where(x => x.HesapId == hesapId).OrderBy(x => x.Sembol).ToListAsync(iptal);
    }
}
