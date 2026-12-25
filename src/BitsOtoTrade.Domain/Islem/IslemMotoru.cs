using BitsOtoTrade.Domain.Piyasa;
using BitsOtoTrade.Domain.Seans;

namespace BitsOtoTrade.Domain.Islem;

/// <summary>Bir payın işlem kararı için bilgileri (piyasa kuralları, G-16).</summary>
public sealed record PayBilgisi(Pay Pay, SiraDurumu Sira, FiyatLimiti? Limit, decimal? OrtalamaGunlukIslemTutari20);

/// <summary>Bu mumda üretilmiş uyarının işlem motoru için özü. Puan 0–100; güçlü = puan güçlü eşiğinde ya da üstünde.</summary>
public sealed record UyariGirdisi(IslemYonu Yon, decimal OnerilenStop, bool Gecikmis, long? UyariId, decimal Puan = 100m, bool Guclu = true);

/// <summary>
/// Üst dilimlerin (1 saat ve günlük) trend yönü; SAT yönündeyse ya da bilinmiyorsa alım yapılmaz (güvenli taraf).
/// Haftalık/aylık yalnız o ufuk seçiliyse hesaplanır (T27): true yukarı, false değil, null bilinmiyor (veri yetersiz).
/// </summary>
public sealed record UstTrend(bool SaatlikSatYonunde, bool GunlukSatYonunde, bool Bilinmiyor = false, bool? HaftalikYukari = null, bool? AylikYukari = null);

/// <summary>
/// BIST 100 (XU100) durumu, karar anına kadar kapanmış mumlardan (T28): son 5 dk kapanışı, 5 dk EMA 20, önceki günün kapanışı ve
/// kapanmış günlük mumlarda EMA 10 &gt; EMA 30; T31: piyasa rejimi. Bilinmeyen alan null (o filtre alım yaptırmaz).
/// </summary>
public sealed record EndeksDurumu(decimal Son, decimal? Ema20, decimal? OncekiKapanis, bool? GunlukYukari, PiyasaRejimi? Rejim = null);

/// <summary>Bir payın kapanan 5 dakikalık mumu ve o anki karar bağlamı.</summary>
public sealed record MumGuncellemesi(
    Mum Mum,
    SeansSaatleri Seans,
    PayBilgisi PayBilgisi,
    IReadOnlyList<UyariGirdisi> Uyarilar,
    UstTrend UstTrend,
    decimal? AlimOrani,
    decimal? Vwap = null,
    decimal? Atr = null,
    EndeksDurumu? Endeks = null,
    ModulOlcumu? Moduller = null)
{
    /// <summary>Kararın verildiği an: mumun kapanışı.</summary>
    public DateTimeOffset An => Mum.Baslangic.AddMinutes(5);
}

public sealed record MotorSonucu(IReadOnlyList<BekleyenEmir> YeniEmirler, IReadOnlyList<RiskOlayi> Olaylar);

/// <summary>
/// İşlem motoru (Demo ve 2. faz aynı motor; fark yalnız aracı kurum adaptöründe). Her kapanan 5 dakikalık mumda sabit sırayla:
/// toplam sınır (R-04) → günlük sınır (R-03) → kâr koruma (R-05) ve kısmi kâr alma (R-06) → pozisyon stopları (R-10) →
/// sat uyarıları → gün sonu kapatma → yeni alımlar (R-02, R-11–R-14, piyasa kuralları). Risk kuralları uyarı sinyalinden üstündür.
/// Strateji ayarları (T27: günlük hedef, iz süren stop, hedefte yarım satış, ters sinyal ve alım filtreleri) risk kurallarından sonra
/// çalışır ve onları yalnız sıkılaştırır. Gerçekleşmeler motora <see cref="Gerceklesti"/> ile verilir; motor emir göndermez, emir ister.
/// </summary>
public sealed class IslemMotoru(RiskAyarlari? ayarlar = null, StratejiAyarlari? strateji = null)
{
    /// <summary>Olay metinleri kültürden bağımsız Türkçe sayı biçimiyle yazılır (sunucu dili ne olursa olsun).</summary>
    private static readonly System.Globalization.CultureInfo Tr = System.Globalization.CultureInfo.GetCultureInfo("tr-TR");
    private static string M(FormattableString f) => f.ToString(Tr);

    private readonly RiskAyarlari _a = ayarlar ?? RiskAyarlari.Varsayilan;

    private readonly StratejiAyarlari _s = strateji ?? StratejiAyarlari.Klasik;

    public RiskAyarlari Ayarlar => _a;
    public StratejiAyarlari Strateji => _s;

    public MotorSonucu MumKapandi(HesapDurumu d, MumGuncellemesi g)
    {
        var emirler = new List<BekleyenEmir>();
        var olaylar = new List<RiskOlayi>();
        var an = g.An;
        var (tarih, saat) = IstanbulSaati.TarihVeSaat(an);

        // Fiyatlar güncellenmeden önce: yeni günün başı tutarı önceki kapanış fiyatlarıyla (sürekli işlem açılışındaki değer).
        if (d.Gun != tarih) GunuBaslat(d, tarih, an, olaylar);
        if (d.Pozisyonlar.TryGetValue(g.Mum.Sembol, out var poz)) poz.SonFiyat = g.Mum.Kapanis;
        IptalKontrolu(d, g, olaylar);

        var deger = d.Deger(_a);
        if (deger > d.Zirve) d.Zirve = deger;
        if (deger > d.GunIciEnYuksek) d.GunIciEnYuksek = Math.Round(deger, 2);
        if (deger < d.GunIciEnDusuk || d.GunIciEnDusuk == 0) d.GunIciEnDusuk = Math.Round(deger, 2);

        // Her AL uyarısı gerekçeli bir karara döner: sınır, koruma ya da gün sonu yüzünden erken çıkılsa da ret kaydedilir.
        var al = g.Mum.Dilim == ZamanDilimi.BesDakika ? g.Uyarilar.FirstOrDefault(u => u.Yon == IslemYonu.Al && !u.Gecikmis) : null;
        MotorSonucu Bitir(string neden)
        {
            if (al is not null) olaylar.Add(new(an, RiskOlayiTuru.AlimReddedildi, g.Mum.Sembol, neden));
            return new(emirler, olaylar);
        }

        // 0. K-033: kullanıcı "hepsini sat ve durdur" dedi: alım yok, kalan her pozisyon için satış (bekleyen satış varsa tekrar verilmez).
        if (d.Kapatiliyor)
        {
            HepsiniSat(d, olaylar, an, "kullanıcı: hepsini sat ve durdur", emirler);
            return Bitir("kullanıcı durdurdu: pozisyonlar satılıyor (K-033)");
        }

        // 1. R-04 toplam kayıp sınırı (zirveye göre).
        if (!d.Durduruldu && deger <= d.Zirve * (1 - _a.ToplamKayipSiniri))
        {
            d.Durduruldu = true;
            d.GunKapandi = true;
            d.GunKapanisNedeni = "toplam kayıp sınırı";
            olaylar.Add(new(an, RiskOlayiTuru.ToplamSinir, null, M($"Tutar {deger:N2} ≤ zirve {d.Zirve:N2} × %{(1 - _a.ToplamKayipSiniri) * 100:0}: her şey satılıyor, bot durdu."),
                Math.Round(deger, 2), Math.Round(d.Zirve * (1 - _a.ToplamKayipSiniri), 2)));
            HepsiniSat(d, olaylar, an, "toplam kayıp sınırı (R-04)", emirler);
            return Bitir("bot durduruldu (toplam kayıp sınırı, R-04)");
        }

        // 2. R-03 günlük kayıp sınırı.
        if (!d.GunKapandi && deger <= d.GunBasiTutari * (1 - _a.GunlukKayipSiniri))
        {
            d.GunKapandi = true;
            d.GunKapanisNedeni = "günlük kayıp sınırı";
            olaylar.Add(new(an, RiskOlayiTuru.GunlukSinir, null, M($"Tutar {deger:N2} ≤ gün başı {d.GunBasiTutari:N2} × %{(1 - _a.GunlukKayipSiniri) * 100:0}: gün kapandı."),
                Math.Round(deger, 2), Math.Round(d.GunBasiTutari * (1 - _a.GunlukKayipSiniri), 2)));
            HepsiniSat(d, olaylar, an, "günlük kayıp sınırı (R-03)", emirler);
            return Bitir("gün kapandı (günlük kayıp sınırı, R-03)");
        }

        // 3. R-05 kâr koruma ve R-06 kısmi kâr alma.
        var kar = d.GunKari(_a);
        if (kar > d.GunIciZirveKar) d.GunIciZirveKar = kar;
        if (!d.GunKapandi && d.GunIciZirveKar >= _a.KorumaEsigi)
        {
            var hedefOran = Math.Max(_a.KorumaEsigi, d.GunIciZirveKar - _a.KorumaGeriVerme);
            var cizgi = Math.Round(d.GunBasiTutari * (1 + hedefOran), 2);
            if (d.KorumaCizgisi is null)
                olaylar.Add(new(an, RiskOlayiTuru.KorumaKuruldu, null, M($"Gün içi kâr %{d.GunIciZirveKar * 100:0.##}: koruma çizgisi {cizgi:N2}.")));
            else if (cizgi > d.KorumaCizgisi)
                olaylar.Add(new(an, RiskOlayiTuru.KorumaYukseldi, null, M($"Koruma çizgisi {d.KorumaCizgisi:N2} → {cizgi:N2}.")));
            if (d.KorumaCizgisi is null || cizgi > d.KorumaCizgisi) d.KorumaCizgisi = cizgi; // yalnız yukarı
        }
        if (!d.GunKapandi && d.KorumaCizgisi is { } koruma && deger <= koruma)
        {
            d.GunKapandi = true;
            d.GunKapanisNedeni = "kâr koruma";
            olaylar.Add(new(an, RiskOlayiTuru.KorumaTetiklendi, null, M($"Tutar {deger:N2} koruma çizgisine ({koruma:N2}) indi: her şey satılıyor, gün kârla kapandı (%{kar * 100:0.##})."),
                Math.Round(deger, 2), koruma));
            HepsiniSat(d, olaylar, an, "kâr koruma (R-05)", emirler);
            return Bitir("gün kapandı (kâr koruma, R-05)");
        }
        if (!d.GunKapandi && !d.KismiSatisYapildi && kar >= _a.KismiSatisEsigi && d.Pozisyonlar.Count > 0)
        {
            d.KismiSatisYapildi = true;
            olaylar.Add(new(an, RiskOlayiTuru.KismiKarAlma, null, M($"Günlük kâr %{kar * 100:0.##}: açık pozisyonların yarısı satılıyor (R-06).")));
            foreach (var p in d.Pozisyonlar.Values.ToList())
            {
                var yari = p.Adet / 2;
                if (yari > 0 && !SatisBekliyor(d, p.Sembol)) emirler.Add(SatisEmri(d, olaylar, p.Sembol, yari, an, "kısmi kâr alma (R-06)"));
            }
        }

        // 3b. T27 günlük hedef: hedefe ulaşan gün yeni alım yapmaz; kâr hedefin yarısına geri düşerse her şey satılır, gün kârla kapanır.
        if (!d.GunKapandi && _s.GunlukHedef is { } hedef)
        {
            if (!d.GunHedefineUlasti && kar >= hedef)
            {
                d.GunHedefineUlasti = true;
                olaylar.Add(new(an, RiskOlayiTuru.GunHedefi, null, M($"Günlük hedef %{hedef * 100:0.##} aşıldı (kâr %{kar * 100:0.##}): yeni alım yok; kâr %{hedef * 50:0.##} altına düşerse gün kapanır.")));
            }
            else if (d.GunHedefineUlasti && kar <= hedef / 2)
            {
                d.GunKapandi = true;
                d.GunKapanisNedeni = "günlük hedef korundu";
                olaylar.Add(new(an, RiskOlayiTuru.GunHedefi, null, M($"Kâr %{kar * 100:0.##}, hedefin yarısına (%{hedef * 50:0.##}) indi: her şey satılıyor, gün kârla kapanıyor.")));
                HepsiniSat(d, olaylar, an, "günlük hedef koruması", emirler);
                return Bitir("gün kapandı (günlük hedef korundu)");
            }
        }

        // 4. R-10 pozisyon stopu ve başaşa çekme (yalnız bu mumun payı).
        if (d.Pozisyonlar.TryGetValue(g.Mum.Sembol, out poz) && !SatisBekliyor(d, poz.Sembol))
        {
            if (g.Mum.Kapanis > poz.EnYuksekKapanis) poz.EnYuksekKapanis = g.Mum.Kapanis;
            if (g.Mum.Kapanis <= poz.Stop)
            {
                d.BugunStopOlanlar.Add(poz.Sembol);
                olaylar.Add(new(an, RiskOlayiTuru.StopTetiklendi, poz.Sembol, M($"Kapanış {g.Mum.Kapanis:N2} ≤ stop {poz.Stop:N2}: satılıyor; bugün bu paya yeniden girilmez.")));
                emirler.Add(SatisEmri(d, olaylar, poz.Sembol, poz.Adet, an, "stop (R-10)"));
            }
            else
            {
                var risk = poz.OrtalamaMaliyet - poz.IlkStop;
                if (risk > 0 && poz.Stop < poz.OrtalamaMaliyet && g.Mum.Kapanis - poz.OrtalamaMaliyet >= _a.BasabasRKati * risk)
                {
                    olaylar.Add(new(an, RiskOlayiTuru.StopBasabasa, poz.Sembol, M($"Kâr 1R'ye ulaştı: stop {poz.Stop:N2} → başaş {poz.OrtalamaMaliyet:N2}.")));
                    poz.Stop = poz.OrtalamaMaliyet; // yalnız yukarı
                }
                // T27 iz süren stop: 1R kârdan sonra en yüksek kapanış − k × ATR; yalnız yukarı ve fiyat adımına aşağı yuvarlanır.
                if (risk > 0 && _s.IzSurenStopAtr is { } k && g.Atr is { } atr && atr > 0 && poz.EnYuksekKapanis - poz.OrtalamaMaliyet >= risk)
                {
                    var iz = FiyatAdimi.Yuvarla(poz.EnYuksekKapanis - k * atr, YuvarlamaYonu.Asagi);
                    if (iz > poz.Stop && iz < g.Mum.Kapanis)
                    {
                        olaylar.Add(new(an, RiskOlayiTuru.StopYukseldi, poz.Sembol, M($"İz süren stop: {poz.Stop:N2} → {iz:N2} (en yüksek kapanış {poz.EnYuksekKapanis:N2} − {k:0.#} × ATR).")));
                        poz.Stop = iz;
                    }
                }
                // T27 hedefte yarım satış: kâr HedefR × R'ye ulaşınca pozisyonun yarısı satılır (bir kez).
                if (risk > 0 && _s.HedefR is { } hr && !poz.HedefSatildi && g.Mum.Kapanis - poz.OrtalamaMaliyet >= hr * risk && poz.Adet / 2 > 0)
                {
                    poz.HedefSatildi = true;
                    olaylar.Add(new(an, RiskOlayiTuru.HedefSatisi, poz.Sembol, M($"Kâr {hr:0.#}R hedefine ulaştı (kapanış {g.Mum.Kapanis:N2}): yarısı satılıyor.")));
                    emirler.Add(SatisEmri(d, olaylar, poz.Sembol, poz.Adet / 2, an, $"hedef {hr:0.#}R"));
                }
            }
        }

        // 5. Sat uyarısı: eldeki payı kapatır (açığa satış yok, R-07). Gecikmiş uyarı işlem kararı vermez.
        // T27: ayara göre her SAT uyarısında, yalnız güçlü uyarıda ya da kapanış VWAP altındayken, ya da hiç.
        if (d.Pozisyonlar.TryGetValue(g.Mum.Sembol, out poz) && !SatisBekliyor(d, poz.Sembol)
            && g.Uyarilar.FirstOrDefault(u => u.Yon == IslemYonu.Sat && !u.Gecikmis) is { } sat)
        {
            var vwapAlti = g.Vwap is { } v && g.Mum.Kapanis < v;
            var cik = _s.TersSinyal switch
            {
                TersSinyalCikisi.Her => true,
                TersSinyalCikisi.GucluYaDaVwapAlti => sat.Guclu || vwapAlti,
                _ => false,
            };
            if (cik)
                emirler.Add(SatisEmri(d, olaylar, poz.Sembol, poz.Adet, an,
                    _s.TersSinyal == TersSinyalCikisi.Her ? "sat uyarısı" : sat.Guclu ? "güçlü sat uyarısı" : "sat uyarısı (VWAP altı)"));
        }

        // 6. Gün sonu: kapanış seansına bırakılmaz, gece pozisyon yok. T28 gece taşıma seçiliyse yalnız taşınmayacaklar satılır.
        if (g.Seans.KapatmaZamani(saat) && _s.GeceTasima)
        {
            d.Bekleyenler.RemoveAll(e => e.Yon == IslemYonu.Al);
            var tasinan = new List<string>();
            foreach (var p in d.Pozisyonlar.Values.ToList())
            {
                var bekleyen = d.Bekleyenler.Where(e => e.Sembol == p.Sembol && e.Yon == IslemYonu.Sat).Sum(e => e.Adet);
                if (p.Adet - bekleyen <= 0) continue;
                var neden = p.TasinanGun >= _s.EnCokTasimaGunu ? M($"gün sonu (en çok {_s.EnCokTasimaGunu} gün taşındı)")
                    : _s.Tasima == TasimaKosulu.Kardakiler && p.SonFiyat * (1 - _a.Komisyon) <= p.OrtalamaMaliyet ? "gün sonu (zararda, taşınmaz)"
                    : null;
                if (neden is not null) emirler.Add(SatisEmri(d, olaylar, p.Sembol, p.Adet - bekleyen, an, neden));
                else tasinan.Add(p.Sembol.Kod);
            }
            if (!d.GunKapandi)
            {
                d.GunKapandi = true;
                d.GunKapanisNedeni = "gün sonu";
                olaylar.Add(new(an, RiskOlayiTuru.GeceTasima, null, tasinan.Count > 0
                    ? M($"{saat:HH\\:mm}: {string.Join(", ", tasinan)} ertesi güne taşınıyor (gece taşıma).")
                    : M($"{saat:HH\\:mm}: taşınacak pozisyon yok.")));
            }
            return Bitir("gün sonu kapatma zamanı");
        }
        if (g.Seans.KapatmaZamani(saat))
        {
            if (!d.GunKapandi)
            {
                d.GunKapandi = true;
                d.GunKapanisNedeni = "gün sonu";
                olaylar.Add(new(an, RiskOlayiTuru.GunSonuKapatma, null, M($"{saat:HH\\:mm}: açık pozisyonlar kapatılıyor.")));
            }
            HepsiniSat(d, olaylar, an, "gün sonu", emirler);
            return Bitir("gün sonu kapatma zamanı");
        }

        // 7. Yeni alım: yalnız 5 dakikalık AL uyarısıyla.
        if (al is not null)
        {
            var (emir, ret) = AlimDegerlendir(d, g, al, saat);
            if (emir is not null)
            {
                emirler.Add(emir);
                d.Bekleyenler.Add(emir);
                d.BugunAlim++;
                olaylar.Add(new(an, RiskOlayiTuru.AlimEmri, emir.Sembol, M($"{emir.Adet} lot, limit {emir.LimitFiyat:N2}, stop {emir.Stop:N2}.{(_s.Moduller.RejimFiltresi ? $" Rejim: {RejimAdi(g.Endeks?.Rejim)}." : "")}")));
            }
            else olaylar.Add(new(an, RiskOlayiTuru.AlimReddedildi, g.Mum.Sembol, ret!));
        }
        return new(emirler, olaylar);
    }

    /// <summary>Alım uygun mu; uygunsa emir, değilse ret gerekçesi. Her kural ayrı kontrol edilir ve gerekçe döner.</summary>
    private (BekleyenEmir? Emir, string? Ret) AlimDegerlendir(HesapDurumu d, MumGuncellemesi g, UyariGirdisi al, TimeOnly saat)
    {
        var s = g.Mum.Sembol;
        var fiyat = g.Mum.Kapanis;
        var bilgi = g.PayBilgisi;
        if (d.Durduruldu) return (null, "bot durduruldu (toplam kayıp sınırı, R-04)");
        if (d.AlimDurduruldu) return (null, "kullanıcı yeni alımı durdurdu (K-033)");
        if (d.GunKapandi) return (null, $"gün kapandı ({d.GunKapanisNedeni})");
        if (!g.Seans.YeniAlimSerbest(saat)) return (null, M($"alım saati dışında ({g.Seans.IlkOtomatikAlim:HH\\:mm}–{g.Seans.SonOtomatikAlim:HH\\:mm})"));
        if (!bilgi.Sira.YeniAlimaAcik()) return (null, $"sıra durumu {bilgi.Sira}: devre kesici/durdurma ya da bilinmiyor");
        if (!PazarKurallari.OtomatikAlimaUygun(bilgi.Pay.Pazar)) return (null, $"{bilgi.Pay.Pazar}: otomatik alım yalnız Yıldız ve Ana Pazar'da (K-024)");
        if (bilgi.Pay.TedbirliMi) return (null, $"tedbirli pay ({bilgi.Pay.Tedbirler})");
        if (bilgi.OrtalamaGunlukIslemTutari20 is not { } likidite) return (null, "likidite bilgisi yok");
        if (likidite < _a.LikiditeEsigi) return (null, M($"düşük likidite ({likidite:N0} ₺ < {_a.LikiditeEsigi:N0} ₺)"));
        if (bilgi.Limit is { } limit && limit.TavanaYakinMi(fiyat, _a.TavanYakinligi)) return (null, M($"tavana %{_a.TavanYakinligi * 100:0} yakın (tavan {limit.Tavan:N2})"));
        if (g.UstTrend.Bilinmiyor) return (null, "üst dilim trendi bilinmiyor (veri yetersiz)");
        if (g.UstTrend.SaatlikSatYonunde || g.UstTrend.GunlukSatYonunde) return (null, "üst dilim trendi SAT yönünde");
        if (d.BugunStopOlanlar.Contains(s)) return (null, "bugün bu payda stop oldu (R-10)");
        if (d.GunHedefineUlasti) return (null, "günlük hedefe ulaşıldı: kâr korunuyor, yeni alım yok");
        if (_s.SonAlimSaati is { } son && saat >= son) return (null, M($"strateji son alım saati {son:HH\\:mm}"));
        if (al.Puan < _s.EnAzAlimPuani) return (null, M($"uyarı puanı {al.Puan:0.#} < en az alım puanı {_s.EnAzAlimPuani:0.#}"));
        if (_s.VwapFiltresi && g.Vwap is not { } vwap) return (null, "günün ortalama fiyatı (VWAP) bilinmiyor");
        if (_s.VwapFiltresi && fiyat <= g.Vwap) return (null, M($"kapanış {fiyat:N2} günün ortalama fiyatının (VWAP {g.Vwap:N2}) üstünde değil"));
        if (_s.Ufuk == AnalizUfku.Haftalik && g.UstTrend.HaftalikYukari != true)
            return (null, g.UstTrend.HaftalikYukari is null ? "haftalık trend bilinmiyor (veri yetersiz)" : "haftalık trend yukarı değil");
        if (_s.Ufuk == AnalizUfku.Aylik && g.UstTrend.AylikYukari != true)
            return (null, g.UstTrend.AylikYukari is null ? "aylık trend bilinmiyor (veri yetersiz)" : "aylık trend yukarı değil");
        if (EndeksReddi(g.Endeks) is { } endeksReddi) return (null, endeksReddi);
        if (ModulReddi(g) is { } modulReddi) return (null, modulReddi);
        if (d.Pozisyonlar.ContainsKey(s) || d.Bekleyenler.Any(e => e.Sembol == s)) return (null, "bu payda açık pozisyon ya da bekleyen emir var");
        if (d.Pozisyonlar.Count + d.Bekleyenler.Count(e => e.Yon == IslemYonu.Al) >= _a.EnCokPozisyon) return (null, $"en çok {_a.EnCokPozisyon} pozisyon (R-12)");
        if (d.BugunAlim >= _a.GunlukEnCokAlim) return (null, $"günlük en çok {_a.GunlukEnCokAlim} alım (R-13)");
        if (g.AlimOrani is not { } oran || oran <= 0) return (null, "bu pay için alım oranı tanımlı değil (R-02)");

        if (al.OnerilenStop >= fiyat) return (null, "stop girişin altında değil");
        var limitFiyat = FiyatAdimi.Yuvarla(fiyat * (1 + _a.LimitPayi), YuvarlamaYonu.Asagi);
        // R-10: önerilen stop uyarı kapanışına göre en çok %3; limit kapanışın üstünde olabildiği için stop, limit fiyatından
        // en çok %3 uzakta olacak şekilde yukarı çekilir (fiyat adımına yukarı yuvarlanır).
        var stop = Math.Max(al.OnerilenStop, FiyatAdimi.Yuvarla(limitFiyat * (1 - _a.StopEnCok), YuvarlamaYonu.Yukari));
        var riskBasina = limitFiyat - stop;
        // R-11: adet = en küçüğü(alım oranı × yatırım ÷ fiyat; işlem başı risk ÷ (giriş − stop)); aşağı yuvarlanır.
        var oranAdet = (long)Math.Floor(oran * d.YatirimTutari / limitFiyat);
        var riskAdet = (long)Math.Floor(_a.IslemBasiRisk * d.YatirimTutari / riskBasina);
        var adet = Math.Min(oranAdet, riskAdet);
        // R-02: alım, stop olursa günlük kayıp sınırını aşacaksa küçültülür (komisyon ve kayma dahil).
        var gunlukPay = d.Deger(_a) - d.GunBasiTutari * (1 - _a.GunlukKayipSiniri);
        var adetBasiKayip = riskBasina + limitFiyat * (2 * _a.Komisyon + _a.KaymaOrani(limitFiyat));
        adet = Math.Min(adet, (long)Math.Floor(Math.Max(0, gunlukPay) / adetBasiKayip));
        // K-032: açık risk tavanı. Tavana sığmayan alım küçültülür; hiç yer yoksa gerekçeyle reddedilir.
        var kalanRisk = _a.AcikRiskTavani * d.YatirimTutari - AcikRisk(d);
        if (kalanRisk < riskBasina)
            return (null, M($"açık risk tavanı %{_a.AcikRiskTavani * 100:0.##} dolu (açık risk {AcikRisk(d):N2} ₺; K-032)"));
        adet = Math.Min(adet, (long)Math.Floor(kalanRisk / riskBasina));
        // R-12: açık pozisyonların toplamı (maliyet ile son fiyatın büyüğü) yatırım tutarını aşamaz; nakit yetmeli (komisyon dahil).
        var acikToplam = d.Pozisyonlar.Values.Sum(p => p.Adet * Math.Max(p.OrtalamaMaliyet, p.SonFiyat)) + d.Bekleyenler.Where(e => e.Yon == IslemYonu.Al).Sum(e => e.Adet * e.LimitFiyat!.Value);
        var kalanSinir = d.YatirimTutari - acikToplam;
        var kalanNakit = d.Nakit - d.Bekleyenler.Where(e => e.Yon == IslemYonu.Al).Sum(e => e.Adet * e.LimitFiyat!.Value * (1 + _a.Komisyon));
        adet = Math.Min(adet, (long)Math.Floor(Math.Min(kalanSinir, kalanNakit / (1 + _a.Komisyon)) / limitFiyat));
        if (adet <= 0) return (null, "boyut sıfır: risk, alım oranı, yatırım sınırı ya da nakit yetmiyor (R-11, R-12)");

        return (new BekleyenEmir
        {
            IstemciEmirKimligi = Guid.NewGuid(),
            Sembol = s,
            Yon = IslemYonu.Al,
            Adet = adet,
            LimitFiyat = limitFiyat,
            Stop = stop,
            Verilis = g.An,
            Neden = "AL uyarısı",
            UyariId = al.UyariId,
        }, null);
    }

    /// <summary>Gerçekleşmeyi duruma işler (aracı kurum ya da sanal aracı kurum bildirir). Kısmi dolum desteklenir.</summary>
    public void Gerceklesti(HesapDurumu d, Gerceklesme g)
    {
        var emir = d.Bekleyenler.FirstOrDefault(e => e.IstemciEmirKimligi == g.IstemciEmirKimligi);
        if (g.Yon == IslemYonu.Al)
        {
            d.Nakit -= g.Adet * g.Fiyat + g.Komisyon;
            if (d.Pozisyonlar.TryGetValue(g.Sembol, out var p))
            {
                p.OrtalamaMaliyet = (p.OrtalamaMaliyet * p.Adet + g.Fiyat * g.Adet) / (p.Adet + g.Adet);
                p.Adet += g.Adet;
            }
            else
            {
                d.Pozisyonlar[g.Sembol] = new Pozisyon
                {
                    Sembol = g.Sembol, Adet = g.Adet, OrtalamaMaliyet = g.Fiyat, SonFiyat = g.Fiyat, EnYuksekKapanis = g.Fiyat,
                    Stop = emir?.Stop ?? 0, IlkStop = emir?.Stop ?? 0, GirisZamani = g.Zaman, UyariId = g.UyariId,
                };
            }
        }
        else
        {
            if (!d.Pozisyonlar.TryGetValue(g.Sembol, out var p) || g.Adet > p.Adet)
                throw new InvalidOperationException($"Eldeki hisseden fazla satış ({g.Sembol}); açığa satış yok (R-07).");
            d.Nakit += g.Adet * g.Fiyat - g.Komisyon;
            p.Adet -= g.Adet;
            p.SonFiyat = g.Fiyat;
            if (p.Adet == 0) d.Pozisyonlar.Remove(g.Sembol);
        }
        if (emir is not null)
        {
            emir.Adet -= g.Adet;
            if (emir.Adet <= 0) d.Bekleyenler.Remove(emir);
        }
    }

    /// <summary>R-15: para ekleme (+) ya da çekme (−) kâr/zarar sayılmaz; zirve, gün başı ve yatırım tutarı aynı miktarda düzeltilir.</summary>
    public RiskOlayi ParaHareketi(HesapDurumu d, decimal tutar, DateTimeOffset an)
    {
        if (tutar < 0 && -tutar > d.Nakit) throw new InvalidOperationException("Çekilecek tutar nakitten büyük.");
        if (d.YatirimTutari + tutar < DemoKurallari.EnAzTutar)
            throw new InvalidOperationException(M($"Yatırım tutarı {DemoKurallari.EnAzTutar:N0} ₺'nin altına inemez."));
        d.Nakit += tutar;
        d.YatirimTutari += tutar;
        d.Zirve += tutar;
        d.GunBasiTutari += tutar;
        if (d.KorumaCizgisi is { } k) d.KorumaCizgisi = k + tutar;
        return new RiskOlayi(an, RiskOlayiTuru.ParaHareketi, null, M($"{(tutar >= 0 ? "Eklendi" : "Çekildi")} {Math.Abs(tutar):N2} ₺; zirve {d.Zirve:N2}."));
    }

    /// <summary>
    /// R-04 sonrası kullanıcının bilinçli yeniden başlatması: zirve o anki tutara eşitlenir. Gün kapalı kalır; alım ertesi işlem
    /// günü açılır (K-034).
    /// </summary>
    public RiskOlayi YenidenBaslat(HesapDurumu d, DateTimeOffset an)
    {
        if (!d.Durduruldu) throw new InvalidOperationException("Bot durdurulmamış.");
        d.Durduruldu = false;
        d.Zirve = d.Deger(_a);
        return new RiskOlayi(an, RiskOlayiTuru.YenidenBaslatildi, null,
            M($"Kullanıcı yeniden başlattı; zirve {d.Zirve:N2}, toplam sınır {d.Zirve * (1 - _a.ToplamKayipSiniri):N2}. Alım ertesi işlem günü açılır (K-034)."));
    }

    /// <summary>K-033: yeni alımı durdurur; pozisyonlar korunur (stop, sat uyarısı ve gün sonu çalışır).</summary>
    public RiskOlayi AlimiDurdur(HesapDurumu d, DateTimeOffset an)
    {
        d.AlimDurduruldu = true;
        var iptal = d.Bekleyenler.RemoveAll(e => e.Yon == IslemYonu.Al);
        return new RiskOlayi(an, RiskOlayiTuru.AlimDurduruldu, null,
            $"Kullanıcı yeni alımı durdurdu; pozisyonlar korunuyor (stop ve gün sonu çalışır){(iptal > 0 ? $", {iptal} bekleyen alım iptal" : "")}.");
    }

    public RiskOlayi AlimiAc(HesapDurumu d, DateTimeOffset an)
    {
        if (!d.AlimDurduruldu) throw new InvalidOperationException("Alım zaten açık.");
        d.AlimDurduruldu = false;
        return new RiskOlayi(an, RiskOlayiTuru.AlimAcildi, null, "Kullanıcı yeni alımı yeniden açtı.");
    }

    /// <summary>K-033: hepsini sat ve durdur. Bekleyen alımlar iptal; sonraki mumlarda kalan pozisyonlar satılır, bitince deneme biter.</summary>
    public RiskOlayi HepsiniSatVeDurdur(HesapDurumu d, DateTimeOffset an)
    {
        d.Kapatiliyor = true;
        d.AlimDurduruldu = true;
        d.Bekleyenler.RemoveAll(e => e.Yon == IslemYonu.Al);
        return new RiskOlayi(an, RiskOlayiTuru.KapatmaIstendi, null,
            $"Kullanıcı hepsini sat ve durdur dedi: {d.Pozisyonlar.Count} pozisyon sonraki mumlarda satılacak, sonra deneme biter.");
    }

    /// <summary>T28 BIST 100 filtresi: geçerse null, geçmezse ret gerekçesi.</summary>
    private string? EndeksReddi(EndeksDurumu? e)
    {
        if (_s.Endeks == EndeksFiltresi.Kapali) return null;
        if (e is null) return "BIST 100 verisi yok (endeks filtresi)";
        string? Momentum() => e.Ema20 is not { } ema ? "BIST 100 gün içi ortalaması bilinmiyor"
            : e.Son <= ema ? M($"BIST 100 ({e.Son:N2}) 5 dk ortalamasının (EMA 20 {ema:N2}) altında") : null;
        string? Degisim() => e.OncekiKapanis is not { } o ? "BIST 100 önceki kapanışı bilinmiyor"
            : e.Son <= o ? M($"BIST 100 bugün eksi (%{(e.Son / o - 1) * 100:0.##})") : null;
        return _s.Endeks switch
        {
            EndeksFiltresi.GunIciMomentum => Momentum(),
            EndeksFiltresi.GunDegisimi => Degisim(),
            EndeksFiltresi.GunlukTrend => e.GunlukYukari switch { null => "BIST 100 günlük trendi bilinmiyor", false => "BIST 100 günlük trendi yukarı değil", _ => null },
            EndeksFiltresi.MomentumVeDegisim => Momentum() ?? Degisim(),
            _ => null,
        };
    }

    /// <summary>T31 seçimli modüller: geçerse null, geçmezse ret gerekçesi. Verisi olmayan açık modül alım yaptırmaz.</summary>
    private string? ModulReddi(MumGuncellemesi g)
    {
        var (m, o) = (_s.Moduller, g.Moduller);
        if (m.RejimFiltresi)
        {
            if (g.Endeks?.Rejim is not { } rejim) return "piyasa rejimi bilinmiyor (veri yetersiz)";
            if (rejim == PiyasaRejimi.SertDusus) return "piyasa rejimi sert düşüş";
        }
        if (m.TrendGucu)
        {
            if (o?.Adx is not { } adx || o.TrendYukari is not { } yukari) return "trend gücü (ADX) bilinmiyor (veri yetersiz)";
            if (!yukari) return "saatlik trend yönü yukarı değil (+DI ≤ −DI)";
            if (adx < m.EnAzAdx) return M($"trend zayıf (ADX {adx:0.#} < {m.EnAzAdx:0.#})");
        }
        if (m.GoreceliGuc)
        {
            if (o?.GoreceliGuc is not { } fark) return "BIST 100'e göre güç bilinmiyor (veri yetersiz)";
            if (fark <= 0) return M($"pay 20 günde BIST 100'den zayıf ({fark * 100:+0.0;-0.0;0} puan)");
        }
        if (m.OlaganDisiHacim)
        {
            if (o?.GoreceliHacim is not { } kat) return "olağan hacim bilinmiyor (veri yetersiz)";
            if (kat < m.HacimKati) return M($"hacim olağan ({kat:0.0} kat < {m.HacimKati:0.0})");
        }
        return null;
    }

    private static string RejimAdi(PiyasaRejimi? r) => r switch
    {
        PiyasaRejimi.Sakin => "sakin", PiyasaRejimi.Yatay => "yatay", PiyasaRejimi.Gergin => "gergin", PiyasaRejimi.SertDusus => "sert düşüş", _ => "bilinmiyor",
    };

    private void GunuBaslat(HesapDurumu d, DateOnly tarih, DateTimeOffset an, List<RiskOlayi> olaylar)
    {
        // T28: önceki günden taşınan pozisyonların gece sayısı (gece taşıma kapalıyken gün sonunda pozisyon kalmaz).
        if (d.Gun != default) foreach (var p in d.Pozisyonlar.Values) p.TasinanGun++;
        d.Gun = tarih;
        d.GunBasiTutari = d.Deger(_a);
        d.GunIciEnYuksek = d.GunIciEnDusuk = Math.Round(d.GunBasiTutari, 2);
        d.GunIciZirveKar = 0;
        d.KorumaCizgisi = null;
        d.KismiSatisYapildi = false;
        d.GunHedefineUlasti = false;
        d.GunKapandi = d.Durduruldu;
        d.GunKapanisNedeni = d.Durduruldu ? "bot durduruldu" : null;
        d.BugunAlim = 0;
        d.BugunStopOlanlar.Clear();
        olaylar.Add(new(an, RiskOlayiTuru.GunBasladi, null, M($"{tarih:dd.MM.yyyy} gün başı tutarı {d.GunBasiTutari:N2} ₺.")));
    }

    /// <summary>R-14: dolmayan limit alım emri 2 mum sonra iptal (yalnız o payın mumları sayılır).</summary>
    private void IptalKontrolu(HesapDurumu d, MumGuncellemesi g, List<RiskOlayi> olaylar)
    {
        foreach (var e in d.Bekleyenler.Where(e => e.Sembol == g.Mum.Sembol && e.Yon == IslemYonu.Al && e.Verilis < g.Mum.Baslangic.AddMinutes(5)).ToList())
        {
            if (++e.GecenMum < _a.EmirIptalMum) continue;
            d.Bekleyenler.Remove(e);
            olaylar.Add(new(g.An, RiskOlayiTuru.EmirIptal, e.Sembol, M($"Limit {e.LimitFiyat:N2} {_a.EmirIptalMum} mumda dolmadı; iptal (R-14).")));
        }
    }

    private static void HepsiniSat(HesapDurumu d, List<RiskOlayi> olaylar, DateTimeOffset an, string neden, List<BekleyenEmir> emirler)
    {
        // Bekleyen alımlar iptal edilir; açık pozisyonların tamamı için (zaten satış bekleyen yoksa) piyasa satışı.
        d.Bekleyenler.RemoveAll(e => e.Yon == IslemYonu.Al);
        foreach (var p in d.Pozisyonlar.Values.ToList())
        {
            var bekleyen = d.Bekleyenler.Where(e => e.Sembol == p.Sembol && e.Yon == IslemYonu.Sat).Sum(e => e.Adet);
            if (p.Adet - bekleyen > 0) emirler.Add(SatisEmri(d, olaylar, p.Sembol, p.Adet - bekleyen, an, neden));
        }
    }

    /// <summary>Stopa kadar açık risk (K-032): pozisyonlarda adet × (maliyet − stop), en az 0; bekleyen alımlarda adet × (limit − stop).</summary>
    public static decimal AcikRisk(HesapDurumu d) =>
        d.Pozisyonlar.Values.Sum(p => p.Adet * Math.Max(0, p.OrtalamaMaliyet - p.Stop))
        + d.Bekleyenler.Where(e => e.Yon == IslemYonu.Al).Sum(e => e.Adet * Math.Max(0, e.LimitFiyat!.Value - e.Stop));

    private static bool SatisBekliyor(HesapDurumu d, Sembol s) => d.Bekleyenler.Any(e => e.Sembol == s && e.Yon == IslemYonu.Sat);

    private static BekleyenEmir SatisEmri(HesapDurumu d, List<RiskOlayi> olaylar, Sembol s, long adet, DateTimeOffset an, string neden)
    {
        var e = new BekleyenEmir { IstemciEmirKimligi = Guid.NewGuid(), Sembol = s, Yon = IslemYonu.Sat, Adet = adet, Verilis = an, Neden = neden };
        d.Bekleyenler.Add(e);
        olaylar.Add(new RiskOlayi(an, RiskOlayiTuru.SatisEmri, s, $"{adet} lot piyasa satışı: {neden}."));
        return e;
    }
}
