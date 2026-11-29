namespace BitsOtoTrade.Worker;

/// <summary>
/// Arka plan servisi: mum kapanışlarında analiz, uyarı ve Demo/işlem döngüsünü çalıştıracak.
/// T01'de yalnız iskelet; döngü T10'da yazılır.
/// </summary>
public sealed class ArkaPlanServisi(ILogger<ArkaPlanServisi> log) : BackgroundService
{
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        log.LogInformation("Arka plan servisi başladı");
        try
        {
            await Task.Delay(Timeout.Infinite, stoppingToken);
        }
        catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
        {
            log.LogInformation("Arka plan servisi durduruldu");
        }
    }
}
