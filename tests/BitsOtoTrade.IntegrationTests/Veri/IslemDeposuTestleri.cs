using BitsOtoTrade.Application.Islem;
using BitsOtoTrade.Domain.Islem;
using BitsOtoTrade.Domain.Piyasa;
using BitsOtoTrade.Infrastructure.Depolar;
using BitsOtoTrade.Infrastructure.Veri;
using BitsOtoTrade.Infrastructure.Veri.Kayitlar;
using Microsoft.EntityFrameworkCore;

namespace BitsOtoTrade.IntegrationTests.Veri;

[Collection(VeriTabaniKoleksiyonu.Ad)]
public sealed class IslemDeposuTestleri(VeriTabaniOrtami ortam)
{
    private static readonly DateTimeOffset An = new(2026, 12, 1, 7, 15, 0, TimeSpan.Zero);
    private static readonly Sembol Thy = new("THYAO");

    private async Task<Guid> DemoHesabiAsync()
    {
        var h = new HesapDeposu(ortam.Fabrika);
        var k = await h.KullaniciOlusturAsync("D", $"d-{Guid.NewGuid():N}@ornek.invalid", An, default);
        return await h.HesapOlusturAsync(k, "Demo", HesapTuru.Demo, 100_000m, An, default);
    }

    [VeriTabaniFact]
    public async Task Oturum_aktif_listede_gorunur_bitince_cikar_sonuc_saklanir_yeni_oturum_acilabilir()
    {
        var hesap = await DemoHesabiAsync();
        var d = new IslemDeposu(ortam.Fabrika);
        var id = await d.OturumBaslatAsync(hesap, 50_000m, An, An.AddDays(7), default);
        Assert.Contains(await d.AktifDemolarAsync(default), a => a.HesapId == hesap && a.OturumId == id && a.BitisSiniri == An.AddDays(7));
        await Assert.ThrowsAsync<InvalidOperationException>(() => d.OturumBaslatAsync(hesap, 10_000m, An, null, default));

        await d.OturumuBitirAsync(hesap, "süre doldu (7 gün)", An.AddDays(7), RiskAyarlari.Varsayilan, default);
        Assert.DoesNotContain(await d.AktifDemolarAsync(default), a => a.HesapId == hesap);
        var biten = Assert.Single(await d.OturumlarAsync(hesap, default));
        Assert.Equal(50_000m, biten.SonucTutari);
        Assert.Equal("süre doldu (7 gün)", biten.BitisNedeni);
        Assert.False(await d.GuncelleAsync(hesap, (_, _) => throw new InvalidOperationException("bitmiş oturum işlenmemeli"), default));

        // T27/T28: oturum seçtiği ufuk, strateji, BIST 100 filtresi ve gece taşımayla başlar; Worker bunu keşif tablosundan okur.
        var secim = new StratejiSecimi(AnalizUfku.Haftalik, StratejiProfili.Gelismis, BistFiltresi: false, GeceTasima: true,
            Moduller: new ModulAyarlari { RejimFiltresi = true, ZararFreni = true });
        var ikinci = await d.OturumBaslatAsync(hesap, 20_000m, An.AddDays(8), null, default, secim);
        Assert.NotEqual(id, ikinci);
        Assert.Equal(secim, Assert.Single(await d.AktifDemolarAsync(default), a => a.HesapId == hesap).Strateji);
        Assert.Equal(StratejiSecimi.Varsayilan, (await d.OturumlarAsync(hesap, default)).Single(o => o.Id == id) is var ilk
            ? new StratejiSecimi((AnalizUfku)ilk.AnalizUfku, (StratejiProfili)ilk.StratejiProfili) : null);
        Assert.Equal(2, (await d.OturumlarAsync(hesap, default)).Count);
        Assert.Equal(20_000m, (await d.SonDurumAsync(hesap, default))!.Value.Durum.Nakit);
    }

    [VeriTabaniFact]
    public async Task Durum_islemler_ve_olaylar_tek_islemde_yazilir_ve_aynen_geri_okunur()
    {
        var hesap = await DemoHesabiAsync();
        var d = new IslemDeposu(ortam.Fabrika);
        var oturum = await d.OturumBaslatAsync(hesap, 100_000m, An, null, default);
        var emir = Guid.NewGuid();
        Assert.True(await d.GuncelleAsync(hesap, (o, durum) =>
        {
            Assert.Equal(oturum, o);
            durum.Nakit -= 10_010m;
            durum.Pozisyonlar[Thy] = new Pozisyon { Sembol = Thy, Adet = 100, OrtalamaMaliyet = 100.1m, SonFiyat = 100.2m, Stop = 98m, IlkStop = 98m, GirisZamani = An, UyariId = 7,
                EnYuksekKapanis = 101.4m, HedefSatildi = true };
            durum.GunHedefineUlasti = true;
            durum.Bekleyenler.Add(new BekleyenEmir { IstemciEmirKimligi = emir, Sembol = Thy, Yon = IslemYonu.Sat, Adet = 50, Verilis = An, Neden = "kısmi kâr alma (R-06)", GecenMum = 1 });
            durum.KorumaCizgisi = 103_000m;
            durum.BugunStopOlanlar.Add(new Sembol("GARAN"));
            durum.Gun = new DateOnly(2026, 12, 1);
            return new IslemKaydi(
                [new Gerceklesme(Guid.NewGuid(), Thy, IslemYonu.Al, 100, 100.1m, 5m, An, "AL uyarısı", 7)],
                [new RiskOlayi(An, RiskOlayiTuru.AlimEmri, Thy, "100 lot")]);
        }, default));

        var (_, okunan) = (await d.SonDurumAsync(hesap, default))!.Value;
        Assert.Equal(89_990m, okunan.Nakit);
        var p = okunan.Pozisyonlar[Thy];
        Assert.Equal((100L, 100.1m, 98m, 7L), (p.Adet, p.OrtalamaMaliyet, p.Stop, p.UyariId!.Value));
        Assert.Equal((101.4m, true, true), (p.EnYuksekKapanis, p.HedefSatildi, okunan.GunHedefineUlasti));   // T27 alanları
        var e = Assert.Single(okunan.Bekleyenler);
        Assert.Equal((emir, IslemYonu.Sat, 50L, 1), (e.IstemciEmirKimligi, e.Yon, e.Adet, e.GecenMum));
        Assert.Equal(103_000m, okunan.KorumaCizgisi);
        Assert.Contains(new Sembol("GARAN"), okunan.BugunStopOlanlar);
        Assert.Equal(new DateOnly(2026, 12, 1), okunan.Gun);

        var islem = Assert.Single(await d.IslemlerAsync(hesap, oturum, default));
        Assert.Equal((100.1m, 5m, (long?)7), (islem.Fiyat, islem.Komisyon, islem.UyariId));
        Assert.Contains(await d.OlaylarAsync(hesap, oturum, 10, default), o => o.Tur == (short)RiskOlayiTuru.AlimEmri);
        Assert.Contains(await d.OlaylarAsync(hesap, oturum, 10, default), o => o.Tur == (short)RiskOlayiTuru.DemoBasladi);
    }

    [VeriTabaniFact]
    public async Task Gunluk_sonuc_gun_basina_tek_satir_guncellenir_ve_olay_sarkma_alanlari_yazilir()
    {
        var hesap = await DemoHesabiAsync();
        var baska = await DemoHesabiAsync();
        var d = new IslemDeposu(ortam.Fabrika);
        var oturum = await d.OturumBaslatAsync(hesap, 100_000m, An, null, default);
        var gun = new DateOnly(2026, 12, 1);
        foreach (var (son, dusuk) in new[] { (100_500m, 99_800m), (99_000m, 98_900m) })
            await d.GuncelleAsync(hesap, (_, _) => new IslemKaydi([], [new RiskOlayi(An, RiskOlayiTuru.GunlukSinir, null, "x", 94_500m, 95_000m)],
                Gunluk: new GunlukSonuc(gun, 100_000m, son, 101_000m, dusuk, 101_000m)), default);
        var g = Assert.Single(await d.GunlukSonuclarAsync(hesap, oturum, default));
        Assert.Equal((99_000m, 98_900m, 101_000m), (g.Son, g.EnDusuk, g.EnYuksek));
        var olay = (await d.OlaylarAsync(hesap, oturum, 10, default)).First(o => o.Tur == (short)RiskOlayiTuru.GunlukSinir);
        Assert.Equal((94_500m, 95_000m), (olay.Tutar, olay.Sinir));
        await using var db = ortam.Fabrika.Ac(HesapKapsami.Tek(baska));
        Assert.Equal(0, await db.GunlukSonuclar.CountAsync(x => x.HesapId == hesap));   // RLS
    }

    [VeriTabaniFact]
    public async Task Islem_hata_verirse_hicbir_sey_yazilmaz()
    {
        var hesap = await DemoHesabiAsync();
        var d = new IslemDeposu(ortam.Fabrika);
        var oturum = await d.OturumBaslatAsync(hesap, 100_000m, An, null, default);
        await Assert.ThrowsAsync<InvalidOperationException>(() => d.GuncelleAsync(hesap, (_, durum) =>
        {
            durum.Nakit = 0;
            throw new InvalidOperationException("motor hatası");
        }, default));
        Assert.Equal(100_000m, (await d.SonDurumAsync(hesap, default))!.Value.Durum.Nakit);
        Assert.Empty(await d.IslemlerAsync(hesap, oturum, default));
    }

    [VeriTabaniFact]
    public async Task Eszamanli_guncellemeler_satir_kilidiyle_kaybolmaz()
    {
        var hesap = await DemoHesabiAsync();
        var d = new IslemDeposu(ortam.Fabrika);
        await d.OturumBaslatAsync(hesap, 100_000m, An, null, default);
        await Task.WhenAll(Enumerable.Range(0, 20).Select(_ => Task.Run(() => d.GuncelleAsync(hesap, (_, durum) =>
        {
            durum.Nakit += 1;
            return new IslemKaydi([], []);
        }, default))));
        Assert.Equal(100_020m, (await d.SonDurumAsync(hesap, default))!.Value.Durum.Nakit);
    }

    [VeriTabaniFact]
    public async Task Baska_hesabin_kapsaminda_demo_verisi_gorunmez()
    {
        var hesap = await DemoHesabiAsync();
        var baska = await DemoHesabiAsync();
        var d = new IslemDeposu(ortam.Fabrika);
        var oturum = await d.OturumBaslatAsync(hesap, 100_000m, An, null, default);
        await d.GuncelleAsync(hesap, (_, _) => new IslemKaydi([new Gerceklesme(Guid.NewGuid(), Thy, IslemYonu.Al, 1, 1m, 0, An, "x", null)], []), default);

        await using var db = ortam.Fabrika.Ac(HesapKapsami.Tek(baska));
        Assert.Equal(0, await db.DemoOturumlari.CountAsync(o => o.HesapId == hesap));
        Assert.Equal(0, await db.IslemDurumlari.CountAsync(o => o.HesapId == hesap));
        Assert.Equal(0, await db.Islemler.CountAsync(o => o.HesapId == hesap));
        Assert.Equal(0, await db.RiskOlaylari.CountAsync(o => o.HesapId == hesap));
        Assert.False(await d.GuncelleAsync(baska, (_, _) => new IslemKaydi([], []), default)); // başka hesabın oturumu yok
        // Başka hesabın kapsamıyla bu hesaba satır yazılamaz (WITH CHECK).
        db.Islemler.Add(new IslemGecmisiKaydi { HesapId = hesap, OturumId = oturum, Sembol = "THYAO", Neden = "sızma", Zaman = An });
        await Assert.ThrowsAnyAsync<DbUpdateException>(() => db.SaveChangesAsync());

        await using var bos = ortam.Fabrika.AcPiyasa();
        Assert.Equal(0, await bos.IslemDurumlari.CountAsync());
    }
}
