using System.Net;
using System.Net.Http.Json;
using BitsOtoTrade.Contracts;

namespace BitsOtoTrade.UnitTests.Ui;

/// <summary>Bileşen testleri için yol → yanıt eşlemeli sahte HTTP işleyicisi.</summary>
internal sealed class SahteApi : HttpMessageHandler
{
    private readonly Dictionary<string, Func<HttpRequestMessage, HttpResponseMessage>> _yollar = [];
    public List<HttpRequestMessage> Istekler { get; } = [];

    /// <summary>İstek gövdeleri (gönderim anında okunur; istek sonra atılsa da kalır), yol → JSON.</summary>
    public List<(string Yol, string Govde)> Govdeler { get; } = [];

    public SahteApi Yanit(string yontemVeYol, HttpStatusCode durum, object? govde = null)
    {
        _yollar[yontemVeYol] = _ => new HttpResponseMessage(durum) { Content = govde is null ? null : JsonContent.Create(govde) };
        return this;
    }

    protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage istek, CancellationToken iptal)
    {
        Istekler.Add(istek);
        if (istek.Content is { } c) Govdeler.Add((istek.RequestUri!.AbsolutePath, c.ReadAsStringAsync(iptal).GetAwaiter().GetResult()));
        var anahtar = $"{istek.Method} {istek.RequestUri!.PathAndQuery.TrimStart('/').Split('?')[0]}";
        return Task.FromResult(_yollar.TryGetValue(anahtar, out var f) ? f(istek) : new HttpResponseMessage(HttpStatusCode.NotFound));
    }

    public ApiIstemcisi Istemci() => new(new HttpClient(this) { BaseAddress = new Uri("http://test/") });
}
