using BitsOtoTrade.Application.Analiz;
using BitsOtoTrade.Application.Islem;
using BitsOtoTrade.Application.Veri;
using BitsOtoTrade.Application.Zaman;
using BitsOtoTrade.Domain.Piyasa;
using BitsOtoTrade.Domain.Seans;

namespace BitsOtoTrade.Worker;

/// <summary>
/// Arka plan servisi: izlenen payların geçmişini yükler, canlı 5 dakikalık mum akışını (son işlenen mumdan sonrasını) analiz döngüsüne verir,
/// gün sonunda günü kapatır. İzleme listesi değişince akış yeni pay listesiyle yeniden kurulur.
/// Her mum analizden sonra çalışan Demo oturumlarına verilir (T14). Bir mumda hata olursa loglanır ve servis durumuna
/// yazılır; akış durmaz (N-04). Demo'daki hata analizi durdurmaz.
/// </summary>
public sealed class ArkaPlanServisi(
    IPiyasaVerisi veri,
    IIzlenenSemboller izlenen,
    GecmisYukleyici gecmis,
    AnalizDongusu dongu,
    DemoServisi demo,
    UyariSonucServisi sonuclar,
    IServisDurumuDeposu servisDurumu,
    SeansTakvimi takvim,
    ISaat saat,
    ILogger<ArkaPlanServisi> log) : BackgroundService
{
    private static readonly TimeSpan ListeYenileme = TimeSpan.FromMinutes(1);
    private readonly HashSet<Sembol> _yuklenen = [];
    private DateOnly? _kapatilanGun;

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        log.LogInformation("Arka plan servisi başladı");
        var ilk = true;
        while (!stoppingToken.IsCancellationRequested)
        {
            try
            {
                var semboller = await izlenen.OkuAsync(stoppingToken);
                foreach (var s in semboller.Where(s => !_yuklenen.Contains(s)))
                {
                    var sonuc = await gecmis.YukleAsync(s, stoppingToken);
                    _yuklenen.Add(s);
                    // Çalışırken eklenen pay: bugünün mumları döngüye verilir (ilk açılışta BaslatAsync hepsini verir).
                    if (!ilk) await dongu.PayEkleAsync(s, stoppingToken);
                    log.LogInformation("{Sembol} geçmişi yüklendi: {Gunluk} günlük, {Saatlik} saatlik, {Bes} beş dakikalık", s, sonuc.Gunluk, sonuc.Saatlik, sonuc.BesDakikalik);
                }
                if (ilk)
                {
                    await dongu.BaslatAsync(semboller, stoppingToken);
                    log.LogInformation("{Adet} uyarının sonucu yazıldı (G-19)", await sonuclar.SonuclandirAsync(stoppingToken));
                    await servisDurumu.YazAsync(new ServisDurumu(AnalizDongusu.ServisAdi, null, saat.SimdiUtc, $"başladı: {semboller.Count} pay"), stoppingToken);
                    ilk = false;
                }
                await demo.SuresiDolanlariBitirAsync(saat.SimdiUtc, stoppingToken);
                if (semboller.Count == 0)
                {
                    await servisDurumu.YazAsync(new ServisDurumu(AnalizDongusu.ServisAdi, null, saat.SimdiUtc, "izlenen pay yok"), stoppingToken);
                    await Task.Delay(ListeYenileme, stoppingToken);
                    continue;
                }
                await AkisiIsleAsync(semboller, stoppingToken);
            }
            catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
            {
                break;
            }
            catch (Exception hata)
            {
                // Bağlantı kopması vb.: kayıt düşülür, kısa beklemeden sonra yeniden bağlanılır (N-04).
                log.LogError(hata, "Arka plan döngüsünde hata; yeniden denenecek");
                await servisDurumu.YazAsync(new ServisDurumu(AnalizDongusu.ServisAdi, null, saat.SimdiUtc, $"hata: {hata.GetType().Name}"), CancellationToken.None);
                await Task.Delay(TimeSpan.FromSeconds(30), stoppingToken);
            }
        }
        log.LogInformation("Arka plan servisi durduruldu");
    }

    /// <summary>Akışı işler; liste değişince ya da gün kapanınca döner, dış döngü yeniden kurar.</summary>
    private async Task AkisiIsleAsync(IReadOnlyList<Sembol> semboller, CancellationToken durdur)
    {
        using var yenile = CancellationTokenSource.CreateLinkedTokenSource(durdur);
        yenile.CancelAfter(ListeYenileme);
        try
        {
            // Akış son işlenen mumdan sonrasını ister: yeniden kurulurken ya da kesintide kaçan mumlar önce gelir (tekrarlar
            // döngüde ayıklanır, eski mumlar gecikmiş sayılır ve işlem kararı vermez).
            await foreach (var mum in veri.CanliMumlarAsync(semboller, dongu.AkisBaslangici(), yenile.Token))
            {
                var sonuc = await dongu.IsleAsync(mum, durdur);
                foreach (var u in sonuc.Uyarilar)
                    log.LogInformation("Uyarı: {Sembol} {Dilim} {Yon} {Puan}", u.Sembol, u.Dilim, u.Yon, u.Puan);
                try
                {
                    await demo.MumKapandiAsync(mum, sonuc, durdur);
                }
                catch (Exception hata) when (hata is not OperationCanceledException)
                {
                    // Güvenli taraf: bu mumda Demo kararı verilmez (alım yok); sonraki mumda durum kayıttan devam eder.
                    log.LogError(hata, "Demo işlemi {Sembol} {Baslangic} mumunda başarısız", mum.Sembol, mum.Baslangic);
                    await servisDurumu.YazAsync(new ServisDurumu("demo", mum.Baslangic, saat.SimdiUtc, $"hata: {hata.GetType().Name}"), CancellationToken.None);
                }
            }
        }
        catch (OperationCanceledException) when (!durdur.IsCancellationRequested)
        {
            // Liste yenileme zamanı: normal.
        }
        await GunSonuGerekirseAsync(semboller, durdur);
    }

    private async Task GunSonuGerekirseAsync(IReadOnlyList<Sembol> semboller, CancellationToken iptal)
    {
        var bugun = IstanbulSaati.TarihVeSaat(saat.SimdiUtc).Tarih;
        var seans = takvim.Saatler(bugun);
        if (seans is null || _kapatilanGun == bugun || !AnalizGecikmesi.GunKapatilabilir(seans, saat.SimdiUtc, veri.VeriGecikmesi)) return;
        var uyarilar = await dongu.GunuKapatAsync(bugun, semboller, iptal);
        _kapatilanGun = bugun;
        log.LogInformation("{Adet} uyarının sonucu yazıldı (G-19)", await sonuclar.SonuclandirAsync(iptal));
        log.LogInformation("{Tarih} kapandı; {Adet} günlük uyarı", bugun, uyarilar.Count);
    }
}
