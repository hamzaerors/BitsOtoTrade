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
/// <param name="ArdisikZarar">Hesapta bugün üst üste zararla kapanan işlem (motor doldurur).</param>
/// <param name="MaliyetR">Gidiş-dönüş maliyetin işlem riskine oranı (motor doldurur).</param>
public sealed record ModulOlcumu(decimal? Adx = null, bool? TrendYukari = null, decimal? GoreceliGuc = null, decimal? GoreceliHacim = null,
    int ArdisikZarar = 0, decimal? MaliyetR = null);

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

    /// <summary>T33: gün içinde üst üste <see cref="EnCokArdisikZarar"/> işlem zararla kapanırsa o gün yeni alım yok.</summary>
    public bool ZararFreni { get; init; }

    public int EnCokArdisikZarar { get; init; } = 3;

    /// <summary>
    /// T33: gidiş-dönüş maliyet (komisyon + kayma), işlemin riskinin <see cref="EnCokMaliyetR"/> katını aşıyorsa alım yok. Dar stoplu
    /// işlemde maliyet kazancı yer: %0,4 maliyet ve %1 stopta işlem daha başında 0,4R geridedir.
    /// </summary>
    public bool MaliyetFiltresi { get; init; }

    public decimal EnCokMaliyetR { get; init; } = 0.25m;

    /// <summary>T32: açık modüllerin görüşü nasıl birleştirilir.</summary>
    public KoordinasyonKurali Koordinasyon { get; init; } = KoordinasyonKurali.Hepsi;

    /// <summary>Oylamada gereken en az onay (rejim oy vermez, veto eder).</summary>
    public int EnAzOnay { get; init; } = 2;

    public static ModulAyarlari Kapali { get; } = new();

    public bool AcikVar => RejimFiltresi || TrendGucu || GoreceliGuc || OlaganDisiHacim || ZararFreni || MaliyetFiltresi;

    /// <summary>Oy veren açık modül sayısı (veto modülleri hariç: rejim, zarar freni, maliyet).</summary>
    public int OySayisi => (TrendGucu ? 1 : 0) + (GoreceliGuc ? 1 : 0) + (OlaganDisiHacim ? 1 : 0);

    public string? Dogrula()
    {
        if (EnAzAdx is < 5m or > 60m) return "En az ADX 5–60 arasında olmalı.";
        if (HacimKati is < 1.1m or > 20m) return "Hacim katı 1,1–20 arasında olmalı.";
        if (EnCokArdisikZarar is < 1 or > 10) return "Zarar freni 1–10 işlem arasında olmalı.";
        if (EnCokMaliyetR is < 0.05m or > 1m) return "Maliyet sınırı 0,05–1 R arasında olmalı.";
        if (!Enum.IsDefined(Koordinasyon)) return "Koordinasyon Hepsi ya da Oylama olmalı.";
        // Oy veren modülden çok onay istenirse alım hiç yapılamaz; sessizce işlem yapmayan bot yerine açık hata.
        if (Koordinasyon == KoordinasyonKurali.Oylama && AcikVar && (EnAzOnay < 1 || EnAzOnay > OySayisi))
            return $"Oylamada en az onay 1 ile oy veren açık modül sayısı ({OySayisi}) arasında olmalı (rejim, zarar freni ve maliyet oy vermez).";
        return null;
    }
}
