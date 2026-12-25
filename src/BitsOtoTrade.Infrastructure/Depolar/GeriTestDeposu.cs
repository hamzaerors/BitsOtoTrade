using System.Text.Json;
using BitsOtoTrade.Application.Rapor;
using BitsOtoTrade.Domain.Islem;
using BitsOtoTrade.Domain.Piyasa;
using BitsOtoTrade.Infrastructure.Veri;
using BitsOtoTrade.Infrastructure.Veri.Kayitlar;
using Microsoft.EntityFrameworkCore;

namespace BitsOtoTrade.Infrastructure.Depolar;

/// <summary>
/// Ekrandan başlatılan geriye dönük testler (PRJ-0004 T26). Her çağrı yalnız o kullanıcının kapsamında çalışır (RLS).
/// Worker hangi testleri işleyeceğini, tetikleyicinin yazdığı keşif tablosundan (<c>bekleyen_geri_testler</c>: yalnız kimlikler) öğrenir.
/// </summary>
public sealed class GeriTestDeposu(VeriTabaniFabrikasi fabrika) : IGeriTestDeposu
{
    private static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web);

    /// <summary>Yeni test ekler; kullanıcının bekleyen ya da çalışan testi varsa null. En yeni <see cref="GeriTestKurallari.SaklananTest"/> test saklanır.</summary>
    public async Task<long?> EkleAsync(Guid kullanici, GeriTestTalebi t, DateTimeOffset an, CancellationToken iptal)
    {
        await using var db = fabrika.Ac(HesapKapsami.KullaniciIcin(kullanici));
        await using var islem = await db.Database.BeginTransactionAsync(iptal);
        if (await db.GeriTestler.AnyAsync(g => g.KullaniciId == kullanici && (g.Durum == (short)GeriTestDurumu.Bekliyor || g.Durum == (short)GeriTestDurumu.Calisiyor), iptal))
            return null;
        var kayit = new GeriTestKaydi
        {
            KullaniciId = kullanici, Durum = (short)GeriTestDurumu.Bekliyor, Paylar = string.Join(',', t.Paylar.Select(p => p.Kod)),
            Baslangic = t.Baslangic, Bitis = t.Bitis, Tutar = t.Tutar, AlimOrani = t.AlimOrani, Olusturma = an, Guncelleme = an,
            AnalizUfku = (short)(t.Strateji ?? StratejiSecimi.Varsayilan).Ufuk, StratejiProfili = (short)(t.Strateji ?? StratejiSecimi.Varsayilan).Profil,
            BistFiltresi = (t.Strateji ?? StratejiSecimi.Varsayilan).BistFiltresi, GeceTasima = (t.Strateji ?? StratejiSecimi.Varsayilan).GeceTasima,
            Moduller = t.Strateji?.Moduller is { } m ? ModulKodu.Yaz(m) : null,
        };
        db.GeriTestler.Add(kayit);
        try { await db.SaveChangesAsync(iptal); }
        catch (DbUpdateException) { return null; }   // aynı anda gelen ikinci istek: bekleyen test tekil indeksi
        var eskiler = await db.GeriTestler.Where(g => g.KullaniciId == kullanici).OrderByDescending(g => g.Id).Skip(GeriTestKurallari.SaklananTest)
            .Select(g => g.Id).ToListAsync(iptal);
        if (eskiler.Count > 0) await db.GeriTestler.Where(g => eskiler.Contains(g.Id)).ExecuteDeleteAsync(iptal);
        await islem.CommitAsync(iptal);
        return kayit.Id;
    }

    public async Task<IReadOnlyList<GeriTestKaydiOzeti>> ListeAsync(Guid kullanici, CancellationToken iptal)
    {
        await using var db = fabrika.Ac(HesapKapsami.KullaniciIcin(kullanici));
        var kayitlar = await db.GeriTestler.AsNoTracking().Where(g => g.KullaniciId == kullanici).OrderByDescending(g => g.Id)
            .Select(g => new { g.Id, g.Durum, g.Paylar, g.Baslangic, g.Bitis, g.Tutar, g.AlimOrani, g.Olusturma, g.Guncelleme, g.Hata, g.AnalizUfku, g.StratejiProfili, g.BistFiltresi, g.GeceTasima, g.Moduller })
            .ToListAsync(iptal);
        return [.. kayitlar.Select(g => new GeriTestKaydiOzeti(g.Id, (GeriTestDurumu)g.Durum, g.Paylar.Split(','), g.Baslangic, g.Bitis, g.Tutar,
            g.AlimOrani, g.Olusturma, g.Guncelleme, g.Hata, Secim(g.AnalizUfku, g.StratejiProfili, g.BistFiltresi, g.GeceTasima, g.Moduller)))];
    }

    /// <summary>Test ve (tamamlandıysa) raporu; kullanıcının değilse null.</summary>
    public async Task<(GeriTestKaydiOzeti Ozet, GeriTestRaporu? Rapor)?> GetirAsync(Guid kullanici, long id, CancellationToken iptal)
    {
        await using var db = fabrika.Ac(HesapKapsami.KullaniciIcin(kullanici));
        var g = await db.GeriTestler.AsNoTracking().SingleOrDefaultAsync(x => x.Id == id && x.KullaniciId == kullanici, iptal);
        if (g is null) return null;
        var ozet = new GeriTestKaydiOzeti(g.Id, (GeriTestDurumu)g.Durum, g.Paylar.Split(','), g.Baslangic, g.Bitis, g.Tutar, g.AlimOrani,
            g.Olusturma, g.Guncelleme, g.Hata, Secim(g.AnalizUfku, g.StratejiProfili, g.BistFiltresi, g.GeceTasima, g.Moduller));
        return (ozet, g.Sonuc is null ? null : JsonSerializer.Deserialize<GeriTestRaporu>(g.Sonuc, Json));
    }

    /// <summary>Çalışmakta olan test silinmez (Worker sonucu yazacak); silindiyse true.</summary>
    public async Task<bool> SilAsync(Guid kullanici, long id, CancellationToken iptal)
    {
        await using var db = fabrika.Ac(HesapKapsami.KullaniciIcin(kullanici));
        return await db.GeriTestler.Where(g => g.Id == id && g.KullaniciId == kullanici && g.Durum != (short)GeriTestDurumu.Calisiyor)
            .ExecuteDeleteAsync(iptal) > 0;
    }

    public async Task<IReadOnlyList<BekleyenGeriTest>> BekleyenlerAsync(CancellationToken iptal)
    {
        await using var db = fabrika.AcPiyasa();
        return await db.Database.SqlQuery<BekleyenSatir>($"SELECT id AS \"Id\", kullanici_id AS \"KullaniciId\" FROM bekleyen_geri_testler ORDER BY id")
            .Select(x => new BekleyenGeriTest(x.Id, x.KullaniciId)).ToListAsync(iptal);
    }

    public async Task<GeriTestTalebi?> BaslatAsync(Guid kullanici, long id, DateTimeOffset an, CancellationToken iptal)
    {
        await using var db = fabrika.Ac(HesapKapsami.KullaniciIcin(kullanici));
        var g = await db.GeriTestler.SingleOrDefaultAsync(x => x.Id == id && x.KullaniciId == kullanici, iptal);
        if (g is null || g.Durum is not ((short)GeriTestDurumu.Bekliyor or (short)GeriTestDurumu.Calisiyor)) return null;
        g.Durum = (short)GeriTestDurumu.Calisiyor;
        g.Guncelleme = an;
        await db.SaveChangesAsync(iptal);
        return new GeriTestTalebi([.. g.Paylar.Split(',').Select(p => new Sembol(p))], g.Baslangic, g.Bitis, g.Tutar, g.AlimOrani,
            Secim(g.AnalizUfku, g.StratejiProfili, g.BistFiltresi, g.GeceTasima, g.Moduller));
    }

    private static StratejiSecimi Secim(short ufuk, short profil, bool bist, bool gece, string? moduller) =>
        new((AnalizUfku)ufuk, (StratejiProfili)profil, bist, gece, moduller is null ? null : ModulKodu.Coz(moduller).Ayar ?? ModulAyarlari.Kapali);

    public async Task TamamlaAsync(Guid kullanici, long id, GeriTestRaporu rapor, DateTimeOffset an, CancellationToken iptal)
    {
        var json = JsonSerializer.Serialize(rapor, Json);
        await using var db = fabrika.Ac(HesapKapsami.KullaniciIcin(kullanici));
        await db.GeriTestler.Where(g => g.Id == id && g.KullaniciId == kullanici).ExecuteUpdateAsync(s => s
            .SetProperty(g => g.Durum, (short)GeriTestDurumu.Tamamlandi).SetProperty(g => g.Sonuc, json).SetProperty(g => g.Hata, (string?)null)
            .SetProperty(g => g.Baslangic, rapor.Baslangic).SetProperty(g => g.Bitis, rapor.Bitis).SetProperty(g => g.Guncelleme, an), iptal);
    }

    public async Task HataYazAsync(Guid kullanici, long id, string hata, DateTimeOffset an, CancellationToken iptal)
    {
        var kisa = hata.Length > 500 ? hata[..500] : hata;
        await using var db = fabrika.Ac(HesapKapsami.KullaniciIcin(kullanici));
        await db.GeriTestler.Where(g => g.Id == id && g.KullaniciId == kullanici).ExecuteUpdateAsync(s => s
            .SetProperty(g => g.Durum, (short)GeriTestDurumu.Hata).SetProperty(g => g.Hata, kisa).SetProperty(g => g.Guncelleme, an), iptal);
    }

    private sealed record BekleyenSatir(long Id, Guid KullaniciId);
}
