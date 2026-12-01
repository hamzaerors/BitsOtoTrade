using BitsOtoTrade.Application.Bildirim;
using BitsOtoTrade.Domain.Piyasa;
using BitsOtoTrade.Infrastructure.Veri;
using BitsOtoTrade.Infrastructure.Veri.Kayitlar;
using Microsoft.EntityFrameworkCore;

namespace BitsOtoTrade.Infrastructure.Depolar;

/// <summary>Bildirim tercihleri, tarayıcı abonelikleri ve kuyruk. Kullanıcı verisi yalnız o kullanıcının kapsamında okunur.</summary>
public sealed class BildirimDeposu(VeriTabaniFabrikasi fabrika) : IBildirimDeposu
{
    public async Task<IReadOnlyList<BildirilecekUyari>> YeniUyarilarAsync(DateTimeOffset sonra, CancellationToken iptal)
    {
        await using var db = fabrika.AcPiyasa();
        var kayitlar = await db.Uyarilar.AsNoTracking().Where(u => u.MumBaslangici > sonra && !u.Gecikmis).OrderBy(u => u.Id).ToListAsync(iptal);
        return [.. kayitlar.Select(u => new BildirilecekUyari(u.Id, u.Sembol, Dilim(u.Dilim), u.Yon == 0 ? "al" : "sat", u.Puan,
            u.Guc == 1 ? "guclu" : "orta", u.Giris, u.Stop, u.IlkHedef, u.MumBaslangici))];
    }

    public async Task<IReadOnlyList<Guid>> PayiIzleyenlerAsync(string sembol, CancellationToken iptal)
    {
        await using var db = fabrika.AcPiyasa();
        return await db.Database.SqlQuery<Guid>($"SELECT kullanici_id AS \"Value\" FROM bildirim_abonelikleri WHERE sembol = {sembol}").ToListAsync(iptal);
    }

    /// <summary>Kullanıcılar tablosu RLS'li olduğu için sahiplerin kimlikleri tetikleyicinin yazdığı keşif tablosundan okunur.</summary>
    public async Task<IReadOnlyList<Guid>> SistemSahipleriAsync(CancellationToken iptal)
    {
        await using var db = fabrika.AcPiyasa();
        return await db.Database.SqlQuery<Guid>($"SELECT kullanici_id AS \"Value\" FROM sistem_sahipleri ORDER BY kullanici_id").ToListAsync(iptal);
    }

    public async Task<UyariFiltresi> UyariFiltresiAsync(Guid kullanici, CancellationToken iptal) =>
        await new KullaniciAyarDeposu(fabrika).OkuAsync<UyariFiltresi>(kullanici, UyariFiltresi.Anahtar, iptal) ?? UyariFiltresi.Varsayilan;

    public async Task<IReadOnlyList<BildirimHedefi>> HedeflerAsync(Guid kullanici, CancellationToken iptal)
    {
        await using var db = fabrika.Ac(HesapKapsami.KullaniciIcin(kullanici));
        var acik = await db.BildirimTercihleri.AsNoTracking().Where(t => t.KullaniciId == kullanici && t.Acik).Select(t => t.Kanal).ToListAsync(iptal);
        var hedefler = new List<BildirimHedefi>();
        if (acik.Contains(Kanal.EPosta) && await db.Kullanicilar.AsNoTracking().SingleOrDefaultAsync(k => k.Id == kullanici, iptal) is { } k)
            hedefler.Add(new BildirimHedefi(kullanici, Kanal.EPosta, k.EPosta));
        if (acik.Contains(Kanal.Tarayici))
            hedefler.AddRange((await db.TarayiciAbonelikleri.AsNoTracking().Where(a => a.KullaniciId == kullanici).ToListAsync(iptal))
                .Select(a => new BildirimHedefi(kullanici, Kanal.Tarayici, a.Adres, a.P256dh, a.Auth)));
        // SMS: sağlayıcı seçilince (Q-012) telefon numarasıyla eklenecek.
        return hedefler;
    }

    public async Task KuyrugaEkleAsync(Guid kullanici, long uyariId, string kanal, DateTimeOffset an, CancellationToken iptal)
    {
        await using var db = fabrika.Ac(HesapKapsami.KullaniciIcin(kullanici));
        await db.Database.ExecuteSqlInterpolatedAsync($"""
            INSERT INTO bildirim_kuyrugu (kullanici_id, uyari_id, kanal, durum, deneme, olusturma, guncelleme)
            VALUES ({kullanici}, {uyariId}, {kanal}, {(short)KuyrukDurumu.Bekliyor}, 0, {an}, {an})
            ON CONFLICT (uyari_id, kullanici_id, kanal) DO NOTHING
            """, iptal);
    }

    public async Task<IReadOnlyList<KuyrukKaydi>> BekleyenlerAsync(Guid kullanici, CancellationToken iptal)
    {
        await using var db = fabrika.Ac(HesapKapsami.KullaniciIcin(kullanici));
        return await db.BildirimKuyrugu.AsNoTracking().Where(b => b.KullaniciId == kullanici && b.Durum == (short)KuyrukDurumu.Bekliyor)
            .OrderBy(b => b.Id).Select(b => new KuyrukKaydi(b.Id, b.KullaniciId, b.UyariId, b.Kanal, b.Deneme, b.Olusturma)).ToListAsync(iptal);
    }

    public async Task<int> SonSaatteGonderilenAsync(Guid kullanici, string kanal, DateTimeOffset an, CancellationToken iptal)
    {
        await using var db = fabrika.Ac(HesapKapsami.KullaniciIcin(kullanici));
        var bas = an.AddHours(-1);
        return await db.BildirimKuyrugu.CountAsync(b => b.KullaniciId == kullanici && b.Kanal == kanal && b.Durum == (short)KuyrukDurumu.Gonderildi && b.Guncelleme > bas, iptal);
    }

    public async Task SonucYazAsync(Guid kullanici, long kayitId, KuyrukDurumu durum, int deneme, string? hata, DateTimeOffset an, CancellationToken iptal)
    {
        await using var db = fabrika.Ac(HesapKapsami.KullaniciIcin(kullanici));
        var kisa = hata is { Length: > 500 } ? hata[..500] : hata;
        await db.BildirimKuyrugu.Where(b => b.Id == kayitId).ExecuteUpdateAsync(s => s
            .SetProperty(b => b.Durum, (short)durum).SetProperty(b => b.Deneme, deneme).SetProperty(b => b.SonHata, kisa).SetProperty(b => b.Guncelleme, an), iptal);
    }

    public async Task TarayiciAboneliginiSilAsync(Guid kullanici, string adres, CancellationToken iptal)
    {
        await using var db = fabrika.Ac(HesapKapsami.KullaniciIcin(kullanici));
        await db.TarayiciAbonelikleri.Where(a => a.KullaniciId == kullanici && a.Adres == adres).ExecuteDeleteAsync(iptal);
    }

    // ---- Profil (API) ----

    public async Task<IReadOnlyDictionary<string, bool>> TercihlerAsync(Guid kullanici, CancellationToken iptal)
    {
        await using var db = fabrika.Ac(HesapKapsami.KullaniciIcin(kullanici));
        var kayit = await db.BildirimTercihleri.AsNoTracking().Where(t => t.KullaniciId == kullanici).ToDictionaryAsync(t => t.Kanal, t => t.Acik, iptal);
        return Kanal.Hepsi.ToDictionary(k => k, k => kayit.GetValueOrDefault(k));
    }

    public async Task TercihYazAsync(Guid kullanici, string kanal, bool acik, CancellationToken iptal)
    {
        if (!Kanal.Hepsi.Contains(kanal)) throw new ArgumentException($"Bilinmeyen kanal: {kanal}", nameof(kanal));
        await using var db = fabrika.Ac(HesapKapsami.KullaniciIcin(kullanici));
        await db.Database.ExecuteSqlInterpolatedAsync($"""
            INSERT INTO bildirim_tercihleri (kullanici_id, kanal, acik) VALUES ({kullanici}, {kanal}, {acik})
            ON CONFLICT (kullanici_id, kanal) DO UPDATE SET acik = EXCLUDED.acik
            """, iptal);
    }

    public async Task TarayiciAboneligiEkleAsync(Guid kullanici, string adres, string p256dh, string auth, DateTimeOffset an, CancellationToken iptal)
    {
        await using var db = fabrika.Ac(HesapKapsami.KullaniciIcin(kullanici));
        await db.Database.ExecuteSqlInterpolatedAsync($"""
            INSERT INTO tarayici_abonelikleri (kullanici_id, adres, p256dh, auth, olusturma) VALUES ({kullanici}, {adres}, {p256dh}, {auth}, {an})
            ON CONFLICT (kullanici_id, adres) DO UPDATE SET p256dh = EXCLUDED.p256dh, auth = EXCLUDED.auth
            """, iptal);
    }

    public async Task<IReadOnlyList<BildirimKaydi>> KuyrukAsync(Guid kullanici, CancellationToken iptal)
    {
        await using var db = fabrika.Ac(HesapKapsami.KullaniciIcin(kullanici));
        return await db.BildirimKuyrugu.AsNoTracking().Where(b => b.KullaniciId == kullanici).OrderBy(b => b.Id).ToListAsync(iptal);
    }

    private static string Dilim(short d) => (ZamanDilimi)d switch { ZamanDilimi.BesDakika => "5dk", ZamanDilimi.BirSaat => "1s", _ => "1g" };
}
