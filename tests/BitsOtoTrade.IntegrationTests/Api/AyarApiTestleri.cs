using System.Net;
using System.Net.Http.Json;
using BitsOtoTrade.Analysis.Formasyonlar;
using BitsOtoTrade.Application.Bildirim;
using BitsOtoTrade.Contracts;
using BitsOtoTrade.Infrastructure.Depolar;
using BitsOtoTrade.Infrastructure.Veri;
using BitsOtoTrade.Infrastructure.Veri.Kayitlar;
using BitsOtoTrade.IntegrationTests.Veri;
using Microsoft.EntityFrameworkCore;

namespace BitsOtoTrade.IntegrationTests.Api;

/// <summary>PRJ-0004 T11: uyarı filtresi (kullanıcı başına, geçmişli), panoya uygulanması, salt okunur parametreler, RLS.</summary>
[Collection(VeriTabaniKoleksiyonu.Ad)]
public sealed class AyarApiTestleri(VeriTabaniOrtami ortam) : IDisposable
{
    private readonly ApiFabrikasi _api = new();
    public void Dispose() => _api.Dispose();

    [VeriTabaniFact]
    public async Task Filtre_kaydedilir_gecmise_yazilir_gecersizi_reddedilir()
    {
        using var web = await _api.WebIstemcisiAsync(await _api.KullaniciKurAsync());
        var api = new ApiIstemcisi(web);
        var f = (await api.UyariFiltresiAsync())!;
        Assert.Equal((0m, false, 3), (f.EnDusukPuan, f.YalnizGuclu, f.Dilimler.Count));     // varsayılan: hepsi
        Assert.Equal((60m, 75m), (f.UretimEsigi, f.GucluEsigi));

        var yeni = (await api.UyariFiltresiYazAsync(new UyariFiltresiIstegi(70m, true, ["1s", "5dk", "5dk"])))!;
        Assert.Equal(["1s", "5dk"], yeni.Dilimler);                                          // tekrar ayıklanır
        await api.UyariFiltresiYazAsync(new UyariFiltresiIstegi(70m, true, ["1s", "5dk"]));   // aynı değer: geçmişe yazılmaz
        await api.UyariFiltresiYazAsync(new UyariFiltresiIstegi(65m, false, ["1g"]));
        var gecmis = await api.UyariFiltresiGecmisiAsync();
        Assert.Equal(2, gecmis.Count);
        Assert.Equal("en düşük 65 · 1g", gecmis[0].Yeni);                                     // en yeni önce
        Assert.Equal("en düşük 70 · yalnız güçlü · 1s, 5dk", gecmis[0].Eski);
        Assert.Null(gecmis[1].Eski);

        Assert.Equal(HttpStatusCode.BadRequest, (await web.PutAsJsonAsync("/api/v1/profil/uyari-filtresi", new UyariFiltresiIstegi(101m, false, ["5dk"]))).StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, (await web.PutAsJsonAsync("/api/v1/profil/uyari-filtresi", new UyariFiltresiIstegi(70m, false, []))).StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, (await web.PutAsJsonAsync("/api/v1/profil/uyari-filtresi", new UyariFiltresiIstegi(70m, false, ["2dk"]))).StatusCode);
        Assert.Equal(65m, (await api.UyariFiltresiAsync())!.EnDusukPuan);                     // ret kaydı bozmaz

        // Başka kullanıcı bu filtreyi görmez (kendi varsayılanını görür).
        using var yabanci = await _api.WebIstemcisiAsync(await _api.KullaniciKurAsync());
        Assert.Equal(0m, (await new ApiIstemcisi(yabanci).UyariFiltresiAsync())!.EnDusukPuan);
    }

    [VeriTabaniFact]
    public async Task Pano_uyarilari_filtreyle_suzulur_tumu_suzgecsiz_doner()
    {
        using var web = await _api.WebIstemcisiAsync(await _api.KullaniciKurAsync());
        var api = new ApiIstemcisi(web);
        var hesap = (await (await web.PostAsJsonAsync("/api/v1/hesaplar", new HesapIstegi("Demo", "demo", 100_000m))).EnsureSuccessStatusCode().Content.ReadFromJsonAsync<HesapYaniti>())!;
        var s = new BitsOtoTrade.Domain.Piyasa.Sembol("F" + Guid.NewGuid().ToString("N")[..4].ToUpperInvariant().Replace('0', 'A'));
        await api.IzlemeyeEkleAsync(hesap.Id, s.Kod, null);
        var an = DateTimeOffset.UtcNow.AddMinutes(-Random.Shared.Next(1, 100_000));
        var depo = new UyariDeposu(ortam.Fabrika);
        await depo.KaydetAsync(ApiTestleri.OrnekUyari(s, an), false, an, default);                              // 70, orta, 5dk
        await depo.KaydetAsync(ApiTestleri.OrnekUyari(s, an.AddMinutes(5)) with { Puan = 80m, Guc = BitsOtoTrade.Analysis.Uyarilar.UyariGucu.Guclu }, false, an, default);

        Assert.Equal(2, (await api.UyarilarAsync()).Count);
        await api.UyariFiltresiYazAsync(new UyariFiltresiIstegi(75m, false, ["5dk"]));
        Assert.Equal([80m], (await api.UyarilarAsync()).Select(u => u.Puan));
        Assert.Equal(2, (await api.UyarilarAsync(tumu: true)).Count);                       // hisse sayfası: hepsi
        await api.UyariFiltresiYazAsync(new UyariFiltresiIstegi(0m, false, ["1g"]));
        Assert.Empty(await api.UyarilarAsync());
    }

    [VeriTabaniFact]
    public async Task Parametreler_salt_okunur_onayli_degerleri_doner()
    {
        using var web = await _api.WebIstemcisiAsync(await _api.KullaniciKurAsync());
        var p = await new ApiIstemcisi(web).ParametrelerAsync();
        Assert.Equal(0.05m, p.Single(x => x.Kural == "R-03").Deger);
        Assert.Equal(0.03m, p.Single(x => x.Kural == "K-032").Deger);
        Assert.Equal(60m, p.Single(x => x.Ad == "Uyarı üretim eşiği").Deger);
        Assert.Equal(HttpStatusCode.MethodNotAllowed, (await web.PutAsJsonAsync("/api/v1/ayarlar/parametreler", p)).StatusCode);
    }

    [VeriTabaniFact]
    public async Task Kullanici_ayari_rls_ile_yalitilir()
    {
        _ = ortam;
        using var web = await _api.WebIstemcisiAsync(await _api.KullaniciKurAsync());
        var ben = (await web.GetFromJsonAsync<KullaniciYaniti>("/api/v1/kullanici/ben"))!;
        await new ApiIstemcisi(web).UyariFiltresiYazAsync(new UyariFiltresiIstegi(70m, false, ["5dk"]));
        await using (var baska = ortam.Fabrika.Ac(HesapKapsami.KullaniciIcin(Guid.NewGuid())))
        {
            Assert.Equal(0, await baska.KullaniciAyarlari.CountAsync(a => a.KullaniciId == ben.Id));
            Assert.Equal(0, await baska.KullaniciAyarGecmisi.CountAsync(a => a.KullaniciId == ben.Id));
            // Başkası adına yazılamaz (WITH CHECK).
            baska.KullaniciAyarlari.Add(new KullaniciAyarKaydi { KullaniciId = ben.Id, Anahtar = "x", Deger = "1", Guncelleme = DateTimeOffset.UtcNow });
            await Assert.ThrowsAnyAsync<DbUpdateException>(() => baska.SaveChangesAsync());
        }
        Assert.Equal(70m, (await new KullaniciAyarDeposu(ortam.Fabrika).OkuAsync<UyariFiltresi>(ben.Id, UyariFiltresi.Anahtar, default))!.EnDusukPuan);
    }

    [VeriTabaniFact]
    public async Task Sistem_sahipleri_tetikleyiciyle_kesif_tablosuna_yazilir()
    {
        using var sahip = await _api.WebIstemcisiAsync(await _api.KullaniciKurAsync(sistemSahibi: true));
        using var kullanici = await _api.WebIstemcisiAsync(await _api.KullaniciKurAsync(sistemSahibi: false));
        var s = (await sahip.GetFromJsonAsync<KullaniciYaniti>("/api/v1/kullanici/ben"))!.Id;
        var k = (await kullanici.GetFromJsonAsync<KullaniciYaniti>("/api/v1/kullanici/ben"))!.Id;
        var sahipler = await new BildirimDeposu(ortam.Fabrika).SistemSahipleriAsync(default);
        Assert.Contains(s, sahipler);
        Assert.DoesNotContain(k, sahipler);
    }

    /// <summary>Genel koruma: hesap_id ya da kullanici_id taşıyan her tabloda RLS açık ve zorunlu (kırmızı çizgi 4).</summary>
    [VeriTabaniFact]
    public async Task Hesap_ve_kullanici_tablolarinin_hepsinde_rls_zorunlu()
    {
        await using var db = new VeriTabaniFabrikasi(VeriTabaniOrtami.SahipBaglantisi!).AcPiyasa();
        var eksik = await db.Database.SqlQuery<string>($"""
            SELECT c.relname AS "Value" FROM pg_class c JOIN pg_namespace n ON n.oid = c.relnamespace
            WHERE n.nspname = 'public' AND c.relkind = 'r'
              AND EXISTS (SELECT 1 FROM information_schema.columns k WHERE k.table_schema = 'public' AND k.table_name = c.relname AND k.column_name IN ('hesap_id', 'kullanici_id'))
              AND NOT (c.relrowsecurity AND c.relforcerowsecurity)
            """).ToListAsync();
        // Bilinçli istisnalar (migration notları): arka plan servislerinin keşif tabloları; yalnız kimlik taşır, tetikleyiciyle
        // kaynak satırın kapsamında güncellenir, uygulama rolü yalnız okur (aşağıda doğrulanır).
        string[] kesifTablolari = ["aktif_demolar", "bekleyen_geri_testler", "bildirim_abonelikleri", "sistem_sahipleri"];
        Assert.Equal(kesifTablolari, eksik.Order());
        foreach (var t in kesifTablolari)
            Assert.Equal(["SELECT"], await db.Database.SqlQuery<string>(
                $"SELECT privilege_type AS \"Value\" FROM information_schema.role_table_grants WHERE grantee = 'bitsoto_uygulama' AND table_name = {t}").ToListAsync());
        Assert.Contains("kullanici_ayarlari", await db.Database.SqlQuery<string>($"SELECT tablename AS \"Value\" FROM pg_policies").ToListAsync());
    }
}
