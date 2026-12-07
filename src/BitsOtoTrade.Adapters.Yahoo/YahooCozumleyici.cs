using System.Text.Json;
using BitsOtoTrade.Domain.Piyasa;
using BitsOtoTrade.Domain.Seans;

namespace BitsOtoTrade.Adapters.Yahoo;

/// <summary>Yahoo'nun döndürdüğü hata (ör. geçersiz sembol, izin verilmeyen aralık).</summary>
public sealed class YahooHatasi(string mesaj) : Exception(mesaj);

/// <summary>Bir grafik yanıtının çözümü: kapanmış mumlar ve verinin ait olduğu son işlem anı (gecikmeli).</summary>
public sealed record YahooGrafigi(IReadOnlyList<Mum> Mumlar, DateTimeOffset? VeriSaati);

/// <summary>
/// Yahoo Finance grafik yanıtını (v8/finance/chart) mumlara çevirir. Ağdan bağımsızdır; birim testleri kaydedilmiş yanıtla çalışır.
/// <list type="bullet">
/// <item>5 dakikalık: yalnız sürekli işlem dilimleri (10:00–17:55) alınır; 09:55 açılış ve 18:00 kapanış seansı çubukları ile
/// işlem görmeyen (boş) çubuklar atlanır. Sonu, verinin son işlem anını (regularMarketTime) geçmeyen çubuklar kapanmış sayılır.</item>
/// <item>Günlük: temettü ve bölünmeye göre düzeltilir (adjclose / close oranı); veri saati kapanış fiyatı belirleme başlangıcından (18:05) önceyse (seans sürüyor) alınmaz.</item>
/// <item>Fiyatlar priceHint basamağına yuvarlanır; tutarsız çubukta en yüksek/en düşük açılış ve kapanışı kapsayacak biçimde genişletilir.</item>
/// </list>
/// </summary>
public static class YahooCozumleyici
{
    public static YahooGrafigi Coz(string json, Sembol sembol, ZamanDilimi dilim, SeansTakvimi takvim)
    {
        if (dilim == ZamanDilimi.BirSaat) throw new NotSupportedException("Saatlik mum 5 dakikalıklardan üretilir (MumToplayici).");
        using var belge = JsonDocument.Parse(json);
        var grafik = belge.RootElement.GetProperty("chart");
        if (grafik.TryGetProperty("error", out var hata) && hata.ValueKind == JsonValueKind.Object)
            throw new YahooHatasi($"{sembol}: {Metin(hata, "description") ?? Metin(hata, "code") ?? "bilinmeyen hata"}");
        if (!grafik.TryGetProperty("result", out var sonuclar) || sonuclar.ValueKind != JsonValueKind.Array || sonuclar.GetArrayLength() == 0)
            return new([], null);

        var r = sonuclar[0];
        var meta = r.GetProperty("meta");
        DateTimeOffset? veriSaati = meta.TryGetProperty("regularMarketTime", out var rmt) && rmt.ValueKind == JsonValueKind.Number
            ? DateTimeOffset.FromUnixTimeSeconds(rmt.GetInt64()) : null;
        var basamak = meta.TryGetProperty("priceHint", out var ph) && ph.ValueKind == JsonValueKind.Number ? Math.Clamp(ph.GetInt32(), 0, 6) : 2;
        if (!r.TryGetProperty("timestamp", out var zamanlar) || zamanlar.ValueKind != JsonValueKind.Array) return new([], veriSaati);

        var g = r.GetProperty("indicators");
        var q = g.GetProperty("quote")[0];
        var (ac, yu, du, ka, ha) = (q.GetProperty("open"), q.GetProperty("high"), q.GetProperty("low"), q.GetProperty("close"), q.GetProperty("volume"));
        JsonElement? duz = dilim == ZamanDilimi.BirGun && g.TryGetProperty("adjclose", out var adj) && adj.GetArrayLength() > 0
            ? adj[0].GetProperty("adjclose") : null;

        var mumlar = new List<Mum>(zamanlar.GetArrayLength());
        for (var i = 0; i < zamanlar.GetArrayLength(); i++)
        {
            if (Sayi(ac, i) is not { } o || Sayi(yu, i) is not { } h || Sayi(du, i) is not { } l || Sayi(ka, i) is not { } c) continue;
            if (o <= 0 || h <= 0 || l <= 0 || c <= 0) continue;
            var an = DateTimeOffset.FromUnixTimeSeconds(zamanlar[i].GetInt64());
            var (tarih, saat) = IstanbulSaati.TarihVeSaat(an);
            var seans = takvim.Saatler(tarih);
            if (seans is null) continue;
            var hacim = Sayi(ha, i) is { } v ? (long)Math.Max(0, v) : 0;

            DateTimeOffset baslangic;
            var oran = 1m;
            if (dilim == ZamanDilimi.BesDakika)
            {
                if (!seans.SurekliIslemde(saat) || saat.Minute % 5 != 0) continue;
                if (hacim == 0 && o == h && h == l && l == c) continue; // işlem görmeyen dilim
                baslangic = IstanbulSaati.Utc(tarih, new TimeOnly(saat.Hour, saat.Minute));
                if (veriSaati is { } vs && baslangic.AddMinutes(5) > vs) continue; // henüz kapanmadı
            }
            else
            {
                baslangic = IstanbulSaati.Utc(tarih, TimeOnly.MinValue);
                // Kapanış fiyatı 18:05'ten sonra belirlenir; Yahoo'nun son işlem anı (ör. 18:09:43) seans bitişinden (18:10) önce kalabilir.
                if (veriSaati is { } vs && IstanbulSaati.Utc(tarih, seans.KapanisFiyatBelirleme) > vs) continue; // gün sürüyor
                if (duz is { } d && Sayi(d, i) is { } a && a > 0) oran = a / c;
            }
            decimal Y(decimal x) => Math.Round(x * oran, basamak, MidpointRounding.AwayFromZero);
            var (yo, yc) = (Y(o), Y(c));
            var (yh, yl) = (Math.Max(Y(h), Math.Max(yo, yc)), Math.Min(Y(l), Math.Min(yo, yc)));
            if (yl <= 0) continue;
            mumlar.Add(new Mum(sembol, dilim, baslangic, yo, yh, yl, yc, hacim, duzeltilmis: true));
        }
        // Aynı başlangıç iki kez gelirse sonuncusu (en güncel) kalır.
        return new(mumlar.GroupBy(m => m.Baslangic).Select(x => x.Last()).OrderBy(m => m.Baslangic).ToList(), veriSaati);
    }

    private static decimal? Sayi(JsonElement dizi, int i) =>
        i < dizi.GetArrayLength() && dizi[i].ValueKind == JsonValueKind.Number && dizi[i].TryGetDouble(out var d) && double.IsFinite(d)
            ? (decimal)d : null;

    private static string? Metin(JsonElement e, string ad) => e.TryGetProperty(ad, out var v) && v.ValueKind == JsonValueKind.String ? v.GetString() : null;
}
