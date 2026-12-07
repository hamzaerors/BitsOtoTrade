using BitsOtoTrade.Application.Zaman;
using BitsOtoTrade.Domain.Piyasa;
using BitsOtoTrade.Domain.Seans;

namespace BitsOtoTrade.Adapters.Yahoo;

public sealed record IndirmeSonucu(IReadOnlyList<Mum> Mumlar, IReadOnlyList<string> Hatalar);

/// <summary>
/// Geriye dönük test için Yahoo'dan toplu indirme: her pay için günlük (varsayılan 600 gün: 250 işlem günü ısınma + test) ve
/// 5 dakikalık (Yahoo sınırı: son 60 işlem günü, PRJ-0004 T28). Pay başına ayrı hata: biri başarısız olursa diğerleri yine indirilir.
/// </summary>
public static class YahooIndirici
{
    public static async Task<IndirmeSonucu> IndirAsync(YahooPiyasaVerisi kaynak, ISaat saat, IReadOnlyList<Sembol> paylar,
        int gunlukGun = 600, int besDakikaGun = 100, CancellationToken iptal = default, IReadOnlyList<Sembol>? ekler = null)
    {
        var mumlar = new List<Mum>();
        var hatalar = new List<string>();
        var simdi = saat.SimdiUtc;
        // Ekler (ör. BIST 100, T28) payların yanında indirilir; alınamazsa hata listesine yazılır, test yine çalışır.
        foreach (var p in paylar.Concat(ekler ?? []).Distinct())
        {
            try
            {
                var gunluk = await kaynak.GecmisMumlarAsync(p, ZamanDilimi.BirGun, simdi.AddDays(-gunlukGun), simdi, iptal);
                var bes = await kaynak.GecmisMumlarAsync(p, ZamanDilimi.BesDakika, simdi.AddDays(-besDakikaGun), simdi, iptal);
                if (gunluk.Count == 0 && bes.Count == 0) { hatalar.Add($"{p}: veri yok (sembol doğru mu?)."); continue; }
                mumlar.AddRange(gunluk);
                mumlar.AddRange(bes);
            }
            catch (Exception e) when (e is HttpRequestException or YahooHatasi or System.Text.Json.JsonException)
            {
                hatalar.Add($"{p}: {e.Message}");
            }
        }
        return new(mumlar, hatalar);
    }

    /// <summary>İndirilen 5 dakikalık verinin kapsadığı ilk ve son işlem günü (yoksa null).</summary>
    public static (DateOnly Ilk, DateOnly Son)? BesDakikaKapsami(IEnumerable<Mum> mumlar)
    {
        var gunler = mumlar.Where(m => m.Dilim == ZamanDilimi.BesDakika).Select(m => IstanbulSaati.TarihVeSaat(m.Baslangic).Tarih).ToList();
        return gunler.Count == 0 ? null : (gunler.Min(), gunler.Max());
    }
}
