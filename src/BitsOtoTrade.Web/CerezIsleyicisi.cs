using Microsoft.AspNetCore.Components.WebAssembly.Http;

namespace BitsOtoTrade.Web;

/// <summary>
/// Tarayıcıda API'nin oturum çerezinin gönderilmesini sağlar (fetch credentials: include). Çerez HttpOnly olduğu için
/// JavaScript'ten okunamaz; web istemcisi belirteç saklamaz.
/// </summary>
public sealed class CerezIsleyicisi : DelegatingHandler
{
    protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
    {
        request.SetBrowserRequestCredentials(BrowserRequestCredentials.Include);
        return base.SendAsync(request, cancellationToken);
    }
}
