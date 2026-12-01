using System.Diagnostics;
using BitsOtoTrade.Application.Zaman;
using BitsOtoTrade.Adapters.Simulation.Islem;
using BitsOtoTrade.Adapters.Simulation.Veri;
using BitsOtoTrade.Adapters.Simulation.Zaman;
using BitsOtoTrade.Application.Analiz;
using BitsOtoTrade.Application.Islem;
using BitsOtoTrade.Application.Veri;
using BitsOtoTrade.Domain.Islem;
using BitsOtoTrade.Domain.Piyasa;
using BitsOtoTrade.Domain.Seans;
using BitsOtoTrade.Infrastructure.Depolar;
using BitsOtoTrade.Infrastructure.Veri.Kayitlar;
using Xunit.Abstractions;
using FYon = BitsOtoTrade.Analysis.Formasyonlar.Yon;

namespace BitsOtoTrade.IntegrationTests.Veri;

/// <summary>
/// T20 uçtan uca senaryolar (yapay veri, gerçek veritabanı): yarım gün, devre kesici, gün ortasında yeniden başlatma
/// ve 50 hisselik mum paketinin 5 saniye içinde işlenmesi (N-10).
/// </summary>
[Collection(VeriTabaniKoleksiyonu.Ad)]
public sealed class UcTanUcaTestleri(VeriTabaniOrtami ortam, ITestOutputHelper cikti)
{
    /// <summary>Yapay veri; belirli bir pay için verilen saat aralığında sıra durumunu değiştirir (devre kesici).</summary>
    private sealed class DurumluVeri(YapayPiyasaVerisi ic, ISaat saat, Func<Sembol, DateTimeOffset, SiraDurumu?> sira) : IPiyasaVerisi
    {
        public Task<IReadOnlyList<Mum>> GecmisMumlarAsync(Sembol s, ZamanDilimi d, DateTimeOffset b, DateTimeOffset e, CancellationToken i) => ic.GecmisMumlarAsync(s, d, b, e, i);
        public async Task<PayDurumu?> PayDurumuAsync(Sembol s, CancellationToken i) =>
            await ic.PayDurumuAsync(s, i) is { } p && sira(s, saat.SimdiUtc) is { } x ? p with { Sira = x } : await ic.PayDurumuAsync(s, i);
        public IAsyncEnumerable<Mum> CanliMumlarAsync(IReadOnlyCollection<Sembol> s, DateTimeOffset sonra, CancellationToken i) => ic.CanliMumlarAsync(s, sonra, i);
    }

    private sealed class Duzenek
    {
        public required SeansTakvimi Takvim { get; init; }
        public required SanalSaat Saat { get; init; }
        public required IPiyasaVerisi Veri { get; init; }
        public required MumDeposu Mumlar { get; init; }
        public required UyariDeposu Uyarilar { get; init; }
        public required IslemDeposu Depo { get; init; }
        public required Sembol[] Paylar { get; init; }
        public required Guid Hesap { get; init; }
        public required long Oturum { get; init; }
        public AnalizDongusu Dongu { get; set; } = null!;
        public DemoServisi Demo { get; set; } = null!;
        public int AlUyarisi { get; set; }
    }

    private static Sembol Rastgele() => new("U" + Guid.NewGuid().ToString("N")[..4].ToUpperInvariant().Replace('0', 'A'));

    private async Task<Duzenek> KurAsync(int paySayisi, DateOnly ilkGun, SeansTakvimi takvim, Func<Sembol, DateTimeOffset, SiraDurumu?>? sira = null, decimal oran = 0.2m)
    {
        var saat = new SanalSaat(IstanbulSaati.Utc(ilkGun, new TimeOnly(9, 0)));
        var yapay = new YapayPiyasaVerisi(takvim, saat);
        IPiyasaVerisi veri = sira is null ? yapay : new DurumluVeri(yapay, saat, sira);
        var paylar = Enumerable.Range(0, paySayisi).Select(_ => Rastgele()).ToArray();
        var h = new HesapDeposu(ortam.Fabrika);
        var k = await h.KullaniciOlusturAsync("U", $"u-{Guid.NewGuid():N}@ornek.invalid", saat.SimdiUtc, default);
        var hesap = await h.HesapOlusturAsync(k, "Demo", HesapTuru.Demo, 100_000m, saat.SimdiUtc, default);
        foreach (var p in paylar) await h.IzlemeyeEkleAsync(hesap, p, Math.Min(oran, Math.Floor(100m / paySayisi) / 100m), saat.SimdiUtc, default);
        var depo = new IslemDeposu(ortam.Fabrika);
        var oturum = await depo.OturumBaslatAsync(hesap, 100_000m, saat.SimdiUtc, null, default);
        var mumlar = new MumDeposu(ortam.Fabrika);
        foreach (var p in paylar) await new GecmisYukleyici(veri, mumlar, takvim, saat).YukleAsync(p, default);
        var d = new Duzenek
        {
            Takvim = takvim, Saat = saat, Veri = veri, Mumlar = mumlar, Uyarilar = new UyariDeposu(ortam.Fabrika), Depo = depo,
            Paylar = paylar, Hesap = hesap, Oturum = oturum,
        };
        await YenidenBaslatAsync(d);
        return d;
    }

    /// <summary>Servisin yeniden başlaması gibi: yeni nesneler, durum veritabanından.</summary>
    private async Task YenidenBaslatAsync(Duzenek d)
    {
        d.Dongu = new AnalizDongusu(d.Mumlar, new FormasyonDeposu(ortam.Fabrika), d.Uyarilar, new ServisDurumuDeposu(ortam.Fabrika), d.Takvim, d.Saat);
        d.Demo = new DemoServisi(d.Depo, new SanalAraciKurum(), d.Veri, d.Mumlar, d.Uyarilar, d.Takvim);
        await d.Dongu.BaslatAsync(d.Paylar, default);
    }

    private static async Task<List<Mum>> GunMumlariAsync(Duzenek d, DateOnly gun)
    {
        var kaynak = new YapayPiyasaVerisi(d.Takvim, new SanalSaat(IstanbulSaati.Utc(gun, new TimeOnly(19, 0))));
        var liste = new List<Mum>();
        foreach (var p in d.Paylar)
            liste.AddRange(await kaynak.GecmisMumlarAsync(p, ZamanDilimi.BesDakika, IstanbulSaati.Utc(gun, TimeOnly.MinValue), IstanbulSaati.Utc(gun, new TimeOnly(19, 0)), default));
        return [.. liste.OrderBy(m => m.Baslangic).ThenBy(m => m.Sembol.Kod)];
    }

    /// <summary>Mumları paket paket (aynı başlangıç) işler; her paketin süresini döner.</summary>
    private static async Task<List<TimeSpan>> OynatAsync(Duzenek d, IEnumerable<Mum> mumlar)
    {
        var sureler = new List<TimeSpan>();
        foreach (var paket in mumlar.GroupBy(m => m.Baslangic))
        {
            d.Saat.Ayarla(paket.Key.AddMinutes(5));
            var sw = Stopwatch.StartNew();
            foreach (var m in paket)
            {
                var sonuc = await d.Dongu.IsleAsync(m, default);
                d.AlUyarisi += sonuc.Uyarilar.Count(u => u.Dilim == ZamanDilimi.BesDakika && u.Yon == FYon.Al && !sonuc.Gecikmis);
                await d.Demo.MumKapandiAsync(m, sonuc, default);
            }
            sureler.Add(sw.Elapsed);
        }
        return sureler;
    }

    private async Task<IReadOnlyList<RiskOlayiKaydi>> OlaylarAsync(Duzenek d) => await d.Depo.OlaylarAsync(d.Hesap, d.Oturum, 5000, default);

    private async Task BitirAsync(Duzenek d) => await d.Depo.OturumuBitirAsync(d.Hesap, "test bitti", d.Saat.SimdiUtc, RiskAyarlari.Varsayilan, default);

    [VeriTabaniFact]
    public async Task Yarim_gun_12_30_da_biter_son_alim_12_00_kapatma_12_15()
    {
        var gun = new DateOnly(2026, 12, 31); // yılbaşı arifesi gibi yarım gün (takvim ayarı)
        var takvim = new SeansTakvimi([], [gun]);
        var d = await KurAsync(5, gun, takvim);
        var mumlar = await GunMumlariAsync(d, gun);
        Assert.All(mumlar, m => Assert.True(IstanbulSaati.TarihVeSaat(m.Baslangic).Saat < new TimeOnly(12, 30)));
        await OynatAsync(d, mumlar);
        d.Saat.Ayarla(IstanbulSaati.Utc(gun, new TimeOnly(12, 45)));
        await d.Dongu.GunuKapatAsync(gun, d.Paylar, default);

        var olaylar = await OlaylarAsync(d);
        Assert.All(olaylar.Where(o => o.Tur == (short)RiskOlayiTuru.AlimEmri),
            o => Assert.True(IstanbulSaati.TarihVeSaat(o.Zaman).Saat < new TimeOnly(12, 0), $"12:00'dan sonra alım: {o.Zaman}"));
        var kapatma = Assert.Single(olaylar, o => o.Tur == (short)RiskOlayiTuru.GunSonuKapatma && o.Aciklama.Contains("12:15"));
        Assert.Equal(new TimeOnly(12, 15), IstanbulSaati.TarihVeSaat(kapatma.Zaman).Saat);
        Assert.Equal(d.AlUyarisi, olaylar.Count(o => o.Tur is (short)RiskOlayiTuru.AlimEmri or (short)RiskOlayiTuru.AlimReddedildi));
        var (_, durum) = (await d.Depo.SonDurumAsync(d.Hesap, default))!.Value;
        Assert.All(durum.Pozisyonlar.Values, p => Assert.Contains(durum.Bekleyenler, e => e.Sembol == p.Sembol && e.Yon == IslemYonu.Sat));
        cikti.WriteLine($"yarım gün: {mumlar.Count} mum, {d.AlUyarisi} AL uyarısı, {olaylar.Count(o => o.Tur == (short)RiskOlayiTuru.AlimEmri)} alım emri");
        await BitirAsync(d);
    }

    [VeriTabaniFact]
    public async Task Devre_kesicide_alim_yok_emir_dolmaz_bitince_devam_eder()
    {
        var gun = new DateOnly(2026, 12, 2);
        var takvim = new SeansTakvimi([], []);
        DateTimeOffset bas = IstanbulSaati.Utc(gun, new TimeOnly(11, 0)), son = IstanbulSaati.Utc(gun, new TimeOnly(14, 0));
        // Tüm paylar 11:00–14:00 arası devre kesicide (endeks geneli durdurma gibi, K-024).
        var d = await KurAsync(6, gun, takvim, (_, an) => an > bas && an <= son ? SiraDurumu.DevreKesici : null);
        await OynatAsync(d, await GunMumlariAsync(d, gun));

        var olaylar = await OlaylarAsync(d);
        var icinde = olaylar.Where(o => o.Zaman > bas && o.Zaman <= son).ToList();
        Assert.DoesNotContain(icinde, o => o.Tur == (short)RiskOlayiTuru.AlimEmri);
        Assert.All(icinde.Where(o => o.Tur == (short)RiskOlayiTuru.AlimReddedildi && !o.Aciklama.Contains("pozisyon")),
            o => Assert.Contains("sıra durumu DevreKesici", o.Aciklama));
        var islemler = await d.Depo.IslemlerAsync(d.Hesap, d.Oturum, default);
        // Dolum, emir verildikten sonraki mumun başında olur; mum başlangıcı devre kesici aralığındaysa dolum yok.
        Assert.DoesNotContain(islemler, i => i.Zaman > bas && i.Zaman < son);
        Assert.Equal(d.AlUyarisi, olaylar.Count(o => o.Tur is (short)RiskOlayiTuru.AlimEmri or (short)RiskOlayiTuru.AlimReddedildi));
        cikti.WriteLine($"devre kesici: aralıkta {icinde.Count(o => o.Tur == (short)RiskOlayiTuru.AlimReddedildi)} ret, toplam {islemler.Count} gerçekleşme");
        await BitirAsync(d);
    }

    [VeriTabaniFact]
    public async Task Gun_ortasinda_yeniden_baslatma_gun_basini_korur_uyari_ve_karar_tekrarlanmaz()
    {
        var gun = new DateOnly(2026, 12, 3);
        var d = await KurAsync(6, gun, new SeansTakvimi([], []));
        var mumlar = await GunMumlariAsync(d, gun);
        var kesme = IstanbulSaati.Utc(gun, new TimeOnly(13, 0));
        await OynatAsync(d, mumlar.Where(m => m.Baslangic < kesme));
        var (_, once) = (await d.Depo.SonDurumAsync(d.Hesap, default))!.Value;

        await YenidenBaslatAsync(d);                          // süreç yeniden başladı: bellek boş, durum veritabanında
        // Kesintide son paket ikinci kez gelirse (yeniden bağlanma) tekrar işlenmez.
        await OynatAsync(d, mumlar.Where(m => m.Baslangic == kesme.AddMinutes(-5)));
        var (_, sonra) = (await d.Depo.SonDurumAsync(d.Hesap, default))!.Value;
        Assert.Equal(once.Nakit, sonra.Nakit);
        Assert.Equal(once.Pozisyonlar.Count, sonra.Pozisyonlar.Count);

        await OynatAsync(d, mumlar.Where(m => m.Baslangic >= kesme));
        var (_, durum) = (await d.Depo.SonDurumAsync(d.Hesap, default))!.Value;
        Assert.Equal(once.GunBasiTutari, durum.GunBasiTutari);
        var olaylar = await OlaylarAsync(d);
        Assert.Single(olaylar, o => o.Tur == (short)RiskOlayiTuru.GunBasladi);
        Assert.Equal(d.AlUyarisi, olaylar.Count(o => o.Tur is (short)RiskOlayiTuru.AlimEmri or (short)RiskOlayiTuru.AlimReddedildi));
        Assert.True(durum.GunKapandi);
        await BitirAsync(d);
    }

    [VeriTabaniFact]
    public async Task Elli_hissenin_mum_paketi_5_saniyede_islenir()
    {
        var gun = new DateOnly(2026, 12, 4);
        var d = await KurAsync(50, gun, new SeansTakvimi([], []));
        var mumlar = await GunMumlariAsync(d, gun);
        var sureler = await OynatAsync(d, mumlar.Where(m => IstanbulSaati.TarihVeSaat(m.Baslangic).Saat < new TimeOnly(11, 0)));
        var enUzun = sureler.Max();
        cikti.WriteLine($"50 hisse, {sureler.Count} paket: ortalama {sureler.Average(s => s.TotalMilliseconds):0} ms, en uzun {enUzun.TotalMilliseconds:0} ms " +
            $"(veritabanında {(await d.Depo.AktifDemolarAsync(default)).Count} çalışan Demo oturumu)");
        Assert.True(enUzun < TimeSpan.FromSeconds(5), $"en uzun paket {enUzun.TotalSeconds:0.00} sn (N-10: 5 sn)");
        await BitirAsync(d);
    }
}
