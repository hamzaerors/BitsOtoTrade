using BitsOtoTrade.Analysis.Formasyonlar;
using BitsOtoTrade.Analysis.Gostergeler;
using BitsOtoTrade.Domain.Piyasa;

namespace BitsOtoTrade.Analysis.Uyarilar;

/// <summary>
/// Uyarı üretim kuralı: tetik (zorunlu) + trend + RSI + MACD histogramı + hacim + üst dilim uyumu = 0–100 puan;
/// puan eşiği (60) geçerse uyarı. Günlük dilimin üst dilimi yoktur; puanı 90 üzerinden hesaplanıp 100'e ölçeklenir.
/// Her bileşen ısınmamış göstergede 0 puan verir ve "veri yetersiz" işaretlenir; tetik ısınmamışsa uyarı üretilmez.
/// Yalnız 0..i mumları kullanılır.
/// </summary>
public sealed class UyariPuanlayici(UyariAyarlari? ayarlar = null, FormasyonTarayici? tarayici = null)
{
    private readonly UyariAyarlari _a = ayarlar ?? UyariAyarlari.Varsayilan;
    private readonly FormasyonTarayici _tarayici = tarayici ?? FormasyonTarayici.Tumu();

    /// <summary>Seri göstergeleri (bir kez hesaplanır, puanlayıcı içinde kullanılır).</summary>
    internal sealed class SeriGostergeleri(AnalizSerisi s)
    {
        public AnalizSerisi Seri { get; } = s;
        public IReadOnlyList<decimal> Kapanislar { get; } = s.Mumlar.Select(m => m.Kapanis).ToList();
        public decimal?[] Ema200 { get; } = Ema.Hesapla(s.Mumlar.Select(m => m.Kapanis).ToList(), 200);
        public decimal?[] Rsi { get; } = BitsOtoTrade.Analysis.Gostergeler.Rsi.Hesapla(s.Mumlar.Select(m => m.Kapanis).ToList());
        public MacdSonucu Macd { get; } = BitsOtoTrade.Analysis.Gostergeler.Macd.Hesapla(s.Mumlar.Select(m => m.Kapanis).ToList());
    }

    /// <summary>i mumunda her iki yön için puanlama; eşiği geçen uyarıları döner (en fazla bir AL ve bir SAT).</summary>
    public IReadOnlyList<Uyari> Degerlendir(AnalizSerisi seri, int i, UstDilimDurumu? ustDilim = null) =>
        Degerlendir(seri, i, ustDilim, _tarayici.IndekseKadar(seri, i));

    /// <summary>Formasyon taraması önceden yapıldıysa (analiz döngüsü) aynı sonuçla puanlar; tarama ikinci kez yapılmaz.</summary>
    public IReadOnlyList<Uyari> Degerlendir(AnalizSerisi seri, int i, UstDilimDurumu? ustDilim, IReadOnlyList<FormasyonTespiti> formasyonlar)
    {
        var g = new SeriGostergeleri(seri);
        return [.. new[] { Yon.Al, Yon.Sat }.Select(y => Puanla(g, i, y, formasyonlar, ustDilim)).OfType<Uyari>()];
    }

    internal Uyari? Puanla(SeriGostergeleri g, int i, Yon yon, IReadOnlyList<FormasyonTespiti> formasyonlar, UstDilimDurumu? ustDilim)
    {
        var s = g.Seri;
        var (tetik, tetikler, yonFormasyonlari) = Tetik(g, i, yon, formasyonlar);
        if (tetik.Puan == 0) return null;
        if (RsiVetosu(g, i, yon)) return null;

        var bilesenler = new List<UyariBileseni> { tetik, Trend(g, i, yon), RsiBileseni(g, i, yon), Histogram(g, i, yon), Hacim(s, i) };
        var gunluk = s[i].Dilim == ZamanDilimi.BirGun;
        if (!gunluk) bilesenler.Add(UstDilim(ustDilim, yon));

        var ham = bilesenler.Sum(b => b.Puan);
        var enCok = bilesenler.Sum(b => b.EnCok);
        var puan = Math.Round(enCok == 0 ? 0 : ham * 100m / enCok, 2);
        if (puan < _a.Esik) return null;

        var giris = s[i].Kapanis;
        var stop = OnerilenStop(s, i, yon, giris);
        var risk = Math.Abs(giris - stop);
        return new Uyari(s[i].Sembol, s[i].Dilim, yon, i, s[i].Baslangic, GecerlilikBitisi(s[i]), puan,
            puan >= _a.GucluEsigi ? UyariGucu.Guclu : UyariGucu.Orta, bilesenler, tetikler, giris, stop,
            yon == Yon.Al ? giris + _a.HedefRiskKati * risk : giris - _a.HedefRiskKati * risk, yonFormasyonlari);
    }

    /// <summary>Uyarının geçerliliği: 5 dk 3 mum, 1 saat 2 mum, günlük 1 işlem günü (mumun bitişinden itibaren).</summary>
    public static DateTimeOffset GecerlilikBitisi(Mum m) => m.Dilim switch
    {
        ZamanDilimi.BesDakika => m.Baslangic.AddMinutes(5 + 3 * 5),
        ZamanDilimi.BirSaat => m.Baslangic.AddHours(1 + 2),
        _ => m.Baslangic.AddDays(2),
    };

    // ---- Bileşenler ----

    internal (UyariBileseni Bilesen, IReadOnlyList<string> Tetikler, IReadOnlyList<FormasyonTespiti> Formasyonlar) Tetik(
        SeriGostergeleri g, int i, Yon yon, IReadOnlyList<FormasyonTespiti> formasyonlar)
    {
        var s = g.Seri;
        var tetikler = new List<string>();
        var uygun = formasyonlar.Where(f => f.Yon == yon && f.TamamlanmaIndeksi == i && f.Guven.Toplam >= _a.FormasyonGuvenEsigi).ToList();
        tetikler.AddRange(uygun.Select(f => $"Formasyon: {f.Tur} (güven {f.Guven.Toplam:0.00})"));

        var macdIsindi = Isinma.Isindi(g.Macd.Histogram, i, Isinma.Macd) && i > 0 && g.Macd.Histogram[i - 1].HasValue;
        if (macdIsindi)
        {
            var (onceki, simdi) = (g.Macd.Histogram[i - 1]!.Value, g.Macd.Histogram[i]!.Value);
            if (yon == Yon.Al ? onceki <= 0 && simdi > 0 : onceki >= 0 && simdi < 0)
                tetikler.Add(yon == Yon.Al ? "MACD sinyal çizgisini yukarı kesti" : "MACD sinyal çizgisini aşağı kesti");
        }

        var emaIsindi = Isinma.Isindi(s.Ema50, i, 50) && s.Ema50[i - 1].HasValue && Isinma.Isindi(s.Atr, i, Isinma.Atr14)
                        && Isinma.Isindi(s.HacimOrt, i, Isinma.HacimOrtalamasi20);
        if (emaIsindi && HacimliKapanis(s, i, yon)) tetikler.Add(yon == Yon.Al ? "EMA 50 üstüne hacimli kapanış" : "EMA 50 altına hacimli kapanış");

        var yetersiz = !macdIsindi && !emaIsindi && uygun.Count == 0 && i + 1 < Isinma.Macd;
        var bilesen = tetikler.Count > 0
            ? new UyariBileseni("Tetik", _a.TetikAgirligi, _a.TetikAgirligi, string.Join(", ", tetikler))
            : new UyariBileseni("Tetik", 0, _a.TetikAgirligi, yetersiz ? "veri yetersiz" : "tetik yok", yetersiz);
        return (bilesen, tetikler, uygun);
    }

    /// <summary>Önceki mum EMA 50'nin gerisinde kapanmışken bu mum öbür tarafında kapanır; gövde ≥ 0,5 × ATR; hacim ≥ 1,5 × ortalama.</summary>
    internal bool HacimliKapanis(AnalizSerisi s, int i, Yon yon)
    {
        var (e0, e1) = (s.Ema50[i - 1]!.Value, s.Ema50[i]!.Value);
        var gecti = yon == Yon.Al ? s[i - 1].Kapanis < e0 && s[i].Kapanis >= e1 : s[i - 1].Kapanis > e0 && s[i].Kapanis <= e1;
        var govdeYonu = yon == Yon.Al ? s[i].YukselenMi : s[i].DusenMi;
        return gecti && govdeYonu && s[i].Govde >= 0.5m * s.Atr[i]!.Value && s[i].Hacim >= _a.HacimKati * s.HacimOrt[i]!.Value;
    }

    internal UyariBileseni Trend(SeriGostergeleri g, int i, Yon yon)
    {
        var s = g.Seri;
        if (!Isinma.Isindi(g.Ema200, i, 200) || !Isinma.Isindi(s.Ema50, i, 50))
            return new UyariBileseni("Trend", 0, _a.TrendAgirligi, "veri yetersiz (EMA 200 için 200 mum)", true);
        var (fiyat, e50, e200) = (s[i].Kapanis, s.Ema50[i]!.Value, g.Ema200[i]!.Value);
        var yarim = _a.TrendAgirligi / 2;
        var p1 = (yon == Yon.Al ? fiyat > e200 : fiyat < e200) ? yarim : 0;
        var p2 = (yon == Yon.Al ? e50 > e200 : e50 < e200) ? yarim : 0;
        var aciklama = yon == Yon.Al ? "fiyat EMA 200 üstünde" : "fiyat EMA 200 altında";
        var aciklama2 = yon == Yon.Al ? "EMA 50 > EMA 200" : "EMA 50 < EMA 200";
        return new UyariBileseni("Trend", p1 + p2, _a.TrendAgirligi,
            string.Join(", ", new[] { p1 > 0 ? aciklama : null, p2 > 0 ? aciklama2 : null }.OfType<string>()));
    }

    /// <summary>RSI > 70 iken AL, RSI &lt; 30 iken SAT uyarısı verilmez.</summary>
    internal bool RsiVetosu(SeriGostergeleri g, int i, Yon yon) =>
        g.Rsi[i] is { } r && (yon == Yon.Al ? r > _a.RsiAsiriAlim : r < _a.RsiAsiriSatim);

    internal UyariBileseni RsiBileseni(SeriGostergeleri g, int i, Yon yon)
    {
        if (!Isinma.Isindi(g.Rsi, i, Isinma.Rsi14) || !g.Rsi[i - 1].HasValue)
            return new UyariBileseni("RSI", 0, _a.RsiAgirligi, "veri yetersiz", true);
        var (r, onceki) = (g.Rsi[i]!.Value, g.Rsi[i - 1]!.Value);
        decimal puan = 0;
        var notlar = new List<string>();
        var al = yon == Yon.Al;
        if (al ? r >= 40 && r <= 70 && r > onceki : r >= 30 && r <= 60 && r < onceki)
        {
            puan += 10;
            notlar.Add(al ? $"RSI {r:0.0} ve yükseliyor" : $"RSI {r:0.0} ve düşüyor");
        }
        for (var j = Math.Max(1, i - 4); j <= i; j++)
        {
            if (g.Rsi[j - 1] is not { } a || g.Rsi[j] is not { } b) continue;
            if (al ? a < _a.RsiAsiriSatim && b >= _a.RsiAsiriSatim : a > _a.RsiAsiriAlim && b <= _a.RsiAsiriAlim)
            {
                puan += 5;
                notlar.Add(al ? "30 altından dönüş" : "70 üstünden dönüş");
                break;
            }
        }
        if (Uyumsuzluk(g, i, yon))
        {
            puan += 5;
            notlar.Add(al ? "pozitif uyumsuzluk" : "negatif uyumsuzluk");
        }
        return new UyariBileseni("RSI", Math.Min(puan, _a.RsiAgirligi), _a.RsiAgirligi, string.Join(", ", notlar));
    }

    /// <summary>
    /// Pozitif uyumsuzluk: son iki kesin pivot dipte fiyat daha düşük dip, RSI daha yüksek dip; dipler arası 5–60 mum;
    /// ilk dipte RSI 40'ın altında. Negatif: tepelerde tersi, ilk tepede RSI 60'ın üstünde.
    /// </summary>
    internal static bool Uyumsuzluk(SeriGostergeleri g, int i, Yon yon)
    {
        var tur = yon == Yon.Al ? PivotTuru.Dip : PivotTuru.Tepe;
        var son2 = g.Seri.KesinPivotlar(i, tur).TakeLast(2).ToList();
        if (son2.Count < 2) return false;
        var (p1, p2) = (son2[0], son2[1]);
        var ara = p2.Indeks - p1.Indeks;
        if (ara < 5 || ara > 60 || g.Rsi[p1.Indeks] is not { } r1 || g.Rsi[p2.Indeks] is not { } r2) return false;
        return yon == Yon.Al ? p2.Fiyat < p1.Fiyat && r2 > r1 && r1 < 40 : p2.Fiyat > p1.Fiyat && r2 < r1 && r1 > 60;
    }

    internal UyariBileseni Histogram(SeriGostergeleri g, int i, Yon yon)
    {
        if (!Isinma.Isindi(g.Macd.Histogram, i, Isinma.Macd) || !g.Macd.Histogram[i - 1].HasValue)
            return new UyariBileseni("MACD histogramı", 0, _a.MacdHistogramAgirligi, "veri yetersiz", true);
        var artiyor = g.Macd.Histogram[i]!.Value > g.Macd.Histogram[i - 1]!.Value;
        var uygun = yon == Yon.Al ? artiyor : !artiyor && g.Macd.Histogram[i] < g.Macd.Histogram[i - 1];
        return new UyariBileseni("MACD histogramı", uygun ? _a.MacdHistogramAgirligi : 0, _a.MacdHistogramAgirligi,
            uygun ? (yon == Yon.Al ? "histogram artıyor" : "histogram azalıyor") : "");
    }

    internal UyariBileseni Hacim(AnalizSerisi s, int i)
    {
        if (!Isinma.Isindi(s.HacimOrt, i, Isinma.HacimOrtalamasi20))
            return new UyariBileseni("Hacim", 0, _a.HacimAgirligi, "veri yetersiz", true);
        var kat = s[i].Hacim / s.HacimOrt[i]!.Value;
        var uygun = kat >= _a.HacimKati;
        return new UyariBileseni("Hacim", uygun ? _a.HacimAgirligi : 0, _a.HacimAgirligi, uygun ? $"hacim ortalamanın {kat:0.0} katı" : "");
    }

    internal UyariBileseni UstDilim(UstDilimDurumu? d, Yon yon)
    {
        if (d is null || d.Bilinmiyor)
            return new UyariBileseni("Üst dilim", 0, _a.UstDilimAgirligi, "veri yetersiz", true);
        var uygun = d.Uyumlu(yon);
        return new UyariBileseni("Üst dilim", uygun ? _a.UstDilimAgirligi : 0, _a.UstDilimAgirligi, uygun ? "üst dilim aynı yönde" : "");
    }

    /// <summary>
    /// Önerilen stop (R-10): giriş ∓ 1,5 × ATR; mesafe en az %1, en çok %3; fiyat adımına dışa yuvarlanır. Dışa yuvarlama
    /// mesafeyi %3'ün üstüne taşırsa içe yuvarlanır (örn. 10,01 girişte 9,70 değil 9,71: en çok %3 kuralı korunur).
    /// </summary>
    internal decimal OnerilenStop(AnalizSerisi s, int i, Yon yon, decimal giris)
    {
        var mesafe = s.Atr[i] is { } atr ? _a.StopAtrKati * atr : _a.StopEnAz * giris;
        mesafe = Math.Clamp(mesafe, _a.StopEnAz * giris, _a.StopEnCok * giris);
        var ham = Math.Max(yon == Yon.Al ? giris - mesafe : giris + mesafe, FiyatAdimi.EnDusukFiyat);
        var (disa, ice) = yon == Yon.Al ? (YuvarlamaYonu.Asagi, YuvarlamaYonu.Yukari) : (YuvarlamaYonu.Yukari, YuvarlamaYonu.Asagi);
        var stop = FiyatAdimi.Yuvarla(ham, disa);
        return Math.Abs(giris - stop) > _a.StopEnCok * giris ? FiyatAdimi.Yuvarla(ham, ice) : stop;
    }
}
