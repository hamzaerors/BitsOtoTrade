using System.Text.Json;
using BitsOtoTrade.Application.Islem;
using BitsOtoTrade.Domain.Islem;
using BitsOtoTrade.Domain.Piyasa;
using BitsOtoTrade.Infrastructure.Veri;
using BitsOtoTrade.Infrastructure.Veri.Kayitlar;
using Microsoft.EntityFrameworkCore;

namespace BitsOtoTrade.Infrastructure.Depolar;

/// <summary>
/// Demo oturumları, işlem durumu, gerçekleşmeler, risk olayları ve para hareketleri. Her çağrı yalnız verilen
/// hesabın kapsamında çalışır (RLS). Çalışan oturumların listesi, tetikleyiciyle güncellenen ortak
/// <c>aktif_demolar</c> tablosundan okunur (yalnız hesap ve oturum kimliği; tutar ya da işlem bilgisi yok).
/// </summary>
public sealed class IslemDeposu(VeriTabaniFabrikasi fabrika) : IIslemDeposu
{
    private static readonly System.Globalization.CultureInfo Tr = System.Globalization.CultureInfo.GetCultureInfo("tr-TR");
    private static string M(FormattableString f) => f.ToString(Tr);

    public async Task<IReadOnlyList<AktifDemo>> AktifDemolarAsync(CancellationToken iptal)
    {
        await using var db = fabrika.AcPiyasa();
        return await db.Database.SqlQuery<AktifDemo>($"SELECT hesap_id AS \"HesapId\", oturum_id AS \"OturumId\", bitis_siniri AS \"BitisSiniri\", analiz_ufku AS \"AnalizUfku\", strateji_profili AS \"StratejiProfili\", bist_filtresi AS \"BistFiltresi\", gece_tasima AS \"GeceTasima\", moduller AS \"Moduller\" FROM aktif_demolar ORDER BY hesap_id")
            .ToListAsync(iptal);
    }

    public async Task<long> OturumBaslatAsync(Guid hesapId, decimal tutar, DateTimeOffset an, DateTimeOffset? bitisSiniri, CancellationToken iptal,
        StratejiSecimi? strateji = null)
    {
        DemoKurallari.TutariDogrula(tutar);
        await using var db = fabrika.Ac(HesapKapsami.Tek(hesapId));
        await using var tx = await db.Database.BeginTransactionAsync(iptal);
        if (await db.DemoOturumlari.AnyAsync(o => o.HesapId == hesapId && o.Bitis == null, iptal))
            throw new InvalidOperationException("Bu hesapta çalışan bir Demo oturumu var; önce durdurun.");
        var secim = strateji ?? StratejiSecimi.Varsayilan;
        var oturum = new DemoOturumuKaydi
        {
            HesapId = hesapId, BaslangicTutari = tutar, Baslangic = an, BitisSiniri = bitisSiniri,
            AnalizUfku = (short)secim.Ufuk, StratejiProfili = (short)secim.Profil, BistFiltresi = secim.BistFiltresi, GeceTasima = secim.GeceTasima,
            Moduller = secim.Moduller is { } m ? ModulKodu.Yaz(m) : null,
        };
        db.DemoOturumlari.Add(oturum);
        await db.SaveChangesAsync(iptal);

        var belge = DurumBelgesi.Yaz(HesapDurumu.Yeni(hesapId, tutar));
        var mevcut = await db.IslemDurumlari.SingleOrDefaultAsync(x => x.HesapId == hesapId, iptal);
        if (mevcut is null) db.IslemDurumlari.Add(new IslemDurumuKaydi { HesapId = hesapId, OturumId = oturum.Id, Durum = belge, Guncelleme = an });
        else { mevcut.OturumId = oturum.Id; mevcut.Durum = belge; mevcut.Guncelleme = an; }
        db.RiskOlaylari.Add(new RiskOlayiKaydi { HesapId = hesapId, OturumId = oturum.Id, Zaman = an, Tur = (short)RiskOlayiTuru.DemoBasladi,
            Aciklama = M($"Demo başladı: sanal tutar {tutar:N2} ₺") + (bitisSiniri is { } b ? M($", bitiş {b:dd.MM.yyyy HH:mm} UTC.") : ", süre sınırı yok.") });
        await db.SaveChangesAsync(iptal);
        await tx.CommitAsync(iptal);
        return oturum.Id;
    }

    public async Task<bool> GuncelleAsync(Guid hesapId, Func<long, HesapDurumu, IslemKaydi?> islem, CancellationToken iptal)
    {
        await using var db = fabrika.Ac(HesapKapsami.Tek(hesapId));
        await using var tx = await db.Database.BeginTransactionAsync(iptal);
        var kayit = await KilitleAsync(db, hesapId, iptal);
        if (kayit is null) return false;
        var calisiyor = await db.DemoOturumlari.AnyAsync(o => o.Id == kayit.OturumId && o.Bitis == null, iptal);
        if (!calisiyor) return false;

        var durum = DurumBelgesi.Coz(kayit.Durum, hesapId);
        var sonuc = islem(kayit.OturumId, durum);
        if (sonuc is null) return true;

        kayit.Durum = DurumBelgesi.Yaz(durum);
        kayit.Guncelleme = sonuc.Olaylar.Select(o => o.Zaman).Concat(sonuc.Gerceklesmeler.Select(g => g.Zaman)).DefaultIfEmpty(DateTimeOffset.UtcNow).Max();
        foreach (var g in sonuc.Gerceklesmeler)
            db.Islemler.Add(new IslemGecmisiKaydi
            {
                HesapId = hesapId, OturumId = kayit.OturumId, EmirKimligi = g.IstemciEmirKimligi, Sembol = g.Sembol.Kod, Yon = (short)g.Yon,
                Adet = g.Adet, Fiyat = g.Fiyat, Komisyon = g.Komisyon, Zaman = g.Zaman, Neden = Kisalt(g.Neden, 200), UyariId = g.UyariId,
            });
        foreach (var o in sonuc.Olaylar)
            db.RiskOlaylari.Add(new RiskOlayiKaydi
            {
                HesapId = hesapId, OturumId = kayit.OturumId, Zaman = o.Zaman, Tur = (short)o.Tur, Sembol = o.Sembol?.Kod, Aciklama = Kisalt(o.Aciklama, 500),
                Tutar = o.Tutar, Sinir = o.Sinir,
            });
        if (sonuc.Gunluk is { } gs)
        {
            // Gün özeti her işlemde güncellenir (aynı satır); oturum değişse de gün başına tek satır.
            var mevcut = await db.GunlukSonuclar.SingleOrDefaultAsync(x => x.HesapId == hesapId && x.Gun == gs.Gun, iptal);
            if (mevcut is null) db.GunlukSonuclar.Add(mevcut = new GunlukSonucKaydi { HesapId = hesapId, Gun = gs.Gun });
            (mevcut.OturumId, mevcut.GunBasi, mevcut.Son, mevcut.EnYuksek, mevcut.EnDusuk, mevcut.Zirve) =
                (kayit.OturumId, gs.GunBasi, gs.Son, gs.EnYuksek, gs.EnDusuk, gs.Zirve);
        }
        if (sonuc.ParaHareketi is { } tutar)
            db.ParaHareketleri.Add(new ParaHareketiKaydi { HesapId = hesapId, OturumId = kayit.OturumId, Tutar = tutar, Zaman = kayit.Guncelleme });
        await db.SaveChangesAsync(iptal);
        await tx.CommitAsync(iptal);
        return true;
    }

    public async Task OturumuBitirAsync(Guid hesapId, string neden, DateTimeOffset an, RiskAyarlari ayar, CancellationToken iptal)
    {
        await using var db = fabrika.Ac(HesapKapsami.Tek(hesapId));
        await using var tx = await db.Database.BeginTransactionAsync(iptal);
        var kayit = await KilitleAsync(db, hesapId, iptal);
        if (kayit is null) return;
        var oturum = await db.DemoOturumlari.SingleOrDefaultAsync(o => o.Id == kayit.OturumId && o.Bitis == null, iptal);
        if (oturum is null) return;
        var durum = DurumBelgesi.Coz(kayit.Durum, hesapId);
        oturum.Bitis = an;
        oturum.BitisNedeni = Kisalt(neden, 200);
        oturum.SonucTutari = Math.Round(durum.Deger(ayar), 2);
        db.RiskOlaylari.Add(new RiskOlayiKaydi { HesapId = hesapId, OturumId = oturum.Id, Zaman = an, Tur = (short)RiskOlayiTuru.DemoBitti,
            Aciklama = M($"Demo bitti ({oturum.BitisNedeni}): sonuç {oturum.SonucTutari:N2} ₺, başlangıç {oturum.BaslangicTutari:N2} ₺.") });
        await db.SaveChangesAsync(iptal);
        await tx.CommitAsync(iptal);
    }

    public async Task<IReadOnlyDictionary<Sembol, decimal?>> AlimOranlariAsync(Guid hesapId, CancellationToken iptal)
    {
        await using var db = fabrika.Ac(HesapKapsami.Tek(hesapId));
        var liste = await db.IzlemeListesi.AsNoTracking().Where(x => x.HesapId == hesapId).ToListAsync(iptal);
        return liste.ToDictionary(x => new Sembol(x.Sembol), x => x.AlimOrani);
    }

    // ---- Ekran okumaları (API) ----

    public async Task<IReadOnlyList<DemoOturumuKaydi>> OturumlarAsync(Guid hesapId, CancellationToken iptal)
    {
        await using var db = fabrika.Ac(HesapKapsami.Tek(hesapId));
        return await db.DemoOturumlari.AsNoTracking().Where(o => o.HesapId == hesapId).OrderByDescending(o => o.Baslangic).ToListAsync(iptal);
    }

    /// <summary>Son (çalışan ya da biten) oturumun durumu.</summary>
    public async Task<(DemoOturumuKaydi Oturum, HesapDurumu Durum)?> SonDurumAsync(Guid hesapId, CancellationToken iptal)
    {
        await using var db = fabrika.Ac(HesapKapsami.Tek(hesapId));
        var kayit = await db.IslemDurumlari.AsNoTracking().SingleOrDefaultAsync(x => x.HesapId == hesapId, iptal);
        if (kayit is null) return null;
        var oturum = await db.DemoOturumlari.AsNoTracking().SingleAsync(o => o.Id == kayit.OturumId, iptal);
        return (oturum, DurumBelgesi.Coz(kayit.Durum, hesapId));
    }

    public async Task<IReadOnlyList<IslemGecmisiKaydi>> IslemlerAsync(Guid hesapId, long oturumId, CancellationToken iptal)
    {
        await using var db = fabrika.Ac(HesapKapsami.Tek(hesapId));
        return await db.Islemler.AsNoTracking().Where(x => x.HesapId == hesapId && x.OturumId == oturumId).OrderBy(x => x.Zaman).ThenBy(x => x.Id).ToListAsync(iptal);
    }

    public async Task<IReadOnlyList<GunlukSonucKaydi>> GunlukSonuclarAsync(Guid hesapId, long oturumId, CancellationToken iptal)
    {
        await using var db = fabrika.Ac(HesapKapsami.Tek(hesapId));
        return await db.GunlukSonuclar.AsNoTracking().Where(x => x.HesapId == hesapId && x.OturumId == oturumId).OrderBy(x => x.Gun).ToListAsync(iptal);
    }

    public async Task<IReadOnlyList<RiskOlayiKaydi>> OlaylarAsync(Guid hesapId, long oturumId, int adet, CancellationToken iptal)
    {
        await using var db = fabrika.Ac(HesapKapsami.Tek(hesapId));
        return await db.RiskOlaylari.AsNoTracking().Where(x => x.HesapId == hesapId && x.OturumId == oturumId)
            .OrderByDescending(x => x.Zaman).ThenByDescending(x => x.Id).Take(adet).ToListAsync(iptal);
    }

    private static Task<IslemDurumuKaydi?> KilitleAsync(BitsOtoDbContext db, Guid hesapId, CancellationToken iptal) =>
        db.IslemDurumlari.FromSqlInterpolated($"SELECT * FROM islem_durumlari WHERE hesap_id = {hesapId} FOR UPDATE").SingleOrDefaultAsync(iptal);

    private static string Kisalt(string s, int n) => s.Length <= n ? s : s[..n];
}

/// <summary><see cref="HesapDurumu"/>'nun JSON biçimi (jsonb). Alan eklemek geriye uyumludur; eksik alan varsayılanı alır.</summary>
internal static class DurumBelgesi
{
    private sealed record PozisyonB(string Sembol, long Adet, decimal OrtalamaMaliyet, decimal Stop, decimal IlkStop, decimal SonFiyat, DateTimeOffset GirisZamani, long? UyariId,
        decimal EnYuksekKapanis = 0, bool HedefSatildi = false, int TasinanGun = 0);
    private sealed record EmirB(Guid Kimlik, string Sembol, IslemYonu Yon, long Adet, decimal? LimitFiyat, decimal Stop, DateTimeOffset Verilis, int GecenMum, string Neden, long? UyariId);
    private sealed record Belge(
        decimal Nakit, decimal YatirimTutari, decimal Zirve, DateOnly? Gun, decimal GunBasiTutari, decimal GunIciZirveKar, decimal? KorumaCizgisi,
        bool KismiSatisYapildi, bool GunKapandi, string? GunKapanisNedeni, bool Durduruldu, int BugunAlim, List<string> BugunStopOlanlar,
        List<PozisyonB> Pozisyonlar, List<EmirB> Bekleyenler, bool AlimDurduruldu = false, bool Kapatiliyor = false,
        decimal GunIciEnYuksek = 0, decimal GunIciEnDusuk = 0, bool GunHedefineUlasti = false, int BugunArdisikZarar = 0);

    private static readonly JsonSerializerOptions Secenek = new(JsonSerializerDefaults.Web);

    public static string Yaz(HesapDurumu d) => JsonSerializer.Serialize(new Belge(
        d.Nakit, d.YatirimTutari, d.Zirve, d.Gun, d.GunBasiTutari, d.GunIciZirveKar, d.KorumaCizgisi, d.KismiSatisYapildi, d.GunKapandi,
        d.GunKapanisNedeni, d.Durduruldu, d.BugunAlim, [.. d.BugunStopOlanlar.Select(s => s.Kod)],
        [.. d.Pozisyonlar.Values.Select(p => new PozisyonB(p.Sembol.Kod, p.Adet, p.OrtalamaMaliyet, p.Stop, p.IlkStop, p.SonFiyat, p.GirisZamani, p.UyariId, p.EnYuksekKapanis, p.HedefSatildi, p.TasinanGun))],
        [.. d.Bekleyenler.Select(e => new EmirB(e.IstemciEmirKimligi, e.Sembol.Kod, e.Yon, e.Adet, e.LimitFiyat, e.Stop, e.Verilis, e.GecenMum, e.Neden, e.UyariId))],
        d.AlimDurduruldu, d.Kapatiliyor, d.GunIciEnYuksek, d.GunIciEnDusuk, d.GunHedefineUlasti, d.BugunArdisikZarar), Secenek);

    public static HesapDurumu Coz(string json, Guid hesapId)
    {
        var b = JsonSerializer.Deserialize<Belge>(json, Secenek) ?? throw new InvalidOperationException("İşlem durumu okunamadı.");
        var d = new HesapDurumu
        {
            HesapId = hesapId, Nakit = b.Nakit, YatirimTutari = b.YatirimTutari, Zirve = b.Zirve, Gun = b.Gun, GunBasiTutari = b.GunBasiTutari,
            GunIciZirveKar = b.GunIciZirveKar, KorumaCizgisi = b.KorumaCizgisi, KismiSatisYapildi = b.KismiSatisYapildi, GunKapandi = b.GunKapandi,
            GunKapanisNedeni = b.GunKapanisNedeni, Durduruldu = b.Durduruldu, BugunAlim = b.BugunAlim,
            AlimDurduruldu = b.AlimDurduruldu, Kapatiliyor = b.Kapatiliyor, GunIciEnYuksek = b.GunIciEnYuksek, GunIciEnDusuk = b.GunIciEnDusuk,
            GunHedefineUlasti = b.GunHedefineUlasti, BugunArdisikZarar = b.BugunArdisikZarar,
            BugunStopOlanlar = [.. (b.BugunStopOlanlar ?? []).Select(k => new Sembol(k))],
            Bekleyenler = [.. (b.Bekleyenler ?? []).Select(e => new BekleyenEmir
            {
                IstemciEmirKimligi = e.Kimlik, Sembol = new Sembol(e.Sembol), Yon = e.Yon, Adet = e.Adet, LimitFiyat = e.LimitFiyat, Stop = e.Stop,
                Verilis = e.Verilis, GecenMum = e.GecenMum, Neden = e.Neden, UyariId = e.UyariId,
            })],
        };
        foreach (var p in b.Pozisyonlar ?? [])
            d.Pozisyonlar[new Sembol(p.Sembol)] = new Pozisyon
            {
                Sembol = new Sembol(p.Sembol), Adet = p.Adet, OrtalamaMaliyet = p.OrtalamaMaliyet, Stop = p.Stop, IlkStop = p.IlkStop,
                SonFiyat = p.SonFiyat, GirisZamani = p.GirisZamani, UyariId = p.UyariId,
                // Eski kayıtta alan yoksa en yüksek kapanış en az maliyet ve son fiyattır.
                EnYuksekKapanis = Math.Max(p.EnYuksekKapanis, Math.Max(p.OrtalamaMaliyet, p.SonFiyat)), HedefSatildi = p.HedefSatildi,
                TasinanGun = p.TasinanGun,
            };
        return d;
    }
}
