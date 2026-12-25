namespace BitsOtoTrade.Domain.Islem;

/// <summary>BIST 100'ün rejimi (T31). Sakin yalnız "oynaklık olağan ve trend belirgin" demektir; trend aşağı da olabilir.</summary>
public enum PiyasaRejimi
{
    Sakin,
    Yatay,
    Gergin,
    SertDusus,
}

/// <summary>
/// Karar mumunda payın modül ölçüleri (T31); bilinmeyen değer null (açık modül alım yaptırmaz).
/// </summary>
/// <param name="Adx">Saatlik ADX 14.</param>
/// <param name="TrendYukari">Saatlik +DI &gt; −DI.</param>
/// <param name="GoreceliGuc">Son 20 işlem gününde payın getirisi eksi BIST 100 getirisi.</param>
/// <param name="GoreceliHacim">Son 15 dakikanın hacmi ÷ önceki günlerin aynı saatlerindeki ortalama.</param>
public sealed record ModulOlcumu(decimal? Adx = null, bool? TrendYukari = null, decimal? GoreceliGuc = null, decimal? GoreceliHacim = null);

/// <summary>
/// Seçimli modüller (PRJ-0004 T31). Hepsi varsayılan olarak KAPALI ve yalnız alıma ek koşul getirir: hiçbiri alım başlatmaz, stop ya
/// da risk kuralını değiştirmez. Aynı mumlardan hesaplandıkları için birbirinden bağımsız kanıt sayılmazlar; her biri geriye dönük
/// testte tek tek açılıp ölçülmeden kullanılmaz.
/// </summary>
public sealed record ModulAyarlari
{
    /// <summary>BIST 100 sert düşüşteyse yeni alım yok.</summary>
    public bool RejimFiltresi { get; init; }

    /// <summary>Payın saatlik trendi yukarı ve ADX en az <see cref="EnAzAdx"/> değilse alım yok.</summary>
    public bool TrendGucu { get; init; }

    public decimal EnAzAdx { get; init; } = 20m;

    /// <summary>Pay son 20 işlem gününde BIST 100'den iyi değilse alım yok.</summary>
    public bool GoreceliGuc { get; init; }

    /// <summary>Hacim olağanın <see cref="HacimKati"/> katına ulaşmadıysa alım yok; ulaşınca günde bir kez uyarı kaydı yazılır.</summary>
    public bool OlaganDisiHacim { get; init; }

    public decimal HacimKati { get; init; } = 2m;

    /// <summary>T32: açık modüllerin görüşü nasıl birleştirilir.</summary>
    public KoordinasyonKurali Koordinasyon { get; init; } = KoordinasyonKurali.Hepsi;

    /// <summary>Oylamada gereken en az onay (rejim oy vermez, veto eder).</summary>
    public int EnAzOnay { get; init; } = 2;

    public static ModulAyarlari Kapali { get; } = new();

    public bool AcikVar => RejimFiltresi || TrendGucu || GoreceliGuc || OlaganDisiHacim;

    /// <summary>Oy veren açık modül sayısı (rejim hariç).</summary>
    public int OySayisi => (TrendGucu ? 1 : 0) + (GoreceliGuc ? 1 : 0) + (OlaganDisiHacim ? 1 : 0);

    public string? Dogrula()
    {
        if (EnAzAdx is < 5m or > 60m) return "En az ADX 5–60 arasında olmalı.";
        if (HacimKati is < 1.1m or > 20m) return "Hacim katı 1,1–20 arasında olmalı.";
        if (!Enum.IsDefined(Koordinasyon)) return "Koordinasyon Hepsi ya da Oylama olmalı.";
        // Oy veren modülden çok onay istenirse alım hiç yapılamaz; sessizce işlem yapmayan bot yerine açık hata.
        if (Koordinasyon == KoordinasyonKurali.Oylama && AcikVar && (EnAzOnay < 1 || EnAzOnay > OySayisi))
            return $"Oylamada en az onay 1 ile oy veren açık modül sayısı ({OySayisi}) arasında olmalı (rejim oy vermez).";
        return null;
    }
}
