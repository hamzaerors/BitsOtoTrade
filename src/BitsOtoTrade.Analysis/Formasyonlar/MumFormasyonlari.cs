using BitsOtoTrade.Domain.Piyasa;

namespace BitsOtoTrade.Analysis.Formasyonlar;

/// <summary>
/// Çekiç: önceki düşüş; gövde aralığın en fazla %35'i; alt fitil en az 2 × gövde; üst fitil en fazla aralığın %10'u;
/// aralık en az 0,8 × ATR. Tamamlanma: sonraki mum çekicin kapanışının üstünde kapanınca (onay mumu).
/// </summary>
public sealed class CekicDedektoru : IFormasyonDedektoru
{
    public FormasyonTuru Tur => FormasyonTuru.Cekic;

    public FormasyonTespiti? Tara(AnalizSerisi s, int i)
    {
        var c = i - 1; // çekiç mumu; i onay mumu
        if (c < 1 || s.Atr[c] is not { } atr || atr <= 0) return null;
        var m = s[c];
        if (m.Aralik <= 0) return null;
        if (m.Govde > 0.35m * m.Aralik || m.AltFitil < 2m * m.Govde || m.UstFitil > 0.10m * m.Aralik || m.Aralik < 0.8m * atr)
            return null;
        if (s[i].Kapanis <= m.Kapanis) return null;
        var baglam = Olcu.OncekiTrend(s, c - 1, Yon.Al);
        if (baglam == 0) return null;

        var geometri = Olcu.Ort(
            Olcu.Oran(m.AltFitil / m.Aralik, 0.55m, 0.80m),
            Olcu.Oran(m.Aralik / atr, 0.8m, 1.6m),
            Olcu.Oran(m.Govde / m.Aralik, 0.35m, 0.10m));
        return new FormasyonTespiti(Tur, m.Sembol, m.Dilim, i, s[i].Baslangic,
            new GuvenBilesenleri(geometri, Olcu.HacimPuani(s, i), baglam),
            [new("Çekiç dibi", m.Baslangic, m.EnDusuk), new("Çekiç tepesi", m.Baslangic, m.EnYuksek), new("Onay", s[i].Baslangic, s[i].Kapanis)],
            GecersizlikSeviyesi: m.EnDusuk);
    }
}

/// <summary>
/// Yutan boğa / yutan ayı: 2. mumun gövdesi 1. mumun gövdesini tamamen kapsar (1 fiyat adımı tolerans);
/// 2. gövde en az 1,2 × 1. gövde ve en az 0,5 × ATR. Boğa: önceki düşüş, düşen + yükselen; ayı: tersi.
/// </summary>
public sealed class YutanDedektoru(Yon yon) : IFormasyonDedektoru
{
    public FormasyonTuru Tur => yon == Yon.Al ? FormasyonTuru.YutanBoga : FormasyonTuru.YutanAyi;

    public FormasyonTespiti? Tara(AnalizSerisi s, int i)
    {
        if (i < 2 || s.Atr[i] is not { } atr || atr <= 0) return null;
        var (m1, m2) = (s[i - 1], s[i]);
        var dogruRenk = yon == Yon.Al ? m1.DusenMi && m2.YukselenMi : m1.YukselenMi && m2.DusenMi;
        if (!dogruRenk) return null;

        var adim = FiyatAdimi.Bul(m1.Kapanis);
        var (ust1, alt1) = (Math.Max(m1.Acilis, m1.Kapanis), Math.Min(m1.Acilis, m1.Kapanis));
        var (ust2, alt2) = (Math.Max(m2.Acilis, m2.Kapanis), Math.Min(m2.Acilis, m2.Kapanis));
        if (alt2 > alt1 + adim || ust2 < ust1 - adim) return null;
        if (m2.Govde < 1.2m * m1.Govde || m2.Govde < 0.5m * atr) return null;
        var baglam = Olcu.OncekiTrend(s, i - 2, yon);
        if (baglam == 0) return null;

        var geometri = Olcu.Ort(
            Olcu.Oran(m1.Govde == 0 ? 3m : m2.Govde / m1.Govde, 1.2m, 2.5m),
            Olcu.Oran(m2.Govde / atr, 0.5m, 1.2m));
        return new FormasyonTespiti(Tur, m2.Sembol, m2.Dilim, i, m2.Baslangic,
            new GuvenBilesenleri(geometri, Olcu.HacimPuani(s, i), baglam),
            [new("1. gövde üst", m1.Baslangic, ust1), new("1. gövde alt", m1.Baslangic, alt1),
             new("2. gövde üst", m2.Baslangic, ust2), new("2. gövde alt", m2.Baslangic, alt2)],
            GecersizlikSeviyesi: yon == Yon.Al ? Math.Min(m1.EnDusuk, m2.EnDusuk) : Math.Max(m1.EnYuksek, m2.EnYuksek));
    }
}

/// <summary>
/// Sabah yıldızı / akşam yıldızı: 1. mum uzun (gövde en az 0,6 × ATR) ve trend yönünde; 2. mum küçük gövdeli
/// (1. gövdenin en fazla %30'u) ve gövdesi 1. gövdenin ortasının ötesinde; 3. mum ters yönde ve 1. gövdenin
/// ortasını geçerek kapanır. BIST'te gün içi boşluk nadir olduğundan boşluk şartı aranmaz.
/// </summary>
public sealed class YildizDedektoru(Yon yon) : IFormasyonDedektoru
{
    public FormasyonTuru Tur => yon == Yon.Al ? FormasyonTuru.SabahYildizi : FormasyonTuru.AksamYildizi;

    public FormasyonTespiti? Tara(AnalizSerisi s, int i)
    {
        if (i < 3 || s.Atr[i - 2] is not { } atr || atr <= 0) return null;
        var (m1, m2, m3) = (s[i - 2], s[i - 1], s[i]);
        var al = yon == Yon.Al;
        if (al ? !(m1.DusenMi && m3.YukselenMi) : !(m1.YukselenMi && m3.DusenMi)) return null;
        if (m1.Govde < 0.6m * atr || m2.Govde > 0.3m * m1.Govde) return null;

        var orta = (m1.Acilis + m1.Kapanis) / 2;
        var govde2Ust = Math.Max(m2.Acilis, m2.Kapanis);
        var govde2Alt = Math.Min(m2.Acilis, m2.Kapanis);
        if (al ? govde2Ust >= orta : govde2Alt <= orta) return null;
        if (al ? m3.Kapanis <= orta : m3.Kapanis >= orta) return null;
        var baglam = Olcu.OncekiTrend(s, i - 3, yon);
        if (baglam == 0) return null;

        var geri = al ? (m3.Kapanis - m1.Kapanis) / m1.Govde : (m1.Kapanis - m3.Kapanis) / m1.Govde;
        var geometri = Olcu.Ort(
            Olcu.Oran(m1.Govde / atr, 0.6m, 1.5m),
            Olcu.Oran(m1.Govde == 0 ? 0m : m2.Govde / m1.Govde, 0.3m, 0.05m),
            Olcu.Oran(geri, 0.5m, 1.0m));
        return new FormasyonTespiti(Tur, m3.Sembol, m3.Dilim, i, m3.Baslangic,
            new GuvenBilesenleri(geometri, Olcu.HacimPuani(s, i), baglam),
            [new("1. mum", m1.Baslangic, m1.Acilis), new("Yıldız", m2.Baslangic, al ? m2.EnDusuk : m2.EnYuksek), new("3. mum", m3.Baslangic, m3.Kapanis)],
            GecersizlikSeviyesi: al ? m2.EnDusuk : m2.EnYuksek);
    }
}
