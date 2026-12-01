using BitsOtoTrade.Application.Isletim;

namespace BitsOtoTrade.Worker;

/// <summary>Metrik özeti (PRJ-0004 T16): <c>Metrik:OzetDakika</c> (15) aralığında son aralığın sayaç ve süre özetini loga yazar.</summary>
public sealed class MetrikOzetiServisi(IConfiguration ayar, ILogger<MetrikOzetiServisi> log) : BackgroundService
{
    protected override async Task ExecuteAsync(CancellationToken durdur)
    {
        using var ozet = new MetrikOzeti();
        var aralik = TimeSpan.FromMinutes(ayar.GetValue("Metrik:OzetDakika", 15));
        while (!durdur.IsCancellationRequested)
        {
            await Task.Delay(aralik, durdur).ContinueWith(_ => { }, TaskScheduler.Default);
            log.LogInformation("Metrik özeti ({Dakika} dk): {Ozet}", (int)aralik.TotalMinutes, ozet.OzetVeSifirla());
        }
    }
}
