namespace BitsOtoTrade.Infrastructure.Veri;

/// <summary>
/// Bir veritabanı bağlantısının görebileceği hesaplar. Bağlantı açılışında oturum ayarı olarak verilir;
/// RLS politikaları yalnız bu hesapların satırlarını gösterir. Boş kapsam hiçbir hesap satırı görmez.
/// </summary>
/// <remarks>
/// <see cref="Kullanici"/> verilirse kullanıcı kendi kaydını ve kendi hesaplarının listesini görür (hesap açarken ve
/// girişten sonra hesapları bulmak için). <see cref="GirisEPosta"/> yalnız girişte, o e-postanın kaydını okumak içindir.
/// </remarks>
public sealed record HesapKapsami(IReadOnlyCollection<Guid> Hesaplar, Guid? Kullanici = null, string? GirisEPosta = null)
{
    public static HesapKapsami Bos { get; } = new([]);

    public static HesapKapsami Tek(Guid hesap) => new([hesap]);

    public static HesapKapsami KullaniciIcin(Guid kullanici, IReadOnlyCollection<Guid>? hesaplar = null) => new(hesaplar ?? [], kullanici);

    public static HesapKapsami Giris(string ePosta) => new([], null, ePosta.Trim().ToLowerInvariant());

    /// <summary>PostgreSQL oturum ayarına yazılan değer: virgülle ayrılmış kimlikler.</summary>
    public string AyarDegeri => string.Join(',', Hesaplar);
}
