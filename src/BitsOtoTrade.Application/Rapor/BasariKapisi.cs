using BitsOtoTrade.Analysis.Uyarilar;
using BitsOtoTrade.Domain.Islem;
using BitsOtoTrade.Domain.Piyasa;

namespace BitsOtoTrade.Application.Rapor;

/// <summary>K-031 eşikleri (ayar).</summary>
public sealed record BasariKapisiAyarlari
{
    public int EnAzUyari { get; init; } = 200;
    public decimal EnAzBeklenenDegerR { get; init; } = 0.10m;
    /// <summary>%95 güven aralığı için z değeri.</summary>
    public decimal GuvenZ { get; init; } = 1.96m;
    public int DususGunSayisi { get; init; } = 20;
    public decimal EnCokDusus { get; init; } = 0.08m;
    /// <summary>Kapanışta kontrol nedeniyle bu orana kadar sarkma ihlal sayılmaz.</summary>
    public decimal SarkmaPayi { get; init; } = 0.005m;
    public static BasariKapisiAyarlari Varsayilan { get; } = new();
}

public enum KriterDurumu { Gecti, Kaldi, VeriYetersiz }

public sealed record KapiKriteri(string Kod, string Ad, string Deger, string Esik, KriterDurumu Durum);

public sealed record BasariKapisiSonucu(IReadOnlyList<KapiKriteri> Kriterler)
{
    /// <summary>Kapı yalnız bütün ölçütler geçtiyse geçer; veri yetersizse kararsızdır.</summary>
    public KriterDurumu Genel => Kriterler.Any(k => k.Durum == KriterDurumu.Kaldi) ? KriterDurumu.Kaldi
        : Kriterler.All(k => k.Durum == KriterDurumu.Gecti) ? KriterDurumu.Gecti : KriterDurumu.VeriYetersiz;
}

/// <summary>
/// 1. faz başarı kapısı (K-031). Uyarı ölçütleri 5 dakikalık uyarılardan (işlemi yalnız onlar başlatır), maliyet sonrası R ile;
/// düşüş ve ihlal Demo'nun günlük sonuçlarından hesaplanır. Yapay veriyle hesaplanan sonuç strateji başarısını göstermez.
/// </summary>
public static class BasariKapisi
{
    private static readonly System.Globalization.CultureInfo Tr = System.Globalization.CultureInfo.GetCultureInfo("tr-TR");

    public static BasariKapisiSonucu Hesapla(IReadOnlyCollection<SonuclanmisUyari> uyarilar, IReadOnlyList<GunlukSonuc> gunler,
        RiskAyarlari risk, BasariKapisiAyarlari? ayar = null)
    {
        var a = ayar ?? BasariKapisiAyarlari.Varsayilan;
        var bes = uyarilar.Where(u => u.Dilim == ZamanDilimi.BesDakika).ToList();
        var r = bes.Select(u => NetR(u, risk)).ToList();
        var kriterler = new List<KapiKriteri>
        {
            new("uyari-sayisi", "Sonuçlanmış 5 dk uyarı", bes.Count.ToString(Tr), $"≥ {a.EnAzUyari}",
                bes.Count >= a.EnAzUyari ? KriterDurumu.Gecti : KriterDurumu.VeriYetersiz),
        };

        if (r.Count < 2)
            kriterler.Add(new("beklenen-deger", "Maliyet sonrası beklenen değer ve %95 alt sınır", "—", $"> +{a.EnAzBeklenenDegerR.ToString("0.00", Tr)} R ve alt sınır > 0", KriterDurumu.VeriYetersiz));
        else
        {
            var (ort, alt) = GuvenAraligi(r, a.GuvenZ);
            var gecti = ort > a.EnAzBeklenenDegerR && alt > 0;
            kriterler.Add(new("beklenen-deger", "Maliyet sonrası beklenen değer ve %95 alt sınır",
                $"{ort.ToString("+0.00;-0.00", Tr)} R (alt {alt.ToString("+0.00;-0.00", Tr)} R)", $"> +{a.EnAzBeklenenDegerR.ToString("0.00", Tr)} R ve alt sınır > 0",
                bes.Count < a.EnAzUyari ? KriterDurumu.VeriYetersiz : gecti ? KriterDurumu.Gecti : KriterDurumu.Kaldi));
        }

        var dusus = EnBuyukDusus(gunler.TakeLast(a.DususGunSayisi).ToList());
        kriterler.Add(new("dusus", $"Son {a.DususGunSayisi} işlem günü en büyük düşüş", gunler.Count == 0 ? "—" : $"%{(dusus * 100).ToString("0.##", Tr)}",
            $"< %{(a.EnCokDusus * 100).ToString("0.##", Tr)}",
            gunler.Count < a.DususGunSayisi ? (dusus >= a.EnCokDusus ? KriterDurumu.Kaldi : KriterDurumu.VeriYetersiz)
                : dusus < a.EnCokDusus ? KriterDurumu.Gecti : KriterDurumu.Kaldi));

        var ihlal = Ihlaller(gunler, risk, a);
        kriterler.Add(new("ihlal", "Kayıp sınırı ihlali (%0,5'e kadar sarkma sayılmaz)", gunler.Count == 0 ? "—" : ihlal.ToString(Tr), "0",
            ihlal > 0 ? KriterDurumu.Kaldi : gunler.Count < a.DususGunSayisi ? KriterDurumu.VeriYetersiz : KriterDurumu.Gecti));
        return new BasariKapisiSonucu(kriterler);
    }

    /// <summary>Maliyet sonrası R: gidiş-dönüş maliyet 2 × (komisyon + kayma) × giriş; riske bölünerek R'den düşülür.</summary>
    public static decimal NetR(SonuclanmisUyari u, RiskAyarlari risk) =>
        u.Sonuc.RKati - (u.RiskOrani > 0 ? 2 * (risk.Komisyon + risk.Kayma) / u.RiskOrani : 0);

    /// <summary>Ortalama ve normal yaklaşımla %95 güven aralığının alt sınırı (örneklem standart sapması).</summary>
    public static (decimal Ortalama, decimal AltSinir) GuvenAraligi(IReadOnlyList<decimal> x, decimal z)
    {
        var ort = x.Average();
        var varyans = x.Sum(v => (v - ort) * (v - ort)) / (x.Count - 1);
        var ss = (decimal)Math.Sqrt((double)varyans);
        return (Math.Round(ort, 4), Math.Round(ort - z * ss / (decimal)Math.Sqrt(x.Count), 4));
    }

    /// <summary>Günlerin içinde ve arasında zirveden dibe en büyük düşüş oranı (gün içi en yüksek ve en düşük tutarlarla).</summary>
    public static decimal EnBuyukDusus(IReadOnlyList<GunlukSonuc> gunler)
    {
        decimal zirve = 0, enBuyuk = 0;
        foreach (var g in gunler)
        {
            zirve = Math.Max(zirve, Math.Max(g.GunBasi, g.EnYuksek));
            if (zirve > 0) enBuyuk = Math.Max(enBuyuk, (zirve - g.EnDusuk) / zirve);
        }
        return Math.Round(enBuyuk, 4);
    }

    /// <summary>Gün içi en düşük tutarın günlük ya da toplam sınırın sarkma payından fazla altına indiği gün sayısı.</summary>
    public static int Ihlaller(IReadOnlyList<GunlukSonuc> gunler, RiskAyarlari risk, BasariKapisiAyarlari a) =>
        gunler.Count(g => g.EnDusuk < g.GunBasi * (1 - risk.GunlukKayipSiniri) * (1 - a.SarkmaPayi)
                       || g.EnDusuk < g.Zirve * (1 - risk.ToplamKayipSiniri) * (1 - a.SarkmaPayi));
}
