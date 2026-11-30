using BitsOtoTrade.Api.Uclar;
using BitsOtoTrade.Contracts;
using BitsOtoTrade.Infrastructure.Depolar;
using Microsoft.AspNetCore.SignalR;
using Npgsql;

namespace BitsOtoTrade.Api.Canli;

/// <summary>
/// PostgreSQL LISTEN ile yeni uyarıyı dinler ve hub üzerinden payı izleyen istemcilere iletir. Bağlantı koparsa
/// beklenip yeniden bağlanılır (N-04); bu sürede istemciler uyarıları REST ucundan alabilir.
/// </summary>
public sealed class UyariDinleyici(IConfiguration ayar, UyariDeposu uyarilar, IHubContext<CanliHubu> hub, ILogger<UyariDinleyici> log) : BackgroundService
{
    protected override async Task ExecuteAsync(CancellationToken durdur)
    {
        var baglanti = ayar.GetConnectionString("BitsOto");
        if (string.IsNullOrEmpty(baglanti)) return;
        while (!durdur.IsCancellationRequested)
        {
            try
            {
                await using var b = new NpgsqlConnection(baglanti);
                await b.OpenAsync(durdur);
                b.Notification += async (_, e) => await IletAsync(e.Payload, durdur);
                await using (var dinle = new NpgsqlCommand("LISTEN yeni_uyari", b)) await dinle.ExecuteNonQueryAsync(durdur);
                log.LogInformation("Yeni uyarı bildirimi dinleniyor");
                while (!durdur.IsCancellationRequested) await b.WaitAsync(durdur);
            }
            catch (OperationCanceledException) when (durdur.IsCancellationRequested) { break; }
            catch (Exception hata)
            {
                log.LogWarning(hata, "Uyarı dinleyici bağlantısı koptu; yeniden denenecek");
                await Task.Delay(TimeSpan.FromSeconds(5), durdur);
            }
        }
    }

    private async Task IletAsync(string yuk, CancellationToken iptal)
    {
        try
        {
            if (!long.TryParse(yuk, out var id) || await uyarilar.OkuAsync(id, iptal) is not { } u) return;
            await hub.Clients.Group(CanliHubu.PayGrubu(u.Sembol)).SendAsync(CanliHub.YeniUyari, Donusum.Uyari(u), iptal);
        }
        catch (Exception hata)
        {
            log.LogWarning(hata, "Uyarı {Yuk} iletilemedi", yuk);
        }
    }
}
