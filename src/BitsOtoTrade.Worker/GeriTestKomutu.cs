using System.Globalization;
using BitsOtoTrade.Adapters.Simulation.GeriTest;
using BitsOtoTrade.Adapters.Simulation.Veri;
using BitsOtoTrade.Adapters.Simulation.Zaman;
using BitsOtoTrade.Adapters.Yahoo;
using BitsOtoTrade.Application.Islem;
using BitsOtoTrade.Application.Veri;
using BitsOtoTrade.Domain.Islem;
using BitsOtoTrade.Domain.Piyasa;
using BitsOtoTrade.Domain.Seans;
using BitsOtoTrade.Infrastructure.Zaman;

namespace BitsOtoTrade.Worker;

/// <summary>
/// Geriye dönük test komutu (G-18). Veritabanı kullanmaz; sonuç klasöre yazılır.
/// <code>
/// dotnet run --project src/BitsOtoTrade.Worker -- geri-test --paylar THYAO,GARAN --baslangic 2026-09-01 --bitis 2026-11-27
///     [--ayrim 2026-11-01] [--tutar 100000] [--oran 0,2] [--csv mumlar.csv | --yahoo] [--cikti klasör]
///     [--strateji varsayilan|klasik] [--ufuk gunici|haftalik|aylik] [--puan 70] [--vwap 1|0] [--ters her|guclu|kapali]
///     [--hedef 2|yok] [--iz 2|yok] [--gunhedef 0,01|yok] [--sonalim 16:00|yok]
///     [--rejim 1|0] [--adx 20|yok] [--goreceli 1|0] [--hacim 2|yok]      (T31 modülleri; varsayılan hepsi kapalı)
///     [--fren 3|yok] [--maliyet 0,25|yok]      (T33: üst üste N zararda gün boyu alım yok; maliyet ÷ risk sınırı)
///     [--onay hepsi|2]      (T32 koordinasyon: açık modüllerin hepsi ya da en az N onay; rejim her zaman veto eder)
/// </code>
/// Strateji seçenekleri (T27) önce <c>--strateji</c> ile seçilen ayara uygulanır; risk kurallarını değiştirmez.
/// CSV verilmezse yapay veri kullanılır (yalnız yazılım denemesi). CSV, göstergelerin ısınması için başlangıçtan önceki geçmişi de
/// içermelidir: en az 250 işlem günü günlük ve ~33 işlem günü 5 dakikalık mum.
/// <c>--yahoo</c>: veri Yahoo Finance'tan indirilir (gecikmeli, ücretsiz; 5 dakikalık yalnız son 59 gün). Bu durumda
/// <c>--baslangic</c>/<c>--bitis</c> verilmezse ısınmadan sonraki ilk işlem gününden son kapanmış güne kadar test edilir.
/// </summary>
public static class GeriTestKomutu
{
    /// <summary>Komut satırından strateji: temel ayar + tek tek seçenekler. Geçersiz değerde açıklamalı hata.</summary>
    internal static StratejiAyarlari StratejiOku(Func<string, string?> al)
    {
        var tr = CultureInfo.GetCultureInfo("tr-TR");
        decimal? Ondalik(string ad, decimal? mevcut) => al(ad) is not { } v ? mevcut : v == "yok" ? null : decimal.Parse(v.Replace('.', ','), tr);
        var s = (al("--strateji") ?? "varsayilan") switch
        {
            "varsayilan" => StratejiAyarlari.Varsayilan,
            "klasik" => StratejiAyarlari.Klasik,
            var x => throw new ArgumentException($"--strateji: varsayilan ya da klasik (verilen {x})."),
        };
        s = s with
        {
            Ufuk = al("--ufuk") switch { null => s.Ufuk, "gunici" => AnalizUfku.GunIci, "haftalik" => AnalizUfku.Haftalik, "aylik" => AnalizUfku.Aylik, var x => throw new ArgumentException($"--ufuk: gunici, haftalik ya da aylik (verilen {x}).") },
            EnAzAlimPuani = Ondalik("--puan", s.EnAzAlimPuani) ?? 60m,
            VwapFiltresi = al("--vwap") is { } v ? v == "1" : s.VwapFiltresi,
            TersSinyal = al("--ters") switch { null => s.TersSinyal, "her" => TersSinyalCikisi.Her, "guclu" => TersSinyalCikisi.GucluYaDaVwapAlti, "kapali" => TersSinyalCikisi.Kapali, var x => throw new ArgumentException($"--ters: her, guclu ya da kapali (verilen {x}).") },
            HedefR = Ondalik("--hedef", s.HedefR),
            IzSurenStopAtr = Ondalik("--iz", s.IzSurenStopAtr),
            GunlukHedef = Ondalik("--gunhedef", s.GunlukHedef),
            SonAlimSaati = al("--sonalim") is { } t ? (t == "yok" ? null : TimeOnly.ParseExact(t, "HH:mm", CultureInfo.InvariantCulture)) : s.SonAlimSaati,
            Endeks = al("--endeks") switch
            {
                null => s.Endeks, "kapali" => EndeksFiltresi.Kapali, "momentum" => EndeksFiltresi.GunIciMomentum, "degisim" => EndeksFiltresi.GunDegisimi,
                "gunluk" => EndeksFiltresi.GunlukTrend, "ikisi" => EndeksFiltresi.MomentumVeDegisim,
                var x => throw new ArgumentException($"--endeks: kapali, momentum, degisim, gunluk ya da ikisi (verilen {x})."),
            },
            GeceTasima = al("--gece") is { } g ? g == "1" : s.GeceTasima,
            Tasima = al("--tasima") switch { null => s.Tasima, "hepsi" => TasimaKosulu.Hepsi, "kar" => TasimaKosulu.Kardakiler, var x => throw new ArgumentException($"--tasima: hepsi ya da kar (verilen {x}).") },
            EnCokTasimaGunu = al("--tasimagun") is { } tg ? int.Parse(tg, CultureInfo.InvariantCulture) : s.EnCokTasimaGunu,
            Moduller = ModulOku(s.Moduller),
        };
        ModulAyarlari ModulOku(ModulAyarlari m)
        {
            bool Acik(string ad) => al(ad) switch { null or "0" => false, "1" => true, var x => throw new ArgumentException($"{ad}: 1 ya da 0 (verilen {x}).") };
            var (adx, hacim, fren, maliyet) = (Ondalik("--adx", null), Ondalik("--hacim", null), Ondalik("--fren", null), Ondalik("--maliyet", null));
            int? onay = al("--onay") is null or "hepsi" ? null : int.TryParse(al("--onay"), NumberStyles.None, CultureInfo.InvariantCulture, out var n) ? n
                : throw new ArgumentException($"--onay: hepsi ya da sayı (verilen {al("--onay")}).");
            return m with
            {
                RejimFiltresi = Acik("--rejim"), GoreceliGuc = Acik("--goreceli"),
                TrendGucu = adx is not null, EnAzAdx = adx ?? m.EnAzAdx, OlaganDisiHacim = hacim is not null, HacimKati = hacim ?? m.HacimKati,
                ZararFreni = fren is not null, EnCokArdisikZarar = (int)(fren ?? m.EnCokArdisikZarar),
                MaliyetFiltresi = maliyet is not null, EnCokMaliyetR = maliyet ?? m.EnCokMaliyetR,
                Koordinasyon = onay is null ? KoordinasyonKurali.Hepsi : KoordinasyonKurali.Oylama, EnAzOnay = onay ?? m.EnAzOnay,
            };
        }
        return s.Dogrula() is { } hata ? throw new ArgumentException($"Strateji: {hata}") : s;
    }

    public static async Task<int> CalistirAsync(string[] args, SeansTakvimi takvim)
    {
        string? Al(string ad) { var i = Array.IndexOf(args, ad); return i >= 0 && i + 1 < args.Length ? args[i + 1] : null; }
        try
        {
            var paylar = (Al("--paylar") ?? throw new ArgumentException("--paylar gerekli (ör. THYAO,GARAN)."))
                .Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries).Select(p => new Sembol(p.ToUpperInvariant())).ToList();
            var yahoo = args.Contains("--yahoo");
            if (yahoo && Al("--csv") is not null) throw new ArgumentException("--csv ve --yahoo birlikte verilemez.");
            DateOnly? Tarih(string ad) => Al(ad) is { } t ? DateOnly.ParseExact(t, "yyyy-MM-dd", CultureInfo.InvariantCulture) : null;
            var istenenBas = Tarih("--baslangic");
            var istenenBit = Tarih("--bitis");
            if (!yahoo && istenenBas is null) throw new ArgumentException("--baslangic gerekli (yyyy-MM-dd).");
            if (!yahoo && istenenBit is null) throw new ArgumentException("--bitis gerekli (yyyy-MM-dd).");
            DateOnly? ayrim = Al("--ayrim") is { } ay ? DateOnly.ParseExact(ay, "yyyy-MM-dd", CultureInfo.InvariantCulture) : null;
            var tutar = decimal.Parse(Al("--tutar") ?? "100000", CultureInfo.GetCultureInfo("tr-TR"));
            var oran = decimal.Parse(Al("--oran") ?? (1m / Math.Max(1, paylar.Count)).ToString("0.####", CultureInfo.GetCultureInfo("tr-TR")), CultureInfo.GetCultureInfo("tr-TR"));
            var strateji = StratejiOku(Al);
            var cikti = Al("--cikti") ?? Path.Combine(Environment.CurrentDirectory, $"geri-test-{DateTime.Now:yyyyMMdd-HHmmss}");

            IPiyasaVerisi kaynak;
            string kaynakAdi;
            DateOnly bas, bit;
            if (yahoo)
            {
                Console.WriteLine($"Yahoo Finance'tan indiriliyor (gecikmeli veri): {string.Join(",", paylar.Select(p => p.Kod))} …");
                using var http = new HttpClient { Timeout = TimeSpan.FromSeconds(30) };
                var sistem = new SistemSaati();
                var y = await YahooIndirici.IndirAsync(new YahooPiyasaVerisi(http, takvim, sistem), sistem, paylar, ekler: [DemoServisi.EndeksSembolu]);
                foreach (var h in y.Hatalar) Console.Error.WriteLine($"Yahoo: {h}");
                if (YahooIndirici.BesDakikaKapsami(y.Mumlar) is not { } kapsam) { Console.Error.WriteLine("Hata: 5 dakikalık veri indirilemedi."); return 3; }
                if (Al("--csv-kaydet") is { } kayit)
                {
                    await using var w = new StreamWriter(kayit);
                    CsvDisaAktarici.Yaz(w, y.Mumlar);
                }
                // Isınma: saatlik göstergeler için ~33 işlem günü 5 dakikalık geçmiş (GecmisYukleyici).
                bas = istenenBas ?? GeriTestRaporlayici.IslemGunuSonra(takvim, kapsam.Ilk, GeriTestRaporlayici.IsinmaGunu);
                bit = istenenBit ?? kapsam.Son;
                kaynak = new ListePiyasaVerisi(y.Mumlar);
                kaynakAdi = $"Yahoo Finance, gecikmeli ({y.Mumlar.Count:N0} mum; 5 dk {kapsam.Ilk:yyyy-MM-dd}…{kapsam.Son:yyyy-MM-dd})";
                if (bas > bit) { Console.Error.WriteLine($"Hata: ısınma için yeterli 5 dakikalık veri yok (ilk gün {kapsam.Ilk:yyyy-MM-dd}, test başlangıcı {bas:yyyy-MM-dd})."); return 3; }
            }
            else if (Al("--csv") is { } csv)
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
                (bas, bit) = (istenenBas!.Value, istenenBit!.Value);
            }
            else
            {
                (bas, bit) = (istenenBas!.Value, istenenBit!.Value);
                kaynak = new YapayPiyasaVerisi(takvim, new SanalSaat(IstanbulSaati.Utc(bit.AddDays(1), new TimeOnly(19, 0))));
                kaynakAdi = "yapay";
            }

            Console.WriteLine($"Geriye dönük test: {string.Join(",", paylar.Select(p => p.Kod))} {bas:yyyy-MM-dd}…{bit:yyyy-MM-dd}, kaynak {kaynakAdi}");
            var s = await GeriTestMotoru.CalistirAsync(kaynak, takvim, new GeriTestAyarlari(paylar, bas, bit, tutar, oran, ayrim, VeriKaynagi: kaynakAdi, Strateji: strateji));
            Directory.CreateDirectory(cikti);
            await File.WriteAllTextAsync(Path.Combine(cikti, "rapor.md"), GeriTestMotoru.RaporMarkdown(s));
            await File.WriteAllTextAsync(Path.Combine(cikti, "islemler.csv"), GeriTestMotoru.IslemlerCsv(s));
            await File.WriteAllTextAsync(Path.Combine(cikti, "olaylar.csv"), GeriTestMotoru.OlaylarCsv(s));
            foreach (var d in s.Donemler)
                Console.WriteLine($"{d.Ad}: getiri %{d.Performans.ToplamGetiri * 100:0.##}, düşüş %{d.Performans.EnBuyukDusus * 100:0.##}, {d.Performans.IslemSayisi} işlem, kapı {d.Kapi.Genel}");
            Console.WriteLine($"Rapor: {Path.Combine(cikti, "rapor.md")}");
            return 0;
        }
        catch (InvalidOperationException e) when (e.Message.StartsWith("Strateji", StringComparison.Ordinal))
        {
            Console.Error.WriteLine($"Hata: {e.Message}");
            return 1;
        }
        catch (Exception e) when (e is ArgumentException or FormatException or IOException or HttpRequestException)
        {
            Console.Error.WriteLine($"Hata: {e.Message}");
            return 1;
        }
    }
}
