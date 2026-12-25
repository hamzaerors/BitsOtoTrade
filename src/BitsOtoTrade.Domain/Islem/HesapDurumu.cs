using BitsOtoTrade.Domain.Piyasa;

namespace BitsOtoTrade.Domain.Islem;

/// <summary>
/// Otomatik işlem yapan bir hesabın (Demo ya da 2. fazda gerçek) durumu. Yeniden başlatmada kayıttan aynen kurulur;
/// gün başı tutarı, zirve, koruma çizgisi ve kilitler sıfırlanmaz (R-09).
/// </summary>
public sealed class HesapDurumu
{
    public required Guid HesapId { get; init; }
    public decimal Nakit { get; set; }
    public Dictionary<Sembol, Pozisyon> Pozisyonlar { get; init; } = [];
    public List<BekleyenEmir> Bekleyenler { get; init; } = [];

    /// <summary>R-01 yatırım tutarı: bot yalnız bununla işlem yapar. R-15 para hareketleri buna ve zirveye eklenir.</summary>
    public decimal YatirimTutari { get; set; }

    /// <summary>R-04: tutarın ulaştığı en yüksek değer.</summary>
    public decimal Zirve { get; set; }

    public DateOnly? Gun { get; set; }
    public decimal GunBasiTutari { get; set; }
    public decimal GunIciZirveKar { get; set; }

    /// <summary>Gün içinde mum kapanışlarında görülen en yüksek ve en düşük tutar (sınırdan sarkma ve en büyük düşüş ölçümü).</summary>
    public decimal GunIciEnYuksek { get; set; }
    public decimal GunIciEnDusuk { get; set; }

    /// <summary>R-05: kurulduysa tutarın inemeyeceği çizgi; yalnız yukarı hareket eder.</summary>
    public decimal? KorumaCizgisi { get; set; }
    public bool KismiSatisYapildi { get; set; }

    /// <summary>T27: bugün günlük hedefe ulaşıldı; yeni alım yok, kâr hedefin yarısına düşerse gün kapanır.</summary>
    public bool GunHedefineUlasti { get; set; }

    /// <summary>T33: bugün üst üste zararla kapanan işlem sayısı (kârlı işlem sıfırlar).</summary>
    public int BugunArdisikZarar { get; set; }
    public bool GunKapandi { get; set; }
    public string? GunKapanisNedeni { get; set; }

    /// <summary>R-04 tetiklendiyse bot durur; kullanıcı bilinçli olarak yeniden başlatana kadar alım yapılmaz.</summary>
    public bool Durduruldu { get; set; }
    public int BugunAlim { get; set; }

    /// <summary>K-033: kullanıcı yeni alımı durdurdu; stop, sat uyarısı ve gün sonu çalışmaya devam eder.</summary>
    public bool AlimDurduruldu { get; set; }

    /// <summary>K-033: kullanıcı "hepsini sat ve durdur" dedi; her mumda kalan pozisyonlar satılır, bitince deneme biter.</summary>
    public bool Kapatiliyor { get; set; }

    /// <summary>Kapatma tamamlandı mı: pozisyon ve bekleyen emir kalmadı.</summary>
    public bool KapatmaTamam => Kapatiliyor && Pozisyonlar.Count == 0 && Bekleyenler.Count == 0;
    public HashSet<Sembol> BugunStopOlanlar { get; init; } = [];

    /// <summary>
    /// Tutar: nakit + açık pozisyonların son fiyattan değeri, satış komisyonu ve kayma düşülerek (kâr/zarar tanımı).
    /// Bekleyen alım emirleri için ayrılan nakit nakitte durur (dolunca düşülür).
    /// </summary>
    public decimal Deger(RiskAyarlari a) =>
        Nakit + Pozisyonlar.Values.Sum(p => p.Adet * p.SonFiyat * (1 - a.Komisyon));

    /// <summary>Gün içi kâr oranı (gün başına göre).</summary>
    public decimal GunKari(RiskAyarlari a) => GunBasiTutari == 0 ? 0 : Deger(a) / GunBasiTutari - 1;

    /// <summary>Günün özeti; gün başlamadıysa null.</summary>
    public GunlukSonuc? GunlukSonuc(RiskAyarlari a) =>
        Gun is { } g ? new GunlukSonuc(g, GunBasiTutari, Math.Round(Deger(a), 2), GunIciEnYuksek, GunIciEnDusuk, Zirve) : null;

    public static HesapDurumu Yeni(Guid hesapId, decimal yatirimTutari) => new()
    {
        HesapId = hesapId,
        Nakit = yatirimTutari,
        YatirimTutari = yatirimTutari,
        Zirve = yatirimTutari,
    };
}
