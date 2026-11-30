namespace BitsOtoTrade.Analysis.Uyarilar;

/// <summary>Uyarı üretim kuralının ayarları (analiz dokümanı, "Uyarı üretim kuralı"). Hepsi ayardır; varsayılanlar onaylı değerlerdir.</summary>
public sealed record UyariAyarlari
{
    public decimal Esik { get; init; } = 60m;
    public decimal GucluEsigi { get; init; } = 75m;
    public decimal TetikAgirligi { get; init; } = 30m;
    public decimal TrendAgirligi { get; init; } = 20m;
    public decimal RsiAgirligi { get; init; } = 15m;
    public decimal MacdHistogramAgirligi { get; init; } = 10m;
    public decimal HacimAgirligi { get; init; } = 15m;
    public decimal UstDilimAgirligi { get; init; } = 10m;
    public decimal HacimKati { get; init; } = 1.5m;
    public decimal FormasyonGuvenEsigi { get; init; } = 0.50m;
    public decimal RsiAsiriAlim { get; init; } = 70m;
    public decimal RsiAsiriSatim { get; init; } = 30m;
    public decimal StopAtrKati { get; init; } = 1.5m;
    public decimal StopEnAz { get; init; } = 0.01m;
    public decimal StopEnCok { get; init; } = 0.03m;
    public decimal HedefRiskKati { get; init; } = 2m;

    public static UyariAyarlari Varsayilan { get; } = new();
}
