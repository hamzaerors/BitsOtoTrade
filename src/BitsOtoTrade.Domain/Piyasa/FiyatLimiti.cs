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

    /// <summary>Kapanış seansında geçerli aralık: sürekli işlemdeki son fiyatın ±%3'ü, içeri yuvarlanmış ve günlük limitle sınırlı.</summary>
    public FiyatLimiti KapanisSeansiAraligi(decimal surekliIslemSonFiyati)
    {
        if (surekliIslemSonFiyati < FiyatAdimi.EnDusukFiyat)
            throw new ArgumentOutOfRangeException(nameof(surekliIslemSonFiyati), surekliIslemSonFiyati, "Son fiyat en az 0,01 TL olmalı.");
        var m = PazarKurallari.KapanisSeansiMarji;
        var tavan = Math.Min(Tavan, FiyatAdimi.Yuvarla(surekliIslemSonFiyati * (1 + m), YuvarlamaYonu.Asagi));
        var taban = Math.Max(Taban, FiyatAdimi.Yuvarla(surekliIslemSonFiyati * (1 - m), YuvarlamaYonu.Yukari));
        return new FiyatLimiti(taban, tavan);
    }

    /// <summary>Fiyat tavana verilen eşikten daha yakın mı. Piyasa kuralı: %1'den yakınsa otomatik alım yok.</summary>
    public bool TavanaYakinMi(decimal fiyat, decimal esik = 0.01m) => TavanaUzaklik(fiyat) < esik;

    public bool IcindeMi(decimal fiyat) => fiyat >= Taban && fiyat <= Tavan;

    /// <summary>Fiyatın tavana oransal uzaklığı (0,01 = %1). Piyasa kuralı: %1'den yakınsa otomatik alım yok.</summary>
    public decimal TavanaUzaklik(decimal fiyat)
    {
        if (fiyat <= 0) throw new ArgumentOutOfRangeException(nameof(fiyat), fiyat, "Fiyat pozitif olmalı.");
        return (Tavan - fiyat) / fiyat;
    }
}
