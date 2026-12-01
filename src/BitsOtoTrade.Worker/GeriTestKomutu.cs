using System.Globalization;
using BitsOtoTrade.Adapters.Simulation.GeriTest;
using BitsOtoTrade.Adapters.Simulation.Veri;
using BitsOtoTrade.Adapters.Simulation.Zaman;
using BitsOtoTrade.Application.Veri;
using BitsOtoTrade.Domain.Piyasa;
using BitsOtoTrade.Domain.Seans;

namespace BitsOtoTrade.Worker;

/// <summary>
/// Geriye dönük test komutu (G-18). Veritabanı kullanmaz; sonuç klasöre yazılır.
/// <code>
/// dotnet run --project src/BitsOtoTrade.Worker -- geri-test --paylar THYAO,GARAN --baslangic 2026-09-01 --bitis 2026-11-27
///     [--ayrim 2026-11-01] [--tutar 100000] [--oran 0,2] [--csv mumlar.csv] [--cikti klasör]
/// </code>
/// CSV verilmezse yapay veri kullanılır (yalnız yazılım denemesi). CSV, göstergelerin ısınması için başlangıçtan önceki geçmişi de
/// içermelidir: en az 250 işlem günü günlük ve ~33 işlem günü 5 dakikalık mum.
/// </summary>
public static class GeriTestKomutu
{
    public static async Task<int> CalistirAsync(string[] args, SeansTakvimi takvim)
    {
        string? Al(string ad) { var i = Array.IndexOf(args, ad); return i >= 0 && i + 1 < args.Length ? args[i + 1] : null; }
        try
        {
            var paylar = (Al("--paylar") ?? throw new ArgumentException("--paylar gerekli (ör. THYAO,GARAN)."))
                .Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries).Select(p => new Sembol(p.ToUpperInvariant())).ToList();
            var bas = DateOnly.ParseExact(Al("--baslangic") ?? throw new ArgumentException("--baslangic gerekli (yyyy-MM-dd)."), "yyyy-MM-dd", CultureInfo.InvariantCulture);
            var bit = DateOnly.ParseExact(Al("--bitis") ?? throw new ArgumentException("--bitis gerekli (yyyy-MM-dd)."), "yyyy-MM-dd", CultureInfo.InvariantCulture);
            DateOnly? ayrim = Al("--ayrim") is { } ay ? DateOnly.ParseExact(ay, "yyyy-MM-dd", CultureInfo.InvariantCulture) : null;
            var tutar = decimal.Parse(Al("--tutar") ?? "100000", CultureInfo.GetCultureInfo("tr-TR"));
            var oran = decimal.Parse(Al("--oran") ?? (1m / Math.Max(1, paylar.Count)).ToString("0.####", CultureInfo.GetCultureInfo("tr-TR")), CultureInfo.GetCultureInfo("tr-TR"));
            var cikti = Al("--cikti") ?? Path.Combine(Environment.CurrentDirectory, $"geri-test-{DateTime.Now:yyyyMMdd-HHmmss}");

            IPiyasaVerisi kaynak;
            string kaynakAdi;
            if (Al("--csv") is { } csv)
            {
                using var okuyucu = new StreamReader(csv);
                var sonuc = CsvIceAktarici.Oku(okuyucu);
                if (!sonuc.Gecerli)
                {
                    foreach (var h in sonuc.Hatalar.Take(20)) Console.Error.WriteLine($"CSV satır {h.Satir}: {h.Mesaj}");
                    return 2;
                }
                kaynak = new ListePiyasaVerisi(sonuc.Mumlar);
                kaynakAdi = $"CSV ({Path.GetFileName(csv)}, {sonuc.Mumlar.Count:N0} mum)";
            }
            else
            {
                kaynak = new YapayPiyasaVerisi(takvim, new SanalSaat(IstanbulSaati.Utc(bit.AddDays(1), new TimeOnly(19, 0))));
                kaynakAdi = "yapay";
            }

            Console.WriteLine($"Geriye dönük test: {string.Join(",", paylar.Select(p => p.Kod))} {bas:yyyy-MM-dd}…{bit:yyyy-MM-dd}, kaynak {kaynakAdi}");
            var s = await GeriTestMotoru.CalistirAsync(kaynak, takvim, new GeriTestAyarlari(paylar, bas, bit, tutar, oran, ayrim, VeriKaynagi: kaynakAdi));
            Directory.CreateDirectory(cikti);
            await File.WriteAllTextAsync(Path.Combine(cikti, "rapor.md"), GeriTestMotoru.RaporMarkdown(s));
            await File.WriteAllTextAsync(Path.Combine(cikti, "islemler.csv"), GeriTestMotoru.IslemlerCsv(s));
            foreach (var d in s.Donemler)
                Console.WriteLine($"{d.Ad}: getiri %{d.Performans.ToplamGetiri * 100:0.##}, düşüş %{d.Performans.EnBuyukDusus * 100:0.##}, {d.Performans.IslemSayisi} işlem, kapı {d.Kapi.Genel}");
            Console.WriteLine($"Rapor: {Path.Combine(cikti, "rapor.md")}");
            return 0;
        }
        catch (Exception e) when (e is ArgumentException or FormatException or IOException)
        {
            Console.Error.WriteLine($"Hata: {e.Message}");
            return 1;
        }
    }
}
