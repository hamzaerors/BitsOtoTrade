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
    private readonly CancellationTokenSource _kapat = new();

    /// <summary>İlk bağlantı kurulamazsa bu aralıkla yeniden denenir (otomatik yeniden bağlanma yalnız kurulmuş bağlantı kopunca çalışır).</summary>
    public TimeSpan YenidenDenemeAraligi { get; init; } = TimeSpan.FromSeconds(10);

    /// <summary>Taşıma türü kısıtı (test sunucusu WebSocket desteklemediği için testte LongPolling); boşsa SignalR seçer.</summary>
    public Microsoft.AspNetCore.Http.Connections.HttpTransportType? Tasimalar { get; init; }

    public event Action<UyariYaniti>? YeniUyari;
    public bool Bagli => _baglanti?.State == HubConnectionState.Connected;

    public async Task BaslatAsync()
    {
        if (_baglanti is not null) return;
        _baglanti = new HubConnectionBuilder()
            .WithUrl(hubAdresi, o =>
            {
                if (isleyiciSarmalayici is not null) o.HttpMessageHandlerFactory = isleyiciSarmalayici;
                if (Tasimalar is { } t) o.Transports = t;
            })
            .WithAutomaticReconnect()
            .Build();
        _baglanti.On<UyariYaniti>(CanliHub.YeniUyari, u => YeniUyari?.Invoke(u));
        if (!await DeneAsync()) _ = YenidenDeneAsync();
    }

    private async Task<bool> DeneAsync()
    {
        try { await _baglanti!.StartAsync(_kapat.Token); return true; }
        catch (Exception e) when (e is HttpRequestException or InvalidOperationException or System.Net.WebSockets.WebSocketException)
        {
            return false;   // API kapalı ya da ağ yok: liste REST'ten yenilenir, bağlantı arka planda yeniden denenir
        }
    }

    private async Task YenidenDeneAsync()
    {
        try
        {
            while (!_kapat.IsCancellationRequested && _baglanti is { State: HubConnectionState.Disconnected })
            {
                await Task.Delay(YenidenDenemeAraligi, _kapat.Token);
                if (await DeneAsync()) return;
            }
        }
        catch (OperationCanceledException) { }
    }

    public async ValueTask DisposeAsync()
    {
        await _kapat.CancelAsync();
        if (_baglanti is not null) await _baglanti.DisposeAsync();
    }
}
