using BitsOtoTrade.Domain.Islem;
using BitsOtoTrade.Domain.Piyasa;

namespace BitsOtoTrade.Application.Islem;

/// <summary>Çalışan bir Demo oturumu (arka plan servisinin hangi hesapları işleyeceği; hesap ayrıntısı içermez).</summary>
/// <summary>Çalışan Demo oturumu; T27: oturumun analiz ufku ve strateji profili.</summary>
public sealed record AktifDemo(Guid HesapId, long OturumId, DateTimeOffset? BitisSiniri, short AnalizUfku = 0, short StratejiProfili = 0,
    bool BistFiltresi = true, bool GeceTasima = false, string? Moduller = null)
{
    /// <summary>Modül metni bozuksa seçim yok sayılmaz, tüm modüller kapalı sayılır.</summary>
    public StratejiSecimi Strateji => new((AnalizUfku)AnalizUfku, (StratejiProfili)StratejiProfili, BistFiltresi, GeceTasima,
        Moduller is null ? null : ModulKodu.Coz(Moduller).Ayar ?? ModulAyarlari.Kapali);
}

/// <summary>Bir mumda üretilen ve tek işlemde (atomik) kaydedilecek sonuç.</summary>
public sealed record IslemKaydi(IReadOnlyList<Gerceklesme> Gerceklesmeler, IReadOnlyList<RiskOlayi> Olaylar, decimal? ParaHareketi = null, GunlukSonuc? Gunluk = null);

/// <summary>
/// Demo (ve 2. fazda gerçek hesap) işlem kayıtları. Her çağrı yalnız verilen hesabın kapsamında çalışır (RLS).
/// <see cref="GuncelleAsync"/> durumu satır kilidiyle okur, değiştirir ve aynı işlemde yazar: API (para hareketi,
/// yeniden başlatma) ile arka plan servisi aynı anda aynı hesabı bozamaz.
/// </summary>
public interface IIslemDeposu
{
    Task<IReadOnlyList<AktifDemo>> AktifDemolarAsync(CancellationToken iptal);

    /// <summary>Yeni oturum açar; hesapta çalışan oturum varsa hata.</summary>
    Task<long> OturumBaslatAsync(Guid hesapId, decimal tutar, DateTimeOffset an, DateTimeOffset? bitisSiniri, CancellationToken iptal, StratejiSecimi? strateji = null);

    /// <summary>
    /// Kilitli okuma → <paramref name="islem"/> → yazma. İşlem null dönerse hiçbir şey yazılmaz. Çalışan oturum yoksa false.
    /// </summary>
    Task<bool> GuncelleAsync(Guid hesapId, Func<long, HesapDurumu, IslemKaydi?> islem, CancellationToken iptal);

    /// <summary>Oturumu bitirir; son durumun değeri sonuç olarak saklanır.</summary>
    Task OturumuBitirAsync(Guid hesapId, string neden, DateTimeOffset an, RiskAyarlari ayar, CancellationToken iptal);

    /// <summary>Hesabın izleme listesindeki alım oranları (R-02); oran tanımsızsa null.</summary>
    Task<IReadOnlyDictionary<Sembol, decimal?>> AlimOranlariAsync(Guid hesapId, CancellationToken iptal);
}

/// <summary>
/// Emirleri gerçekleştiren taraf. Demo'da sanal aracı kurum (bekleyen emirleri bir sonraki mumla doldurur);
/// 2. fazda aracı kurum adaptörü bu portun yerine geçer (kullanıcı onayı gerekir).
/// </summary>
public interface IEmirDoldurucu
{
    IReadOnlyList<Gerceklesme> Doldur(HesapDurumu durum, Mum mum, SiraDurumu sira, FiyatLimiti? limit);
}
