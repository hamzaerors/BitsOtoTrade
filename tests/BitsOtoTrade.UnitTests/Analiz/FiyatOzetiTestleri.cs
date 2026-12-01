using BitsOtoTrade.Application.Analiz;
using BitsOtoTrade.Domain.Piyasa;

namespace BitsOtoTrade.UnitTests.Analiz;

public sealed class FiyatOzetiTestleri
{
    private static Mum M(DateTimeOffset t, decimal kapanis) => new(new Sembol("THYAO"), ZamanDilimi.BesDakika, t, kapanis, kapanis, kapanis, kapanis, 10);

    [Fact]
    public void Degisim_onceki_istanbul_gununun_son_kapanisina_gore()
    {
        // 27.11 Cuma 17:55 TSİ kapanış 200; 30.11 Pazartesi 10:00 ve 10:05 TSİ.
        var mumlar = new[]
        {
            M(new DateTimeOffset(2026, 11, 27, 14, 50, 0, TimeSpan.Zero), 199m),
            M(new DateTimeOffset(2026, 11, 27, 14, 55, 0, TimeSpan.Zero), 200m),
            M(new DateTimeOffset(2026, 11, 30, 7, 0, 0, TimeSpan.Zero), 204m),
            M(new DateTimeOffset(2026, 11, 30, 7, 5, 0, TimeSpan.Zero), 205m),
        };
        Assert.Equal((205m, 0.025m), FiyatOzeti.Hesapla(mumlar));
    }

    [Fact]
    public void Gece_yarisi_utc_degil_istanbul_gunu_esas()
    {
        // 21:30 UTC = 00:30 TSİ ertesi gün: aynı UTC gününde olsa da önceki gün sayılır.
        var mumlar = new[] { M(new DateTimeOffset(2026, 11, 30, 20, 55, 0, TimeSpan.Zero), 100m), M(new DateTimeOffset(2026, 11, 30, 21, 30, 0, TimeSpan.Zero), 90m) };
        Assert.Equal((90m, -0.1m), FiyatOzeti.Hesapla(mumlar));
    }

    [Fact]
    public void Onceki_gun_yoksa_degisim_bos_veri_yoksa_hepsi_bos()
    {
        Assert.Equal((101m, (decimal?)null), FiyatOzeti.Hesapla([M(new DateTimeOffset(2026, 11, 30, 7, 0, 0, TimeSpan.Zero), 100m), M(new DateTimeOffset(2026, 11, 30, 7, 5, 0, TimeSpan.Zero), 101m)]));
        Assert.Equal(((decimal?)null, (decimal?)null), FiyatOzeti.Hesapla([]));
    }
}
