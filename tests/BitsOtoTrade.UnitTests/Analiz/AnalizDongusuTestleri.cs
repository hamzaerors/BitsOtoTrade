using System.Diagnostics;
using BitsOtoTrade.Adapters.Simulation.Veri;
using BitsOtoTrade.Adapters.Simulation.Zaman;
using BitsOtoTrade.Application.Analiz;
using BitsOtoTrade.Application.Mumlar;
using BitsOtoTrade.Application.Veri;
using BitsOtoTrade.Domain.Piyasa;
using BitsOtoTrade.Domain.Seans;
using BitsOtoTrade.UnitTests.Veri;

namespace BitsOtoTrade.UnitTests.Analiz;

/// <summary>Sanal saatle bir işlem günü (N-11): geçmiş yüklenir, gün mum mum oynatılır, gün kapatılır.</summary>
public sealed class AnalizDongusuTestleri
{
    private static readonly Sembol[] Paylar = [new("THYAO"), new("GARAN")];
    private static readonly DateOnly Pazartesi = new(2026, 11, 30);
    private static SeansTakvimi Takvim() => new([], []);

    private sealed class Ortam
    {
        public SanalSaat Saat { get; } = new(IstanbulSaati.Utc(Pazartesi, new TimeOnly(9, 0)));
        public BellekMumDeposu Mumlar { get; } = new();
        public BellekFormasyonDeposu Formasyonlar { get; } = new();
        public BellekUyariDeposu Uyarilar { get; } = new();
        public BellekServisDurumu Servis { get; } = new();
        public YapayPiyasaVerisi Veri { get; }

        public Ortam() => Veri = new YapayPiyasaVerisi(Takvim(), Saat);

        public AnalizDongusu YeniDongu() => new(Mumlar, Formasyonlar, Uyarilar, Servis, Takvim(), Saat);

        public async Task GecmisiYukleAsync()
        {
            var y = new GecmisYukleyici(Veri, Mumlar, Takvim(), Saat);
            foreach (var p in Paylar) await y.YukleAsync(p, default);
        }

        /// <summary>Günün 5 dakikalık mumları (sanal saat gün sonuna ilerletilmeden; yapay veri kapanmamış mumu vermez).</summary>
        public async Task<List<Mum>> GununMumlariAsync()
        {
            var gunSonu = new YapayPiyasaVerisi(Takvim(), new SanalSaat(IstanbulSaati.Utc(Pazartesi, new TimeOnly(19, 0))));
            var liste = new List<Mum>();
            foreach (var p in Paylar)
                liste.AddRange(await gunSonu.GecmisMumlarAsync(p, ZamanDilimi.BesDakika, IstanbulSaati.Utc(Pazartesi, TimeOnly.MinValue), IstanbulSaati.Utc(Pazartesi, new TimeOnly(19, 0)), default));
            return [.. liste.OrderBy(m => m.Baslangic).ThenBy(m => m.Sembol.Kod)];
        }

        public async Task OynatAsync(AnalizDongusu dongu, IEnumerable<Mum> mumlar)
        {
            foreach (var m in mumlar)
            {
                if (m.Baslangic.AddMinutes(5) > Saat.SimdiUtc) Saat.Ayarla(m.Baslangic.AddMinutes(5));
                await dongu.IsleAsync(m, default);
            }
        }
    }

    [Fact]
    public async Task Tam_gun_saniyeler_icinde_oynatilir_ve_tum_dilimler_uretilir()
    {
        var o = new Ortam();
        await o.GecmisiYukleAsync();
        var dongu = o.YeniDongu();
        await dongu.BaslatAsync(Paylar, default);
        var gun = await o.GununMumlariAsync();

        var sure = Stopwatch.StartNew();
        await o.OynatAsync(dongu, gun);
        o.Saat.Ayarla(IstanbulSaati.Utc(Pazartesi, new TimeOnly(18, 15)));
        await dongu.GunuKapatAsync(Pazartesi, Paylar, default);
        sure.Stop();

        var bas = IstanbulSaati.Utc(Pazartesi, TimeOnly.MinValue);
        var son = IstanbulSaati.Utc(Pazartesi.AddDays(1), TimeOnly.MinValue);
        foreach (var p in Paylar)
        {
            Assert.Equal(96, (await o.Mumlar.OkuAsync(p, ZamanDilimi.BesDakika, bas, son, default)).Count);
            Assert.Equal(8, (await o.Mumlar.OkuAsync(p, ZamanDilimi.BirSaat, bas, son, default)).Count);
            Assert.Single(await o.Mumlar.OkuAsync(p, ZamanDilimi.BirGun, bas, son, default));
        }
        Assert.Equal(IstanbulSaati.Utc(Pazartesi, new TimeOnly(17, 55)), o.Servis.Kayitlar[AnalizDongusu.ServisAdi].SonMum);
        Assert.True(sure.Elapsed < TimeSpan.FromSeconds(60), $"bir gün {sure.Elapsed.TotalSeconds:0.0} sn sürdü");

        // Tekrar engeli: aynı pay, dilim ve yönde iki uyarı arası bekleme süresinden kısa değil.
        foreach (var grup in o.Uyarilar.Kayitlar.GroupBy(k => (k.Uyari.Sembol, k.Uyari.Dilim, k.Uyari.Yon)))
        {
            var zamanlar = grup.Select(k => k.Uyari.MumBaslangici).OrderBy(z => z).ToList();
            for (var n = 1; n < zamanlar.Count; n++)
                Assert.True(zamanlar[n] - zamanlar[n - 1] >= Analysis.Uyarilar.UyariBekleme.Sure(grup.Key.Dilim));
        }
        Assert.All(o.Uyarilar.Kayitlar, k => Assert.False(k.Gecikmis));
        Assert.NotEmpty(o.Uyarilar.Kayitlar);     // tohumlu yapay seri: tekrar engeli testi boşa geçmesin
    }

    [Fact]
    public async Task Yeniden_baslatmada_kaldigi_yerden_devam_eder()
    {
        var kesintisiz = new Ortam();
        await kesintisiz.GecmisiYukleAsync();
        var gun = await kesintisiz.GununMumlariAsync();
        var d0 = kesintisiz.YeniDongu();
        await d0.BaslatAsync(Paylar, default);
        await kesintisiz.OynatAsync(d0, gun);

        var kesintili = new Ortam();
        await kesintili.GecmisiYukleAsync();
        var d1 = kesintili.YeniDongu();
        await d1.BaslatAsync(Paylar, default);
        var yarim = gun.Count / 2 + 7;                       // bir saatin ortasında kesilir
        await kesintili.OynatAsync(d1, gun.Take(yarim));
        var d2 = kesintili.YeniDongu();                      // süreç yeniden başladı: bellekteki durum yok
        await d2.BaslatAsync(Paylar, default);
        await kesintili.OynatAsync(d2, gun.Skip(yarim - 2)); // akış son iki mumu yeniden gönderir

        var bas = IstanbulSaati.Utc(Pazartesi, TimeOnly.MinValue);
        var son = IstanbulSaati.Utc(Pazartesi.AddDays(1), TimeOnly.MinValue);
        foreach (var p in Paylar)
            Assert.Equal(await kesintisiz.Mumlar.OkuAsync(p, ZamanDilimi.BirSaat, bas, son, default),
                         await kesintili.Mumlar.OkuAsync(p, ZamanDilimi.BirSaat, bas, son, default));
        Assert.Equal(
            kesintisiz.Uyarilar.Kayitlar.Select(k => (k.Uyari.Sembol, k.Uyari.Dilim, k.Uyari.Yon, k.Uyari.MumBaslangici)).ToHashSet(),
            kesintili.Uyarilar.Kayitlar.Select(k => (k.Uyari.Sembol, k.Uyari.Dilim, k.Uyari.Yon, k.Uyari.MumBaslangici)).ToHashSet());
    }

    [Fact]
    public async Task Gecikmis_mum_kaydedilir_ve_gecikmis_isaretlenir_tekrar_yok_sayilir()
    {
        var o = new Ortam();
        await o.GecmisiYukleAsync();
        var dongu = o.YeniDongu();
        await dongu.BaslatAsync(Paylar, default);
        var thyao = (await o.GununMumlariAsync()).Where(m => m.Sembol == Paylar[0]).ToList();

        await o.OynatAsync(dongu, [thyao[0], thyao[2]]);
        var gec = await dongu.IsleAsync(thyao[1], default);
        Assert.Equal(MumKabulDurumu.Gecikmis, gec.Durum);
        Assert.True(gec.Gecikmis);
        Assert.All(gec.Uyarilar, _ => Assert.Contains(o.Uyarilar.Kayitlar, k => k.Gecikmis));
        Assert.Equal(3, (await o.Mumlar.OkuAsync(Paylar[0], ZamanDilimi.BesDakika, thyao[0].Baslangic, thyao[3].Baslangic, default)).Count);

        var tekrar = await dongu.IsleAsync(thyao[2], default);
        Assert.Equal(MumKabulDurumu.AyniTekrar, tekrar.Durum);
        Assert.Empty(tekrar.Uyarilar);
    }

    [Fact]
    public async Task Servis_durumu_her_mumda_yazilir()
    {
        var o = new Ortam();
        var dongu = o.YeniDongu();
        await dongu.BaslatAsync(Paylar, default);
        var ilk = (await o.GununMumlariAsync())[0];
        await o.OynatAsync(dongu, [ilk]);
        var d = o.Servis.Kayitlar[AnalizDongusu.ServisAdi];
        Assert.Equal(ilk.Baslangic, d.SonMum);
        Assert.Equal("çalışıyor", d.Durum);
    }
}

/// <summary>T01 (PRJ-0004): akışın kaldığı yer, geç gelen mum ve çalışırken eklenen pay.</summary>
public sealed class AnalizDongusuAkisTestleri
{
    private static readonly DateOnly Gun = new(2026, 11, 30);
    private static readonly Sembol Thy = new("THYAO"), Gar = new("GARAN");
    private static SeansTakvimi Takvim() => new([], []);
    private static DateTimeOffset T(int saat, int dakika) => IstanbulSaati.Utc(Gun, new TimeOnly(saat, dakika));

    private static async Task<List<Mum>> MumlarAsync(Sembol s) =>
        [.. await new YapayPiyasaVerisi(Takvim(), new SanalSaat(T(19, 0))).GecmisMumlarAsync(s, ZamanDilimi.BesDakika, IstanbulSaati.Utc(Gun, TimeOnly.MinValue), T(19, 0), default)];

    private static AnalizDongusu Dongu(BellekMumDeposu m, SanalSaat saat) =>
        new(m, new BellekFormasyonDeposu(), new BellekUyariDeposu(), new BellekServisDurumu(), Takvim(), saat);

    [Fact]
    public async Task Kapanisindan_5_dakikadan_fazla_sonra_islenen_mum_gecikmis_sayilir()
    {
        var saat = new SanalSaat(T(9, 0));
        var depo = new BellekMumDeposu();
        await new GecmisYukleyici(new YapayPiyasaVerisi(Takvim(), saat), depo, Takvim(), saat).YukleAsync(Thy, default);
        var d = Dongu(depo, saat);
        await d.BaslatAsync([Thy], default);
        Assert.Equal(IstanbulSaati.Utc(Gun, TimeOnly.MinValue), d.AkisBaslangici());   // bugün henüz mum yok
        var mumlar = await MumlarAsync(Thy);

        saat.Ayarla(mumlar[0].Baslangic.AddMinutes(6));                                  // canlı: kapanıştan 1 dk sonra
        Assert.False((await d.IsleAsync(mumlar[0], default)).Gecikmis);
        saat.Ayarla(mumlar[1].Baslangic.AddMinutes(5 + 10));                            // tamamlama: 10 dk sonra
        var gec = await d.IsleAsync(mumlar[1], default);
        Assert.Equal(MumKabulDurumu.Yeni, gec.Durum);
        Assert.True(gec.Gecikmis);
        Assert.Equal(mumlar[1].Baslangic.AddMinutes(5), d.AkisBaslangici());             // akış buradan sonrasını ister
    }

    [Fact]
    public async Task Calisirken_eklenen_payin_saatlik_mumu_tum_parcalardan_uretilir()
    {
        foreach (var ekle in new[] { true, false })
        {
            var saat = new SanalSaat(T(9, 0));
            var depo = new BellekMumDeposu();
            var veri = new YapayPiyasaVerisi(Takvim(), saat);
            await new GecmisYukleyici(veri, depo, Takvim(), saat).YukleAsync(Thy, default);
            var d = Dongu(depo, saat);
            await d.BaslatAsync([Thy], default);

            saat.Ayarla(T(14, 20));                                                      // GARAN 14:20'de listeye eklenir
            await new GecmisYukleyici(veri, depo, Takvim(), saat).YukleAsync(Gar, default);
            if (ekle) await d.PayEkleAsync(Gar, default);
            var gar = await MumlarAsync(Gar);
            foreach (var m in gar.Where(m => m.Baslangic >= T(14, 20) && m.Baslangic < T(15, 0)))
            {
                saat.Ayarla(m.Baslangic.AddMinutes(5));
                await d.IsleAsync(m, default);
            }
            var saatlik = Assert.Single(depo.Tumu, m => m.Sembol == Gar && m.Dilim == ZamanDilimi.BirSaat && m.Baslangic == T(14, 0));
            var dogru = MumBirlestirici.Birlestir([.. gar.Where(m => m.Baslangic >= T(14, 0) && m.Baslangic < T(15, 0))], ZamanDilimi.BirSaat, T(14, 0));
            if (ekle) Assert.Equal(dogru, saatlik);
            else Assert.NotEqual(dogru, saatlik);                                       // düzeltme olmadan eksik parçalardan üretilirdi
        }
    }
}
