using BitsOtoTrade.Application.Bakim;

namespace BitsOtoTrade.Worker;

/// <summary>Gece bakımını 10 dakikada bir yoklar; zamanı gelince günde bir kez çalıştırır. Hata analizi durdurmaz.</summary>
public sealed class BakimArkaPlanServisi(BakimServisi bakim, ILogger<BakimArkaPlanServisi> log) : BackgroundService
{
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        using var zamanlayici = new PeriodicTimer(TimeSpan.FromMinutes(10));
        do
        {
            try { await bakim.GerekirseCalistirAsync(stoppingToken); }
            catch (Exception hata) when (hata is not OperationCanceledException) { log.LogError(hata, "Bakım başarısız; sonraki yoklamada yeniden denenecek"); }
        }
        while (await zamanlayici.WaitForNextTickAsync(stoppingToken));
    }
}
