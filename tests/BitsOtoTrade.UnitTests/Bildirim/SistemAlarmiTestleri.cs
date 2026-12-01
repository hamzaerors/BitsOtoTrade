using BitsOtoTrade.Adapters.Simulation.Zaman;
using BitsOtoTrade.Application.Analiz;
using BitsOtoTrade.Application.Bildirim;
using BitsOtoTrade.Domain.Seans;
using BitsOtoTrade.UnitTests.Veri;
using static BitsOtoTrade.UnitTests.Bildirim.BildirimServisiTestleri;

namespace BitsOtoTrade.UnitTests.Bildirim;

/// <summary>PRJ-0004 T13: seans içinde analiz gecikmesi alarmı, tekrar engeli, düzeldi mesajı.</summary>
public sealed class SistemAlarmiTestleri
{
    // 1 Aralık 2026 Salı; sürekli işlem 10:00 TSİ = 07:00 UTC.
    private static readonly DateTimeOffset SeansBasi = new(2026, 12, 1, 7, 0, 0, TimeSpan.Zero);
    private static readonly SeansTakvimi Takvim = new([], []);
    private static readonly Guid Sahip = Guid.NewGuid(), Kullanici = Guid.NewGuid();

    private static ServisDurumu Durum(DateTimeOffset? sonMum) => new(AnalizDongusu.ServisAdi, sonMum, SeansBasi, "çalışıyor");

    private static (SistemAlarmServisi Alarm, SanalSaat Saat, BellekServisDurumu Servis, SahteKanal EPosta, SahteDepo Depo) Kur()
    {
        var saat = new SanalSaat(SeansBasi.AddMinutes(5));
        var servis = new BellekServisDurumu();
        servis.Kayitlar[AnalizDongusu.ServisAdi] = Durum(SeansBasi.AddHours(-15));          // dünkü son mum
        var depo = new SahteDepo();
        depo.Sahipler.Add(Sahip);
        depo.Hedefler[Sahip] = [new(Sahip, Kanal.EPosta, "sahip@ornek.invalid")];
        depo.Hedefler[Kullanici] = [new(Kullanici, Kanal.EPosta, "kullanici@ornek.invalid")];
        var eposta = new SahteKanal(Kanal.EPosta);
        return (new SistemAlarmServisi(servis, depo, [eposta], Takvim, saat), saat, servis, eposta, depo);
    }

    [Fact]
    public async Task Gecikme_bir_kez_bildirilir_saatte_bir_hatirlatilir_duzelince_haber_verilir()
    {
        var (alarm, saat, servis, eposta, _) = Kur();
        Assert.Equal(0, await alarm.DenetleAsync(default));                 // 10:05: seans yeni açıldı, dünkü mum gecikme sayılmaz
        saat.Ilerlet(TimeSpan.FromMinutes(6));                              // 10:11
        Assert.Equal(1, await alarm.DenetleAsync(default));
        Assert.StartsWith("ALARM: analiz 11 dk gecikmede", eposta.Gonderilen[^1].Mesaj.Baslik);
        Assert.Equal("sahip@ornek.invalid", eposta.Gonderilen[^1].Hedef.Adres);   // yalnız sistem sahibine
        Assert.Contains("veri bağlantısını ve Worker'ı kontrol edin", eposta.Gonderilen[^1].Mesaj.Govde);

        saat.Ilerlet(TimeSpan.FromMinutes(30));                             // tekrar engeli
        Assert.Equal(0, await alarm.DenetleAsync(default));
        saat.Ilerlet(TimeSpan.FromMinutes(31));                             // 61 dk sonra hatırlatma
        Assert.Equal(1, await alarm.DenetleAsync(default));
        Assert.StartsWith("Sürüyor:", eposta.Gonderilen[^1].Mesaj.Baslik);

        servis.Kayitlar[AnalizDongusu.ServisAdi] = Durum(saat.SimdiUtc.AddMinutes(-6));    // son mum yeniden güncel
        Assert.Equal(1, await alarm.DenetleAsync(default));
        Assert.Equal("Düzeldi: analiz yeniden güncel", eposta.Gonderilen[^1].Mesaj.Baslik);
        Assert.False(alarm.AlarmAcik);
        Assert.Equal(0, await alarm.DenetleAsync(default));
        Assert.Equal(3, eposta.Gonderilen.Count);
    }

    [Fact]
    public async Task Seans_kapaninca_alarm_sessizce_kapanir_seans_disinda_alarm_yok()
    {
        var (alarm, saat, _, eposta, _) = Kur();
        saat.Ilerlet(TimeSpan.FromMinutes(20));
        await alarm.DenetleAsync(default);
        Assert.True(alarm.AlarmAcik);
        saat.Ilerlet(TimeSpan.FromHours(9));                                // 19:25 TSİ: seans dışı
        Assert.Equal(0, await alarm.DenetleAsync(default));
        Assert.False(alarm.AlarmAcik);
        Assert.Single(eposta.Gonderilen);                                   // "düzeldi" gönderilmez
        saat.Ilerlet(TimeSpan.FromDays(4));                                 // Cumartesi
        Assert.Equal(0, await alarm.DenetleAsync(default));
    }

    [Fact]
    public async Task Kanali_olmayan_sahipte_gonderim_yok_alarm_yine_acik_kalir()
    {
        var (alarm, saat, _, eposta, depo) = Kur();
        depo.Hedefler[Sahip] = [];
        saat.Ilerlet(TimeSpan.FromMinutes(20));
        Assert.Equal(0, await alarm.DenetleAsync(default));
        Assert.True(alarm.AlarmAcik);                                       // tekrar engeli yine işler (log'a yazılır)
        Assert.Empty(eposta.Gonderilen);
    }

    [Fact]
    public async Task Kanal_hatasi_digerlerini_engellemez()
    {
        var (_, saat, servis, _, depo) = Kur();
        var ikinci = Guid.NewGuid();
        depo.Sahipler.Insert(0, ikinci);
        depo.Hedefler[ikinci] = [new(ikinci, Kanal.EPosta, "bozuk@ornek.invalid")];
        var eposta = new SahteKanal(Kanal.EPosta, h => h.Adres.StartsWith("bozuk", StringComparison.Ordinal) ? throw new TimeoutException() : new GonderimSonucu(GonderimDurumu.Gonderildi));
        var alarm = new SistemAlarmServisi(servis, depo, [eposta], Takvim, saat);
        saat.Ilerlet(TimeSpan.FromMinutes(20));
        Assert.Equal(1, await alarm.DenetleAsync(default));
    }

    [Theory]
    [InlineData(4, null, false)]        // 10:04, son mum dün: seans başından 4 dk
    [InlineData(11, null, true)]
    [InlineData(30, 22, false)]         // 10:30, son mum 10:22 (kapanış 10:27)
    [InlineData(40, 22, true)]          // 13 dk
    public void Gecikme_seans_basindan_ya_da_son_mum_kapanisindan_olculur(int dakika, int? sonMumDakika, bool beklenen)
    {
        var sonMum = sonMumDakika is { } d ? SeansBasi.AddMinutes(d) : SeansBasi.AddHours(-15);
        Assert.Equal(beklenen, AnalizGecikmesi.GecikmedeMi(Durum(sonMum), Takvim, SeansBasi.AddMinutes(dakika)));
    }
}
