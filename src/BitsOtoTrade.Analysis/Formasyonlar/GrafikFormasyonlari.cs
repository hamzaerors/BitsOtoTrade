using BitsOtoTrade.Domain.Piyasa;

namespace BitsOtoTrade.Analysis.Formasyonlar;

/// <summary>Grafik formasyonlarının ortak yardımcıları.</summary>
internal static class Grafik
{
    public const decimal KirilimPayi = 0.2m;   // kırılım: seviyenin en az 0,2 × ATR ötesinde kapanış
    public const decimal EsitlikPayi = 0.5m;   // "aynı seviye": fark 0,5 × ATR'den küçük

    /// <summary>
    /// i mumu seviyeyi yukarı (Al) ya da aşağı (Sat) İLK kez kırıyor mu: i kapanışı eşiğin ötesinde,
    /// <paramref name="baslangic"/>..i−1 kapanışlarının hiçbiri değil. Böylece aynı formasyon her mumda yeniden tespit edilmez.
    /// </summary>
    public static bool IlkKirilim(AnalizSerisi s, int i, int baslangic, Func<int, decimal> esik, Yon yon)
    {
        bool Otesinde(int j) => yon == Yon.Al ? s[j].Kapanis >= esik(j) : s[j].Kapanis <= esik(j);
        if (!Otesinde(i)) return false;
        for (var j = Math.Max(baslangic, 0); j < i; j++)
            if (Otesinde(j)) return false;
        return true;
    }

    public static decimal EnYuksek(AnalizSerisi s, int bas, int son)
    {
        var m = decimal.MinValue;
        for (var j = bas; j <= son; j++) m = Math.Max(m, s[j].EnYuksek);
        return m;
    }

    public static decimal EnDusuk(AnalizSerisi s, int bas, int son)
    {
        var m = decimal.MaxValue;
        for (var j = bas; j <= son; j++) m = Math.Min(m, s[j].EnDusuk);
        return m;
    }

    public static int EnYuksekIndeks(AnalizSerisi s, int bas, int son)
    {
        var k = bas;
        for (var j = bas + 1; j <= son; j++) if (s[j].EnYuksek > s[k].EnYuksek) k = j;
        return k;
    }

    public static int EnDusukIndeks(AnalizSerisi s, int bas, int son)
    {
        var k = bas;
        for (var j = bas + 1; j <= son; j++) if (s[j].EnDusuk < s[k].EnDusuk) k = j;
        return k;
    }

    /// <summary>En küçük kareler doğrusu (x = indeks): eğim ve kesişim.</summary>
    public static (decimal Egim, decimal Kesisim) Dogru(IReadOnlyList<(int X, decimal Y)> noktalar)
    {
        var n = noktalar.Count;
        var ortX = (decimal)noktalar.Average(p => p.X);
        var ortY = noktalar.Average(p => p.Y);
        decimal pay = 0, payda = 0;
        foreach (var (x, y) in noktalar)
        {
            pay += (x - ortX) * (y - ortY);
            payda += (x - ortX) * (x - ortX);
        }
        var egim = n < 2 || payda == 0 ? 0 : pay / payda;
        return (egim, ortY - egim * ortX);
    }

    public static CizimNoktasi Nokta(AnalizSerisi s, string etiket, int indeks, decimal fiyat) => new(etiket, s[indeks].Baslangic, fiyat);

    /// <summary>Formasyon fiyatın EMA 50'ye göre konumuyla uyumlu mu: devam formasyonlarında bağlam puanı.</summary>
    public static decimal EmaBaglami(AnalizSerisi s, int i, Yon yon) =>
        s.Ema50[i] is not { } ema ? 0.5m : (yon == Yon.Al ? s[i].Kapanis > ema : s[i].Kapanis < ema) ? 1m : 0.25m;
}

/// <summary>
/// İkili dip / ikili tepe: önceki trend; iki pivot dip (tepe) aynı seviyede, aralarında 10–60 mum; aradaki en yüksek
/// (düşük) nokta boyundur ve diplerin ortalamasından en az 2 × ATR uzaktadır. Tamamlanma: kapanış boynun en az
/// 0,2 × ATR ötesinde. Hedef: boyun ± formasyon yüksekliği.
/// </summary>
public sealed class IkiliDedektoru(Yon yon) : IFormasyonDedektoru
{
    public FormasyonTuru Tur => yon == Yon.Al ? FormasyonTuru.IkiliDip : FormasyonTuru.IkiliTepe;

    public FormasyonTespiti? Tara(AnalizSerisi s, int i)
    {
        if (s.Atr[i] is not { } atr || atr <= 0) return null;
        var al = yon == Yon.Al;
        var uclar = s.KesinPivotlar(i, al ? PivotTuru.Dip : PivotTuru.Tepe).Where(p => p.Indeks < i).ToList();
        FormasyonTespiti? enIyi = null;
        for (var b = uclar.Count - 1; b >= 1; b--)
        for (var a = b - 1; a >= 0; a--)
        {
            var (u1, u2) = (uclar[a], uclar[b]);
            var ara = u2.Indeks - u1.Indeks;
            if (ara > 60) break;
            if (ara < 10 || Math.Abs(u1.Fiyat - u2.Fiyat) >= Grafik.EsitlikPayi * atr) continue;

            var boyunIndeks = al ? Grafik.EnYuksekIndeks(s, u1.Indeks, u2.Indeks) : Grafik.EnDusukIndeks(s, u1.Indeks, u2.Indeks);
            var boyun = al ? s[boyunIndeks].EnYuksek : s[boyunIndeks].EnDusuk;
            var ort = (u1.Fiyat + u2.Fiyat) / 2;
            var yukseklik = al ? boyun - ort : ort - boyun;
            if (yukseklik < 2m * atr) continue;

            // İkinci uçtan sonra fiyat ilk ucun gerisine geçmemeli (formasyon bozulmamış olmalı).
            var bozuldu = al ? Grafik.EnDusuk(s, u2.Indeks, i) < Math.Min(u1.Fiyat, u2.Fiyat) - Grafik.EsitlikPayi * atr
                             : Grafik.EnYuksek(s, u2.Indeks, i) > Math.Max(u1.Fiyat, u2.Fiyat) + Grafik.EsitlikPayi * atr;
            if (bozuldu) continue;
            var esik = al ? boyun + Grafik.KirilimPayi * atr : boyun - Grafik.KirilimPayi * atr;
            if (!Grafik.IlkKirilim(s, i, u2.Indeks, _ => esik, yon)) continue;
            var baglam = Olcu.OncekiTrend(s, u1.Indeks - 1, yon);
            if (baglam == 0) continue;

            var geometri = Olcu.Ort(
                Olcu.Oran(Math.Abs(u1.Fiyat - u2.Fiyat) / atr, Grafik.EsitlikPayi, 0m),
                Olcu.Oran(yukseklik / atr, 2m, 4m));
            var ikinciAzalan = s[u2.Indeks].Hacim < s[u1.Indeks].Hacim ? 1m : 0.3m;
            var hacim = Olcu.Ort(Olcu.HacimPuani(s, i), ikinciAzalan);
            var t = new FormasyonTespiti(Tur, s[i].Sembol, s[i].Dilim, i, s[i].Baslangic,
                new GuvenBilesenleri(geometri, hacim, baglam),
                [Grafik.Nokta(s, al ? "D1" : "T1", u1.Indeks, u1.Fiyat), Grafik.Nokta(s, "Boyun", boyunIndeks, boyun),
                 Grafik.Nokta(s, al ? "D2" : "T2", u2.Indeks, u2.Fiyat), Grafik.Nokta(s, "Kırılım", i, s[i].Kapanis)],
                Hedef: al ? boyun + yukseklik : boyun - yukseklik,
                GecersizlikSeviyesi: al ? Math.Min(u1.Fiyat, u2.Fiyat) : Math.Max(u1.Fiyat, u2.Fiyat),
                KirilanSeviye: boyun);
            if (enIyi is null || t.Guven.Toplam > enIyi.Guven.Toplam) enIyi = t;
        }
        return enIyi;
    }
}

/// <summary>
/// Direnç kırılımı: son 60 mumda aynı seviyede en az 2 pivot tepe (ilk ve son temas arası en az 10 mum).
/// Tamamlanma: kapanış direncin en az 0,2 × ATR üstünde ve hacim 20 mum ortalamasının en az 1,5 katı.
/// Hedef: kırılım + (direnç − aradaki en düşük dip).
/// </summary>
public sealed class DirencKirilimiDedektoru : IFormasyonDedektoru
{
    public FormasyonTuru Tur => FormasyonTuru.DirencKirilimi;

    public FormasyonTespiti? Tara(AnalizSerisi s, int i)
    {
        if (s.Atr[i] is not { } atr || atr <= 0 || s.HacimOrt[i] is not { } hacimOrt || s[i].Hacim < 1.5m * hacimOrt) return null;
        var tepeler = s.KesinPivotlar(i, PivotTuru.Tepe).Where(p => p.Indeks >= i - 60 && p.Indeks < i).ToList();
        FormasyonTespiti? enIyi = null;
        foreach (var ref_ in tepeler)
        {
            var kume = tepeler.Where(p => Math.Abs(p.Fiyat - ref_.Fiyat) < Grafik.EsitlikPayi * atr).OrderBy(p => p.Indeks).ToList();
            if (kume.Count < 2 || kume[^1].Indeks - kume[0].Indeks < 10) continue;
            var direnc = kume.Max(p => p.Fiyat);
            var esik = direnc + Grafik.KirilimPayi * atr;
            if (!Grafik.IlkKirilim(s, i, kume[0].Indeks, _ => esik, Yon.Al)) continue;
            var dip = Grafik.EnDusuk(s, kume[0].Indeks, i - 1);

            var geometri = Olcu.Ort(Olcu.Oran(kume.Count, 2m, 4m), Olcu.Oran((s[i].Kapanis - direnc) / atr, 0.2m, 0.8m));
            var noktalar = kume.Select((p, n) => Grafik.Nokta(s, $"Temas {n + 1}", p.Indeks, p.Fiyat)).ToList();
            noktalar.Add(Grafik.Nokta(s, "Kırılım", i, s[i].Kapanis));
            var t = new FormasyonTespiti(Tur, s[i].Sembol, s[i].Dilim, i, s[i].Baslangic,
                new GuvenBilesenleri(geometri, Olcu.HacimPuani(s, i), Grafik.EmaBaglami(s, i, Yon.Al)),
                noktalar, Hedef: s[i].Kapanis + (direnc - dip), GecersizlikSeviyesi: dip, KirilanSeviye: direnc);
            if (enIyi is null || t.Guven.Toplam > enIyi.Guven.Toplam) enIyi = t;
        }
        return enIyi;
    }
}

/// <summary>
/// Ters omuz-baş-omuz: önceki düşüş; üç pivot dip (sol omuz, baş, sağ omuz); baş omuzlardan en az 1 × ATR aşağıda;
/// omuzlar arası fark en fazla 1 × ATR; aradaki iki tepe boyun çizgisini çizer, eğimi formasyon yüksekliğinin %30'undan az;
/// sağ ve sol bölüm sürelerinin oranı 0,5–2. Tamamlanma: kapanış o mumdaki boyun değerinin en az 0,2 × ATR üstünde.
/// Hedef: boyun + (boyun − baş).
/// </summary>
public sealed class TersOboDedektoru : IFormasyonDedektoru
{
    public FormasyonTuru Tur => FormasyonTuru.TersOmuzBasOmuz;

    public FormasyonTespiti? Tara(AnalizSerisi s, int i)
    {
        if (s.Atr[i] is not { } atr || atr <= 0) return null;
        var dipler = s.KesinPivotlar(i, PivotTuru.Dip).Where(p => p.Indeks < i && p.Indeks >= i - 120).ToList();
        FormasyonTespiti? enIyi = null;
        for (var c = dipler.Count - 1; c >= 2; c--)
        for (var b = c - 1; b >= 1; b--)
        for (var a = b - 1; a >= 0; a--)
        {
            var (so, bas, sa) = (dipler[a], dipler[b], dipler[c]);
            if (bas.Fiyat > so.Fiyat - atr || bas.Fiyat > sa.Fiyat - atr || Math.Abs(so.Fiyat - sa.Fiyat) > atr) continue;
            var oran = (decimal)(bas.Indeks - so.Indeks) / (sa.Indeks - bas.Indeks);
            if (oran < 0.5m || oran > 2m) continue;

            var t1 = Grafik.EnYuksekIndeks(s, so.Indeks, bas.Indeks);
            var t2 = Grafik.EnYuksekIndeks(s, bas.Indeks, sa.Indeks);
            // Baş mumunun fitili iki aralığın da en yükseğiyse iki boyun tepesi aynı mumdur: boyun çizgisi tanımsız (gerçek veride görüldü).
            if (t2 <= t1) continue;
            var (y1, y2) = (s[t1].EnYuksek, s[t2].EnYuksek);
            var yukseklik = (y1 + y2) / 2 - bas.Fiyat;
            if (yukseklik <= 0 || Math.Abs(y2 - y1) >= 0.3m * yukseklik) continue;
            var egim = (y2 - y1) / (t2 - t1);
            decimal Boyun(int j) => y1 + egim * (j - t1);
            if (!Grafik.IlkKirilim(s, i, sa.Indeks, j => Boyun(j) + Grafik.KirilimPayi * atr, Yon.Al)) continue;
            if (Grafik.EnDusuk(s, sa.Indeks, i) < bas.Fiyat) continue;
            var baglam = Olcu.OncekiTrend(s, so.Indeks - 1, Yon.Al);
            if (baglam == 0) continue;

            var geometri = Olcu.Ort(
                Olcu.Oran(Math.Abs(so.Fiyat - sa.Fiyat) / atr, 1m, 0m),
                Olcu.Oran((Math.Min(so.Fiyat, sa.Fiyat) - bas.Fiyat) / atr, 1m, 2.5m),
                Olcu.Oran(Math.Abs(oran - 1m), 1m, 0m));
            var t = new FormasyonTespiti(Tur, s[i].Sembol, s[i].Dilim, i, s[i].Baslangic,
                new GuvenBilesenleri(geometri, Olcu.HacimPuani(s, i), baglam),
                [Grafik.Nokta(s, "Sol omuz", so.Indeks, so.Fiyat), Grafik.Nokta(s, "Boyun 1", t1, y1), Grafik.Nokta(s, "Baş", bas.Indeks, bas.Fiyat),
                 Grafik.Nokta(s, "Boyun 2", t2, y2), Grafik.Nokta(s, "Sağ omuz", sa.Indeks, sa.Fiyat), Grafik.Nokta(s, "Kırılım", i, s[i].Kapanis)],
                Hedef: Boyun(i) + (Boyun(bas.Indeks) - bas.Fiyat), GecersizlikSeviyesi: sa.Fiyat, KirilanSeviye: Boyun(i));
            if (enIyi is null || t.Guven.Toplam > enIyi.Guven.Toplam) enIyi = t;
        }
        return enIyi;
    }
}

/// <summary>
/// Boğa bayrağı: direk en fazla 10 mumda en az 3 × ATR yükseliş; ardından 5–20 mumluk, paralel ya da hafif aşağı eğimli
/// bayrak; geri çekilme direk boyunun en fazla %50'si; bayrakta hacim direkten düşük. Tamamlanma: kapanış bayrağın üst
/// çizgisinin üstünde ve hacim ortalamanın en az 1,5 katı. Hedef: kırılım + direk boyu.
/// </summary>
public sealed class BogaBayragiDedektoru : IFormasyonDedektoru
{
    public FormasyonTuru Tur => FormasyonTuru.BogaBayragi;

    public FormasyonTespiti? Tara(AnalizSerisi s, int i)
    {
        if (s.Atr[i] is not { } atr || atr <= 0 || s.HacimOrt[i] is not { } hacimOrt || s[i].Hacim < 1.5m * hacimOrt) return null;
        FormasyonTespiti? enIyi = null;
        for (var uzunluk = 5; uzunluk <= 20; uzunluk++)
        {
            var bayrakBas = i - uzunluk;
            var tepe = bayrakBas - 1;           // direğin tepesi
            if (tepe < 1) break;
            var direkBas = Grafik.EnDusukIndeks(s, Math.Max(0, tepe - 10), tepe);
            var direk = s[tepe].EnYuksek - s[direkBas].EnDusuk;
            if (direk < 3m * atr || Grafik.EnYuksek(s, direkBas, tepe) > s[tepe].EnYuksek) continue;
            if (Grafik.EnYuksek(s, bayrakBas, i - 1) > s[tepe].EnYuksek) continue;
            var geriCekilme = s[tepe].EnYuksek - Grafik.EnDusuk(s, bayrakBas, i - 1);
            if (geriCekilme > 0.5m * direk) continue;

            var ust = Grafik.Dogru([.. Enumerable.Range(bayrakBas, uzunluk).Select(j => (j, s[j].EnYuksek))]);
            var alt = Grafik.Dogru([.. Enumerable.Range(bayrakBas, uzunluk).Select(j => (j, s[j].EnDusuk))]);
            if (ust.Egim > 0.05m * atr || alt.Egim > 0.05m * atr) continue;   // yükselen kanal bayrak değildir
            if (ust.Egim < -0.5m * atr) continue;                               // çok dik düşüş bayrak değildir
            decimal UstCizgi(int j) => ust.Kesisim + ust.Egim * j;
            if (!Grafik.IlkKirilim(s, i, bayrakBas, UstCizgi, Yon.Al)) continue;

            var direkHacmi = Enumerable.Range(direkBas, tepe - direkBas + 1).Average(j => (decimal)s[j].Hacim);
            var bayrakHacmi = Enumerable.Range(bayrakBas, uzunluk).Average(j => (decimal)s[j].Hacim);
            if (bayrakHacmi >= direkHacmi) continue;

            var geometri = Olcu.Ort(Olcu.Oran(direk / atr, 3m, 6m), Olcu.Oran(geriCekilme / direk, 0.5m, 0.2m));
            var hacim = Olcu.Ort(Olcu.HacimPuani(s, i), Olcu.Oran(bayrakHacmi / direkHacmi, 1m, 0.5m));
            var t = new FormasyonTespiti(Tur, s[i].Sembol, s[i].Dilim, i, s[i].Baslangic,
                new GuvenBilesenleri(geometri, hacim, Grafik.EmaBaglami(s, i, Yon.Al)),
                [Grafik.Nokta(s, "Direk başı", direkBas, s[direkBas].EnDusuk), Grafik.Nokta(s, "Direk tepesi", tepe, s[tepe].EnYuksek),
                 Grafik.Nokta(s, "Bayrak üst baş", bayrakBas, UstCizgi(bayrakBas)), Grafik.Nokta(s, "Bayrak üst son", i - 1, UstCizgi(i - 1)),
                 Grafik.Nokta(s, "Bayrak alt baş", bayrakBas, alt.Kesisim + alt.Egim * bayrakBas), Grafik.Nokta(s, "Bayrak alt son", i - 1, alt.Kesisim + alt.Egim * (i - 1)),
                 Grafik.Nokta(s, "Kırılım", i, s[i].Kapanis)],
                Hedef: s[i].Kapanis + direk, GecersizlikSeviyesi: Grafik.EnDusuk(s, bayrakBas, i - 1), KirilanSeviye: UstCizgi(i));
            if (enIyi is null || t.Guven.Toplam > enIyi.Guven.Toplam) enIyi = t;
        }
        return enIyi;
    }
}

/// <summary>
/// Yükselen üçgen kırılımı: 15–80 mum içinde yatay direnç (aynı seviyede en az 2 pivot tepe) ve yükselen destek
/// (en az 2 pivot dip, her biri öncekinden en az 0,5 × ATR yukarıda). Tamamlanma: kapanış direncin en az 0,2 × ATR
/// üstünde, hacim ortalamanın en az 1,5 katı. Hedef: kırılım + üçgenin başlangıç yüksekliği.
/// </summary>
public sealed class YukselenUcgenDedektoru : IFormasyonDedektoru
{
    public FormasyonTuru Tur => FormasyonTuru.YukselenUcgenKirilimi;

    public FormasyonTespiti? Tara(AnalizSerisi s, int i)
    {
        if (s.Atr[i] is not { } atr || atr <= 0 || s.HacimOrt[i] is not { } hacimOrt || s[i].Hacim < 1.5m * hacimOrt) return null;
        var tepeler = s.KesinPivotlar(i, PivotTuru.Tepe).Where(p => p.Indeks >= i - 80 && p.Indeks < i).ToList();
        var dipler = s.KesinPivotlar(i, PivotTuru.Dip).Where(p => p.Indeks >= i - 80 && p.Indeks < i).ToList();
        FormasyonTespiti? enIyi = null;
        foreach (var ref_ in tepeler)
        {
            var kume = tepeler.Where(p => Math.Abs(p.Fiyat - ref_.Fiyat) < Grafik.EsitlikPayi * atr).OrderBy(p => p.Indeks).ToList();
            if (kume.Count < 2) continue;
            var direnc = kume.Max(p => p.Fiyat);
            var baslangic = kume[0].Indeks;
            if (i - baslangic < 15 || i - baslangic > 80) continue;

            // Formasyon içindeki dipler (ilk temas ile son mum arası) art arda yükselmeli.
            var icDipler = dipler.Where(p => p.Indeks > baslangic - 5 && p.Indeks < i).OrderBy(p => p.Indeks).ToList();
            if (icDipler.Count < 2) continue;
            var yukselen = true;
            for (var n = 1; n < icDipler.Count; n++)
                if (icDipler[n].Fiyat < icDipler[n - 1].Fiyat + 0.5m * atr) { yukselen = false; break; }
            if (!yukselen || icDipler[^1].Fiyat >= direnc) continue;

            var esik = direnc + Grafik.KirilimPayi * atr;
            if (!Grafik.IlkKirilim(s, i, baslangic, _ => esik, Yon.Al)) continue;
            var yukseklik = direnc - icDipler[0].Fiyat;

            var geometri = Olcu.Ort(Olcu.Oran(kume.Count, 2m, 4m), Olcu.Oran(icDipler.Count, 2m, 4m), Olcu.Oran(yukseklik / atr, 1m, 4m));
            var noktalar = kume.Select((p, n) => Grafik.Nokta(s, $"Direnç {n + 1}", p.Indeks, p.Fiyat))
                .Concat(icDipler.Select((p, n) => Grafik.Nokta(s, $"Destek {n + 1}", p.Indeks, p.Fiyat))).ToList();
            noktalar.Add(Grafik.Nokta(s, "Kırılım", i, s[i].Kapanis));
            var t = new FormasyonTespiti(Tur, s[i].Sembol, s[i].Dilim, i, s[i].Baslangic,
                new GuvenBilesenleri(geometri, Olcu.HacimPuani(s, i), Grafik.EmaBaglami(s, i, Yon.Al)),
                noktalar, Hedef: s[i].Kapanis + yukseklik, GecersizlikSeviyesi: icDipler[^1].Fiyat, KirilanSeviye: direnc);
            if (enIyi is null || t.Guven.Toplam > enIyi.Guven.Toplam) enIyi = t;
        }
        return enIyi;
    }
}
