using BitsOtoTrade.Domain.Seans;

namespace BitsOtoTrade.Domain.Piyasa;

/// <summary>
/// Pay bazında devre kesicinin mumlardan tahmini (PRJ-0004 T30). Yalnız sıra durumunu vermeyen kaynaklarda (Yahoo, CSV) kullanılır;
/// aracı kurum verisi gelince gerçek sıra durumu geçerlidir. Referans, günün ilk işlem fiyatıdır; her durmadan sonra işlemin yeniden
/// başladığı ilk fiyattır (tek fiyat). Mum içinde tetiklenme anı bilinmez: durma, mumun başından en erken bitiş kadar sürer sayılır.
/// Durma sürüyorsa kaynak o aralıkta zaten mum vermez.
/// </summary>
public static class DevreKesiciTahmini
{
    /// <param name="gununMumlari">Payın o günkü 5 dakikalık mumları, zamana göre artan; sonuncusu karar mumu.</param>
    /// <returns>Karar mumunun açılışındaki (bekleyen emirler dolar mı) ve kapanışındaki (yeni alım olur mu) sıra durumu.</returns>
    public static (SiraDurumu Acilista, SiraDurumu Kapanista) Hesapla(IReadOnlyList<Mum> gununMumlari, SeansSaatleri seans, Pazar pazar)
    {
        if (gununMumlari.Count == 0 || PazarKurallari.DevreKesiciOrani(pazar) is not { } oran)
            return (SiraDurumu.SurekliIslem, SiraDurumu.SurekliIslem);

        var yukariVar = seans.Tarih >= PazarKurallari.YukariDevreKesiciBaslangici;
        // Bu saatten sonra tetiklenirse emir toplama kapanış seansına kadar uzar: o gün sürekli işlem bir daha açılmaz.
        var gunSonuEsigi = IstanbulSaati.Utc(seans.Tarih, seans.SurekliIslemBitis) - PazarKurallari.DevreKesiciEmirToplama;
        var referans = gununMumlari[0].Acilis;
        DateTimeOffset? durusSonu = null;
        bool acilista = false, kapanista = false;
        foreach (var m in gununMumlari)
        {
            acilista = durusSonu is { } s && m.Baslangic < s;
            if (!acilista)
            {
                if (durusSonu is not null) referans = m.Acilis;
                var tetiklendi = m.EnDusuk <= referans * (1 - oran) || (yukariVar && m.EnYuksek >= referans * (1 + oran));
                durusSonu = !tetiklendi ? null
                    : m.Baslangic >= gunSonuEsigi ? DateTimeOffset.MaxValue
                    : m.Baslangic + PazarKurallari.DevreKesiciEmirToplama;
            }
            kapanista = durusSonu is { } t && m.Baslangic.AddMinutes(5) < t;
        }
        return (Durum(acilista), Durum(kapanista));
    }

    private static SiraDurumu Durum(bool durdu) => durdu ? SiraDurumu.DevreKesici : SiraDurumu.SurekliIslem;
}
