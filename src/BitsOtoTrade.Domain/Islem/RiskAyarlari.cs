using BitsOtoTrade.Domain.Piyasa;

namespace BitsOtoTrade.Domain.Islem;

/// <summary>
/// Risk ve para yönetimi ayarları (R-01–R-15). Değerler kullanıcı onaylı varsayılanlardır; kodda sabit değil, hesap başına
/// ayardır. Değiştirmek kullanıcı onayı ister (kırmızı çizgi 2).
/// </summary>
public sealed record RiskAyarlari
{
    /// <summary>R-03: gün başı tutarın bu oranı kadar kayıpta gün kapanır.</summary>
    public decimal GunlukKayipSiniri { get; init; } = 0.05m;

    /// <summary>R-04: ulaşılan en yüksek tutarın bu oranı kadar kayıpta her şey satılır ve bot durur.</summary>
    public decimal ToplamKayipSiniri { get; init; } = 0.15m;

    /// <summary>R-05: gün içi kâr bu orana ulaşınca koruma çizgisi kurulur.</summary>
    public decimal KorumaEsigi { get; init; } = 0.03m;

    /// <summary>R-05: koruma çizgisi gün içi zirve kârın bu kadar puan altını izler.</summary>
    public decimal KorumaGeriVerme { get; init; } = 0.01m;

    /// <summary>R-06: bu kârda açık pozisyonların yarısı satılır.</summary>
    public decimal KismiSatisEsigi { get; init; } = 0.05m;

    /// <summary>R-11: işlem başına risk (yatırım tutarının oranı).</summary>
    public decimal IslemBasiRisk { get; init; } = 0.01m;

    /// <summary>R-10: kâr bu kadar risk (R) olunca stop giriş fiyatına çekilir.</summary>
    public decimal BasabasRKati { get; init; } = 1m;

    /// <summary>R-12: eşzamanlı en çok pozisyon.</summary>
    public int EnCokPozisyon { get; init; } = 4;

    /// <summary>R-13: günde en çok alım.</summary>
    public int GunlukEnCokAlim { get; init; } = 10;

    /// <summary>R-14: limit alım fiyatı son fiyatın en çok bu kadar üstü.</summary>
    public decimal LimitPayi { get; init; } = 0.002m;

    /// <summary>R-14: dolmayan limit alım bu kadar mum sonra iptal.</summary>
    public int EmirIptalMum { get; init; } = 2;

    /// <summary>
    /// R-08 (PRJ-0004 T28): aracı kurum komisyonu, işlem tutarının binde 1'i (çevrim içi kurum tarifesi; bankalarda binde 1,5–2).
    /// Aracı kurum seçilince (Q-001) tarifesiyle güncellenir.
    /// </summary>
    public decimal KomisyonOrani { get; init; } = 0.001m;

    /// <summary>R-08: komisyon üzerinden alınan banka ve sigorta muameleleri vergisi (BSMV, %5).</summary>
    public decimal Bsmv { get; init; } = 0.05m;

    /// <summary>R-08: Borsa İstanbul pay piyasası borsa payı (işlem tutarının yüz binde 2,5'i).</summary>
    public decimal BorsaPayi { get; init; } = 0.000025m;

    /// <summary>R-08: bir yönde toplam maliyet oranı = komisyon × (1 + BSMV) + borsa payı (varsayılan %0,1075).</summary>
    public decimal Komisyon => KomisyonOrani * (1 + Bsmv) + BorsaPayi;

    /// <summary>
    /// R-08 kayma, fiyat adımı cinsinden: alış açılışın bu kadar adım üstünden dolar, satış açılıştan. Likit BIST paylarında
    /// alış-satış farkı bir fiyat adımıdır; gidiş-dönüş maliyeti bir adım olur (düşük fiyatlı payda oranca daha yüksek).
    /// </summary>
    public int KaymaAdimi { get; init; } = 1;

    /// <summary>Fiyatı bilinen işlem için gidiş-dönüş kayma oranı (adım ÷ fiyat).</summary>
    public decimal KaymaOrani(decimal fiyat) => fiyat > 0 ? KaymaAdimi * FiyatAdimi.Bul(fiyat) / fiyat : 0;

    /// <summary>
    /// Fiyatı bilinmeyen hesaplarda (uyarı başarı kapısı) bir yöndeki tahmini kayma oranı: gidiş-dönüş bir adımın ortalama payı.
    /// </summary>
    public decimal Kayma { get; init; } = 0.001m;

    /// <summary>Piyasa kuralı: tavana bu orandan yakınsa otomatik alım yok.</summary>
    public decimal TavanYakinligi { get; init; } = 0.01m;

    /// <summary>Piyasa kuralı: son 20 günün ortalama günlük işlem tutarı bunun altındaysa otomatik alım yok.</summary>
    public decimal LikiditeEsigi { get; init; } = 25_000_000m;

    /// <summary>
    /// K-032: açık pozisyonların (adet × (maliyet − stop), başaşa çekilmişse 0) ve bekleyen alımların (adet × (limit − stop))
    /// toplam riski yatırım tutarının bu oranını aşamaz. 4 × %1 = %4'e çıkabilen eşzamanlı riski günlük %5 sınırından uzak tutar.
    /// </summary>
    public decimal AcikRiskTavani { get; init; } = 0.03m;

    /// <summary>R-10: giriş ile stop arası en fazla bu oran. Alım limit fiyatından ölçülür (dolum limitten yüksek olamaz).</summary>
    public decimal StopEnCok { get; init; } = 0.03m;

    public static RiskAyarlari Varsayilan { get; } = new();
}
