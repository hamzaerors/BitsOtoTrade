using BitsOtoTrade.Domain.Piyasa;

namespace BitsOtoTrade.Application.Veri;

/// <summary>Bir payın o anki bilgisi: pazarı, tedbirleri ve işlem sırasının durumu.</summary>
public sealed record PayDurumu(Pay Pay, SiraDurumu Sira);

/// <summary>
/// Piyasa verisi portu (N-02). Aracı kurum seçilene kadar yapay veri ve CSV içe aktarma; sonra kurum adaptörü (Q-001).
/// Motor hangi uygulamanın bağlı olduğunu bilmez.
/// </summary>
public interface IPiyasaVerisi
{
    /// <summary>[başlangıç, bitiş) aralığındaki kapanmış mumlar, zamana göre artan. Günlük mumlar düzeltilmiş olmalı.</summary>
    Task<IReadOnlyList<Mum>> GecmisMumlarAsync(Sembol sembol, ZamanDilimi dilim, DateTimeOffset baslangic, DateTimeOffset bitis, CancellationToken iptal);

    /// <summary>Payın pazarı, tedbirleri ve sıra durumu. Bilinmiyorsa null: otomatik alım yapılmaz.</summary>
    Task<PayDurumu?> PayDurumuAsync(Sembol sembol, CancellationToken iptal);

    /// <summary>
    /// Kapanan 5 dakikalık mumların akışı; kapanışı <paramref name="sonra"/>'dan sonra olan mumlarla başlar (kesintide ya da
    /// akış yeniden kurulurken kaçanlar önce verilir), sonra canlı sürer. İptal edilene kadar sürer.
    /// </summary>
    IAsyncEnumerable<Mum> CanliMumlarAsync(IReadOnlyCollection<Sembol> semboller, DateTimeOffset sonra, CancellationToken iptal);
}

/// <summary>Mumların kalıcı deposu (Infrastructure uygular).</summary>
public interface IMumDeposu
{
    Task KaydetAsync(IReadOnlyCollection<Mum> mumlar, CancellationToken iptal);
    Task<IReadOnlyList<Mum>> OkuAsync(Sembol sembol, ZamanDilimi dilim, DateTimeOffset baslangic, DateTimeOffset bitis, CancellationToken iptal);
    Task<IReadOnlyList<Mum>> SonMumlarAsync(Sembol sembol, ZamanDilimi dilim, int adet, DateTimeOffset oncesi, CancellationToken iptal);
}
