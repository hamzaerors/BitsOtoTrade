using System.Security.Claims;
using BitsOtoTrade.Infrastructure.Depolar;
using Microsoft.AspNetCore.Authentication;
using Microsoft.Extensions.Caching.Memory;

namespace BitsOtoTrade.Api.Guvenlik;

/// <summary>
/// İptal edilmiş oturumun çerezi ya da belirteci kabul edilmez (PRJ-0004 T14). Oturum durumu 60 sn önbelleklenir; çıkış aynı
/// süreçte önbelleği hemen düşürür. Oturum kimliği taşımayan (eski) kimlik de reddedilir: kullanıcı yeniden giriş yapar.
/// </summary>
public sealed class OturumDenetimi(OturumDeposu depo, IMemoryCache onbellek)
{
    public const string Iddia = "oturum";
    private static readonly TimeSpan Sure = TimeSpan.FromSeconds(60);

    public async Task<bool> AktifMiAsync(ClaimsPrincipal p, CancellationToken iptal)
    {
        if (!Guid.TryParse(p.FindFirstValue(ClaimTypes.NameIdentifier), out var k) || !Guid.TryParse(p.FindFirstValue(Iddia), out var o)) return false;
        if (onbellek.TryGetValue(o, out bool aktif)) return aktif;
        aktif = await depo.AktifMiAsync(k, o, iptal);
        onbellek.Set(o, aktif, Sure);
        return aktif;
    }

    public void Dusur(IEnumerable<Guid> oturumlar)
    {
        foreach (var o in oturumlar) onbellek.Set(o, false, Sure);
    }

    /// <summary>Kimlik doğrulamadan sonra: iptal edilmiş oturumun kimliği anonim sayılır, çerezi silinir.</summary>
    public static async Task AraKatman(HttpContext h, Func<Task> sonraki)
    {
        if (h.User.Identity?.IsAuthenticated == true && !await h.RequestServices.GetRequiredService<OturumDenetimi>().AktifMiAsync(h.User, h.RequestAborted))
        {
            if (h.User.Identity.AuthenticationType == Uclar.Uclar.CerezSemasi) await h.SignOutAsync(Uclar.Uclar.CerezSemasi);
            h.User = new ClaimsPrincipal(new ClaimsIdentity());
        }
        await sonraki();
    }
}
