using System.Globalization;
using System.Net;
using System.Runtime.CompilerServices;
using BitsOtoTrade.Application.Veri;
using BitsOtoTrade.Application.Zaman;
using BitsOtoTrade.Domain.Piyasa;
using BitsOtoTrade.Domain.Seans;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.Abstractions;

namespace BitsOtoTrade.Adapters.Yahoo;

/// <summary>Yahoo veri kaynağı ayarları (<c>Veri:Yahoo</c>).</summary>
public sealed record YahooAyarlari
{
    /// <summary>Canlı akışta seans içi yoklama aralığı. Yahoo BIST verisi ~15 dk gecikmelidir; daha sık yoklamak gecikmeyi azaltmaz.</summary>
    public TimeSpan YoklamaAraligi { get; init; } = TimeSpan.FromSeconds(60);

    /// <summary>
    /// Payların pazarı. Yahoo pazar ve tedbir bilgisi vermez: burada olmayan pay için durum "bilinmiyor" döner ve otomatik
    /// alım yapılmaz (güvenli taraf). Listelenen paylarda tedbir olmadığı varsayılır; tedbirli payı listeye eklemeyin.
    /// </summary>
    public IReadOnlyDictionary<string, Pazar> Pazarlar { get; init; } = new Dictionary<string, Pazar>();

    /// <summary>Yahoo'nun BIST yayın gecikmesi.</summary>
    public TimeSpan VeriGecikmesi { get; init; } = KaynakGecikmesi.Yahoo;

    /// <summary>Sıradan denenen sunucular (biri hata verirse diğeri).</summary>
    public IReadOnlyList<string> Sunucular { get; init; } = ["query1.finance.yahoo.com", "query2.finance.yahoo.com"];

    /// <summary>Yahoo 5 dakikalık veriyi period1 ile yalnız son 60 gün için verir; sınırda hata almamak için 59 gün.</summary>
    public int BesDakikaGunSiniri { get; init; } = 59;

    /// <summary>Daha eski başlangıçta istenen "range" (işlem günü): Yahoo 5 dakikalık veriyi son 60 işlem günü için verir.</summary>
    public int BesDakikaIslemGunu { get; init; } = 60;
}

/// <summary>
/// Yahoo Finance üzerinden ücretsiz, GECİKMELİ (~15 dk) Borsa İstanbul verisi (PRJ-0004 T25). Yalnız test, geriye dönük test ve
/// Demo içindir: gerçek emirde kullanılmaz; ekranda "gecikmeli veri" olarak gösterilir. Sembol "THYAO" → "THYAO.IS".
/// Resmi bir API değildir; Yahoo biçimi ya da erişim koşulları haber vermeden değişebilir.
/// </summary>
public sealed class YahooPiyasaVerisi(HttpClient http, SeansTakvimi takvim, ISaat saat, YahooAyarlari? ayarlar = null, ILogger<YahooPiyasaVerisi>? log = null) : IPiyasaVerisi
{
    public const string KullaniciAjani = "BitsOtoTrade/0.4 (+gecikmeli veri; test)";
    private readonly YahooAyarlari _a = ayarlar ?? new YahooAyarlari();
    private readonly ILogger _log = (ILogger?)log ?? NullLogger.Instance;

    public TimeSpan VeriGecikmesi => _a.VeriGecikmesi;

    public async Task<IReadOnlyList<Mum>> GecmisMumlarAsync(Sembol sembol, ZamanDilimi dilim, DateTimeOffset baslangic, DateTimeOffset bitis, CancellationToken iptal)
    {
        if (dilim == ZamanDilimi.BirSaat) throw new NotSupportedException("Saatlik mum 5 dakikalıklardan üretilir (MumToplayici).");
        var simdi = saat.SimdiUtc;
        var son = bitis < simdi ? bitis : simdi;
        var bas = baslangic;
        // Yahoo 5 dakikalık veride period1 ile yalnız son 60 takvim gününü kabul eder; "range=60d" ise son 60 İŞLEM gününü verir
        // (≈ 3 ay). Daha eski başlangıç istenince bu aralık kullanılır ve sonuç istenen döneme süzülür (PRJ-0004 T28).
        var islemGunuAraligi = dilim == ZamanDilimi.BesDakika && bas < simdi.AddDays(-_a.BesDakikaGunSiniri);
        if (islemGunuAraligi)
            _log.LogInformation("Yahoo 5 dakikalık veriyi yalnız son {Gun} işlem günü için verir; {Sembol} için istenen başlangıç {Istenen:yyyy-MM-dd}.",
                _a.BesDakikaIslemGunu, sembol, baslangic);
        if (bas >= son) return [];
        // Günlük çubuk günün başında damgalanır; aralığın başındaki günü kaçırmamak için bir gün önceden istenir.
        var p1 = (dilim == ZamanDilimi.BirGun ? bas.AddDays(-1) : bas).ToUnixTimeSeconds();
        var p2 = son.ToUnixTimeSeconds();
        var aralik = dilim == ZamanDilimi.BesDakika ? "5m" : "1d";
        var donem = islemGunuAraligi
            ? $"range={_a.BesDakikaIslemGunu.ToString(CultureInfo.InvariantCulture)}d"
            : $"period1={p1.ToString(CultureInfo.InvariantCulture)}&period2={p2.ToString(CultureInfo.InvariantCulture)}";
        var yol = $"/v8/finance/chart/{Uri.EscapeDataString(sembol.Kod + ".IS")}?interval={aralik}&{donem}&includePrePost=false&events=div%2Csplits";
        var json = await GetirAsync(yol, iptal);
        var g = YahooCozumleyici.Coz(json, sembol, dilim, takvim);
        // Günlük mumun kapanışı çözümleyicide veri saatine göre denetlenir (gün başı damgası + 1 gün, kapanıştan saatler sonradır).
        return g.Mumlar.Where(m => m.Baslangic >= baslangic && m.Baslangic < bitis && (m.Dilim == ZamanDilimi.BirGun || Bitis(m) <= simdi)).ToList();
    }

    public Task<PayDurumu?> PayDurumuAsync(Sembol sembol, CancellationToken iptal)
    {
        if (!_a.Pazarlar.TryGetValue(sembol.Kod, out var pazar))
        {
            _log.LogWarning("{Sembol} için pazar bilgisi yok (Veri:Yahoo:Pazarlar); otomatik alım yapılmaz.", sembol);
            return Task.FromResult<PayDurumu?>(null);
        }
        // Sıra durumu verinin ait olduğu ana göredir: 17:45 mumu 18:05'te gelir, o an "kapalı" sayılsa gün sonu satışı dolmazdı (T30).
        var (tarih, s) = IstanbulSaati.TarihVeSaat(saat.SimdiUtc - _a.VeriGecikmesi);
        var sira = takvim.Saatler(tarih)?.SurekliIslemde(s) == true ? SiraDurumu.SurekliIslem : SiraDurumu.Kapali;
        return Task.FromResult<PayDurumu?>(new PayDurumu(new Pay(sembol, pazar), sira, SiraTahmini: true));
    }

    /// <summary>
    /// Kapanan 5 dakikalık mumları yoklayarak verir. Önce <paramref name="sonra"/>'dan bu yana kaçanlar (en fazla 59 gün), sonra
    /// her yoklamada yeni kapananlar. Veri ~15 dk gecikmeli gelir. Yahoo hatasında uyarı yazar ve bir sonraki yoklamada yeniden dener.
    /// </summary>
    public async IAsyncEnumerable<Mum> CanliMumlarAsync(IReadOnlyCollection<Sembol> semboller, DateTimeOffset sonra, [EnumeratorCancellation] CancellationToken iptal)
    {
        var sonKapanis = semboller.ToDictionary(s => s, _ => sonra);
        while (!iptal.IsCancellationRequested)
        {
            foreach (var s in semboller)
            {
                IReadOnlyList<Mum> yeni;
                try
                {
                    yeni = (await GecmisMumlarAsync(s, ZamanDilimi.BesDakika, sonKapanis[s].AddMinutes(-5), saat.SimdiUtc, iptal))
                        .Where(m => Bitis(m) > sonKapanis[s]).ToList();
                }
                catch (Exception e) when (e is HttpRequestException or YahooHatasi or TaskCanceledException or System.Text.Json.JsonException && !iptal.IsCancellationRequested)
                {
                    _log.LogWarning("Yahoo yoklaması başarısız ({Sembol}): {Hata}", s, e.Message);
                    continue;
                }
                foreach (var m in yeni)
                {
                    sonKapanis[s] = Bitis(m);
                    yield return m;
                }
            }
            await Task.Delay(SonrakiYoklama(saat.SimdiUtc), iptal).ContinueWith(_ => { }, TaskScheduler.Default);
        }
    }

    /// <summary>Seans içinde (ve kapanıştan sonraki 30 dk gecikme payında) ayarlı aralıkla, dışında 5 dakikada bir.</summary>
    internal TimeSpan SonrakiYoklama(DateTimeOffset simdi)
    {
        var (tarih, s) = IstanbulSaati.TarihVeSaat(simdi);
        var seans = takvim.Saatler(tarih);
        var acik = seans is not null && s >= seans.SurekliIslemBaslangic && s < seans.KapanisBitis.AddMinutes(30);
        return acik ? _a.YoklamaAraligi : TimeSpan.FromMinutes(5);
    }

    private static DateTimeOffset Bitis(Mum m) => m.Dilim == ZamanDilimi.BesDakika ? m.Baslangic.AddMinutes(5) : m.Baslangic.AddDays(1);

    private async Task<string> GetirAsync(string yol, CancellationToken iptal)
    {
        Exception? son = null;
        for (var deneme = 0; deneme < 3; deneme++)
        {
            var sunucu = _a.Sunucular[deneme % _a.Sunucular.Count];
            try
            {
                using var istek = new HttpRequestMessage(HttpMethod.Get, $"https://{sunucu}{yol}");
                istek.Headers.UserAgent.ParseAdd(KullaniciAjani);
                istek.Headers.Accept.ParseAdd("application/json");
                using var yanit = await http.SendAsync(istek, iptal);
                var govde = await yanit.Content.ReadAsStringAsync(iptal);
                // 4xx (429 hariç) Yahoo'nun "chart.error" gövdesiyle gelir; çözümleyici anlamlı hata verir.
                if (yanit.IsSuccessStatusCode || ((int)yanit.StatusCode is >= 400 and < 500 && yanit.StatusCode != HttpStatusCode.TooManyRequests && govde.Contains("\"chart\"", StringComparison.Ordinal)))
                    return govde;
                son = new HttpRequestException($"Yahoo {sunucu} {(int)yanit.StatusCode} döndü.", null, yanit.StatusCode);
            }
            catch (HttpRequestException e) { son = e; }
            catch (TaskCanceledException e) when (!iptal.IsCancellationRequested) { son = e; }
            await Task.Delay(TimeSpan.FromSeconds(1 << deneme), iptal);
        }
        throw son is HttpRequestException h ? h : new HttpRequestException($"Yahoo'ya ulaşılamadı: {son?.Message}", son);
    }
}
