using Microsoft.EntityFrameworkCore;

namespace BitsOtoTrade.Infrastructure.Veri;

/// <summary>
/// Kısa ömürlü <see cref="BitsOtoDbContext"/> üretir; her bağlam açılışında hesap kapsamı yazılır.
/// Bir bağlam iş parçacıkları arasında paylaşılmaz (database-rules).
/// </summary>
public sealed class VeriTabaniFabrikasi(string baglantiDizesi)
{
    public BitsOtoDbContext Ac(HesapKapsami kapsam)
    {
        var secenekler = new DbContextOptionsBuilder<BitsOtoDbContext>()
            .UseNpgsql(baglantiDizesi, o => o.MigrationsHistoryTable("__ef_gecmisi"))
            .AddInterceptors(new KapsamKesicisi(kapsam))
            .Options;
        return new BitsOtoDbContext(secenekler);
    }

    /// <summary>Yalnız ortak piyasa verisi (pay, mum, formasyon, uyarı) için; hesap satırı görmez.</summary>
    public BitsOtoDbContext AcPiyasa() => Ac(HesapKapsami.Bos);
}
