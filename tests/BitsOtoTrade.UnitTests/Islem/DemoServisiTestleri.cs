using BitsOtoTrade.Adapters.Simulation.Islem;
using BitsOtoTrade.Adapters.Simulation.Veri;
using BitsOtoTrade.Adapters.Simulation.Zaman;
using BitsOtoTrade.Application.Analiz;
using BitsOtoTrade.Application.Islem;
using BitsOtoTrade.Application.Mumlar;
using BitsOtoTrade.Domain.Islem;
using BitsOtoTrade.Domain.Piyasa;
using BitsOtoTrade.Domain.Seans;
using BitsOtoTrade.UnitTests.Veri;

namespace BitsOtoTrade.UnitTests.Islem;

public sealed class DemoServisiTestleri
{
    /// <summary>Tek hesaplı bellek deposu; <see cref="KayitHatasi"/> açıkken işlem sonucu yazılmaz (veritabanı işlemi geri alınmış gibi).</summary>
    internal sealed class BellekIslemDeposu(HesapDurumu durum, IReadOnlyDictionary<Sembol, decimal?> oranlar) : IIslemDeposu
    {
        public HesapDurumu Durum { get; private set; } = durum;
        public bool KayitHatasi { get; set; }
        public int Okuma { get; private set; }

        public Task<IReadOnlyList<AktifDemo>> AktifDemolarAsync(CancellationToken iptal) =>
            Task.FromResult<IReadOnlyList<AktifDemo>>([new AktifDemo(Durum.HesapId, 1, null)]);
        public Task<long> OturumBaslatAsync(Guid h, decimal t, DateTimeOffset a, DateTimeOffset? b, CancellationToken i, StratejiSecimi? s = null) => throw new NotSupportedException();
        public List<string> Bitenler { get; } = [];
        public Task OturumuBitirAsync(Guid h, string n, DateTimeOffset a, RiskAyarlari r, CancellationToken i)
        {
            Bitenler.Add(n);
            return Task.CompletedTask;
        }
        public Task<IReadOnlyDictionary<Sembol, decimal?>> AlimOranlariAsync(Guid h, CancellationToken i) => Task.FromResult(oranlar);

        public Task<bool> GuncelleAsync(Guid hesapId, Func<long, HesapDurumu, IslemKaydi?> islem, CancellationToken iptal)
        {
            Okuma++;
            var kopya = Kopya(Durum);
            var sonuc = islem(1, kopya);
            if (sonuc is not null && KayitHatasi) throw new InvalidOperationException("bağlantı koptu (işlem geri alındı)");
            if (sonuc is not null) Durum = kopya;
            return Task.FromResult(true);
        }

        private static HesapDurumu Kopya(HesapDurumu d)
        {
            var k = new HesapDurumu
            {
                HesapId = d.HesapId, Nakit = d.Nakit, YatirimTutari = d.YatirimTutari, Zirve = d.Zirve, Gun = d.Gun, GunBasiTutari = d.GunBasiTutari,
                AlimDurduruldu = d.AlimDurduruldu, Kapatiliyor = d.Kapatiliyor, GunHedefineUlasti = d.GunHedefineUlasti,
                Bekleyenler = [.. d.Bekleyenler.Select(e => new BekleyenEmir { IstemciEmirKimligi = e.IstemciEmirKimligi, Sembol = e.Sembol, Yon = e.Yon,
                    Adet = e.Adet, LimitFiyat = e.LimitFiyat, Stop = e.Stop, Verilis = e.Verilis, GecenMum = e.GecenMum, Neden = e.Neden })],
            };
            foreach (var p in d.Pozisyonlar.Values)
                k.Pozisyonlar[p.Sembol] = new Pozisyon { Sembol = p.Sembol, Adet = p.Adet, OrtalamaMaliyet = p.OrtalamaMaliyet, SonFiyat = p.SonFiyat, Stop = p.Stop, IlkStop = p.IlkStop,
                    EnYuksekKapanis = p.EnYuksekKapanis, HedefSatildi = p.HedefSatildi };
            return k;
        }
    }

    [Fact]
    public async Task Kayit_geri_alinirsa_izlenmeyen_eldeki_pay_sonraki_mumda_yine_islenir()
    {
        var gun = new DateOnly(2026, 12, 1);
        var takvim = new SeansTakvimi([], []);
        var saat = new SanalSaat(IstanbulSaati.Utc(gun, new TimeOnly(11, 0)));
        var thy = new Sembol("THYAO");
        var durum = HesapDurumu.Yeni(Guid.NewGuid(), 100_000m);
        durum.Nakit -= 10_000m;
        durum.Pozisyonlar[thy] = new Pozisyon { Sembol = thy, Adet = 100, OrtalamaMaliyet = 100m, SonFiyat = 100m, Stop = 98m, IlkStop = 98m };
        durum.Bekleyenler.Add(new BekleyenEmir { IstemciEmirKimligi = Guid.NewGuid(), Sembol = thy, Yon = IslemYonu.Sat, Adet = 100,
            Verilis = IstanbulSaati.Utc(gun, new TimeOnly(10, 55)), Neden = "stop (R-10)" });
        // THYAO izleme listesinde değil (yalnız GARAN); elde ve satış emrinde.
        var depo = new BellekIslemDeposu(durum, new Dictionary<Sembol, decimal?> { [new Sembol("GARAN")] = 0.2m });
        var demo = new DemoServisi(depo, new SanalAraciKurum(), new YapayPiyasaVerisi(takvim, saat), new BellekMumDeposu(), new BellekUyariDeposu(), takvim);
        Mum M(int dk) => new(thy, ZamanDilimi.BesDakika, IstanbulSaati.Utc(gun, new TimeOnly(11, dk)), 99m, 99.5m, 98.5m, 99m, 1000);
        var sonuc = new AnalizSonucu(MumKabulDurumu.Yeni, [], [], [], false);

        depo.KayitHatasi = true;
        await demo.MumKapandiAsync(M(0), sonuc, default);       // satış doldu ama kayıt geri alındı
        Assert.Equal(1, demo.Hatalar);
        Assert.True(depo.Durum.Pozisyonlar.ContainsKey(thy));

        depo.KayitHatasi = false;
        await demo.MumKapandiAsync(M(5), sonuc, default);       // önbellek "elde yok" demediği için yine işlenir
        Assert.False(depo.Durum.Pozisyonlar.ContainsKey(thy));
        Assert.Equal(2, depo.Okuma);

        await demo.MumKapandiAsync(M(10), sonuc, default);      // artık elde yok ve izlenmiyor: hesap açılmaz
        Assert.Equal(2, depo.Okuma);
    }

    [Fact]
    public async Task Gecikmis_mumla_islem_yapilmaz()
    {
        var gun = new DateOnly(2026, 12, 1);
        var takvim = new SeansTakvimi([], []);
        var saat = new SanalSaat(IstanbulSaati.Utc(gun, new TimeOnly(11, 0)));
        var thy = new Sembol("THYAO");
        var durum = HesapDurumu.Yeni(Guid.NewGuid(), 100_000m);
        durum.Nakit -= 10_000m;
        durum.Pozisyonlar[thy] = new Pozisyon { Sembol = thy, Adet = 100, OrtalamaMaliyet = 100m, SonFiyat = 100m, Stop = 98m, IlkStop = 98m };
        var depo = new BellekIslemDeposu(durum, new Dictionary<Sembol, decimal?> { [thy] = 0.2m });
        var demo = new DemoServisi(depo, new SanalAraciKurum(), new YapayPiyasaVerisi(takvim, saat), new BellekMumDeposu(), new BellekUyariDeposu(), takvim);
        var mum = new Mum(thy, ZamanDilimi.BesDakika, IstanbulSaati.Utc(gun, new TimeOnly(11, 0)), 97m, 97m, 90m, 90m, 1000); // stop altında
        Assert.Equal(0, await demo.MumKapandiAsync(mum, new AnalizSonucu(MumKabulDurumu.Yeni, [], [], [], Gecikmis: true), default));
        Assert.Equal(0, depo.Okuma);                            // eski fiyatla stop ya da dolum yok (N-03)
        Assert.Equal(1, await demo.MumKapandiAsync(mum, new AnalizSonucu(MumKabulDurumu.Yeni, [], [], [], false), default));
    }

    [Fact]
    public async Task Hepsini_sat_tamamlaninca_deneme_biter()
    {
        var gun = new DateOnly(2026, 12, 1);
        var takvim = new SeansTakvimi([], []);
        var saat = new SanalSaat(IstanbulSaati.Utc(gun, new TimeOnly(11, 0)));
        var thy = new Sembol("THYAO");
        var durum = HesapDurumu.Yeni(Guid.NewGuid(), 100_000m);
        durum.Nakit -= 10_000m;
        durum.Pozisyonlar[thy] = new Pozisyon { Sembol = thy, Adet = 100, OrtalamaMaliyet = 100m, SonFiyat = 100m, Stop = 90m, IlkStop = 90m };
        new IslemMotoru().HepsiniSatVeDurdur(durum, saat.SimdiUtc);
        var depo = new BellekIslemDeposu(durum, new Dictionary<Sembol, decimal?> { [thy] = 0.2m });
        var demo = new DemoServisi(depo, new SanalAraciKurum(), new YapayPiyasaVerisi(takvim, saat), new BellekMumDeposu(), new BellekUyariDeposu(), takvim);
        Mum M(int dk) => new(thy, ZamanDilimi.BesDakika, IstanbulSaati.Utc(gun, new TimeOnly(11, dk)), 100m, 100m, 100m, 100m, 1000);
        var sonuc = new AnalizSonucu(MumKabulDurumu.Yeni, [], [], [], false);
        await demo.MumKapandiAsync(M(0), sonuc, default);          // satış emri
        Assert.Empty(depo.Bitenler);
        await demo.MumKapandiAsync(M(5), sonuc, default);          // dolar, kapatma tamam
        Assert.Equal(["kullanıcı: hepsi satıldı ve durduruldu"], depo.Bitenler);
        Assert.Empty(depo.Durum.Pozisyonlar);
    }
}
