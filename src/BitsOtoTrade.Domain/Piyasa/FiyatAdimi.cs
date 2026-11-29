namespace BitsOtoTrade.Domain.Piyasa;

public enum YuvarlamaYonu
{
    Asagi,
    Yukari,
}

/// <summary>
/// Paylarda fiyat adımı (Pay Piyasası Prosedürü 5.1.9, Tablo-7). Adım baz fiyata değil
/// emrin fiyat seviyesine göre belirlenir.
/// </summary>
public static class FiyatAdimi
{
    // (alt sınır dahil, adım) — yüksekten düşüğe.
    private static readonly (decimal AltSinir, decimal Adim)[] Tablo =
    [
        (2500.00m, 2.50m),
        (1000.00m, 1.00m),
        (500.00m, 0.50m),
        (250.00m, 0.25m),
        (100.00m, 0.10m),
        (50.00m, 0.05m),
        (20.00m, 0.02m),
        (0.01m, 0.01m),
    ];

    public const decimal EnDusukFiyat = 0.01m;

    /// <summary>Verilen fiyat seviyesinde geçerli adım.</summary>
    public static decimal Bul(decimal fiyat)
    {
        if (fiyat < EnDusukFiyat)
            throw new ArgumentOutOfRangeException(nameof(fiyat), fiyat, "Fiyat en az 0,01 TL olmalı.");
        foreach (var (altSinir, adim) in Tablo)
            if (fiyat >= altSinir) return adim;
        throw new InvalidOperationException("Fiyat adımı tablosu eksik.");
    }

    /// <summary>Fiyat kendi seviyesindeki adımın tam katı mı.</summary>
    public static bool GecerliMi(decimal fiyat) => fiyat >= EnDusukFiyat && fiyat % Bul(fiyat) == 0m;

    /// <summary>
    /// Fiyatı geçerli bir adıma yuvarlar. Aşağı yuvarlamada sonuç her zaman fiyattan küçük ya da eşit,
    /// yukarıda büyük ya da eşittir; seviye sınırında sonucun kendi seviyesindeki adımı da sağlanır.
    /// </summary>
    public static decimal Yuvarla(decimal fiyat, YuvarlamaYonu yon)
    {
        if (fiyat < EnDusukFiyat)
            return yon == YuvarlamaYonu.Yukari ? EnDusukFiyat
                : throw new ArgumentOutOfRangeException(nameof(fiyat), fiyat, "0,01 TL'nin altına aşağı yuvarlanamaz.");

        var adim = Bul(fiyat);
        var sonuc = yon == YuvarlamaYonu.Asagi
            ? Math.Floor(fiyat / adim) * adim
            : Math.Ceiling(fiyat / adim) * adim;

        // Yukarı yuvarlama bir üst seviyeye taşarsa (ör. 49,99 → 50,00) sonuç o seviyenin de katıdır,
        // çünkü seviye alt sınırları her adımın katıdır. Aşağı yuvarlama aynı seviyede kalır.
        return sonuc < EnDusukFiyat ? EnDusukFiyat : sonuc;
    }
}
