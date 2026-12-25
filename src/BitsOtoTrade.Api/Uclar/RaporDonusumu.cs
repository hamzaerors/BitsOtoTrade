using BitsOtoTrade.Application.Rapor;
using BitsOtoTrade.Contracts;
using BitsOtoTrade.Domain.Islem;

namespace BitsOtoTrade.Api.Uclar;

/// <summary>Demo ve geriye dönük test yanıtlarının ortak dönüşümleri (T33).</summary>
internal static class RaporDonusumu
{
    public static PerformansYaniti Performans(PerformansOzeti p, IReadOnlyList<GunlukSonuc>? gunler) =>
        new(p.BaslangicTutari, p.SonTutar, p.ToplamGetiri, p.EnBuyukDusus, p.IslemSayisi, p.KazanmaOrani, p.KarFaktoru,
            p.OrtalamaKazanc, p.OrtalamaKayip, p.ToplamKomisyon, p.GunSayisi, gunler is { Count: > 0 } ? Karne(GunKarnesi.Hesapla(gunler)) : null);

    private static GunKarnesiYaniti Karne(GunKarnesi k) =>
        new(k.KarliGun, k.ZararliGun, k.IslemsizGun, k.KarliOran, k.BasabasOrani, k.OrtalamaKarliGun, k.OrtalamaZararliGun, k.EnIyiGun, k.EnKotuGun, k.EnUzunZararSerisi, k.T);

    /// <summary>İstekteki strateji seçimi; geçersizse açıklama. Klasik profilde modül uygulanmaz, seçim saklanmaz.</summary>
    public static (StratejiSecimi? Secim, string? Hata) Secim(string? ufuk, string? strateji, bool? bist, bool? gece, string? moduller)
    {
        if (StratejiSecimi.Coz(ufuk, strateji) is not { } s) return (null, "Analiz ufku gunici, haftalik ya da aylik; strateji gelismis ya da klasik olmalı.");
        ModulAyarlari? m = null;
        if (moduller is not null && s.Profil != StratejiProfili.Klasik && ModulKodu.Coz(moduller) is var (ayar, hata))
        {
            if (ayar is null) return (null, hata);
            m = ayar;
        }
        return (s with { BistFiltresi = bist ?? true, GeceTasima = gece ?? false, Moduller = m }, null);
    }
}
