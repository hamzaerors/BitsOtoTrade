using BitsOtoTrade.Infrastructure.Veri;
using BitsOtoTrade.Infrastructure.Veri.Kayitlar;
using Microsoft.EntityFrameworkCore;

namespace BitsOtoTrade.Infrastructure.Depolar;

/// <summary>Giriş bilgileri. Parola özeti ve şifreli 2FA anahtarı yalnız giriş kapsamında (verilen e-posta) okunur.</summary>
public sealed class KimlikDeposu(VeriTabaniFabrikasi fabrika)
{
    public async Task<KullaniciKaydi?> GirisIcinAsync(string ePosta, CancellationToken iptal)
    {
        var e = ePosta.Trim().ToLowerInvariant();
        await using var db = fabrika.Ac(HesapKapsami.Giris(e));
        return await db.Kullanicilar.AsNoTracking().SingleOrDefaultAsync(k => k.EPosta == e, iptal);
    }

    public async Task<KullaniciKaydi?> KullaniciAsync(Guid id, CancellationToken iptal)
    {
        await using var db = fabrika.Ac(HesapKapsami.KullaniciIcin(id));
        return await db.Kullanicilar.AsNoTracking().SingleOrDefaultAsync(k => k.Id == id, iptal);
    }

    public async Task KimlikBilgisiYazAsync(Guid id, string parolaOzeti, string totpSifreli, CancellationToken iptal)
    {
        await using var db = fabrika.Ac(HesapKapsami.KullaniciIcin(id));
        await db.Kullanicilar.Where(k => k.Id == id).ExecuteUpdateAsync(s => s
            .SetProperty(k => k.ParolaOzeti, parolaOzeti).SetProperty(k => k.TotpSifreli, totpSifreli).SetProperty(k => k.TotpOnayli, false), iptal);
    }

    /// <summary>
    /// 2FA adımını tüketir: yalnız son kabul edilenden yeniyse yazar ve true döner. Koşullu tek güncelleme olduğu için
    /// aynı kodla eşzamanlı iki girişten yalnız biri geçer.
    /// </summary>
    public async Task<bool> TotpAdiminiKullanAsync(Guid id, long adim, CancellationToken iptal)
    {
        await using var db = fabrika.Ac(HesapKapsami.KullaniciIcin(id));
        return await db.Kullanicilar.Where(k => k.Id == id && (k.SonTotpAdimi == null || k.SonTotpAdimi < adim))
            .ExecuteUpdateAsync(s => s.SetProperty(k => k.SonTotpAdimi, adim), iptal) == 1;
    }

    /// <summary>Yeni (onaysız) 2FA anahtarı yazar; onaylanana kadar 2FA kapalıdır.</summary>
    public async Task TotpAnahtariYazAsync(Guid id, string totpSifreli, CancellationToken iptal)
    {
        await using var db = fabrika.Ac(HesapKapsami.KullaniciIcin(id));
        await db.Kullanicilar.Where(k => k.Id == id).ExecuteUpdateAsync(s => s
            .SetProperty(k => k.TotpSifreli, totpSifreli).SetProperty(k => k.TotpOnayli, false), iptal);
    }

    /// <summary>2FA'yı kapatır: anahtar silinir, onay kalkar.</summary>
    public async Task TotpKapatAsync(Guid id, CancellationToken iptal)
    {
        await using var db = fabrika.Ac(HesapKapsami.KullaniciIcin(id));
        await db.Kullanicilar.Where(k => k.Id == id).ExecuteUpdateAsync(s => s
            .SetProperty(k => k.TotpSifreli, (string?)null).SetProperty(k => k.TotpOnayli, false), iptal);
    }

    public async Task TotpOnaylaAsync(Guid id, CancellationToken iptal)
    {
        await using var db = fabrika.Ac(HesapKapsami.KullaniciIcin(id));
        await db.Kullanicilar.Where(k => k.Id == id).ExecuteUpdateAsync(s => s.SetProperty(k => k.TotpOnayli, true), iptal);
    }
}
