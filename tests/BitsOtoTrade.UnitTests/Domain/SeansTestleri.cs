using BitsOtoTrade.Adapters.Simulation.Zaman;
using BitsOtoTrade.Domain.Seans;

namespace BitsOtoTrade.UnitTests.Domain;

public sealed class SeansTestleri
{
    // 2026-11-30 Pazartesi. Tatil ve yarım gün örnekleri testin kendi verisi; gerçek takvim BIST duyurusundan girilir.
    private static readonly DateOnly Pazartesi = new(2026, 11, 30);
    private static readonly DateOnly OrnekTatil = new(2026, 12, 1);
    private static readonly DateOnly OrnekYarimGun = new(2026, 12, 2);

    private static SeansTakvimi Takvim() => new([OrnekTatil], [OrnekYarimGun]);

    [Fact]
    public void Tam_gun_saatleri()
    {
        var s = Takvim().Saatler(Pazartesi)!;
        Assert.Equal(SeansGunuTuru.TamGun, s.Tur);
        Assert.Equal(new TimeOnly(9, 40), s.AcilisEmirToplama);
        Assert.Equal(new TimeOnly(9, 55), s.AcilisFiyatBelirleme);
        Assert.Equal(new TimeOnly(10, 0), s.SurekliIslemBaslangic);
        Assert.Equal(new TimeOnly(18, 0), s.SurekliIslemBitis);
        Assert.Equal(new TimeOnly(18, 5), s.KapanisFiyatBelirleme);
        Assert.Equal(new TimeOnly(18, 10), s.KapanisBitis);
        Assert.Equal(new TimeOnly(10, 15), s.IlkOtomatikAlim);
        Assert.Equal(new TimeOnly(17, 30), s.SonOtomatikAlim);
        Assert.Equal(new TimeOnly(17, 45), s.PozisyonKapatma);
    }

    [Fact]
    public void Yarim_gun_saatleri()
    {
        var s = Takvim().Saatler(OrnekYarimGun)!;
        Assert.Equal(SeansGunuTuru.YarimGun, s.Tur);
        Assert.Equal(new TimeOnly(12, 30), s.SurekliIslemBitis);
        Assert.Equal(new TimeOnly(12, 35), s.KapanisFiyatBelirleme);
        Assert.Equal(new TimeOnly(12, 40), s.KapanisBitis);
        Assert.Equal(new TimeOnly(12, 0), s.SonOtomatikAlim);
        Assert.Equal(new TimeOnly(12, 15), s.PozisyonKapatma);
    }

    [Fact]
    public void Hafta_sonu_ve_tatil_islem_gunu_degil()
    {
        var takvim = Takvim();
        Assert.Equal(SeansGunuTuru.Tatil, takvim.GunTuru(new DateOnly(2026, 11, 28))); // cumartesi
        Assert.Equal(SeansGunuTuru.Tatil, takvim.GunTuru(new DateOnly(2026, 11, 29))); // pazar
        Assert.Equal(SeansGunuTuru.Tatil, takvim.GunTuru(OrnekTatil));
        Assert.Null(takvim.Saatler(OrnekTatil));
    }

    [Fact]
    public void Sonraki_islem_gunu_tatili_atlar()
    {
        var takvim = Takvim();
        Assert.Equal(OrnekYarimGun, takvim.SonrakiIslemGunu(Pazartesi));
        Assert.Equal(Pazartesi, takvim.SonrakiIslemGunu(new DateOnly(2026, 11, 27))); // cuma → pazartesi
    }

    [Fact]
    public void Ayni_gun_hem_tatil_hem_yarim_gun_olamaz() =>
        Assert.Throws<ArgumentException>(() => new SeansTakvimi([OrnekTatil], [OrnekTatil]));

    [Theory]
    [InlineData(9, 59, false, false, false)]
    [InlineData(10, 0, true, false, false)]
    [InlineData(10, 14, true, false, false)]
    [InlineData(10, 15, true, true, false)]
    [InlineData(17, 29, true, true, false)]
    [InlineData(17, 30, true, false, false)]
    [InlineData(17, 45, true, false, true)]
    [InlineData(18, 0, false, false, true)]
    public void Tam_gun_saat_pencereleri(int saat, int dakika, bool surekli, bool alim, bool kapatma)
    {
        var s = Takvim().Saatler(Pazartesi)!;
        var t = new TimeOnly(saat, dakika);
        Assert.Equal(surekli, s.SurekliIslemde(t));
        Assert.Equal(alim, s.YeniAlimSerbest(t));
        Assert.Equal(kapatma, s.KapatmaZamani(t));
    }

    [Fact]
    public void Istanbul_saati_utc_cevirisi()
    {
        var utc = IstanbulSaati.Utc(Pazartesi, new TimeOnly(10, 0));
        Assert.Equal(new DateTimeOffset(2026, 11, 30, 7, 0, 0, TimeSpan.Zero), utc);
        Assert.Equal((Pazartesi, new TimeOnly(10, 0)), IstanbulSaati.TarihVeSaat(utc));
    }

    [Fact]
    public void Sanal_saat_ilerler_ama_geri_gitmez()
    {
        var saat = new SanalSaat(IstanbulSaati.Utc(Pazartesi, new TimeOnly(9, 55)));
        saat.Ilerlet(TimeSpan.FromMinutes(5));
        Assert.Equal(IstanbulSaati.Utc(Pazartesi, new TimeOnly(10, 0)), saat.SimdiUtc);
        Assert.Throws<ArgumentOutOfRangeException>(() => saat.Ilerlet(TimeSpan.FromMinutes(-1)));
        Assert.Throws<ArgumentOutOfRangeException>(() => saat.Ayarla(saat.SimdiUtc.AddSeconds(-1)));
    }
}
