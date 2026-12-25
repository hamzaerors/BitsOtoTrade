using BitsOtoTrade.Domain.Piyasa;

namespace BitsOtoTrade.Domain.Islem;

public enum IslemYonu
{
    Al,
    Sat,
}

/// <summary>Açık pozisyon. Yalnız alım yönlü (R-07): satış yalnız eldeki hisseyi kapatır.</summary>
public sealed class Pozisyon
{
    public required Sembol Sembol { get; init; }
    public long Adet { get; set; }
    public decimal OrtalamaMaliyet { get; set; }
    public decimal Stop { get; set; }

    /// <summary>Alımdaki stop: R (risk) = giriş − ilk stop.</summary>
    public decimal IlkStop { get; set; }
    public decimal SonFiyat { get; set; }
    public DateTimeOffset GirisZamani { get; set; }
    public long? UyariId { get; set; }

    /// <summary>T27: girişten bu yana en yüksek 5 dk kapanışı (iz süren stop).</summary>
    public decimal EnYuksekKapanis { get; set; }

    /// <summary>T27: hedefte yarım satış yapıldı mı (bir kez).</summary>
    public bool HedefSatildi { get; set; }

    /// <summary>T28: pozisyon kaç gece taşındı (her yeni günde bir artar).</summary>
    public int TasinanGun { get; set; }
}

/// <summary>Gönderilmiş, henüz dolmamış emir. Limit fiyatı yoksa piyasa emri (hızlı dolması gereken satışlar).</summary>
public sealed class BekleyenEmir
{
    public required Guid IstemciEmirKimligi { get; init; }
    public required Sembol Sembol { get; init; }
    public required IslemYonu Yon { get; init; }
    public long Adet { get; set; }
    public decimal? LimitFiyat { get; init; }

    /// <summary>Alımlarda dolunca pozisyona yazılacak stop.</summary>
    public decimal Stop { get; init; }
    public required DateTimeOffset Verilis { get; init; }
    public int GecenMum { get; set; }
    public required string Neden { get; init; }
    public long? UyariId { get; init; }
}

/// <summary>Bir emrin (kısmen ya da tamamen) dolması. Tutar = adet × fiyat; komisyon ayrıca düşülür.</summary>
public sealed record Gerceklesme(Guid IstemciEmirKimligi, Sembol Sembol, IslemYonu Yon, long Adet, decimal Fiyat, decimal Komisyon, DateTimeOffset Zaman, string Neden, long? UyariId);

public enum RiskOlayiTuru
{
    AlimReddedildi,
    AlimEmri,
    SatisEmri,
    StopTetiklendi,
    StopBasabasa,
    GunlukSinir,
    ToplamSinir,
    KorumaKuruldu,
    KorumaYukseldi,
    KorumaTetiklendi,
    KismiKarAlma,
    GunSonuKapatma,
    EmirIptal,
    GunBasladi,
    ParaHareketi,
    YenidenBaslatildi,
    DemoBasladi,
    DemoBitti,
    AlimDurduruldu,
    AlimAcildi,
    KapatmaIstendi,
    StopYukseldi,
    HedefSatisi,
    GunHedefi,
    GeceTasima,

    /// <summary>T31: payda olağandışı hacim (modül açıksa, günde bir kez). Sayı değeri veritabanındadır; yeni tür sona eklenir.</summary>
    HacimUyarisi,
}

/// <summary>Her karar gerekçesiyle kaydedilir (N-08): zaman, hesap, pay, tür, açıklama.</summary>
/// <summary>Risk olayı. Sınır olaylarında <see cref="Tutar"/> tetiklendiği andaki tutar, <see cref="Sinir"/> aşılan çizgidir (sarkma ölçümü, GAP-007).</summary>
public sealed record RiskOlayi(DateTimeOffset Zaman, RiskOlayiTuru Tur, Sembol? Sembol, string Aciklama, decimal? Tutar = null, decimal? Sinir = null);

/// <summary>Bir işlem gününün tutar özeti (performans ve başarı kapısı, K-031).</summary>
public sealed record GunlukSonuc(DateOnly Gun, decimal GunBasi, decimal Son, decimal EnYuksek, decimal EnDusuk, decimal Zirve);
