using BitsOtoTrade.Domain.Piyasa;
using BitsOtoTrade.Domain.Seans;

namespace BitsOtoTrade.Application.Mumlar;

/// <summary>
/// 5 dakikalık mumları pay pay toplar, saatlik mumları üretir; tekrar, düzeltme, geç ve eksik mumu ayırt eder.
/// Saatlik mum, aralığının son 5 dakikalık mumu geldiğinde ya da sonraki bir aralıktan mum geldiğinde kapanır.
/// Günün açık kalan aralığı <see cref="GunuKapat"/> ile kapatılır. Bir payın mumları sırayla tek iş parçacığından eklenir.
/// </summary>
public sealed class MumToplayici(SeansTakvimi takvim)
{
    private readonly Dictionary<Sembol, PayDurumu> _durumlar = [];

    public MumToplamaSonucu Ekle(Mum mum)
    {
        ArgumentNullException.ThrowIfNull(mum);
        if (mum.Dilim != ZamanDilimi.BesDakika)
            return MumToplamaSonucu.Red($"Yalnız 5 dakikalık mum toplanır; gelen: {mum.Dilim}.");

        var (tarih, saat) = IstanbulSaati.TarihVeSaat(mum.Baslangic);
        var seans = takvim.Saatler(tarih);
        if (seans is null)
            return MumToplamaSonucu.Red($"{tarih} işlem günü değil.");
        if (!SeansDilimleri.BesDakikayaHizali(saat))
            return MumToplamaSonucu.Red($"{saat} 5 dakikalık ızgaraya oturmuyor.");
        if (!seans.SurekliIslemde(saat))
            return MumToplamaSonucu.Red($"{saat} sürekli işlem dışında.");

        var durum = Durum(mum.Sembol);
        var aralik = SeansDilimleri.SaatlikAralikBaslangici(seans, saat);
        var aralikAni = IstanbulSaati.Utc(tarih, aralik);

        if (durum.SonBaslangic is { } son && mum.Baslangic <= son)
            return GecEkle(durum, mum, aralikAni);

        var eksikler = Eksikler(durum, mum, tarih, seans);
        var kapananlar = new List<Mum>();
        if (durum.AcikAralik is { } acik && acik != aralikAni)
            kapananlar.AddRange(AcikAraligiKapat(durum));

        durum.AcikAralik = aralikAni;
        durum.AcikParcalar[mum.Baslangic] = mum;
        durum.SonBaslangic = mum.Baslangic;

        if (AraligiSonMumu(seans, saat))
            kapananlar.AddRange(AcikAraligiKapat(durum));

        return new MumToplamaSonucu(MumKabulDurumu.Yeni, kapananlar, eksikler);
    }

    /// <summary>Günün açık kalan saatlik aralığını (veri kesilmiş olsa bile) kapatır.</summary>
    public IReadOnlyList<Mum> GunuKapat(DateOnly tarih)
    {
        var kapananlar = new List<Mum>();
        foreach (var durum in _durumlar.Values)
        {
            if (durum.AcikAralik is { } acik && IstanbulSaati.TarihVeSaat(acik).Tarih <= tarih)
                kapananlar.AddRange(AcikAraligiKapat(durum));
        }
        return kapananlar;
    }

    private MumToplamaSonucu GecEkle(PayDurumu durum, Mum mum, DateTimeOffset aralikAni)
    {
        var acikAralikta = durum.AcikAralik == aralikAni;
        if (acikAralikta && durum.AcikParcalar.TryGetValue(mum.Baslangic, out var mevcut))
        {
            if (mevcut == mum) return new MumToplamaSonucu(MumKabulDurumu.AyniTekrar, [], []);
            durum.AcikParcalar[mum.Baslangic] = mum;
            return new MumToplamaSonucu(MumKabulDurumu.Duzeltildi, [], []);
        }

        // Açık aralıktaki boşluğu dolduran geç mum saatlik muma katılır; kapanmış aralığınki katılmaz.
        if (acikAralikta)
            durum.AcikParcalar[mum.Baslangic] = mum;
        return new MumToplamaSonucu(MumKabulDurumu.Gecikmis, [], []);
    }

    private static IReadOnlyList<DateTimeOffset> Eksikler(PayDurumu durum, Mum mum, DateOnly tarih, SeansSaatleri seans)
    {
        // Eksikler yalnız gelen mumun günü içinde aranır: bir önceki günün sonu ya da günün başı eksikse buradan sayılır.
        var gununIlki = IstanbulSaati.Utc(tarih, seans.SurekliIslemBaslangic);
        var baslangic = durum.SonBaslangic is { } son && son >= gununIlki ? son.AddMinutes(5) : gununIlki;
        var liste = new List<DateTimeOffset>();
        for (var t = baslangic; t < mum.Baslangic; t = t.AddMinutes(5))
            liste.Add(t);
        return liste;
    }

    private static bool AraligiSonMumu(SeansSaatleri seans, TimeOnly saat)
    {
        var aralik = SeansDilimleri.SaatlikAralikBaslangici(seans, saat);
        var bitis = SeansDilimleri.SaatlikAraliklar(seans).Single(a => a.Baslangic == aralik).Bitis;
        return saat.Add(TimeSpan.FromMinutes(5)) == bitis;
    }

    private static IEnumerable<Mum> AcikAraligiKapat(PayDurumu durum)
    {
        if (durum.AcikAralik is not { } acik || durum.AcikParcalar.Count == 0)
        {
            durum.AcikAralik = null;
            return [];
        }
        var saatlik = MumBirlestirici.Birlestir([.. durum.AcikParcalar.Values], ZamanDilimi.BirSaat, acik);
        durum.AcikParcalar.Clear();
        durum.AcikAralik = null;
        return [saatlik];
    }

    private PayDurumu Durum(Sembol sembol)
    {
        if (!_durumlar.TryGetValue(sembol, out var durum))
            _durumlar[sembol] = durum = new PayDurumu();
        return durum;
    }

    private sealed class PayDurumu
    {
        public DateTimeOffset? SonBaslangic { get; set; }
        public DateTimeOffset? AcikAralik { get; set; }
        public SortedDictionary<DateTimeOffset, Mum> AcikParcalar { get; } = [];
    }
}
