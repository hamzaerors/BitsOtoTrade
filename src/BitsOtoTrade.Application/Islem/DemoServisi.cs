using BitsOtoTrade.Analysis.Uyarilar;
using BitsOtoTrade.Application.Isletim;
using BitsOtoTrade.Application.Analiz;
using BitsOtoTrade.Application.Mumlar;
using BitsOtoTrade.Application.Veri;
using BitsOtoTrade.Domain.Islem;
using BitsOtoTrade.Domain.Piyasa;
using BitsOtoTrade.Domain.Seans;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.Abstractions;
using FYon = BitsOtoTrade.Analysis.Formasyonlar.Yon;

namespace BitsOtoTrade.Application.Islem;

/// <summary>
/// Demo işlem servisi (T14). Analiz döngüsünün işlediği her 5 dakikalık mumda, çalışan her Demo oturumu için:
/// süre kontrolü → bekleyen emirlerin sanal aracı kurumla doldurulması → işlem motoru (R-01–R-15) → atomik kayıt.
/// Demo ile 2. faz aynı motoru kullanır; fark yalnız <see cref="IEmirDoldurucu"/> adaptöründedir.
/// Demo'nun işlem olayları yalnız ekranda gösterilir; bildirim kanalına gitmez (G-11).
/// </summary>
public sealed class DemoServisi(
    IIslemDeposu depo,
    IEmirDoldurucu kurum,
    IPiyasaVerisi veri,
    IMumDeposu mumlar,
    IUyariDeposu uyarilar,
    SeansTakvimi takvim,
    RiskAyarlari? ayarlar = null,
    ILogger<DemoServisi>? log = null)
{
    private readonly IslemMotoru _motor = new(ayarlar);
    private readonly ILogger _log = log ?? NullLogger<DemoServisi>.Instance;

    // Paket önbelleği: aynı başlangıçlı mumlar (bir paket) için çalışan oturumlar ve alım oranları bir kez okunur (N-10).
    private DateTimeOffset? _paket;
    private IReadOnlyList<AktifDemo> _demolar = [];
    private readonly Dictionary<Guid, IReadOnlyDictionary<Sembol, decimal?>> _oranlar = [];
    // Hesabın elde ya da emirde tuttuğu paylar (son kayıttan). İzlenmeyen ve elde olmayan payda hesap hiç açılmaz.
    private readonly Dictionary<Guid, HashSet<Sembol>> _eldekiler = [];

    public RiskAyarlari Ayarlar => _motor.Ayarlar;

    /// <summary>İşlenemeyen hesap-mum sayısı (servis durumu ve testler için).</summary>
    public int Hatalar { get; private set; }

    /// <summary>Kapanan 5 dakikalık mumu çalışan Demo oturumlarına uygular. Dönen değer işlenen oturum sayısı.</summary>
    public async Task<int> MumKapandiAsync(Mum mum, AnalizSonucu sonuc, CancellationToken iptal)
    {
        if (mum.Dilim != ZamanDilimi.BesDakika) return 0;
        if (sonuc.Durum is MumKabulDurumu.Reddedildi or MumKabulDurumu.AyniTekrar or MumKabulDurumu.Duzeltildi) return 0;
        // Geç gelen ya da kesinti sonrası tamamlanan mumla işlem yapılmaz (N-03): dolum, stop ve alım bir sonraki canlı mumda.
        if (sonuc.Gecikmis) return 0;
        var an = mum.Baslangic.AddMinutes(5);
        if (_paket != mum.Baslangic)
        {
            _paket = mum.Baslangic;
            _demolar = await depo.AktifDemolarAsync(iptal);
            _oranlar.Clear();
        }
        var demolar = _demolar;
        if (demolar.Count == 0) return 0;
        var (tarih, _) = IstanbulSaati.TarihVeSaat(mum.Baslangic);
        var seans = takvim.Saatler(tarih);
        if (seans is null) return 0;

        var baglam = await BaglamAsync(mum, sonuc, an, iptal);
        var islenen = 0;
        foreach (var demo in demolar)
        {
            if (DemoKurallari.SuresiDoldu(demo.BitisSiniri, an))
            {
                await depo.OturumuBitirAsync(demo.HesapId, "süre doldu (7 gün)", an, Ayarlar, iptal);
                _log.LogInformation("Demo süresi doldu: hesap {Hesap}", demo.HesapId);
                continue;
            }
            try
            {
                if (!_oranlar.TryGetValue(demo.HesapId, out var oranlar))
                    _oranlar[demo.HesapId] = oranlar = await depo.AlimOranlariAsync(demo.HesapId, iptal);
                var izleniyor = oranlar.TryGetValue(mum.Sembol, out var oran);
                if (!izleniyor && _eldekiler.TryGetValue(demo.HesapId, out var elde) && !elde.Contains(mum.Sembol)) continue;
                HashSet<Sembol>? yeniEldekiler = null;
                var kapatmaTamam = false;
                IReadOnlyList<Gerceklesme> sonDolumlar = [];
                IReadOnlyList<RiskOlayi> sonOlaylar = [];
                var oldu = await depo.GuncelleAsync(demo.HesapId, (_, d) =>
                {
                    yeniEldekiler = Eldekiler(d);
                    // İzleme listesinden çıkarılmış olsa da elde ya da emirde olan pay işlenmeye devam eder (stop, gün sonu).
                    if (!izleniyor && !d.Pozisyonlar.ContainsKey(mum.Sembol) && d.Bekleyenler.All(e => e.Sembol != mum.Sembol)) return null;
                    var dolumlar = kurum.Doldur(d, mum, baglam.Bilgi.Sira, baglam.Bilgi.Limit);
                    foreach (var g in dolumlar) _motor.Gerceklesti(d, g);
                    var r = _motor.MumKapandi(d, new MumGuncellemesi(mum, seans, baglam.Bilgi, baglam.Uyarilar, baglam.Trend, izleniyor ? oran : null));
                    yeniEldekiler = Eldekiler(d);
                    kapatmaTamam = d.KapatmaTamam;
                    (sonDolumlar, sonOlaylar) = (dolumlar, r.Olaylar);
                    return new IslemKaydi(dolumlar, r.Olaylar, Gunluk: d.GunlukSonuc(Ayarlar));
                }, iptal);
                // Önbellek yalnız kayıt başarıyla yazıldıktan sonra güncellenir; geri alınan durum önbelleğe girmez.
                if (oldu && yeniEldekiler is not null) _eldekiler[demo.HesapId] = yeniEldekiler;
                else _eldekiler.Remove(demo.HesapId);
                // K-033: "hepsini sat ve durdur" tamamlandı: deneme biter, sonuç saklanır.
                if (oldu && kapatmaTamam) await depo.OturumuBitirAsync(demo.HesapId, "kullanıcı: hepsi satıldı ve durduruldu", an, Ayarlar, iptal);
                if (oldu)
                {
                    // Yalnız yazılan kayıt sayılır (geri alınan işlem ölçüme girmez).
                    foreach (var g in sonDolumlar) Metrikler.Gerceklesme.Add(1, new KeyValuePair<string, object?>("yon", g.Yon.ToString()));
                    foreach (var o in sonOlaylar) Metrikler.RiskOlayi.Add(1, new KeyValuePair<string, object?>("tur", o.Tur.ToString()));
                }
                Metrikler.DemoIslendi.Add(1);
                islenen++;
            }
            catch (Exception hata) when (hata is not OperationCanceledException)
            {
                // Bir hesabın hatası diğer hesapların stop ve sınırlarını engellemez; bu hesap bu mumda işlem yapmaz.
                _eldekiler.Remove(demo.HesapId);
                _log.LogError(hata, "Demo hesap {Hesap} {Sembol} {Baslangic} mumunda işlenemedi", demo.HesapId, mum.Sembol, mum.Baslangic);
                Metrikler.DemoHatasi.Add(1);
                Hatalar++;
            }
        }
        return islenen;
    }

    /// <summary>Mum gelmese de (hafta sonu, tatil) süresi dolan oturumları bitirir. Arka plan servisi düzenli çağırır.</summary>
    public async Task SuresiDolanlariBitirAsync(DateTimeOffset an, CancellationToken iptal)
    {
        foreach (var d in await depo.AktifDemolarAsync(iptal))
            if (DemoKurallari.SuresiDoldu(d.BitisSiniri, an))
                await depo.OturumuBitirAsync(d.HesapId, "süre doldu (7 gün)", an, Ayarlar, iptal);
    }

    private static HashSet<Sembol> Eldekiler(HesapDurumu d) => [.. d.Pozisyonlar.Keys, .. d.Bekleyenler.Select(e => e.Sembol)];

    private sealed record Baglam(PayBilgisi Bilgi, IReadOnlyList<UyariGirdisi> Uyarilar, UstTrend Trend);

    /// <summary>Mumun tüm hesaplar için ortak piyasa bağlamı: pay bilgisi, likidite, fiyat limiti, uyarılar, üst trend.</summary>
    private async Task<Baglam> BaglamAsync(Mum mum, AnalizSonucu sonuc, DateTimeOffset an, CancellationToken iptal)
    {
        var s = mum.Sembol;
        var durum = await veri.PayDurumuAsync(s, iptal);
        // Bilinmeyen pay durumu güvenli tarafta kalır: sıra "bilinmiyor" → alım yok, emir dolmaz.
        var pay = durum?.Pay ?? new Pay(s, Pazar.YildizPazar);
        var sira = durum?.Sira ?? SiraDurumu.Bilinmiyor;

        var gununBasi = IstanbulSaati.Utc(IstanbulSaati.TarihVeSaat(mum.Baslangic).Tarih, TimeOnly.MinValue);
        var gunluk = await mumlar.SonMumlarAsync(s, ZamanDilimi.BirGun, 20, gununBasi, iptal);
        decimal? likidite = gunluk.Count >= 20 ? gunluk.Average(m => m.Kapanis * m.Hacim) : null;
        FiyatLimiti? limit = gunluk.Count > 0 ? FiyatLimiti.Hesapla(gunluk[^1].Kapanis, pay.Pazar) : null;

        var girdiler = new List<UyariGirdisi>();
        foreach (var u in sonuc.Uyarilar.Where(u => u.Dilim == ZamanDilimi.BesDakika && u.Sembol == s))
        {
            var id = await uyarilar.KimlikAsync(u.Sembol, u.Dilim, u.Yon, u.MumBaslangici, iptal);
            girdiler.Add(new UyariGirdisi(u.Yon == FYon.Al ? IslemYonu.Al : IslemYonu.Sat, u.OnerilenStop, sonuc.Gecikmis, id));
        }

        var trend = new UstTrend(false, false, Bilinmiyor: true);
        if (girdiler.Any(g => g.Yon == IslemYonu.Al))
        {
            var saatlik = UstDilimDurumu.Hesapla(await mumlar.SonMumlarAsync(s, ZamanDilimi.BirSaat, AnalizDongusu.GecmisMumSayisi, an, iptal), an);
            var gun = UstDilimDurumu.Hesapla(await mumlar.SonMumlarAsync(s, ZamanDilimi.BirGun, AnalizDongusu.GecmisMumSayisi, an, iptal), an);
            trend = new UstTrend(saatlik.Uyumlu(FYon.Sat), gun.Uyumlu(FYon.Sat), saatlik.Bilinmiyor || gun.Bilinmiyor);
        }
        return new Baglam(new PayBilgisi(pay, sira, limit, likidite), girdiler, trend);
    }
}
