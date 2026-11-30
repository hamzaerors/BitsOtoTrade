using BitsOtoTrade.Contracts;
using Microsoft.AspNetCore.SignalR.Client;

namespace BitsOtoTrade.Ui.Servisler;

/// <summary>
/// SignalR ile yeni uyarıları dinler. Kimlik bilgisinin taşınması (tarayıcı çerezi, mobilde belirteç) istemciye göre
/// değiştiği için HTTP işleyicisini saran fonksiyon dışarıdan verilir.
/// </summary>
public sealed class CanliUyariServisi(Uri hubAdresi, Func<HttpMessageHandler, HttpMessageHandler>? isleyiciSarmalayici = null) : IAsyncDisposable
{
    private HubConnection? _baglanti;

    public event Action<UyariYaniti>? YeniUyari;
    public bool Bagli => _baglanti?.State == HubConnectionState.Connected;

    public async Task BaslatAsync()
    {
        if (_baglanti is not null) return;
        _baglanti = new HubConnectionBuilder()
            .WithUrl(hubAdresi, o => { if (isleyiciSarmalayici is not null) o.HttpMessageHandlerFactory = isleyiciSarmalayici; })
            .WithAutomaticReconnect()
            .Build();
        _baglanti.On<UyariYaniti>(CanliHub.YeniUyari, u => YeniUyari?.Invoke(u));
        try { await _baglanti.StartAsync(); }
        catch (HttpRequestException) { /* bağlantı yoksa liste REST'ten yenilenir; otomatik yeniden bağlanma dener */ }
    }

    public async ValueTask DisposeAsync()
    {
        if (_baglanti is not null) await _baglanti.DisposeAsync();
    }
}
