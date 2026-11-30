using BitsOtoTrade.Api.Guvenlik;
using BitsOtoTrade.Infrastructure.Depolar;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.SignalR;

namespace BitsOtoTrade.Api.Canli;

/// <summary>
/// Gerçek zamanlı hub. Bağlanan istemci, hesaplarının izleme listesindeki payların gruplarına eklenir; yeni uyarı yalnız
/// o payı izleyenlere gider.
/// </summary>
[Authorize]
public sealed class CanliHubu(HesapDeposu hesaplar) : Hub
{
    public static string PayGrubu(string sembol) => $"pay:{sembol}";

    public override async Task OnConnectedAsync()
    {
        var kullanici = Context.User!.KullaniciId();
        foreach (var h in await hesaplar.KullanicininHesaplariAsync(kullanici, Context.ConnectionAborted))
            foreach (var i in await hesaplar.IzlemeListesiAsync(h.Id, Context.ConnectionAborted))
                await Groups.AddToGroupAsync(Context.ConnectionId, PayGrubu(i.Sembol), Context.ConnectionAborted);
        await base.OnConnectedAsync();
    }
}
