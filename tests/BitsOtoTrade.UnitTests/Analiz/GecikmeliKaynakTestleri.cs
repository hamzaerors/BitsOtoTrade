using BitsOtoTrade.Adapters.Simulation.Islem;
using BitsOtoTrade.Adapters.Simulation.Veri;
using BitsOtoTrade.Adapters.Simulation.Zaman;
using BitsOtoTrade.Application.Analiz;
using BitsOtoTrade.Application.Islem;
using BitsOtoTrade.Application.Mumlar;
using BitsOtoTrade.Application.Veri;
using BitsOtoTrade.Domain.Islem;
using BitsOtoTrade.Domain.Piyasa;
using BitsOtoTrade.Domain.Seans;
using BitsOtoTrade.UnitTests.Islem;
using BitsOtoTrade.UnitTests.Veri;

namespace BitsOtoTrade.UnitTests.Analiz;

/// <summary>PRJ-0004 T30: ~15 dk gecikmeli kaynakta (Yahoo) Demo çalışır; gecikme kuralı (N-03) kaynağın gecikmesinin üstüne uygulanır.</summary>
public sealed class GecikmeliKaynakTestleri
{
    private static readonly DateOnly Gun = new(2026, 11, 30);
    private static readonly Sembol Thy = new("THYAO");
    private static readonly SeansTakvimi Takvim = new([], []);
    private static DateTimeOffset T(int saat, int dakika) => IstanbulSaati.Utc(Gun, new TimeOnly(saat, dakika));

    /// <summary>Tam gün, her mum kapanışından <paramref name="gecikme"/> dakika sonra işlenir.</summary>
    private static async Task<(List<AnalizSonucu> Sonuclar, BellekUyariDeposu Uyarilar)> OynatAsync(int gecikme, TimeSpan veriGecikmesi)
    {
        var saat = new SanalSaat(T(9, 0));
        var depo = new BellekMumDeposu();
        await new GecmisYukleyici(new YapayPiyasaVerisi(Takvim, saat), depo, Takvim, saat).YukleAsync(Thy, default);
        var uyarilar = new BellekUyariDeposu();
        var dongu = new AnalizDongusu(depo, new BellekFormasyonDeposu(), uyarilar, new BellekServisDurumu(), Takvim, saat, veriGecikmesi: veriGecikmesi);
        await dongu.BaslatAsync([Thy], default);
        var sonuclar = new List<AnalizSonucu>();
        foreach (var m in await new YapayPiyasaVerisi(Takvim, new SanalSaat(T(19, 0))).GecmisMumlarAsync(Thy, ZamanDilimi.BesDakika, T(0, 0), T(19, 0), default))
        {
            saat.Ayarla(m.Baslangic.AddMinutes(5 + gecikme));
            sonuclar.Add(await dongu.IsleAsync(m, default));
        }
        return (sonuclar, uyarilar);
    }

    [Fact]
    public async Task Bilinen_gecikmeyle_gelen_mum_islem_kararina_girer_ve_uyarisi_anlik_sayilir()
    {
        var (sonuclar, uyarilar) = await OynatAsync(16, KaynakGecikmesi.Yahoo);
        Assert.All(sonuclar, s => Assert.False(s.Gecikmis));
        Assert.NotEmpty(uyarilar.Kayitlar);
        Assert.All(uyarilar.Kayitlar, k => Assert.False(k.Gecikmis));       // K-039: bildirilir; verinin gecikmeli olduğu ekranda ve mesajda yazar
    }

    [Fact]
    public async Task Bilinen_gecikmenin_bes_dakikadan_fazla_ustu_ve_gecikmesiz_kaynakta_gec_mum_islem_yapmaz()
    {
        Assert.All((await OynatAsync(21, KaynakGecikmesi.Yahoo)).Sonuclar, s => Assert.True(s.Gecikmis));
        Assert.All((await OynatAsync(16, TimeSpan.Zero)).Sonuclar, s => Assert.True(s.Gecikmis));
    }

    [Fact]
    public void Kaynak_gecikmesi_yalniz_yahooda() =>
        Assert.Equal((TimeSpan.FromMinutes(15), TimeSpan.Zero), (KaynakGecikmesi.Bul("yahoo"), KaynakGecikmesi.Bul("yapay")));

    [Fact]
    public void Analiz_gecikmesi_kaynagin_gecikmesini_duser()
    {
        var durum = new ServisDurumu(AnalizDongusu.ServisAdi, T(11, 0), T(11, 21), "çalışıyor");   // kapanış 11:05
        Assert.False(AnalizGecikmesi.GecikmedeMi(durum, Takvim, T(11, 25), KaynakGecikmesi.Yahoo));
        Assert.True(AnalizGecikmesi.GecikmedeMi(durum, Takvim, T(11, 25)));
        Assert.True(AnalizGecikmesi.GecikmedeMi(durum, Takvim, T(11, 31), KaynakGecikmesi.Yahoo));   // 11 dk gerçek gecikme
    }

    [Fact]
    public void Gun_son_gecikmeli_mumlar_gelmeden_kapatilmaz()
    {
        var seans = Takvim.Saatler(Gun)!;
        Assert.True(AnalizGecikmesi.GunKapatilabilir(seans, T(18, 10)));
        Assert.False(AnalizGecikmesi.GunKapatilabilir(seans, T(18, 24), KaynakGecikmesi.Yahoo));
        Assert.True(AnalizGecikmesi.GunKapatilabilir(seans, T(18, 25), KaynakGecikmesi.Yahoo));
    }

    /// <summary>Sıra durumunu vermeyen kaynak (Yahoo, CSV gibi).</summary>
    private sealed class SirasizVeri(bool tahmini) : IPiyasaVerisi
    {
        public Task<IReadOnlyList<Mum>> GecmisMumlarAsync(Sembol s, ZamanDilimi d, DateTimeOffset b, DateTimeOffset e, CancellationToken i) => Task.FromResult<IReadOnlyList<Mum>>([]);
        public Task<PayDurumu?> PayDurumuAsync(Sembol s, CancellationToken i) =>
            Task.FromResult<PayDurumu?>(new PayDurumu(new Pay(s, Pazar.YildizPazar), SiraDurumu.SurekliIslem, tahmini));
        public IAsyncEnumerable<Mum> CanliMumlarAsync(IReadOnlyCollection<Sembol> s, DateTimeOffset sonra, CancellationToken i) => throw new NotSupportedException();
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task Devre_kesicide_stop_satisi_durma_bitince_dolar(bool tahmini)
    {
        var durum = HesapDurumu.Yeni(Guid.NewGuid(), 100_000m);
        durum.Nakit -= 10_000m;
        durum.Pozisyonlar[Thy] = new Pozisyon { Sembol = Thy, Adet = 100, OrtalamaMaliyet = 100m, SonFiyat = 100m, Stop = 97m, IlkStop = 97m };
        var depo = new DemoServisiTestleri.BellekIslemDeposu(durum, new Dictionary<Sembol, decimal?> { [Thy] = 0.2m });
        var mumlar = new BellekMumDeposu();
        var demo = new DemoServisi(depo, new SanalAraciKurum(), new SirasizVeri(tahmini), mumlar, new BellekUyariDeposu(), Takvim);
        async Task Isle(int dakika, decimal acilis, decimal kapanis)
        {
            var m = new Mum(Thy, ZamanDilimi.BesDakika, T(11, dakika), acilis, Math.Max(acilis, kapanis), Math.Min(acilis, kapanis), kapanis, 1000);
            await mumlar.KaydetAsync([m], default);                          // analiz döngüsü mumu Demo'dan önce kaydeder
            await demo.MumKapandiAsync(m, new AnalizSonucu(MumKabulDurumu.Yeni, [], [], [], false), default);
        }
        await Isle(0, 100m, 100m);
        await Isle(5, 100m, 94m);                                            // −%6: stop tetiklenir ve devre kesici çalışır
        await Isle(10, 94m, 94m);
        Assert.Equal(tahmini, depo.Durum.Pozisyonlar.ContainsKey(Thy));      // durma sürerken dolmaz
        await Isle(20, 93m, 93m);                                            // 11:20'de yeniden açılır
        Assert.False(depo.Durum.Pozisyonlar.ContainsKey(Thy));
    }
}
