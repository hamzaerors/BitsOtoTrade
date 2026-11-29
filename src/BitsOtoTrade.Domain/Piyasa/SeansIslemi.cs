namespace BitsOtoTrade.Domain.Piyasa;

/// <summary>
/// Açılış ya da kapanış seansında tek fiyattan oluşan işlem: belirlenen fiyat ve o fiyattan işlem gören lot.
/// Analizde açılış işlemi günün ilk, kapanış işlemi son 5 dakikalık mumuna katılır.
/// </summary>
public readonly record struct SeansIslemi(decimal Fiyat, long Hacim)
{
    public SeansIslemi Dogrula()
    {
        if (Fiyat <= 0) throw new ArgumentOutOfRangeException(nameof(Fiyat), Fiyat, "Seans fiyatı pozitif olmalı.");
        if (Hacim < 0) throw new ArgumentOutOfRangeException(nameof(Hacim), Hacim, "Hacim negatif olamaz.");
        return this;
    }
}
