using System.Globalization;
using System.Text;
using BitsOtoTrade.Application.Rapor;
using BitsOtoTrade.Application.Veri;
using BitsOtoTrade.Domain.Islem;
using BitsOtoTrade.Domain.Piyasa;
using BitsOtoTrade.Domain.Seans;

namespace BitsOtoTrade.Adapters.Simulation.GeriTest;

public sealed record Varyant(string Ad, StratejiAyarlari Strateji);

public sealed record VaryantSonucu(string Varyant, string Grup, string Strateji, decimal Getiri, decimal EnBuyukDusus, int Islem, decimal? KarFaktoru, GunKarnesi Karne, Kiyas Kiyas);

/// <summary>
/// Modülleri tek tek açıp aynı veride, iki AYRI hisse grubunda modülsüz tabanla karşılaştırır (PRJ-0004 T33). Çok varyant denemek şansı
/// başarı gibi gösterir; bu yüzden aday olmak için iki grupta da kâr, tabandan iyi olmak ve günlük getiride t ≥ 3 gerekir.
/// </summary>
public static class VaryantKarsilastirici
{
    public const decimal EnAzT = 3m;
    private static readonly CultureInfo Tr = CultureInfo.GetCultureInfo("tr-TR");

    /// <summary>T27 raporundaki ayar ve doğrulama grupları.</summary>
    public static readonly IReadOnlyDictionary<string, string[]> Gruplar = new Dictionary<string, string[]>
    {
        ["ayar"] = ["GARAN", "THYAO", "ASELS", "ENERY", "SKBNK", "EDATA", "AKBNK", "BIMAS", "KCHOL", "EREGL", "TUPRS", "SISE", "YKBNK", "SAHOL", "PGSUS", "FROTO"],
        ["doğrulama"] = ["TCELL", "TOASO", "ARCLK", "PETKM", "KOZAL", "HEKTS", "SASA", "ISCTR", "VAKBN", "HALKB", "TAVHL", "MGROS", "ULKER", "DOHOL", "ENKAI", "OYAKC"],
    };

    /// <summary>İlk varyant tabandır. Modüller tek tek, sonra birlikte (oylama) ve gece taşımayla denenir.</summary>
    public static IReadOnlyList<Varyant> Varyantlar()
    {
        var t = StratejiAyarlari.Varsayilan;
        Varyant V(string ad, ModulAyarlari m, StratejiAyarlari? s = null) => new(ad, (s ?? t) with { Moduller = m });
        var tumu = new ModulAyarlari { RejimFiltresi = true, TrendGucu = true, GoreceliGuc = true, OlaganDisiHacim = true, ZararFreni = true, MaliyetFiltresi = true, Koordinasyon = KoordinasyonKurali.Oylama, EnAzOnay = 2 };
        return
        [
            new("taban (modülsüz)", t),
            V("rejim", new() { RejimFiltresi = true }),
            V("trend gücü", new() { TrendGucu = true }),
            V("göreceli güç", new() { GoreceliGuc = true }),
            V("olağandışı hacim", new() { OlaganDisiHacim = true }),
            V("zarar freni", new() { ZararFreni = true }),
            V("maliyet filtresi", new() { MaliyetFiltresi = true }),
            V("hepsi, en az 2 onay", tumu),
            new("gece taşıma", t.GeceTasimali()),
            V("gece taşıma + hepsi, en az 2 onay", tumu, t.GeceTasimali()),
        ];
    }

    public static async Task<IReadOnlyList<VaryantSonucu>> CalistirAsync(IPiyasaVerisi kaynak, SeansTakvimi takvim, IReadOnlyDictionary<string, string[]> gruplar,
        DateOnly bas, DateOnly bit, decimal tutar, decimal oran, string kaynakAdi, IReadOnlyList<Varyant>? varyantlar = null, Action<VaryantSonucu>? ilerleme = null, CancellationToken iptal = default)
    {
        // Testler birbirinden bağımsızdır; çekirdek sayısı kadar aynı anda çalışır, sıra korunur.
        var isler = (from v in varyantlar ?? Varyantlar() from g in gruplar select (Varyant: v, Grup: g.Key, Paylar: g.Value)).ToList();
        var sonuc = new VaryantSonucu[isler.Count];
        var kilit = new object();
        await Parallel.ForEachAsync(Enumerable.Range(0, isler.Count), new ParallelOptions { MaxDegreeOfParallelism = Environment.ProcessorCount, CancellationToken = iptal }, async (i, c) =>
        {
            var (v, grup, paylar) = isler[i];
            var s = await GeriTestMotoru.CalistirAsync(kaynak, takvim, new GeriTestAyarlari([.. paylar.Select(p => new Sembol(p))], bas, bit, tutar, oran, VeriKaynagi: kaynakAdi, Strateji: v.Strateji), c);
            var p = s.Donemler[0].Performans;
            sonuc[i] = new VaryantSonucu(v.Ad, grup, GeriTestMotoru.StratejiMetni(v.Strateji), p.ToplamGetiri, p.EnBuyukDusus, p.IslemSayisi, p.KarFaktoru, GunKarnesi.Hesapla(s.Gunler), s.Kiyas);
            lock (kilit) ilerleme?.Invoke(sonuc[i]);
        });
        return sonuc;
    }

    /// <summary>Varyant her grupta kârda, tabandan iyi ve t ≥ 3 ise aday.</summary>
    public static bool AdayMi(string varyant, IReadOnlyList<VaryantSonucu> s)
    {
        var taban = s[0].Varyant;
        return varyant != taban && s.Where(x => x.Varyant == varyant).All(x => x.Getiri > 0 && x.Karne.T >= EnAzT
            && x.Getiri > s.Single(t => t.Varyant == taban && t.Grup == x.Grup).Getiri);
    }

    public static string RaporMarkdown(IReadOnlyList<VaryantSonucu> s, DateOnly bas, DateOnly bit, string kaynakAdi, int oncekiDeneme)
    {
        static string Y(decimal? v) => v is { } x ? $"%{(x * 100).ToString("0.##", Tr)}" : "—";
        var r = new StringBuilder("# Varyant Karşılaştırması (T33)\n\n");
        var gruplar = s.Select(x => x.Grup).Distinct().ToList();
        var varyantlar = s.Select(x => x.Varyant).Distinct().ToList();
        r.AppendLine($"- Dönem: {bas:dd.MM.yyyy} – {bit:dd.MM.yyyy} · veri: {kaynakAdi}");
        r.AppendLine($"- Bu çalışmada {varyantlar.Count} varyant denendi; kayıtta daha önce {oncekiDeneme} deneme var. Deneme sayısı arttıkça şansla iyi görünen varyant çıkması beklenir.");
        r.AppendLine($"- Aday koşulu: her grupta kâr, tabandan iyi ve günlük getiride t ≥ {EnAzT.ToString("0", Tr)}.");
        if (kaynakAdi == "yapay") r.AppendLine("- **Yapay veri:** sonuçlar yalnız yazılımın çalıştığını gösterir, strateji başarısını göstermez.");
        r.AppendLine();
        foreach (var g in gruplar)
        {
            var ilk = s.First(x => x.Grup == g);
            r.AppendLine($"## Grup: {g}").AppendLine();
            r.AppendLine($"Al-tut {Y(ilk.Kiyas.AlTut)} · BIST 100 {Y(ilk.Kiyas.Endeks)}").AppendLine();
            r.AppendLine("| Varyant | Getiri | Düşüş | İşlem | Kâr faktörü | Kârlı / zararlı gün | Kârlı gün oranı | En kötü gün | t |").AppendLine("|---|---|---|---|---|---|---|---|---|");
            foreach (var x in s.Where(x => x.Grup == g))
                r.AppendLine($"| {x.Varyant} | {Y(x.Getiri)} | {Y(x.EnBuyukDusus)} | {x.Islem} | {(x.KarFaktoru is { } f ? f.ToString("0.00", Tr) : "—")} | {x.Karne.KarliGun} / {x.Karne.ZararliGun} | {Y(x.Karne.KarliOran)} | {Y(x.Karne.EnKotuGun)} | {(x.Karne.T is { } t ? t.ToString("0.00", Tr) : "—")} |");
            r.AppendLine();
        }
        var adaylar = varyantlar.Where(v => AdayMi(v, s)).ToList();
        r.AppendLine(adaylar.Count == 0 ? "**Sonuç: koşulları karşılayan varyant yok; varsayılan ayar değiştirilmez.**" : $"**Aday: {string.Join(", ", adaylar)}.** Önce hiç kullanılmamış yeni bir dönemde ve Demo'da doğrulanmalı.");
        return r.ToString();
    }

    public const string DenemeBasligi = "zaman;veri;baslangic;bitis;grup;varyant;strateji;getiri;dusus;islem;karli_gun;zararli_gun;t";

    /// <summary>Deneme kaydı satırları (CSV): başarısız denemeler de yazılır, yoksa şans payı ölçülemez.</summary>
    public static IEnumerable<string> DenemeSatirlari(IReadOnlyList<VaryantSonucu> s, DateTimeOffset an, DateOnly bas, DateOnly bit, string kaynakAdi) => s.Select(x =>
        string.Join(';', an.ToString("yyyy-MM-dd HH:mm", CultureInfo.InvariantCulture), kaynakAdi.Replace(';', ','), bas.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture), bit.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture),
            x.Grup, x.Varyant, x.Strateji.Replace(';', ','), x.Getiri.ToString("0.######", Tr), x.EnBuyukDusus.ToString("0.####", Tr), x.Islem, x.Karne.KarliGun, x.Karne.ZararliGun, x.Karne.T?.ToString("0.00", Tr)));
}
