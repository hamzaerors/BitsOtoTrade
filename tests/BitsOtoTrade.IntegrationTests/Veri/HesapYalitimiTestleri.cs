using BitsOtoTrade.Domain.Piyasa;
using BitsOtoTrade.Infrastructure.Depolar;
using BitsOtoTrade.Infrastructure.Veri;
using BitsOtoTrade.Infrastructure.Veri.Kayitlar;
using Microsoft.EntityFrameworkCore;
using Npgsql;

namespace BitsOtoTrade.IntegrationTests.Veri;

/// <summary>Satır düzeyinde güvenlik (N-06, database-rules denetimi). Her test kendi rastgele hesaplarını açar.</summary>
[Collection(VeriTabaniKoleksiyonu.Ad)]
public sealed class HesapYalitimiTestleri(VeriTabaniOrtami ortam)
{
    private static readonly DateTimeOffset An = new(2026, 11, 30, 7, 0, 0, TimeSpan.Zero);
    private static readonly Sembol Thyao = new("THYAO");

    private async Task<(Guid A, Guid B)> IkiHesap()
    {
        var depo = new HesapDeposu(ortam.Fabrika);
        var k = await depo.KullaniciOlusturAsync("Test", $"test-{Guid.NewGuid():N}@ornek.invalid", An, default);
        var a = await depo.HesapOlusturAsync(k, "A", HesapTuru.Demo, 100_000m, An, default);
        var b = await depo.HesapOlusturAsync(k, "B", HesapTuru.Demo, 50_000m, An, default);
        await depo.IzlemeyeEkleAsync(a, Thyao, 0.2m, An, default);
        await depo.IzlemeyeEkleAsync(b, Thyao, 0.3m, An, default);
        return (a, b);
    }

    [VeriTabaniFact]
    public async Task Baglanti_kullanicisi_super_degil_ve_rls_asamaz()
    {
        await using var db = ortam.Fabrika.AcPiyasa();
        var (super, bypass) = await db.Database.SqlQuery<RolBilgisi>($"SELECT rolsuper AS \"Super\", rolbypassrls AS \"Bypass\" FROM pg_roles WHERE rolname = current_user")
            .SingleAsync();
        Assert.False(super);
        Assert.False(bypass);
    }

    [VeriTabaniFact]
    public async Task Kapsamsiz_baglanti_hic_hesap_satiri_gormez()
    {
        await IkiHesap();
        await using var db = ortam.Fabrika.AcPiyasa();
        Assert.Equal(0, await db.Hesaplar.CountAsync());
        Assert.Equal(0, await db.IzlemeListesi.CountAsync());
    }

    [VeriTabaniFact]
    public async Task Hesap_baskasinin_satirini_okuyamaz()
    {
        var (a, b) = await IkiHesap();
        await using var db = ortam.Fabrika.Ac(HesapKapsami.Tek(a));
        Assert.Equal([a], await db.Hesaplar.Select(h => h.Id).ToListAsync());
        Assert.Empty(await db.IzlemeListesi.Where(x => x.HesapId == b).ToListAsync());
        Assert.Equal(0.2m, (await db.IzlemeListesi.SingleAsync()).AlimOrani);
    }

    [VeriTabaniFact]
    public async Task Hesap_baskasinin_satirini_degistiremez_ve_silemez()
    {
        var (a, b) = await IkiHesap();
        await using (var db = ortam.Fabrika.Ac(HesapKapsami.Tek(a)))
        {
            Assert.Equal(0, await db.IzlemeListesi.Where(x => x.HesapId == b).ExecuteUpdateAsync(s => s.SetProperty(x => x.AlimOrani, 0.9m)));
            Assert.Equal(0, await db.IzlemeListesi.Where(x => x.HesapId == b).ExecuteDeleteAsync());
        }
        await using var dbB = ortam.Fabrika.Ac(HesapKapsami.Tek(b));
        Assert.Equal(0.3m, (await dbB.IzlemeListesi.SingleAsync()).AlimOrani);
    }

    [VeriTabaniFact]
    public async Task Hesap_baskasi_adina_yazamaz()
    {
        var (a, b) = await IkiHesap();
        await using var db = ortam.Fabrika.Ac(HesapKapsami.Tek(a));
        db.IzlemeListesi.Add(new IzlemeKaydi { HesapId = b, Sembol = "GARAN", Eklenme = An });
        var hata = await Assert.ThrowsAsync<DbUpdateException>(() => db.SaveChangesAsync());
        Assert.Contains("row-level security", hata.InnerException?.Message ?? "", StringComparison.OrdinalIgnoreCase);
    }

    [VeriTabaniFact]
    public async Task Alim_oranlari_toplami_yuzde_yuzu_asamaz()
    {
        var (a, _) = await IkiHesap();
        var depo = new HesapDeposu(ortam.Fabrika);
        await depo.IzlemeyeEkleAsync(a, new Sembol("GARAN"), 0.5m, An, default);
        await Assert.ThrowsAsync<InvalidOperationException>(() => depo.IzlemeyeEkleAsync(a, new Sembol("ASELS"), 0.31m, An, default));
        await depo.IzlemeyeEkleAsync(a, new Sembol("ASELS"), 0.30m, An, default);
        Assert.Equal(3, (await depo.IzlemeListesiAsync(a, default)).Count);
    }

    [VeriTabaniFact]
    public async Task Ayar_degisikligi_gecmise_yazilir()
    {
        var (a, _) = await IkiHesap();
        var depo = new AyarDeposu(ortam.Fabrika);
        await depo.YazAsync(a, "uyari.esik", 60m, An, default);
        await depo.YazAsync(a, "uyari.esik", 60m, An.AddMinutes(1), default);   // aynı değer: geçmişe yazılmaz
        await depo.YazAsync(a, "uyari.esik", 65m, An.AddMinutes(2), default);
        Assert.Equal(65m, await depo.OkuAsync<decimal>(a, "uyari.esik", default));
        var gecmis = await depo.GecmisAsync(a, "uyari.esik", default);
        Assert.Equal(2, gecmis.Count);
        Assert.Null(gecmis[0].EskiDeger);
        Assert.Equal("60", gecmis[1].EskiDeger);
    }

    private sealed record RolBilgisi(bool Super, bool Bypass);
}
