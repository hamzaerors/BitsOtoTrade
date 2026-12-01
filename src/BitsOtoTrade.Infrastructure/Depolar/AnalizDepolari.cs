using System.Text.Json;
using BitsOtoTrade.Analysis.Formasyonlar;
using BitsOtoTrade.Analysis.Uyarilar;
using BitsOtoTrade.Application.Analiz;
using BitsOtoTrade.Domain.Piyasa;
using BitsOtoTrade.Infrastructure.Veri;
using BitsOtoTrade.Infrastructure.Veri.Kayitlar;
using Microsoft.EntityFrameworkCore;
using Npgsql;

namespace BitsOtoTrade.Infrastructure.Depolar;

public sealed class FormasyonDeposu(VeriTabaniFabrikasi fabrika) : IFormasyonDeposu
{
    public async Task KaydetAsync(IReadOnlyCollection<FormasyonTespiti> tespitler, CancellationToken iptal)
    {
        await using var db = fabrika.AcPiyasa();
        foreach (var t in tespitler)
        {
            var noktalar = JsonSerializer.Serialize(t.Noktalar.Select(n => new { n.Etiket, n.Zaman, n.Fiyat }));
            // Aynı formasyon (pay, dilim, tür, tamamlanma) ikinci kez kaydedilmez.
            await db.Database.ExecuteSqlInterpolatedAsync($"""
                INSERT INTO formasyon_tespitleri (sembol, dilim, tur, tamamlanma, guven, noktalar, hedef, gecersizlik, kirilan_seviye)
                VALUES ({t.Sembol.Kod}, {(short)t.Dilim}, {(short)t.Tur}, {t.TamamlanmaZamani}, {t.Guven.Toplam}, {noktalar}::jsonb, {t.Hedef}, {t.GecersizlikSeviyesi}, {t.KirilanSeviye})
                ON CONFLICT (sembol, dilim, tur, tamamlanma) DO NOTHING
                """, iptal);
        }
    }

    public async Task<IReadOnlyList<FormasyonKaydi>> OkuAsync(Sembol sembol, ZamanDilimi dilim, DateTimeOffset baslangic, CancellationToken iptal)
    {
        await using var db = fabrika.AcPiyasa();
        var (kod, d) = (sembol.Kod, (short)dilim);
        return await db.Formasyonlar.AsNoTracking().Where(f => f.Sembol == kod && f.Dilim == d && f.Tamamlanma >= baslangic)
            .OrderBy(f => f.Tamamlanma).ToListAsync(iptal);
    }
}

/// <summary>Uyarı listesi süzgeci (kullanıcının uyarı filtresi; dilimler <c>ZamanDilimi</c> değerleri).</summary>
public sealed record UyariSorgusu(decimal EnDusukPuan, bool YalnizGuclu, IReadOnlyList<short> Dilimler);

public sealed class UyariDeposu(VeriTabaniFabrikasi fabrika) : IUyariDeposu
{
    public async Task<bool> KaydetAsync(Uyari u, bool gecikmis, DateTimeOffset an, CancellationToken iptal)
    {
        await using var db = fabrika.AcPiyasa();
        var bilesenler = JsonSerializer.Serialize(u.Bilesenler);
        var tetikler = JsonSerializer.Serialize(u.Tetikler);
        var eklenen = await db.Database.ExecuteSqlInterpolatedAsync($"""
            INSERT INTO uyarilar (sembol, dilim, yon, mum_baslangici, gecerlilik_bitisi, puan, guc, bilesenler, tetikler, giris, stop, ilk_hedef, gecikmis, olusturma)
            VALUES ({u.Sembol.Kod}, {(short)u.Dilim}, {(short)u.Yon}, {u.MumBaslangici}, {u.GecerlilikBitisi}, {u.Puan}, {(short)u.Guc},
                    {bilesenler}::jsonb, {tetikler}::jsonb, {u.Giris}, {u.OnerilenStop}, {u.IlkHedef}, {gecikmis}, {an})
            ON CONFLICT (sembol, dilim, yon, mum_baslangici) DO NOTHING
            """, iptal);
        return eklenen == 1;
    }

    public async Task<IReadOnlyList<UyariOzeti>> SonrakilerAsync(DateTimeOffset sonra, CancellationToken iptal)
    {
        await using var db = fabrika.AcPiyasa();
        var kayitlar = await db.Uyarilar.AsNoTracking().Where(u => u.MumBaslangici > sonra).OrderBy(u => u.MumBaslangici).ToListAsync(iptal);
        return [.. kayitlar.Select(k => new UyariOzeti(new Sembol(k.Sembol), (ZamanDilimi)k.Dilim, (Yon)k.Yon, k.MumBaslangici))];
    }

    public async Task<long?> KimlikAsync(Sembol sembol, ZamanDilimi dilim, Yon yon, DateTimeOffset mumBaslangici, CancellationToken iptal)
    {
        await using var db = fabrika.AcPiyasa();
        return await db.Uyarilar.AsNoTracking()
            .Where(u => u.Sembol == sembol.Kod && u.Dilim == (short)dilim && u.Yon == (short)yon && u.MumBaslangici == mumBaslangici)
            .Select(u => (long?)u.Id).SingleOrDefaultAsync(iptal);
    }

    /// <summary>Verilen payların son uyarıları, en yenisi önce.</summary>
    public async Task<IReadOnlyList<UyariKaydi>> SonUyarilarAsync(IReadOnlyCollection<string> semboller, int adet, CancellationToken iptal, UyariSorgusu? suzgec = null)
    {
        await using var db = fabrika.AcPiyasa();
        var q = db.Uyarilar.AsNoTracking().Where(u => semboller.Contains(u.Sembol));
        // Süzgeç veritabanında uygulanır: "son N uyarı" süzülmüş uyarılardan sayılır.
        if (suzgec is { } s)
        {
            q = q.Where(u => u.Puan >= s.EnDusukPuan && s.Dilimler.Contains(u.Dilim));
            if (s.YalnizGuclu) q = q.Where(u => u.Guc == 1);
        }
        return await q
            .OrderByDescending(u => u.MumBaslangici).ThenByDescending(u => u.Id).Take(adet).ToListAsync(iptal);
    }

    /// <summary>Her pay için en son uyarı (izleme listesi satırı).</summary>
    public async Task<IReadOnlyList<UyariKaydi>> PayBasinaSonUyariAsync(IReadOnlyCollection<string> semboller, CancellationToken iptal)
    {
        await using var db = fabrika.AcPiyasa();
        return await db.Uyarilar.AsNoTracking().Where(u => semboller.Contains(u.Sembol)).GroupBy(u => u.Sembol)
            .Select(g => g.OrderByDescending(u => u.MumBaslangici).ThenByDescending(u => u.Id).First()).ToListAsync(iptal);
    }

    public async Task<UyariKaydi?> OkuAsync(long id, CancellationToken iptal)
    {
        await using var db = fabrika.AcPiyasa();
        return await db.Uyarilar.AsNoTracking().SingleOrDefaultAsync(u => u.Id == id, iptal);
    }
}

/// <summary>Uyarı sonuçları (G-19): açık uyarılar ve sonuç yazımı; rapor için sonuçlanmışlar.</summary>
public sealed class UyariSonucDeposu(VeriTabaniFabrikasi fabrika) : IUyariSonucDeposu
{
    public async Task<IReadOnlyList<AcikUyari>> AciklarAsync(DateTimeOffset oncesi, int adet, CancellationToken iptal)
    {
        await using var db = fabrika.AcPiyasa();
        var k = await db.Uyarilar.AsNoTracking().Where(u => u.SonucTur == null && u.MumBaslangici < oncesi)
            .OrderBy(u => u.MumBaslangici).Take(adet).ToListAsync(iptal);
        return [.. k.Select(u => new AcikUyari(u.Id, new Sembol(u.Sembol), (ZamanDilimi)u.Dilim, (Yon)u.Yon, u.MumBaslangici, u.Giris, u.Stop, u.IlkHedef))];
    }

    public async Task YazAsync(long uyariId, UyariSonucu s, CancellationToken iptal)
    {
        await using var db = fabrika.AcPiyasa();
        // Sonuç bir kez yazılır; sonradan değişmez.
        await db.Uyarilar.Where(u => u.Id == uyariId && u.SonucTur == null).ExecuteUpdateAsync(x => x
            .SetProperty(u => u.SonucTur, (short)s.Tur).SetProperty(u => u.SonucZamani, s.Zaman)
            .SetProperty(u => u.SonucGetiri, s.Getiri).SetProperty(u => u.SonucR, s.RKati), iptal);
    }

    /// <summary>Verilen payların, verilen andan sonraki sonuçlanmış uyarıları ve açık kalan sayısı.</summary>
    public async Task<(IReadOnlyList<SonuclanmisUyari> Sonuclanan, int Acik)> RaporVerisiAsync(IReadOnlyCollection<string> semboller, DateTimeOffset sonra, CancellationToken iptal)
    {
        await using var db = fabrika.AcPiyasa();
        var k = await db.Uyarilar.AsNoTracking().Where(u => semboller.Contains(u.Sembol) && u.MumBaslangici >= sonra).ToListAsync(iptal);
        var sonuclanan = k.Where(u => u.SonucTur != null).Select(u => new SonuclanmisUyari(u.Sembol, (ZamanDilimi)u.Dilim, (Yon)u.Yon, u.Puan,
            JsonSerializer.Deserialize<List<string>>(u.Tetikler) ?? [],
            new UyariSonucu((UyariSonucTuru)u.SonucTur!.Value, u.SonucZamani!.Value, u.SonucGetiri ?? 0, u.SonucR ?? 0),
            u.Giris > 0 ? Math.Abs(u.Giris - u.Stop) / u.Giris : 0)).ToList();
        return (sonuclanan, k.Count(u => u.SonucTur == null));
    }
}

public sealed class ServisDurumuDeposu(VeriTabaniFabrikasi fabrika) : IServisDurumuDeposu
{
    public async Task YazAsync(ServisDurumu d, CancellationToken iptal)
    {
        await using var db = fabrika.AcPiyasa();
        await db.Database.ExecuteSqlInterpolatedAsync($"""
            INSERT INTO servis_durumu (ad, son_mum, son_calisma, durum) VALUES ({d.Ad}, {d.SonMum}, {d.SonCalisma}, {d.Durum})
            ON CONFLICT (ad) DO UPDATE SET son_mum = EXCLUDED.son_mum, son_calisma = EXCLUDED.son_calisma, durum = EXCLUDED.durum
            """, iptal);
    }

    public async Task<ServisDurumu?> OkuAsync(string ad, CancellationToken iptal)
    {
        await using var db = fabrika.AcPiyasa();
        var k = await db.ServisDurumu.AsNoTracking().SingleOrDefaultAsync(x => x.Ad == ad, iptal);
        return k is null ? null : new ServisDurumu(k.Ad, k.SonMum, k.SonCalisma, k.Durum);
    }
}

/// <summary>
/// Tüm hesapların izleme listelerindeki payların birleşimi. Arka plan servisi hesap kapsamı taşımaz; bu yüzden
/// izleme listesi değiştikçe tetikleyiciyle güncellenen ortak tablodan yalnız semboller okunur (hesap bilgisi yok).
/// </summary>
public sealed class IzlenenSemboller(VeriTabaniFabrikasi fabrika) : IIzlenenSemboller
{
    public async Task<IReadOnlyList<Sembol>> OkuAsync(CancellationToken iptal)
    {
        await using var db = fabrika.AcPiyasa();
        var kodlar = await db.Database.SqlQuery<string>($"SELECT sembol AS \"Value\" FROM izlenen_semboller()").ToListAsync(iptal);
        return [.. kodlar.Select(k => new Sembol(k))];
    }
}
