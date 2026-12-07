using System.Globalization;
using BitsOtoTrade.Domain.Piyasa;
using BitsOtoTrade.Domain.Seans;

namespace BitsOtoTrade.Adapters.Simulation.Veri;

/// <summary>Mumları <see cref="CsvIceAktarici"/>'nın okuduğu biçimde yazar (';' ayırıcı, Türkçe ondalık, İstanbul saati).</summary>
public static class CsvDisaAktarici
{
    private static readonly CultureInfo Tr = CultureInfo.GetCultureInfo("tr-TR");

    public static void Yaz(TextWriter yazici, IEnumerable<Mum> mumlar)
    {
        yazici.WriteLine("sembol;dilim;baslangic;acilis;yuksek;dusuk;kapanis;hacim;duzeltilmis");
        foreach (var m in mumlar.OrderBy(m => m.Sembol.Kod).ThenBy(m => m.Dilim).ThenBy(m => m.Baslangic))
        {
            var yerel = IstanbulSaati.YereleCevir(m.Baslangic);
            var (dilim, zaman) = m.Dilim switch
            {
                ZamanDilimi.BesDakika => ("5dk", yerel.ToString("yyyy-MM-dd HH:mm", CultureInfo.InvariantCulture)),
                ZamanDilimi.BirSaat => ("1s", yerel.ToString("yyyy-MM-dd HH:mm", CultureInfo.InvariantCulture)),
                _ => ("1g", yerel.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture)),
            };
            // Binlik ayırıcı yok: "1.234,5" değil "1234,5".
            string F(decimal d) => d.ToString("0.######", Tr);
            yazici.WriteLine(string.Join(';', m.Sembol.Kod, dilim, zaman, F(m.Acilis), F(m.EnYuksek), F(m.EnDusuk), F(m.Kapanis),
                m.Hacim.ToString(CultureInfo.InvariantCulture), m.Duzeltilmis ? "evet" : "hayır"));
        }
    }
}
