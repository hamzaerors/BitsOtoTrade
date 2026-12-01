using BitsOtoTrade.Application.Bildirim;

namespace BitsOtoTrade.Worker;

/// <summary>Dakikada bir sistem alarmı denetimi (PRJ-0004 T13): seansta analiz gecikirse sistem sahiplerine haber verir.</summary>
public sealed class SistemAlarmArkaPlanServisi(SistemAlarmServisi alarm, ILogger<SistemAlarmArkaPlanServisi> log) : BackgroundService
{
    private static readonly TimeSpan Aralik = TimeSpan.FromMinutes(1);

    protected override async Task ExecuteAsync(CancellationToken durdur)
    {
        while (!durdur.IsCancellationRequested)
        {
            try { await alarm.DenetleAsync(durdur); }
            catch (OperationCanceledException) when (durdur.IsCancellationRequested) { break; }
            catch (Exception hata) { log.LogError(hata, "Sistem alarmı denetimi başarısız; sonraki turda yeniden denenecek"); }
            await Task.Delay(Aralik, durdur).ContinueWith(_ => { }, TaskScheduler.Default);
        }
    }
}
