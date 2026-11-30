using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;

namespace BitsOtoTrade.Infrastructure.Veri;

/// <summary>
/// `dotnet ef` araçları için. Bağlantı dizesi BITSOTO_DB ortam değişkeninden okunur (repoda şifre tutulmaz).
/// Migration yönetici (sahip) kullanıcıyla uygulanır; uygulama kısıtlı kullanıcıyla bağlanır.
/// </summary>
public sealed class TasarimZamaniFabrikasi : IDesignTimeDbContextFactory<BitsOtoDbContext>
{
    public BitsOtoDbContext CreateDbContext(string[] args)
    {
        var baglanti = Environment.GetEnvironmentVariable("BITSOTO_DB") ?? "Host=localhost;Database=bitsoto";
        var secenekler = new DbContextOptionsBuilder<BitsOtoDbContext>()
            .UseNpgsql(baglanti, o => o.MigrationsHistoryTable("__ef_gecmisi"))
            .Options;
        return new BitsOtoDbContext(secenekler);
    }
}
