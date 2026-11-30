using BitsOtoTrade.Application.Bildirim;

namespace BitsOtoTrade.Worker;

/// <summary>Bildirim kuyruğunu belirli aralıklarla işler (yeni uyarıları kuyruğa alır, bekleyenleri gönderir).</summary>
public sealed class BildirimArkaPlanServisi(BildirimServisi bildirim, ILogger<BildirimArkaPlanServisi> log) : BackgroundService
{
    private static readonly TimeSpan Aralik = TimeSpan.FromSeconds(15);

    protected override async Task ExecuteAsync(CancellationToken durdur)
    {
        while (!durdur.IsCancellationRequested)
        {
            try
            {
                var adet = await bildirim.IsleAsync(durdur);
                if (adet > 0) log.LogInformation("{Adet} bildirim gönderildi", adet);
            }
            catch (OperationCanceledException) when (durdur.IsCancellationRequested) { break; }
            catch (Exception hata)
            {
                log.LogError(hata, "Bildirim döngüsünde hata; sonraki turda yeniden denenecek");
            }
            await Task.Delay(Aralik, durdur).ContinueWith(_ => { }, TaskScheduler.Default);
        }
    }
}
