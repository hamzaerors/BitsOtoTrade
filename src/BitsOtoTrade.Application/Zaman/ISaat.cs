namespace BitsOtoTrade.Application.Zaman;

/// <summary>
/// Şimdiki zaman. Domain ve Application kodu DateTime.Now/UtcNow kullanmaz (development-rules);
/// testlerde sanal saat verilir, böylece bir işlem günü saniyeler içinde oynatılır (N-11).
/// </summary>
public interface ISaat
{
    DateTimeOffset SimdiUtc { get; }
}
