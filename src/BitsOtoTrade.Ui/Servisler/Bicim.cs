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
    public static string Dilim(string d) => d switch { "5dk" => "5 dk", "1s" => "1 saat", "1g" => "Günlük", _ => d };
    public static string Yon(string y) => y == "al" ? "AL" : "SAT";
}
