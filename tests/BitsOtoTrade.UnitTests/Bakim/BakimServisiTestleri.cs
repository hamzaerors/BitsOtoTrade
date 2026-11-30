using BitsOtoTrade.Adapters.Simulation.Zaman;
using BitsOtoTrade.Application.Bakim;
using BitsOtoTrade.Domain.Seans;
using BitsOtoTrade.UnitTests.Veri;

namespace BitsOtoTrade.UnitTests.Bakim;

public sealed class BakimServisiTestleri
{
    private sealed class SayanDepo : IBakimDeposu
    {
        public List<DateTimeOffset> Cagrilar { get; } = [];
        public Task<long> EskiBesDakikalikMumlariSilAsync(DateTimeOffset oncesi, CancellationToken iptal)
        {
            Cagrilar.Add(oncesi);
            return Task.FromResult(7L);
        }
    }

    private static DateTimeOffset An(int gun, int saat, int dakika) => IstanbulSaati.Utc(new DateOnly(2026, 12, gun), new TimeOnly(saat, dakika));

    [Fact]
    public async Task Gunde_bir_kez_ayar_saatinden_sonra_calisir_24_ay_oncesini_siler()
    {
        var depo = new SayanDepo();
        var durum = new BellekServisDurumu();
        var saat = new SanalSaat(An(1, 2, 0));
        var b = new BakimServisi(depo, durum, saat);
        Assert.False(await b.GerekirseCalistirAsync(default));   // 02:30'dan önce
        saat.Ayarla(An(1, 2, 30));
        Assert.True(await b.GerekirseCalistirAsync(default));
        Assert.Equal(An(1, 2, 30).AddMonths(-24), Assert.Single(depo.Cagrilar));
        saat.Ayarla(An(1, 23, 0));
        Assert.False(await b.GerekirseCalistirAsync(default));   // aynı gün ikinci kez yok
        saat.Ayarla(An(2, 2, 40));
        Assert.True(await b.GerekirseCalistirAsync(default));
        Assert.Equal(2, depo.Cagrilar.Count);
        Assert.Contains("7 eski", durum.Kayitlar[BakimServisi.ServisAdi].Durum);
    }

    [Fact]
    public async Task Yeniden_baslatmada_ayni_gun_tekrar_calismaz()
    {
        var depo = new SayanDepo();
        var durum = new BellekServisDurumu();
        var saat = new SanalSaat(An(3, 3, 0));
        Assert.True(await new BakimServisi(depo, durum, saat).GerekirseCalistirAsync(default));
        saat.Ayarla(An(3, 9, 0));
        Assert.False(await new BakimServisi(depo, durum, saat).GerekirseCalistirAsync(default)); // yeni süreç, kayıttan bilir
        Assert.Single(depo.Cagrilar);
    }
}
