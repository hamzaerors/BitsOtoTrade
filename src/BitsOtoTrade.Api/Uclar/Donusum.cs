using System.Text.Json;
using BitsOtoTrade.Analysis.Formasyonlar;
using BitsOtoTrade.Analysis.Uyarilar;
using BitsOtoTrade.Contracts;
using BitsOtoTrade.Domain.Piyasa;
using BitsOtoTrade.Infrastructure.Veri.Kayitlar;

namespace BitsOtoTrade.Api.Uclar;

/// <summary>Kayıt ve domain tiplerinden API sözleşmelerine dönüşüm. Sözleşmede enum yerine sabit metin kullanılır (mobil sürüm uyumu).</summary>
internal static class Donusum
{
    public static string Dilim(ZamanDilimi d) => d switch { ZamanDilimi.BesDakika => "5dk", ZamanDilimi.BirSaat => "1s", _ => "1g" };

    public static ZamanDilimi? Dilim(string? metin) => metin switch
    {
        "5dk" or null => ZamanDilimi.BesDakika,
        "1s" => ZamanDilimi.BirSaat,
        "1g" => ZamanDilimi.BirGun,
        _ => null,
    };

    public static string Yon(short y) => (Yon)y == Analysis.Formasyonlar.Yon.Al ? "al" : "sat";

    public static UyariYaniti Uyari(UyariKaydi u) => new(
        u.Id, u.Sembol, Dilim((ZamanDilimi)u.Dilim), Yon(u.Yon), u.MumBaslangici, u.GecerlilikBitisi, u.Puan,
        (UyariGucu)u.Guc == UyariGucu.Guclu ? "guclu" : "orta",
        JsonSerializer.Deserialize<List<UyariBileseni>>(u.Bilesenler)!.Select(b => new UyariBileseniYaniti(b.Ad, b.Puan, b.EnCok, b.Aciklama, b.VeriYetersiz)).ToList(),
        JsonSerializer.Deserialize<List<string>>(u.Tetikler)!, u.Giris, u.Stop, u.IlkHedef, u.Gecikmis);

    public static MumYaniti Mum(Mum m) => new(m.Baslangic, m.Acilis, m.EnYuksek, m.EnDusuk, m.Kapanis, m.Hacim, m.Duzeltilmis);

    public static FormasyonYaniti Formasyon(FormasyonKaydi f)
    {
        var tur = (FormasyonTuru)f.Tur;
        var noktalar = JsonSerializer.Deserialize<List<CizimNoktasiYaniti>>(f.Noktalar) ?? [];
        return new(tur.ToString(), tur.Yon() == Analysis.Formasyonlar.Yon.Al ? "al" : "sat", f.Tamamlanma, f.Guven, noktalar, f.Hedef, f.Gecersizlik);
    }

    public static HesapYaniti Hesap(HesapKaydi h) => new(h.Id, h.Ad, h.Tur == HesapTuru.Demo ? "demo" : "gercek", h.YatirimTutari, h.Olusturma);
}
