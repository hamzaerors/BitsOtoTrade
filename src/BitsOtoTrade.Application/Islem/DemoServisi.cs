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
    ILogger<DemoServisi>? log = null,
    StratejiAyarlari? strateji = null,
    ModulAyarlari? moduller = null)
{
    private readonly IslemMotoru _motor = new(ayarlar, strateji);
    // T27: strateji verilmediyse her oturum kendi seçimiyle (ufuk + profil) çalışır; aynı ayar için motor bir kez kurulur.
    private readonly StratejiAyarlari? _sabitStrateji = strateji;
    private readonly Dictionary<StratejiAyarlari, IslemMotoru> _motorlar = [];

    // T31/T33: oturum başlatılırken seçilen modüller geçerlidir; seçim yoksa (eski oturum) Worker ayarı. Klasik profil değişmez.
    private readonly ModulAyarlari _moduller = moduller ?? ModulAyarlari.Kapali;

    private StratejiAyarlari StratejiAyari(AktifDemo d) => _sabitStrateji
        ?? (d.Strateji.Profil == StratejiProfili.Klasik || d.Strateji.Moduller is not null ? d.Strateji.Ayarlar : d.Strateji.Ayarlar with { Moduller = _moduller });

    private IslemMotoru Motor(AktifDemo d)
    {
        var s = StratejiAyari(d);
        if (!_motorlar.TryGetValue(s, out var m)) _motorlar[s] = m = new IslemMotoru(_motor.Ayarlar, s);
        return m;
    }
    private readonly ILogger _log = log ?? NullLogger<DemoServisi>.Instance;

    // Paket önbelleği: aynı başlangıçlı mumlar (bir paket) için çalışan oturumlar ve alım oranları bir kez okunur (N-10).
    private DateTimeOffset? _paket;
    private IReadOnlyList<AktifDemo> _demolar = [];
    private readonly Dictionary<Guid, IReadOnlyDictionary<Sembol, decimal?>> _oranlar = [];
    // Hesabın elde ya da emirde tuttuğu paylar (son kayıttan). İzlenmeyen ve elde olmayan payda hesap hiç açılmaz.
    private readonly Dictionary<Guid, HashSet<Sembol>> _eldekiler = [];

    public RiskAyarlari Ayarlar => _motor.Ayarlar;
    /// <summary>Sabit strateji (geri test); verilmediyse her oturumun kendi seçimi kullanılır.</summary>
    public StratejiAyarlari? SabitStrateji => _sabitStrateji;

    /// <summary>ATR ve VWAP için okunan 5 dakikalık geçmiş (bir işlem günü ≈ 96 mum + ATR ısınması).</summary>
    private const int GostergeMumu = 120;

    /// <summary>Haftalık/aylık trend için okunan günlük mum (≈ 600 takvim günü; aylık 6/12 EMA'ya 13 kapanmış ay gerekir).</summary>
    private const int UzunVadeMumu = 420;

    /// <summary>BIST 100 endeksi (T28 piyasa yönü filtresi). Veri kaynağı bu kodla endeks mumlarını verir (Yahoo: XU100.IS).</summary>
    public static readonly Sembol EndeksSembolu = new("XU100");

    /// <summary>Olağan hacim için okunan 5 dakikalık geçmiş (≈ 13 işlem günü).</summary>
    private const int HacimMumu = 1300;

    /// <summary>Rejim için okunan günlük endeks geçmişi (takvim günü; oynaklık ortancası 120 işlem günü + ısınma).</summary>
    private const int EndeksGunu = 300;

    // T31: olağandışı hacim kaydı hesap ve pay başına günde bir kez (bellekte; Worker yeniden başlarsa bir kez daha yazılabilir).
    private readonly Dictionary<(Guid Hesap, Sembol Pay), DateOnly> _hacimUyarilari = [];
    private IReadOnlyList<Mum> _endeksGunluk = [];

    private DateTimeOffset? _endeksAni;
    private EndeksDurumu? _endeks;

    /// <summary>
    /// Karar anına kadar kapanmış endeks mumlarından durum. Son 5 dk mumu 30 dakikadan eskiyse ya da veri okunamazsa null
    /// (filtre alım yaptırmaz, güvenli taraf).
    /// </summary>
    private async Task<EndeksDurumu?> EndeksAsync(DateTimeOffset an, CancellationToken iptal)
    {
        if (_endeksAni == an) return _endeks;
        _endeksAni = an;
        _endeks = null;
        _endeksGunluk = [];
        try
        {
            var gunBasi = IstanbulSaati.Utc(IstanbulSaati.TarihVeSaat(an).Tarih, TimeOnly.MinValue);
            var bes = (await veri.GecmisMumlarAsync(EndeksSembolu, ZamanDilimi.BesDakika, an.AddDays(-7), an, iptal))
                .Where(m => m.Baslangic.AddMinutes(5) <= an).OrderBy(m => m.Baslangic).ToList();
            if (bes.Count == 0 || an - bes[^1].Baslangic > TimeSpan.FromMinutes(30)) return null;
            var ema = BitsOtoTrade.Analysis.Gostergeler.Ema.Hesapla(bes.Select(m => m.Kapanis).ToList(), 20)[^1];
            var once = bes.LastOrDefault(m => m.Baslangic < gunBasi)?.Kapanis;
            _endeksGunluk = [.. (await veri.GecmisMumlarAsync(EndeksSembolu, ZamanDilimi.BirGun, an.AddDays(-EndeksGunu), gunBasi, iptal))
                .Where(m => m.Baslangic < gunBasi).OrderBy(m => m.Baslangic)];
            var gunluk = _endeksGunluk.Where(m => m.Baslangic >= an.AddDays(-120)).Select(m => m.Kapanis).ToList();
            bool? yukari = null;
            if (gunluk.Count >= 31)
            {
                var (k, u) = (BitsOtoTrade.Analysis.Gostergeler.Ema.Hesapla(gunluk, 10)[^1], BitsOtoTrade.Analysis.Gostergeler.Ema.Hesapla(gunluk, 30)[^1]);
                if (k is { } kk && u is { } uu) yukari = kk > uu;
            }
            _endeks = new EndeksDurumu(bes[^1].Kapanis, ema, once, yukari, PiyasaRejimiTespiti.Hesapla(_endeksGunluk, bes[^1].Kapanis));
        }
        catch (Exception hata) when (hata is not OperationCanceledException)
        {
            _log.LogWarning(hata, "BIST 100 verisi okunamadı; endeks filtresi bu mumda alım yaptırmaz");
        }
        return _endeks;
    }

    private static readonly System.Globalization.CultureInfo Tr = System.Globalization.CultureInfo.GetCultureInfo("tr-TR");

    /// <summary>
    /// T31 modül ölçüleri; yalnız açık modülün verisi okunur. Hacim her mumda (uyarı kaydı için), diğerleri yalnız AL uyarısında.
    /// Endeks durumu önceden okunmuş olmalı (göreceli güç aynı günlük mumları kullanır).
    /// </summary>
    private async Task<ModulOlcumu> OlcumAsync(Sembol s, DateTimeOffset an, bool alVar, List<StratejiAyarlari> ayarlari, CancellationToken iptal)
    {
        var o = new ModulOlcumu();
        if (ayarlari.Any(x => x.Moduller.OlaganDisiHacim))
            o = o with { GoreceliHacim = ModulOlculeri.GoreceliHacim(await mumlar.SonMumlarAsync(s, ZamanDilimi.BesDakika, HacimMumu, an, iptal)) };
        if (!alVar) return o;
        if (ayarlari.Any(x => x.Moduller.TrendGucu)
            && ModulOlculeri.TrendGucu([.. (await mumlar.SonMumlarAsync(s, ZamanDilimi.BirSaat, AnalizDongusu.GecmisMumSayisi, an, iptal))
                .Where(m => m.Baslangic.AddHours(1) <= an)]) is { } t)
            o = o with { Adx = t.Adx, TrendYukari = t.Yukari };
        if (ayarlari.Any(x => x.Moduller.GoreceliGuc))
        {
            var gunBasi = IstanbulSaati.Utc(IstanbulSaati.TarihVeSaat(an).Tarih, TimeOnly.MinValue);
            o = o with { GoreceliGuc = ModulOlculeri.GoreceliGuc(await mumlar.SonMumlarAsync(s, ZamanDilimi.BirGun, 60, gunBasi, iptal), _endeksGunluk) };
        }
        return o;
    }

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

        var baglam = await BaglamAsync(mum, sonuc, an, seans, demolar.Any(x => StratejiAyari(x).Ufuk != AnalizUfku.GunIci), iptal);
        // T28: BIST 100 durumu yalnız AL uyarısı varken ve endeksi kullanan oturum varsa okunur (mum anı başına bir kez).
        var alVar = baglam.Uyarilar.Any(u => u.Yon == IslemYonu.Al);
        var ayarlari = demolar.Select(StratejiAyari).ToList();
        var endeks = alVar && ayarlari.Any(x => x.Endeks != EndeksFiltresi.Kapali || x.Moduller.RejimFiltresi || x.Moduller.GoreceliGuc)
            ? await EndeksAsync(an, iptal) : null;
        var olcum = ayarlari.Any(x => x.Moduller.AcikVar) ? await OlcumAsync(mum.Sembol, an, alVar, ayarlari, iptal) : null;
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
                var hacimUyarisi = false;
                IReadOnlyList<Gerceklesme> sonDolumlar = [];
                IReadOnlyList<RiskOlayi> sonOlaylar = [];
                var oldu = await depo.GuncelleAsync(demo.HesapId, (_, d) =>
                {
                    yeniEldekiler = Eldekiler(d);
                    // İzleme listesinden çıkarılmış olsa da elde ya da emirde olan pay işlenmeye devam eder (stop, gün sonu).
                    if (!izleniyor && !d.Pozisyonlar.ContainsKey(mum.Sembol) && d.Bekleyenler.All(e => e.Sembol != mum.Sembol)) return null;
                    var motor = Motor(demo);
                    var dolumlar = kurum.Doldur(d, mum, baglam.DolumSirasi, baglam.Bilgi.Limit);
                    foreach (var g in dolumlar) motor.Gerceklesti(d, g);
                    var r = motor.MumKapandi(d, new MumGuncellemesi(mum, seans, baglam.Bilgi, baglam.Uyarilar, baglam.Trend, izleniyor ? oran : null,
                        baglam.Vwap, baglam.Atr, endeks, olcum));
                    var olaylar = r.Olaylar;
                    var modul = motor.Strateji.Moduller;
                    hacimUyarisi = izleniyor && modul.OlaganDisiHacim && olcum?.GoreceliHacim >= modul.HacimKati
                        && _hacimUyarilari.GetValueOrDefault((demo.HesapId, mum.Sembol)) != tarih;
                    if (hacimUyarisi) olaylar = [.. olaylar, new RiskOlayi(an, RiskOlayiTuru.HacimUyarisi, mum.Sembol,
                        string.Create(Tr, $"Son 15 dakikanın hacmi olağanın {olcum!.GoreceliHacim:0.0} katı (son fiyat {mum.Kapanis:N2}). Yönü göstermez."))];
                    yeniEldekiler = Eldekiler(d);
                    kapatmaTamam = d.KapatmaTamam;
                    (sonDolumlar, sonOlaylar) = (dolumlar, olaylar);
                    return new IslemKaydi(dolumlar, olaylar, Gunluk: d.GunlukSonuc(Ayarlar));
                }, iptal);
                // Önbellek yalnız kayıt başarıyla yazıldıktan sonra güncellenir; geri alınan durum önbelleğe girmez.
                if (oldu && yeniEldekiler is not null) _eldekiler[demo.HesapId] = yeniEldekiler;
                else _eldekiler.Remove(demo.HesapId);
                if (oldu && hacimUyarisi) _hacimUyarilari[(demo.HesapId, mum.Sembol)] = tarih;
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

    /// <param name="DolumSirasi">Mumun açılışındaki sıra durumu: bekleyen emirler buna göre dolar.</param>
    private sealed record Baglam(PayBilgisi Bilgi, SiraDurumu DolumSirasi, IReadOnlyList<UyariGirdisi> Uyarilar, UstTrend Trend, decimal? Vwap, decimal? Atr);

    /// <summary>Mumun tüm hesaplar için ortak piyasa bağlamı: pay bilgisi, likidite, fiyat limiti, uyarılar, üst trend.</summary>
    private async Task<Baglam> BaglamAsync(Mum mum, AnalizSonucu sonuc, DateTimeOffset an, SeansSaatleri seans, bool uzunVade, CancellationToken iptal)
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
            girdiler.Add(new UyariGirdisi(u.Yon == FYon.Al ? IslemYonu.Al : IslemYonu.Sat, u.OnerilenStop, sonuc.Gecikmis, id, u.Puan, u.Guc == UyariGucu.Guclu));
        }

        // T27: günün ortalama fiyatı (VWAP, tipik fiyat × hacim) ve 5 dk ATR (iz süren stop). Mum analiz döngüsünde kaydedildi.
        var son5 = await mumlar.SonMumlarAsync(s, ZamanDilimi.BesDakika, GostergeMumu, an, iptal);
        var bugun = son5.Where(m => m.Baslangic >= gununBasi).ToList();
        var hacim = bugun.Sum(m => (decimal)m.Hacim);
        decimal? vwap = hacim > 0 ? Math.Round(bugun.Sum(m => (m.EnYuksek + m.EnDusuk + m.Kapanis) / 3 * m.Hacim) / hacim, 4) : null;
        // T30: kaynak sıra durumunu vermiyorsa devre kesici günün mumlarından tahmin edilir; durma sürerken alım yok, emir dolmaz.
        var dolumSirasi = sira;
        if (durum is { SiraTahmini: true } && sira == SiraDurumu.SurekliIslem)
            (dolumSirasi, sira) = DevreKesiciTahmini.Hesapla([.. bugun.Where(m => m.Baslangic < mum.Baslangic), mum], seans, pay.Pazar);
        var atrSerisi = BitsOtoTrade.Analysis.Gostergeler.Atr.Hesapla(son5);
        var atr = atrSerisi.Length > 0 ? atrSerisi[^1] : null;

        var trend = new UstTrend(false, false, Bilinmiyor: true);
        if (girdiler.Any(g => g.Yon == IslemYonu.Al))
        {
            var saatlik = UstDilimDurumu.Hesapla(await mumlar.SonMumlarAsync(s, ZamanDilimi.BirSaat, AnalizDongusu.GecmisMumSayisi, an, iptal), an);
            var gun = UstDilimDurumu.Hesapla(await mumlar.SonMumlarAsync(s, ZamanDilimi.BirGun, AnalizDongusu.GecmisMumSayisi, an, iptal), an);
            bool? haftalik = null, aylik = null;
            if (uzunVade)
            {
                var uzun = await mumlar.SonMumlarAsync(s, ZamanDilimi.BirGun, UzunVadeMumu, an, iptal);
                haftalik = UzunVadeTrendi.Yukari(uzun, an, UzunVade.Hafta);
                aylik = UzunVadeTrendi.Yukari(uzun, an, UzunVade.Ay);
            }
            trend = new UstTrend(saatlik.Uyumlu(FYon.Sat), gun.Uyumlu(FYon.Sat), saatlik.Bilinmiyor || gun.Bilinmiyor, haftalik, aylik);
        }
        return new Baglam(new PayBilgisi(pay, sira, limit, likidite), dolumSirasi, girdiler, trend, vwap, atr);
    }
}
