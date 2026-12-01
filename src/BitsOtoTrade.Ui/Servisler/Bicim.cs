using System.Globalization;

namespace BitsOtoTrade.Ui.Servisler;

/// <summary>Ekran metinleri: Türkçe sayı ve İstanbul saati.</summary>
public static class Bicim
{
    public static readonly CultureInfo Tr = CultureInfo.GetCultureInfo("tr-TR");
    private static readonly TimeZoneInfo Istanbul = TimeZoneInfo.TryFindSystemTimeZoneById("Europe/Istanbul", out var z) ? z
        : TimeZoneInfo.CreateCustomTimeZone("TRT", TimeSpan.FromHours(3), "İstanbul", "İstanbul");

    public static string Fiyat(decimal? d) => d?.ToString("N2", Tr) ?? "—";
    public static string Puan(decimal d) => d.ToString("0.#", Tr);
    public static string Yuzde(decimal? d) => d is null ? "—" : (d.Value * 100).ToString("0.##", Tr) + "%";
    public static string Saat(DateTimeOffset t) => TimeZoneInfo.ConvertTime(t, Istanbul).ToString("dd.MM HH:mm", Tr);
    /// <summary>Formasyon türü kodunun (API sözleşmesi) ekrandaki Türkçe adı; bilinmeyen kod olduğu gibi gösterilir.</summary>
    public static string Formasyon(string kod) => kod switch
    {
        "Cekic" => "Çekiç", "YutanBoga" => "Yutan boğa", "YutanAyi" => "Yutan ayı", "SabahYildizi" => "Sabah yıldızı",
        "AksamYildizi" => "Akşam yıldızı", "IkiliDip" => "İkili dip", "IkiliTepe" => "İkili tepe", "DirencKirilimi" => "Direnç kırılımı",
        "TersOmuzBasOmuz" => "Ters OBO", "BogaBayragi" => "Boğa bayrağı", "YukselenUcgenKirilimi" => "Yükselen üçgen", _ => kod,
    };
    public static string Dilim(string d) => d switch { "5dk" => "5 dk", "1s" => "1 saat", "1g" => "Günlük", _ => d };
    public static string Yon(string y) => y == "al" ? "AL" : "SAT";
    /// <summary>Renk körlüğüne karşı yön yalnız renkle değil simgeyle de gösterilir (yukarı ok AL, aşağı ok SAT).</summary>
    public static string YonSimgesi(string y) => y == "al" ? MudBlazor.Icons.Material.Filled.TrendingUp : MudBlazor.Icons.Material.Filled.TrendingDown;
    /// <summary>İşaretli yüzde: +1,25% / -0,4%.</summary>
    public static string Degisim(decimal? d) => d is null ? "—" : (d.Value > 0 ? "+" : "") + Yuzde(d);
}
