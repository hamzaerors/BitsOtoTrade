using System.Text.RegularExpressions;
using BitsOtoTrade.Domain.Islem;
using BitsOtoTrade.Domain.Piyasa;

namespace BitsOtoTrade.Application.Rapor;

// ---- Ekrandan başlatılan geriye dönük test (PRJ-0004 T26) ----
// API isteği kaydeder; Worker (geri test motoruna ve Yahoo'ya yalnız o bağlanır) testi çalıştırıp sonucu yazar; ekran sonucu gösterir.

/// <summary>Kullanıcının istediği test. Tarihler boşsa verinin izin verdiği en uzun dönem (ısınmadan sonraki ilk gün → son kapanmış gün).</summary>
/// T27: analiz ufku ve strateji profili (boşsa gün içi, geliştirilmiş).
public sealed record GeriTestTalebi(IReadOnlyList<Sembol> Paylar, DateOnly? Baslangic, DateOnly? Bitis, decimal Tutar, decimal AlimOrani,
    StratejiSecimi? Strateji = null);

public enum GeriTestDurumu : short { Bekliyor = 0, Calisiyor = 1, Tamamlandi = 2, Hata = 3 }

/// <summary>Bir gidiş-dönüş işlem: ilk alıştan pozisyon sıfırlanana kadar. Fiyatlar adet ağırlıklı ortalama; net = brüt − komisyon.</summary>
public sealed record GidisDonus(
    string Sembol, DateTimeOffset Alis, decimal AlisFiyati, DateTimeOffset Satis, decimal SatisFiyati, long Adet,
    decimal Brut, decimal Komisyon, decimal Net, string CikisNedeni, int SatisSayisi, long? UyariId);

public sealed record GeriTestGerceklesmesi(string Sembol, string Yon, long Adet, decimal Fiyat, decimal Komisyon, DateTimeOffset Zaman, string Neden, long? UyariId);

public sealed record GeriTestMumu(string Sembol, DateTimeOffset Baslangic, decimal Acilis, decimal EnYuksek, decimal EnDusuk, decimal Kapanis, long Hacim);

public sealed record GeriTestOlayi(DateTimeOffset Zaman, string Tur, string? Sembol, string Aciklama);

/// <summary>Testin ekranda gösterilen sonucu (veritabanında JSON olarak saklanır).</summary>
public sealed record GeriTestRaporu(
    string VeriKaynagi,
    IReadOnlyList<string> Paylar,
    DateOnly Baslangic,
    DateOnly Bitis,
    int IslemGunu,
    int UyariSayisi,
    PerformansOzeti Performans,
    IReadOnlyList<GidisDonus> Islemler,
    IReadOnlyList<GeriTestGerceklesmesi> Gerceklesmeler,
    IReadOnlyList<GeriTestOlayi> Olaylar,
    IReadOnlyList<GeriTestMumu> Mumlar,
    string? Strateji = null,
    IReadOnlyList<GunlukSonuc>? Gunler = null,
    Kiyas? Kiyas = null);

/// <summary>Listede görünen satır; rapor yalnız tamamlanmış testte vardır.</summary>
public sealed record GeriTestKaydiOzeti(
    long Id, GeriTestDurumu Durum, IReadOnlyList<string> Paylar, DateOnly? Baslangic, DateOnly? Bitis, decimal Tutar, decimal AlimOrani,
    DateTimeOffset Olusturma, DateTimeOffset Guncelleme, string? Hata, StratejiSecimi? Strateji = null);

/// <summary>Worker'ın işleyeceği test (keşif tablosundan; kullanıcı kimliği yalnız kapsam açmak için).</summary>
public sealed record BekleyenGeriTest(long Id, Guid KullaniciId);

/// <summary>Ekrandan başlatılan testlerin kaydı. Kullanıcı verisi yalnız o kullanıcının kapsamında okunur ve yazılır (RLS).</summary>
public interface IGeriTestDeposu
{
    Task<IReadOnlyList<BekleyenGeriTest>> BekleyenlerAsync(CancellationToken iptal);

    /// <summary>Testi "çalışıyor" yapar ve talebi döner; kayıt yoksa ya da tamamlanmışsa null.</summary>
    Task<GeriTestTalebi?> BaslatAsync(Guid kullanici, long id, DateTimeOffset an, CancellationToken iptal);

    Task TamamlaAsync(Guid kullanici, long id, GeriTestRaporu rapor, DateTimeOffset an, CancellationToken iptal);

    Task HataYazAsync(Guid kullanici, long id, string hata, DateTimeOffset an, CancellationToken iptal);
}

/// <summary>İstek sınırları: Yahoo'ya ve Worker'a yük bindirmemek, saklanan sonucu küçük tutmak için.</summary>
public static partial class GeriTestKurallari
{
    public const int EnCokPay = 10;
    public const int EnCokBekleyen = 1;
    public const int SaklananTest = 20;
    public const decimal EnAzTutar = 1_000m;
    public const decimal EnCokTutar = 100_000_000m;

    /// <summary>Talebi doğrular; hata varsa açıklamasını döner.</summary>
    public static string? Dogrula(IReadOnlyList<string> paylar, DateOnly? baslangic, DateOnly? bitis, decimal tutar, decimal? alimOrani,
        DateOnly bugun, out GeriTestTalebi? talep)
    {
        talep = null;
        var temiz = paylar.Select(p => p?.Trim().ToUpperInvariant() ?? "").Where(p => p.Length > 0).Distinct().ToList();
        if (temiz.Count == 0) return "En az bir pay seçin.";
        if (temiz.Count > EnCokPay) return $"En çok {EnCokPay} pay seçilebilir.";
        if (temiz.FirstOrDefault(p => !PayKodu().IsMatch(p)) is { } hatali) return $"Geçersiz pay kodu: {hatali}.";
        if (tutar < EnAzTutar || tutar > EnCokTutar) return $"Sanal tutar {EnAzTutar:N0} ile {EnCokTutar:N0} ₺ arasında olmalı.";
        var oran = alimOrani ?? Math.Round(1m / temiz.Count, 4);
        if (oran <= 0 || oran > 1) return "Alım oranı 0 ile 1 arasında olmalı (0,2 = pay başına tutarın %20'si).";
        if (baslangic is { } b && bitis is { } s && s < b) return "Bitiş başlangıçtan önce olamaz.";
        if (bitis is { } bt && bt > bugun) return "Bitiş bugünden sonra olamaz.";
        talep = new GeriTestTalebi([.. temiz.Select(p => new Sembol(p))], baslangic, bitis, tutar, oran);
        return null;
    }

    [GeneratedRegex("^[A-Z][A-Z0-9]{2,5}$")]
    private static partial Regex PayKodu();
}

public static class GidisDonusler
{
    /// <summary>
    /// Gerçekleşmeleri pay bazında gidiş-dönüşlere ayırır: ilk alıştan pozisyon sıfırlanana kadar (kısmi kâr almalar dahil) tek işlem.
    /// Kapanmamış pozisyon (test sonunda açık) listeye girmez. Brüt = satış tutarı − alış tutarı; komisyon alış + satış.
    /// </summary>
    public static IReadOnlyList<GidisDonus> Olustur(IEnumerable<Gerceklesme> gerceklesmeler)
    {
        var sonuc = new List<GidisDonus>();
        foreach (var g in gerceklesmeler.GroupBy(x => x.Sembol))
        {
            Gerceklesme? ilk = null;
            long elde = 0, alinan = 0, satilan = 0;
            decimal alisTutari = 0, satisTutari = 0, komisyon = 0;
            var satisSayisi = 0;
            foreach (var x in g.OrderBy(x => x.Zaman).ThenBy(x => x.Yon))
            {
                if (x.Yon == IslemYonu.Al)
                {
                    ilk ??= x;
                    elde += x.Adet;
                    alinan += x.Adet;
                    alisTutari += x.Adet * x.Fiyat;
                    komisyon += x.Komisyon;
                    continue;
                }
                if (ilk is null) continue;
                elde -= x.Adet;
                satilan += x.Adet;
                satisTutari += x.Adet * x.Fiyat;
                komisyon += x.Komisyon;
                satisSayisi++;
                if (elde > 0) continue;
                var brut = Math.Round(satisTutari - alisTutari, 2, MidpointRounding.AwayFromZero);
                var kom = Math.Round(komisyon, 2, MidpointRounding.AwayFromZero);
                sonuc.Add(new GidisDonus(g.Key.Kod, ilk.Zaman, Math.Round(alisTutari / alinan, 4), x.Zaman, Math.Round(satisTutari / satilan, 4),
                    alinan, brut, kom, brut - kom, x.Neden, satisSayisi, ilk.UyariId));
                (ilk, elde, alinan, satilan, alisTutari, satisTutari, komisyon, satisSayisi) = (null, 0, 0, 0, 0, 0, 0, 0);
            }
        }
        return [.. sonuc.OrderBy(i => i.Alis).ThenBy(i => i.Sembol)];
    }
}
