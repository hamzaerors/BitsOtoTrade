using BitsOtoTrade.Contracts;

namespace BitsOtoTrade.Ui.Servisler;

/// <summary>Bir payın Demo işlemlerinin özeti: alış/satış, gerçekleşen kâr/zarar (komisyon dahil) ve tetikleyen uyarılar.</summary>
public sealed record HisseIslemOzeti(
    string Sembol,
    long AlisAdet,
    long SatisAdet,
    decimal OrtalamaAlis,
    decimal OrtalamaSatis,
    decimal GerceklesenKarZarar,
    decimal Komisyon,
    long EldeAdet,
    IReadOnlyList<IslemYaniti> Islemler);

public static class IslemOzeti
{
    /// <summary>
    /// İşlemleri zaman sırasıyla işler. Maliyet ortalama yöntemle (alış komisyonu maliyete eklenir); satışta
    /// gerçekleşen = satış tutarı − satış komisyonu − satılan adet × ortalama maliyet.
    /// </summary>
    public static IReadOnlyList<HisseIslemOzeti> Hesapla(IEnumerable<IslemYaniti> islemler) =>
        [.. islemler.GroupBy(i => i.Sembol).Select(g =>
        {
            var sirali = g.OrderBy(i => i.Zaman).ThenBy(i => i.Id).ToList();
            long elde = 0, alis = 0, satis = 0;
            decimal maliyet = 0, gerceklesen = 0, komisyon = 0, alisTutar = 0, satisTutar = 0;
            foreach (var i in sirali)
            {
                komisyon += i.Komisyon;
                if (i.Yon == "al")
                {
                    maliyet += i.Adet * i.Fiyat + i.Komisyon;
                    elde += i.Adet;
                    alis += i.Adet;
                    alisTutar += i.Adet * i.Fiyat;
                }
                else
                {
                    var ortalama = elde == 0 ? 0 : maliyet / elde;
                    gerceklesen += i.Adet * i.Fiyat - i.Komisyon - i.Adet * ortalama;
                    maliyet -= i.Adet * ortalama;
                    elde -= i.Adet;
                    satis += i.Adet;
                    satisTutar += i.Adet * i.Fiyat;
                }
            }
            return new HisseIslemOzeti(g.Key, alis, satis, alis == 0 ? 0 : alisTutar / alis, satis == 0 ? 0 : satisTutar / satis,
                Math.Round(gerceklesen, 2, MidpointRounding.AwayFromZero), komisyon, elde, sirali);
        }).OrderByDescending(o => o.Islemler[^1].Zaman)];

    /// <summary>Risk olayı türünün ekran adı.</summary>
    public static string OlayAdi(string tur) => tur switch
    {
        "AlimReddedildi" => "Alım reddedildi",
        "AlimEmri" => "Alım emri",
        "SatisEmri" => "Satış emri",
        "StopTetiklendi" => "Stop",
        "StopBasabasa" => "Stop başaşa",
        "GunlukSinir" => "Günlük sınır",
        "ToplamSinir" => "Toplam sınır",
        "KorumaKuruldu" => "Koruma kuruldu",
        "KorumaYukseldi" => "Koruma yükseldi",
        "KorumaTetiklendi" => "Koruma tetiklendi",
        "KismiKarAlma" => "Kısmi kâr alma",
        "GunSonuKapatma" => "Gün sonu",
        "EmirIptal" => "Emir iptal",
        "GunBasladi" => "Gün başladı",
        "ParaHareketi" => "Para hareketi",
        "YenidenBaslatildi" => "Yeniden başlatıldı",
        "DemoBasladi" => "Demo başladı",
        "DemoBitti" => "Demo bitti",
        "AlimDurduruldu" => "Alım durduruldu",
        "AlimAcildi" => "Alım açıldı",
        "KapatmaIstendi" => "Hepsini sat ve durdur",
        "StopYukseldi" => "İz süren stop",
        "HedefSatisi" => "Hedefte yarım satış",
        "GunHedefi" => "Günlük hedef",
        "GeceTasima" => "Gece taşıma",
        "HacimUyarisi" => "Olağandışı hacim",
        _ => tur,
    };

    /// <summary>Kırmızı (sınır/stop), turuncu (ret/iptal), yeşil (koruma/kâr) ya da nötr.</summary>
    public static string OlayRengi(string tur) => tur switch
    {
        "GunlukSinir" or "ToplamSinir" or "StopTetiklendi" => "hata",
        "AlimReddedildi" or "EmirIptal" => "uyari",
        "KorumaKuruldu" or "KorumaYukseldi" or "KorumaTetiklendi" or "KismiKarAlma" or "StopBasabasa" or "StopYukseldi" or "HedefSatisi" or "GunHedefi" or "GeceTasima" => "basari",
        _ => "notr",
    };
}
