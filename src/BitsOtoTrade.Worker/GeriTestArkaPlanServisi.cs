using BitsOtoTrade.Adapters.Simulation.GeriTest;
using BitsOtoTrade.Adapters.Simulation.Veri;
using BitsOtoTrade.Adapters.Yahoo;
using BitsOtoTrade.Application.Islem;
using BitsOtoTrade.Application.Rapor;
using BitsOtoTrade.Application.Zaman;
using BitsOtoTrade.Domain.Piyasa;
using BitsOtoTrade.Domain.Seans;

namespace BitsOtoTrade.Worker;

/// <summary>
/// Ekrandan başlatılan geriye dönük testleri çalıştırır (PRJ-0004 T26). Veri her zaman Yahoo'dan gecikmeli gerçek fiyatlardır
/// (Worker'ın canlı veri kaynağından bağımsız); motor ve kurallar <c>geri-test</c> komutuyla aynıdır. Testler sırayla çalışır.
/// Yalnız geliştirme ortamında <c>GeriTest:YapayVeri=true</c> ile internetsiz yapay veri kullanılabilir; sonuçta "Yapay veri" yazar (T33).
/// İndirilen veri pay başına kısa süre önbellekte tutulur: aynı paylarla art arda testler Yahoo'ya yeniden gitmez.
/// </summary>
public sealed class GeriTestArkaPlanServisi(IGeriTestDeposu depo, SeansTakvimi takvim, ISaat saat, ILogger<GeriTestArkaPlanServisi> log,
    bool yapayVeri = false) : BackgroundService
{
    private static readonly TimeSpan Aralik = TimeSpan.FromSeconds(5);
    private static readonly TimeSpan OnbellekSuresi = TimeSpan.FromMinutes(15);
    private readonly HttpClient _http = new() { Timeout = TimeSpan.FromSeconds(30) };
    private readonly Dictionary<Sembol, (DateTimeOffset Zaman, IReadOnlyList<Mum> Mumlar)> _onbellek = [];

    protected override async Task ExecuteAsync(CancellationToken durdur)
    {
        while (!durdur.IsCancellationRequested)
        {
            try
            {
                foreach (var b in await depo.BekleyenlerAsync(durdur))
                    await IsleAsync(b, durdur);
            }
            catch (OperationCanceledException) when (durdur.IsCancellationRequested) { break; }
            catch (Exception hata) { log.LogError(hata, "Geri test döngüsünde hata; sonraki turda yeniden denenecek"); }
            await Task.Delay(Aralik, durdur).ContinueWith(_ => { }, TaskScheduler.Default);
        }
    }

    private async Task IsleAsync(BekleyenGeriTest b, CancellationToken durdur)
    {
        if (await depo.BaslatAsync(b.KullaniciId, b.Id, saat.SimdiUtc, durdur) is not { } talep) return;
        log.LogInformation("Geri test {Id} başladı: {Paylar}", b.Id, string.Join(",", talep.Paylar.Select(p => p.Kod)));
        try
        {
            var mumlar = yapayVeri ? await YapayMumlarAsync(talep.Paylar, durdur) : await MumlarAsync(talep.Paylar, durdur);
            var kapsam = YahooIndirici.BesDakikaKapsami(mumlar);
            var kaynak = $"{(yapayVeri ? "Yapay veri (yalnız yazılım denemesi)" : "Yahoo Finance, gecikmeli")} (5 dk {kapsam?.Ilk:dd.MM.yyyy}–{kapsam?.Son:dd.MM.yyyy})";
            var rapor = await GeriTestRaporlayici.CalistirAsync(mumlar, kaynak, takvim, talep, durdur);
            await depo.TamamlaAsync(b.KullaniciId, b.Id, rapor, saat.SimdiUtc, durdur);
            log.LogInformation("Geri test {Id} tamamlandı: {Islem} işlem", b.Id, rapor.Islemler.Count);
        }
        catch (OperationCanceledException) when (durdur.IsCancellationRequested) { throw; }
        catch (Exception hata) when (hata is InvalidOperationException or HttpRequestException or ArgumentException or TaskCanceledException)
        {
            log.LogWarning("Geri test {Id} yapılamadı: {Hata}", b.Id, hata.Message);
            await depo.HataYazAsync(b.KullaniciId, b.Id, hata.Message, saat.SimdiUtc, CancellationToken.None);
        }
        catch (Exception hata)
        {
            log.LogError(hata, "Geri test {Id} beklenmeyen hata", b.Id);
            await depo.HataYazAsync(b.KullaniciId, b.Id, "Beklenmeyen hata; ayrıntı Worker logunda.", saat.SimdiUtc, CancellationToken.None);
        }
    }

    /// <summary>Yahoo'nun kapsamı kadar yapay veri: 59 gün 5 dakikalık, 600 gün günlük.</summary>
    private async Task<IReadOnlyList<Mum>> YapayMumlarAsync(IReadOnlyList<Sembol> paylar, CancellationToken durdur)
    {
        var veri = new YapayPiyasaVerisi(takvim, saat);
        var liste = new List<Mum>();
        foreach (var p in paylar.Append(DemoServisi.EndeksSembolu).Distinct())
        {
            liste.AddRange(await veri.GecmisMumlarAsync(p, ZamanDilimi.BirGun, saat.SimdiUtc.AddDays(-600), saat.SimdiUtc, durdur));
            liste.AddRange(await veri.GecmisMumlarAsync(p, ZamanDilimi.BesDakika, saat.SimdiUtc.AddDays(-59), saat.SimdiUtc, durdur));
        }
        return liste;
    }

    private async Task<IReadOnlyList<Mum>> MumlarAsync(IReadOnlyList<Sembol> paylar, CancellationToken durdur)
    {
        var simdi = saat.SimdiUtc;
        foreach (var eski in _onbellek.Where(x => simdi - x.Value.Zaman > OnbellekSuresi).Select(x => x.Key).ToList()) _onbellek.Remove(eski);
        var eksik = paylar.Where(p => !_onbellek.ContainsKey(p)).ToList();
        // T28: BIST 100 (endeks filtresi) paylarla birlikte indirilir; alınamazsa test çalışır, filtre o testte alım yaptırmaz.
        var endeks = DemoServisi.EndeksSembolu;
        var endeksEksik = !_onbellek.ContainsKey(endeks);
        if (eksik.Count > 0 || endeksEksik)
        {
            var y = await YahooIndirici.IndirAsync(new YahooPiyasaVerisi(_http, takvim, saat), saat, eksik, iptal: durdur, ekler: endeksEksik ? new[] { endeks } : null);
            var endeksMumlari = y.Mumlar.Where(m => m.Sembol == endeks).ToList();
            if (endeksMumlari.Any(m => m.Dilim == ZamanDilimi.BesDakika)) _onbellek[endeks] = (simdi, endeksMumlari);
            else if (endeksEksik) log.LogWarning("BIST 100 verisi indirilemedi; endeks filtresi bu testte alım yaptırmaz");
            var hatali = new List<string>();
            foreach (var p in eksik)
            {
                var payin = y.Mumlar.Where(m => m.Sembol == p).ToList();
                if (payin.Any(m => m.Dilim == ZamanDilimi.BesDakika)) _onbellek[p] = (simdi, payin);
                else hatali.Add(p.Kod);
            }
            if (hatali.Count > 0)
                throw new InvalidOperationException($"Yahoo'dan veri alınamadı: {string.Join(", ", hatali)}" +
                    (y.Hatalar.Count > 0 ? $" ({string.Join("; ", y.Hatalar.Take(3))})" : "") + ". Pay kodunu ve bağlantıyı kontrol edin.");
        }
        return [.. paylar.Where(p => p != endeks).SelectMany(p => _onbellek[p].Mumlar),
            .. _onbellek.TryGetValue(endeks, out var e) ? e.Mumlar : []];
    }

    public override void Dispose()
    {
        _http.Dispose();
        base.Dispose();
    }
}
