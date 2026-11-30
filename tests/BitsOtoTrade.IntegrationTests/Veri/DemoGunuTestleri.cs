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
/// Yapay veriyle (gerçek değil) iki işlem günü, gerçek depolarla: analiz döngüsü → Demo servisi → sanal aracı kurum.
/// Her 5 dakikalık AL uyarısının ya emre ya da gerekçeli redde dönüştüğü, gece pozisyon kalmadığı ve 7 gün
/// sınırının işlediği doğrulanır.
/// </summary>
[Collection(VeriTabaniKoleksiyonu.Ad)]
public sealed class DemoGunuTestleri(VeriTabaniOrtami ortam, ITestOutputHelper cikti)
{
    private static Sembol Rastgele() => new("D" + Guid.NewGuid().ToString("N")[..4].ToUpperInvariant().Replace('0', 'A'));

    [VeriTabaniFact]
    public async Task Iki_gunluk_demo_her_al_uyarisi_karara_doner_gece_pozisyon_kalmaz_sure_dolunca_biter()
    {
        var takvim = new SeansTakvimi([], []);
        var gunler = new[] { new DateOnly(2026, 11, 26), new DateOnly(2026, 11, 27) };
        var saat = new SanalSaat(IstanbulSaati.Utc(gunler[0], new TimeOnly(9, 0)));
        var veri = new YapayPiyasaVerisi(takvim, saat);
        var mumlar = new MumDeposu(ortam.Fabrika);
        var uyariDeposu = new UyariDeposu(ortam.Fabrika);
        var depo = new IslemDeposu(ortam.Fabrika);
        var paylar = Enumerable.Range(0, 5).Select(_ => Rastgele()).ToArray();

        var h = new HesapDeposu(ortam.Fabrika);
        var k = await h.KullaniciOlusturAsync("Demo", $"g-{Guid.NewGuid():N}@ornek.invalid", saat.SimdiUtc, default);
        var hesap = await h.HesapOlusturAsync(k, "Demo", HesapTuru.Demo, 100_000m, saat.SimdiUtc, default);
        foreach (var p in paylar) await h.IzlemeyeEkleAsync(hesap, p, 0.2m, saat.SimdiUtc, default);
        var bitisSiniri = DemoKurallari.BitisSiniri(saat.SimdiUtc, sistemSahibi: false)!.Value;
        var oturum = await depo.OturumBaslatAsync(hesap, 100_000m, saat.SimdiUtc, bitisSiniri, default);

        foreach (var p in paylar) await new GecmisYukleyici(veri, mumlar, takvim, saat).YukleAsync(p, default);
        var dongu = new AnalizDongusu(mumlar, new FormasyonDeposu(ortam.Fabrika), uyariDeposu, new ServisDurumuDeposu(ortam.Fabrika), takvim, saat);
        var demo = new DemoServisi(depo, new SanalAraciKurum(), veri, mumlar, uyariDeposu, takvim);
        await dongu.BaslatAsync(paylar, default);

        var alUyarisi = 0;
        foreach (var gun in gunler)
        {
            var kaynak = new YapayPiyasaVerisi(takvim, new SanalSaat(IstanbulSaati.Utc(gun, new TimeOnly(19, 0))));
            var liste = new List<Mum>();
            foreach (var p in paylar)
                liste.AddRange(await kaynak.GecmisMumlarAsync(p, ZamanDilimi.BesDakika, IstanbulSaati.Utc(gun, TimeOnly.MinValue), IstanbulSaati.Utc(gun, new TimeOnly(19, 0)), default));
            foreach (var m in liste.OrderBy(m => m.Baslangic).ThenBy(m => m.Sembol.Kod))
            {
                if (m.Baslangic.AddMinutes(5) > saat.SimdiUtc) saat.Ayarla(m.Baslangic.AddMinutes(5));
                var sonuc = await dongu.IsleAsync(m, default);
                alUyarisi += sonuc.Uyarilar.Count(u => u.Dilim == ZamanDilimi.BesDakika && u.Yon == FYon.Al && !sonuc.Gecikmis);
                await demo.MumKapandiAsync(m, sonuc, default);
            }
            saat.Ayarla(IstanbulSaati.Utc(gun, new TimeOnly(18, 15)));
            await dongu.GunuKapatAsync(gun, paylar, default);

            var (_, durum) = (await depo.SonDurumAsync(hesap, default))!.Value;
            Assert.Equal(gun, durum.Gun);
            Assert.True(durum.GunKapandi, "gün sonu kapatması çalışmadı");
            // Gece pozisyon yok: kalan her pozisyonun satış emri var (sonraki mumda dolar) ya da hiç pozisyon yok.
            Assert.All(durum.Pozisyonlar.Values, x => Assert.Contains(durum.Bekleyenler, e => e.Sembol == x.Sembol && e.Yon == IslemYonu.Sat));
            Assert.True(durum.Nakit >= 0);
        }

        var olaylar = await depo.OlaylarAsync(hesap, oturum, 2000, default);
        var kararlar = olaylar.Count(o => o.Tur is (short)RiskOlayiTuru.AlimEmri or (short)RiskOlayiTuru.AlimReddedildi);
        Assert.Equal(alUyarisi, kararlar);
        Assert.Equal(2, olaylar.Count(o => o.Tur == (short)RiskOlayiTuru.GunBasladi));
        var islemler = await depo.IslemlerAsync(hesap, oturum, default);
        var aliş = islemler.Where(i => i.Yon == (short)IslemYonu.Al).Sum(i => i.Adet);
        var satis = islemler.Where(i => i.Yon == (short)IslemYonu.Sat).Sum(i => i.Adet);
        Assert.True(satis <= aliş, "açığa satış olmamalı (R-07)");
        foreach (var g in olaylar.Where(o => o.Tur == (short)RiskOlayiTuru.AlimReddedildi).GroupBy(o => o.Aciklama.Split(" (")[0]).OrderByDescending(g => g.Count()))
            cikti.WriteLine($"ret: {g.Key} × {g.Count()}");
        cikti.WriteLine($"5 dk AL uyarısı {alUyarisi}, karar {kararlar}, gerçekleşme {islemler.Count} (alış {aliş} lot, satış {satis} lot)");

        // 7 gün sınırı: süre dolunca (mum gelmese de) oturum biter, sonuç saklanır.
        await demo.SuresiDolanlariBitirAsync(bitisSiniri.AddMinutes(-1), default);
        Assert.Contains(await depo.AktifDemolarAsync(default), a => a.HesapId == hesap);
        await demo.SuresiDolanlariBitirAsync(bitisSiniri, default);
        Assert.DoesNotContain(await depo.AktifDemolarAsync(default), a => a.HesapId == hesap);
        var biten = Assert.Single(await depo.OturumlarAsync(hesap, default));
        Assert.Equal("süre doldu (7 gün)", biten.BitisNedeni);
        Assert.NotNull(biten.SonucTutari);
    }
}
