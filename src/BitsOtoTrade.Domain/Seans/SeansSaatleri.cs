namespace BitsOtoTrade.Domain.Seans;

/// <summary>
/// Bir işlem gününün seans bölümleri, İstanbul yerel saatiyle (Pay Piyasası Prosedürü Ek-9).
/// Tam gün: açılış emir toplama 09:40, açılış fiyatı 09:55, sürekli işlem 10:00–18:00, kapanış fiyatı 18:05, seans sonu 18:10.
/// Yarım gün: sürekli işlem 10:00–12:30, kapanış fiyatı 12:35, seans sonu 12:40. "(+)" saatler işlemlere göre birkaç saniye kayabilir.
/// </summary>
public sealed record SeansSaatleri(
    DateOnly Tarih,
    SeansGunuTuru Tur,
    TimeOnly AcilisEmirToplama,
    TimeOnly AcilisFiyatBelirleme,
    TimeOnly SurekliIslemBaslangic,
    TimeOnly SurekliIslemBitis,
    TimeOnly KapanisFiyatBelirleme,
    TimeOnly KapanisBitis,
    TimeOnly IlkOtomatikAlim,
    TimeOnly SonOtomatikAlim,
    TimeOnly PozisyonKapatma)
{
    public static SeansSaatleri Olustur(DateOnly tarih, SeansGunuTuru tur, OtomatikIslemSaatAyarlari ayar)
    {
        if (tur == SeansGunuTuru.Tatil)
            throw new ArgumentException("Tatil gününün seans saati yok.", nameof(tur));

        var acilis = new TimeOnly(9, 40);
        var acilisFiyati = new TimeOnly(9, 55);
        var surekliBaslangic = new TimeOnly(10, 0);
        var (surekliBitis, kapanisFiyati, kapanisBitis) = tur == SeansGunuTuru.TamGun
            ? (new TimeOnly(18, 0), new TimeOnly(18, 5), new TimeOnly(18, 10))
            : (new TimeOnly(12, 30), new TimeOnly(12, 35), new TimeOnly(12, 40));

        return new SeansSaatleri(tarih, tur, acilis, acilisFiyati, surekliBaslangic, surekliBitis, kapanisFiyati, kapanisBitis,
            IlkOtomatikAlim: surekliBaslangic.Add(ayar.AcilisBeklemesi),
            SonOtomatikAlim: surekliBitis.Add(-ayar.SonAlimPayi),
            PozisyonKapatma: surekliBitis.Add(-ayar.KapatmaPayi));
    }

    /// <summary>Sürekli işlem bölümünde mi (başlangıç dahil, bitiş hariç).</summary>
    public bool SurekliIslemde(TimeOnly saat) => saat >= SurekliIslemBaslangic && saat < SurekliIslemBitis;

    /// <summary>Otomatik yeni alım yapılabilir mi (ilk alım dahil, son alım hariç).</summary>
    public bool YeniAlimSerbest(TimeOnly saat) => saat >= IlkOtomatikAlim && saat < SonOtomatikAlim;

    /// <summary>Açık pozisyonların kapatılma zamanı geldi mi.</summary>
    public bool KapatmaZamani(TimeOnly saat) => saat >= PozisyonKapatma;
}
