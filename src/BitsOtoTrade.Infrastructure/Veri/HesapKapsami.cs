namespace BitsOtoTrade.Infrastructure.Veri;

/// <summary>
/// Bir veritabanı bağlantısının görebileceği hesaplar. Bağlantı açılışında oturum ayarı olarak verilir;
/// RLS politikaları yalnız bu hesapların satırlarını gösterir. Boş kapsam hiçbir hesap satırı görmez.
/// </summary>
public sealed record HesapKapsami(IReadOnlyCollection<Guid> Hesaplar)
{
    public static HesapKapsami Bos { get; } = new([]);

    public static HesapKapsami Tek(Guid hesap) => new([hesap]);

    /// <summary>PostgreSQL oturum ayarına yazılan değer: virgülle ayrılmış kimlikler.</summary>
    public string AyarDegeri => string.Join(',', Hesaplar);
}
