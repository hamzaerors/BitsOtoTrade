namespace BitsOtoTrade.Domain.Piyasa;

/// <summary>
/// Bir zaman dilimindeki açılış, en yüksek, en düşük, kapanış ve hacim.
/// <see cref="Baslangic"/> mumun başladığı an (UTC); hacim lot olarak.
/// </summary>
public sealed record Mum
{
    public Sembol Sembol { get; }
    public ZamanDilimi Dilim { get; }
    public DateTimeOffset Baslangic { get; }
    public decimal Acilis { get; }
    public decimal EnYuksek { get; }
    public decimal EnDusuk { get; }
    public decimal Kapanis { get; }
    public long Hacim { get; }

    /// <summary>Sermaye artırımı ve temettüye göre düzeltilmiş mi. Göstergeler düzeltilmiş fiyatla hesaplanır.</summary>
    public bool Duzeltilmis { get; }

    public Mum(Sembol sembol, ZamanDilimi dilim, DateTimeOffset baslangic,
        decimal acilis, decimal enYuksek, decimal enDusuk, decimal kapanis, long hacim, bool duzeltilmis = true)
    {
        if (enDusuk <= 0)
            throw new ArgumentOutOfRangeException(nameof(enDusuk), enDusuk, "Fiyatlar pozitif olmalı.");
        if (enYuksek < Math.Max(acilis, kapanis) || enDusuk > Math.Min(acilis, kapanis))
            throw new ArgumentException(
                $"Tutarsız mum ({sembol} {baslangic:O}): en yüksek {enYuksek}, en düşük {enDusuk}, açılış {acilis}, kapanış {kapanis}.");
        if (hacim < 0)
            throw new ArgumentOutOfRangeException(nameof(hacim), hacim, "Hacim negatif olamaz.");

        Sembol = sembol;
        Dilim = dilim;
        Baslangic = baslangic.ToUniversalTime();
        Acilis = acilis;
        EnYuksek = enYuksek;
        EnDusuk = enDusuk;
        Kapanis = kapanis;
        Hacim = hacim;
        Duzeltilmis = duzeltilmis;
    }

    public decimal Govde => Math.Abs(Kapanis - Acilis);
    public decimal Aralik => EnYuksek - EnDusuk;
    public decimal UstFitil => EnYuksek - Math.Max(Acilis, Kapanis);
    public decimal AltFitil => Math.Min(Acilis, Kapanis) - EnDusuk;
    public bool YukselenMi => Kapanis > Acilis;
    public bool DusenMi => Kapanis < Acilis;
}
