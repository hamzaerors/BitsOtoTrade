namespace BitsOtoTrade.Domain.Piyasa;

/// <summary>Bir payın gün içi taban ve tavan fiyatı (Pay Piyasası Prosedürü 5.1.11).</summary>
public readonly record struct FiyatLimiti(decimal Taban, decimal Tavan)
{
    /// <summary>
    /// Baz fiyat ve pazar marjından limitleri hesaplar. Yuvarlama içeri doğrudur:
    /// tavan aşağı adıma, taban yukarı adıma (işlem yapılabilecek aralık daralır).
    /// </summary>
    public static FiyatLimiti Hesapla(decimal bazFiyat, Pazar pazar)
    {
        if (bazFiyat < FiyatAdimi.EnDusukFiyat)
            throw new ArgumentOutOfRangeException(nameof(bazFiyat), bazFiyat, "Baz fiyat en az 0,01 TL olmalı.");
        var marj = PazarKurallari.FiyatMarji(pazar);
        var tavan = FiyatAdimi.Yuvarla(bazFiyat * (1 + marj), YuvarlamaYonu.Asagi);
        var taban = FiyatAdimi.Yuvarla(bazFiyat * (1 - marj), YuvarlamaYonu.Yukari);
        return new FiyatLimiti(taban, tavan);
    }

    public bool IcindeMi(decimal fiyat) => fiyat >= Taban && fiyat <= Tavan;

    /// <summary>Fiyatın tavana oransal uzaklığı (0,01 = %1). Piyasa kuralı: %1'den yakınsa otomatik alım yok.</summary>
    public decimal TavanaUzaklik(decimal fiyat)
    {
        if (fiyat <= 0) throw new ArgumentOutOfRangeException(nameof(fiyat), fiyat, "Fiyat pozitif olmalı.");
        return (Tavan - fiyat) / fiyat;
    }
}
