using BitsOtoTrade.Application.Rapor;
using BitsOtoTrade.Application.Veri;
using BitsOtoTrade.Domain.Islem;
using BitsOtoTrade.Domain.Piyasa;
using BitsOtoTrade.Domain.Seans;

namespace BitsOtoTrade.Adapters.Simulation.GeriTest;

/// <summary>
/// Hazır mumlarla (Yahoo indirmesi ya da CSV) geriye dönük testi çalıştırıp ekranda gösterilecek raporu üretir (PRJ-0004 T26).
/// Motor, kurallar ve maliyetler <see cref="GeriTestMotoru"/> ile aynıdır; bu sınıf yalnız dönemi belirler ve sonucu biçimler.
/// </summary>
public static class GeriTestRaporlayici
{
    /// <summary>Saatlik göstergelerin ısınması için gereken 5 dakikalık geçmiş (işlem günü; <see cref="GecmisYukleyici"/>).</summary>
    public const int IsinmaGunu = GecmisYukleyici.GerekenSaatlik / 8 + 2;

    /// <summary>
    /// Test dönemi: verilmeyen başlangıç, 5 dakikalık verinin ilk gününden ısınma kadar sonrası; verilmeyen bitiş, son 5 dakikalık gün.
    /// Isınmaya yetecek veri yoksa açıklamalı hata.
    /// </summary>
    public static (DateOnly Baslangic, DateOnly Bitis) Donem(IReadOnlyList<Mum> mumlar, SeansTakvimi takvim, DateOnly? baslangic, DateOnly? bitis)
    {
        var gunler = mumlar.Where(m => m.Dilim == ZamanDilimi.BesDakika).Select(m => IstanbulSaati.TarihVeSaat(m.Baslangic).Tarih).ToList();
        if (gunler.Count == 0) throw new InvalidOperationException("5 dakikalık veri yok.");
        var enErken = IslemGunuSonra(takvim, gunler.Min(), IsinmaGunu);
        var bas = baslangic ?? enErken;
        var bit = bitis is { } b && b < gunler.Max() ? b : gunler.Max();
        if (bas < enErken)
            throw new InvalidOperationException($"Başlangıç en erken {enErken:dd.MM.yyyy} olabilir: göstergelerin ısınması için {IsinmaGunu} işlem günü 5 dakikalık geçmiş gerekir.");
        if (bas > bit) throw new InvalidOperationException($"Seçilen dönemde test edilecek gün yok (veri {gunler.Max():dd.MM.yyyy} tarihine kadar).");
        return (bas, bit);
    }

    public static async Task<GeriTestRaporu> CalistirAsync(IReadOnlyList<Mum> mumlar, string kaynakAdi, SeansTakvimi takvim, GeriTestTalebi talep,
        CancellationToken iptal = default)
    {
        var (bas, bit) = Donem(mumlar, takvim, talep.Baslangic, talep.Bitis);
        var strateji = (talep.Strateji ?? StratejiSecimi.Varsayilan).Ayarlar;
        var s = await GeriTestMotoru.CalistirAsync(new ListePiyasaVerisi(mumlar), takvim,
            new GeriTestAyarlari(talep.Paylar, bas, bit, talep.Tutar, talep.AlimOrani, VeriKaynagi: kaynakAdi, Strateji: strateji), iptal);
        var donem = s.Donemler[0];
        var ilk = IstanbulSaati.Utc(bas, TimeOnly.MinValue);
        var son = IstanbulSaati.Utc(bit.AddDays(1), TimeOnly.MinValue);
        var paylar = talep.Paylar.ToHashSet();
        return new GeriTestRaporu(
            kaynakAdi,
            [.. talep.Paylar.Select(p => p.Kod)],
            bas,
            bit,
            s.IslemGunu,
            donem.UyariSayisi,
            donem.Performans,
            GidisDonusler.Olustur(s.Gerceklesmeler),
            [.. s.Gerceklesmeler.OrderBy(g => g.Zaman).Select(g => new GeriTestGerceklesmesi(g.Sembol.Kod, g.Yon == IslemYonu.Al ? "al" : "sat",
                g.Adet, g.Fiyat, g.Komisyon, g.Zaman, g.Neden, g.UyariId))],
            [.. s.Olaylar.Where(o => o.Tur != RiskOlayiTuru.GunBasladi).OrderBy(o => o.Zaman)
                .Select(o => new GeriTestOlayi(o.Zaman, o.Tur.ToString(), o.Sembol?.Kod, o.Aciklama))],
            [.. mumlar.Where(m => m.Dilim == ZamanDilimi.BesDakika && paylar.Contains(m.Sembol) && m.Baslangic >= ilk && m.Baslangic < son)
                .OrderBy(m => m.Sembol.Kod).ThenBy(m => m.Baslangic)
                .Select(m => new GeriTestMumu(m.Sembol.Kod, m.Baslangic, m.Acilis, m.EnYuksek, m.EnDusuk, m.Kapanis, m.Hacim))],
            GeriTestMotoru.StratejiMetni(strateji), s.Gunler, s.Kiyas);
    }

    public static DateOnly IslemGunuSonra(SeansTakvimi takvim, DateOnly gun, int islemGunu)
    {
        for (var n = 0; n < islemGunu; )
        {
            gun = gun.AddDays(1);
            if (takvim.GunTuru(gun) != SeansGunuTuru.Tatil) n++;
        }
        return gun;
    }
}
