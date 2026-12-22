using BitsOtoTrade.Analysis.Formasyonlar;
using BitsOtoTrade.Analysis.Uyarilar;
using BitsOtoTrade.Application.Isletim;
using BitsOtoTrade.Application.Mumlar;
using BitsOtoTrade.Application.Veri;
using BitsOtoTrade.Application.Zaman;
using BitsOtoTrade.Domain.Piyasa;
using BitsOtoTrade.Domain.Seans;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.Abstractions;

namespace BitsOtoTrade.Application.Analiz;

/// <summary>Bir 5 dakikalık mumun işlenmesinin sonucu.</summary>
public sealed record AnalizSonucu(
    MumKabulDurumu Durum,
    IReadOnlyList<Mum> KapananSaatlikMumlar,
    IReadOnlyList<FormasyonTespiti> Formasyonlar,
    IReadOnlyList<Uyari> Uyarilar,
    bool Gecikmis);

/// <summary>
/// Analiz döngüsü (T10). Her kapanan 5 dakikalık mumda: mumu kaydeder, saatlik mumu üretir, kapanan her dilim için
/// formasyonları tarar ve uyarı puanlar; tekrar engelinden geçen uyarıyı kaydeder. Gecikmiş mumun uyarısı
/// "gecikmiş" işaretlenir: analiz edilir ama işlem kararı vermez (N-03). Bir payın mumları sırayla işlenir.
/// </summary>
public sealed class AnalizDongusu(
    IMumDeposu mumlar,
    IFormasyonDeposu formasyonlar,
    IUyariDeposu uyarilar,
    IServisDurumuDeposu servisDurumu,
    SeansTakvimi takvim,
    ISaat saat,
    UyariPuanlayici? puanlayici = null,
    ILogger<AnalizDongusu>? log = null,
    TimeSpan veriGecikmesi = default)
{
    public const string ServisAdi = "analiz";

    /// <summary>Göstergelerin ısınması için okunan geçmiş (EMA 200 + pay).</summary>
    public const int GecmisMumSayisi = 260;

    /// <summary>
    /// Kapanışından bu kadar sonra işlenen mum (kesinti sonrası tamamlama) gecikmiş sayılır: analiz edilir, uyarısı "gecikmiş"
    /// işaretlenir, işlem kararı vermez (N-03). Canlı mum kapanıştan saniyeler sonra gelir; gecikmeli kaynakta (Yahoo) işlem
    /// kararının sınırına kaynağın bilinen gecikmesi eklenir (T30), yoksa Demo hiç işlem yapamaz.
    /// </summary>
    public static readonly TimeSpan GecikmeSiniri = TimeSpan.FromMinutes(5);

    private readonly MumToplayici _toplayici = new(takvim);
    private readonly UyariBekleme _bekleme = new();
    private readonly UyariPuanlayici _puanlayici = puanlayici ?? new UyariPuanlayici();
    private readonly FormasyonTarayici _tarayici = FormasyonTarayici.Tumu();
    private readonly ILogger _log = log ?? NullLogger<AnalizDongusu>.Instance;
    private DateTimeOffset? _sonMum;

    /// <summary>
    /// Yeniden başlatmada durumu kurar: bugünün kayıtlı 5 dakikalık mumları toplayıcıya yeniden verilir (analiz
    /// edilmeden) ve son bir günün uyarıları tekrar engeline yüklenir. Böylece aynı uyarı ikinci kez üretilmez.
    /// </summary>
    public async Task BaslatAsync(IReadOnlyCollection<Sembol> semboller, CancellationToken iptal)
    {
        var simdi = saat.SimdiUtc;
        var bugun = IstanbulSaati.TarihVeSaat(simdi).Tarih;
        var gununBasi = IstanbulSaati.Utc(bugun, TimeOnly.MinValue);
        foreach (var s in semboller) await BugunuYukleAsync(s, gununBasi, simdi, iptal);
        foreach (var u in await uyarilar.SonrakilerAsync(simdi.AddDays(-1), iptal))
            _bekleme.Kabul(new Uyari(u.Sembol, u.Dilim, u.Yon, 0, u.MumBaslangici, u.MumBaslangici, 0, UyariGucu.Orta, [], [], 0, 0, 0, []));
        _log.LogInformation("Analiz döngüsü başladı: {Pay} pay, son mum {SonMum}", semboller.Count, _sonMum);
    }

    /// <summary>
    /// Akışın kaldığı yer: son işlenen 5 dakikalık mumun kapanışı; bugün hiç mum işlenmediyse bugünün başı. Akış buradan
    /// sonrasını ister; böylece akış yeniden kurulurken ya da servis kapalıyken kapanan mumlar kaybolmaz.
    /// </summary>
    public DateTimeOffset AkisBaslangici()
    {
        var gununBasi = IstanbulSaati.Utc(IstanbulSaati.TarihVeSaat(saat.SimdiUtc).Tarih, TimeOnly.MinValue);
        return _sonMum is { } son && son.AddMinutes(5) > gununBasi ? son.AddMinutes(5) : gununBasi;
    }

    /// <summary>
    /// Servis çalışırken izleme listesine eklenen pay: bugünün kayıtlı mumları toplayıcıya verilir (analiz edilmeden). Böylece
    /// o saatin saatlik mumu eksik parçalardan üretilmez.
    /// </summary>
    public Task PayEkleAsync(Sembol sembol, CancellationToken iptal)
    {
        var simdi = saat.SimdiUtc;
        return BugunuYukleAsync(sembol, IstanbulSaati.Utc(IstanbulSaati.TarihVeSaat(simdi).Tarih, TimeOnly.MinValue), simdi, iptal);
    }

    private async Task BugunuYukleAsync(Sembol s, DateTimeOffset gununBasi, DateTimeOffset simdi, CancellationToken iptal)
    {
        foreach (var m in await mumlar.OkuAsync(s, ZamanDilimi.BesDakika, gununBasi, simdi, iptal))
        {
            _toplayici.Ekle(m);
            if (_sonMum is null || m.Baslangic > _sonMum) _sonMum = m.Baslangic;
        }
    }

    public async Task<AnalizSonucu> IsleAsync(Mum besDakika, CancellationToken iptal)
    {
        var baslangic = System.Diagnostics.Stopwatch.GetTimestamp();
        var kabul = _toplayici.Ekle(besDakika);
        Metrikler.MumIslendi.Add(1, new KeyValuePair<string, object?>("durum", kabul.Durum.ToString()));
        if (kabul.Durum is MumKabulDurumu.Reddedildi or MumKabulDurumu.AyniTekrar)
        {
            if (kabul.Durum == MumKabulDurumu.Reddedildi)
                _log.LogWarning("Mum reddedildi {Sembol} {Baslangic}: {Neden}", besDakika.Sembol, besDakika.Baslangic, kabul.RedNedeni);
            return new AnalizSonucu(kabul.Durum, [], [], [], false);
        }
        if (kabul.EksikBesDakikalikBaslangiclar.Count > 0)
            _log.LogWarning("{Sembol} için {Adet} eksik 5 dakikalık mum", besDakika.Sembol, kabul.EksikBesDakikalikBaslangiclar.Count);

        await mumlar.KaydetAsync([besDakika, .. kabul.KapananSaatlikMumlar], iptal);

        // Gecikmiş mum da analiz edilir (kendi zamanına göre) ama uyarısı "gecikmiş" işaretlenir: işlem kararı vermez (N-03).
        // Düzeltilen mum yalnız kaydedilir; o mumun kararı zaten verildi.
        var yas = saat.SimdiUtc - besDakika.Baslangic.AddMinutes(5);
        var gecikmis = kabul.Durum == MumKabulDurumu.Gecikmis || yas > GecikmeSiniri + veriGecikmesi;
        // Kayıttaki işaret gerçek saate göredir: gecikmeli kaynağın uyarısı ekranda "gecikmiş" görünür ve dış kanala bildirilmez.
        var uyariGecikmis = gecikmis || yas > GecikmeSiniri;
        var tumFormasyonlar = new List<FormasyonTespiti>();
        var tumUyarilar = new List<Uyari>();
        if (kabul.Durum != MumKabulDurumu.Duzeltildi)
        {
            var sonucBes = await DilimiAnalizEtAsync(besDakika.Sembol, ZamanDilimi.BesDakika, besDakika.Baslangic.AddMinutes(5), uyariGecikmis, iptal);
            tumFormasyonlar.AddRange(sonucBes.Formasyonlar);
            tumUyarilar.AddRange(sonucBes.Uyarilar);
            foreach (var saatlik in kabul.KapananSaatlikMumlar)
            {
                var sonucSaat = await DilimiAnalizEtAsync(saatlik.Sembol, ZamanDilimi.BirSaat, saatlik.Baslangic.AddHours(1), uyariGecikmis, iptal);
                tumFormasyonlar.AddRange(sonucSaat.Formasyonlar);
                tumUyarilar.AddRange(sonucSaat.Uyarilar);
            }
        }

        if (_sonMum is null || besDakika.Baslangic > _sonMum) _sonMum = besDakika.Baslangic;
        await servisDurumu.YazAsync(new ServisDurumu(ServisAdi, _sonMum, saat.SimdiUtc, "çalışıyor"), iptal);
        Metrikler.MumIslemeSuresi.Record(System.Diagnostics.Stopwatch.GetElapsedTime(baslangic).TotalMilliseconds);
        Metrikler.MumGecikmesi.Record(Math.Max(0, (saat.SimdiUtc - besDakika.Baslangic.AddMinutes(5)).TotalSeconds));
        return new AnalizSonucu(kabul.Durum, kabul.KapananSaatlikMumlar, tumFormasyonlar, tumUyarilar, gecikmis);
    }

    /// <summary>
    /// Gün sonu: açık kalan saatlik aralığı kapatır, her pay için günlük mumu 5 dakikalıklardan üretir ve günlük dilimi
    /// analiz eder (günlük uyarılar bilgi amaçlıdır).
    /// </summary>
    public async Task<IReadOnlyList<Uyari>> GunuKapatAsync(DateOnly tarih, IReadOnlyCollection<Sembol> semboller, CancellationToken iptal)
    {
        var saatlikler = _toplayici.GunuKapat(tarih);
        if (saatlikler.Count > 0) await mumlar.KaydetAsync(saatlikler, iptal);

        var uyariListesi = new List<Uyari>();
        var seans = takvim.Saatler(tarih);
        if (seans is null) return uyariListesi;
        var bas = IstanbulSaati.Utc(tarih, TimeOnly.MinValue);
        var son = IstanbulSaati.Utc(tarih.AddDays(1), TimeOnly.MinValue);
        foreach (var s in semboller)
        {
            var gunMumlari = await mumlar.OkuAsync(s, ZamanDilimi.BesDakika, bas, son, iptal);
            if (gunMumlari.Count == 0) continue;
            await mumlar.KaydetAsync([MumBirlestirici.Birlestir(gunMumlari, ZamanDilimi.BirGun, bas)], iptal);
            uyariListesi.AddRange((await DilimiAnalizEtAsync(s, ZamanDilimi.BirGun, son, false, iptal)).Uyarilar);
        }
        await servisDurumu.YazAsync(new ServisDurumu(ServisAdi, _sonMum, saat.SimdiUtc, $"{tarih:yyyy-MM-dd} kapandı"), iptal);
        return uyariListesi;
    }

    private async Task<(IReadOnlyList<FormasyonTespiti> Formasyonlar, IReadOnlyList<Uyari> Uyarilar)> DilimiAnalizEtAsync(
        Sembol sembol, ZamanDilimi dilim, DateTimeOffset oncesi, bool gecikmis, CancellationToken iptal)
    {
        var gecmis = await mumlar.SonMumlarAsync(sembol, dilim, GecmisMumSayisi, oncesi, iptal);
        if (gecmis.Count == 0) return ([], []);
        var seri = new AnalizSerisi(gecmis);
        var i = seri.Sayi - 1;
        var tespitler = _tarayici.IndekseKadar(seri, i);
        if (tespitler.Count > 0) await formasyonlar.KaydetAsync(tespitler, iptal);

        UstDilimDurumu? ust = null;
        if (dilim.UstDilim() is { } ustDilim)
            ust = UstDilimDurumu.Hesapla(await mumlar.SonMumlarAsync(sembol, ustDilim, GecmisMumSayisi, oncesi, iptal), oncesi);

        var yeni = new List<Uyari>();
        foreach (var u in _puanlayici.Degerlendir(seri, i, ust, tespitler))
        {
            if (!_bekleme.Kabul(u)) continue;
            if (await uyarilar.KaydetAsync(u, gecikmis, saat.SimdiUtc, iptal))
            {
                yeni.Add(u);
                Metrikler.UyariUretildi.Add(1, new KeyValuePair<string, object?>("dilim", u.Dilim.ToString()),
                    new KeyValuePair<string, object?>("guc", u.Guc.ToString()), new KeyValuePair<string, object?>("gecikmis", gecikmis));
                _log.LogInformation("Uyarı {Sembol} {Dilim} {Yon} puan {Puan} gecikmiş {Gecikmis}", u.Sembol, u.Dilim, u.Yon, u.Puan, gecikmis);
            }
        }
        return (tespitler, yeni);
    }
}
