using System.Security.Claims;
using BitsOtoTrade.Api.Guvenlik;
using BitsOtoTrade.Application.Zaman;
using BitsOtoTrade.Contracts;
using BitsOtoTrade.Domain.Islem;
using BitsOtoTrade.Infrastructure.Depolar;
using BitsOtoTrade.Infrastructure.Veri.Kayitlar;

namespace BitsOtoTrade.Api.Uclar;

/// <summary>
/// Demo uçları (T14): başlatma, durdurma, para hareketi (R-15), R-04 sonrası bilinçli yeniden başlatma, durum ve geçmiş.
/// Yalnız Demo hesapta çalışır; gerçek hesapta otomatik işlem 2. fazdadır ve kullanıcının ayrı onayını ister.
/// </summary>
public static class DemoUclari
{
    public static void Esle(RouteGroupBuilder k)
    {
        var g = k.MapGroup("/hesaplar/{hesapId:guid}/demo");
        g.MapGet("", DurumAsync);
        g.MapPost("", BaslatAsync);
        g.MapPost("/durdur", async (Guid hesapId, ClaimsPrincipal p, HesapDeposu h, IslemDeposu d, RiskAyarlari a, ISaat saat, CancellationToken c) =>
        {
            if (await DemoHesabiAsync(p, hesapId, h, c) is null) return Results.NotFound();
            await d.OturumuBitirAsync(hesapId, "kullanıcı durdurdu", saat.SimdiUtc, a, c);
            return Results.NoContent();
        });
        // K-033: durdurma seçenekleri.
        g.MapPost("/alim-durdur", (Guid hesapId, ClaimsPrincipal p, HesapDeposu h, IslemDeposu d, RiskAyarlari a, ISaat saat, CancellationToken c) =>
            MotorIslemiAsync(hesapId, p, h, d, a, (m, durum) => m.AlimiDurdur(durum, saat.SimdiUtc), c));
        g.MapPost("/alim-ac", (Guid hesapId, ClaimsPrincipal p, HesapDeposu h, IslemDeposu d, RiskAyarlari a, ISaat saat, CancellationToken c) =>
            MotorIslemiAsync(hesapId, p, h, d, a, (m, durum) => m.AlimiAc(durum, saat.SimdiUtc), c));
        g.MapPost("/hepsini-sat", async (Guid hesapId, ClaimsPrincipal p, HesapDeposu h, IslemDeposu d, RiskAyarlari a, ISaat saat, CancellationToken c) =>
        {
            var bos = false;
            var sonuc = await MotorIslemiAsync(hesapId, p, h, d, a, (m, durum) =>
            {
                var olay = m.HepsiniSatVeDurdur(durum, saat.SimdiUtc);
                bos = durum.KapatmaTamam;
                return olay;
            }, c);
            // Satılacak pozisyon yoksa deneme hemen biter.
            if (bos) await d.OturumuBitirAsync(hesapId, "kullanıcı: hepsi satıldı ve durduruldu", saat.SimdiUtc, a, c);
            return sonuc;
        });
        g.MapPost("/para", async (Guid hesapId, ParaHareketiIstegi istek, ClaimsPrincipal p, HesapDeposu h, IslemDeposu d, RiskAyarlari a, ISaat saat, CancellationToken c) =>
        {
            if (await DemoHesabiAsync(p, hesapId, h, c) is null) return Results.NotFound();
            if (istek.Tutar == 0 || Math.Abs(istek.Tutar) > DemoKurallari.EnCokTutar) return Results.BadRequest(new HataYaniti("Geçersiz tutar."));
            var motor = new IslemMotoru(a);
            try
            {
                var oldu = await d.GuncelleAsync(hesapId, (_, durum) =>
                    new Application.Islem.IslemKaydi([], [motor.ParaHareketi(durum, istek.Tutar, saat.SimdiUtc)], istek.Tutar), c);
                return oldu ? Results.NoContent() : Results.Conflict(new HataYaniti("Çalışan Demo oturumu yok."));
            }
            catch (InvalidOperationException e) { return Results.BadRequest(new HataYaniti(e.Message)); }
        });
        g.MapPost("/yeniden-baslat", async (Guid hesapId, ClaimsPrincipal p, HesapDeposu h, IslemDeposu d, RiskAyarlari a, ISaat saat, CancellationToken c) =>
        {
            if (await DemoHesabiAsync(p, hesapId, h, c) is null) return Results.NotFound();
            var motor = new IslemMotoru(a);
            try
            {
                var oldu = await d.GuncelleAsync(hesapId, (_, durum) => new Application.Islem.IslemKaydi([], [motor.YenidenBaslat(durum, saat.SimdiUtc)]), c);
                return oldu ? Results.NoContent() : Results.Conflict(new HataYaniti("Çalışan Demo oturumu yok."));
            }
            catch (InvalidOperationException e) { return Results.BadRequest(new HataYaniti(e.Message)); }
        });
        g.MapGet("/oturumlar", async (Guid hesapId, ClaimsPrincipal p, HesapDeposu h, IslemDeposu d, CancellationToken c) =>
            await DemoHesabiAsync(p, hesapId, h, c) is null ? Results.NotFound()
                : Results.Ok((await d.OturumlarAsync(hesapId, c)).Select(Oturum)));
        g.MapGet("/islemler", async (Guid hesapId, long? oturum, ClaimsPrincipal p, HesapDeposu h, IslemDeposu d, CancellationToken c) =>
        {
            if (await DemoHesabiAsync(p, hesapId, h, c) is null) return Results.NotFound();
            var id = oturum ?? (await d.SonDurumAsync(hesapId, c))?.Oturum.Id;
            if (id is null) return Results.Ok(Array.Empty<IslemYaniti>());
            return Results.Ok((await d.IslemlerAsync(hesapId, id.Value, c)).Select(i =>
                new IslemYaniti(i.Id, i.Sembol, Yon((IslemYonu)i.Yon), i.Adet, i.Fiyat, i.Komisyon, i.Zaman, i.Neden, i.UyariId)));
        });
        g.MapGet("/gunluk", async (Guid hesapId, long? oturum, ClaimsPrincipal p, HesapDeposu h, IslemDeposu d, CancellationToken c) =>
        {
            if (await DemoHesabiAsync(p, hesapId, h, c) is null) return Results.NotFound();
            var id = oturum ?? (await d.SonDurumAsync(hesapId, c))?.Oturum.Id;
            if (id is null) return Results.Ok(Array.Empty<GunlukSonucYaniti>());
            return Results.Ok((await d.GunlukSonuclarAsync(hesapId, id.Value, c)).Select(x =>
                new GunlukSonucYaniti(x.Gun, x.GunBasi, x.Son, x.EnYuksek, x.EnDusuk, x.Zirve)));
        });
        g.MapGet("/olaylar", async (Guid hesapId, long? oturum, int? adet, ClaimsPrincipal p, HesapDeposu h, IslemDeposu d, CancellationToken c) =>
        {
            if (await DemoHesabiAsync(p, hesapId, h, c) is null) return Results.NotFound();
            var id = oturum ?? (await d.SonDurumAsync(hesapId, c))?.Oturum.Id;
            if (id is null) return Results.Ok(Array.Empty<RiskOlayiYaniti>());
            return Results.Ok((await d.OlaylarAsync(hesapId, id.Value, Math.Clamp(adet ?? 200, 1, 2000), c)).Select(o =>
                new RiskOlayiYaniti(o.Id, o.Zaman, ((RiskOlayiTuru)o.Tur).ToString(), o.Sembol, o.Aciklama, o.Tutar, o.Sinir)));
        });
    }

    private static async Task<IResult> BaslatAsync(Guid hesapId, DemoBaslatIstegi istek, ClaimsPrincipal p, HesapDeposu h, KimlikDeposu k,
        IslemDeposu d, ISaat saat, CancellationToken c)
    {
        if (await DemoHesabiAsync(p, hesapId, h, c) is null) return Results.NotFound();
        var kullanici = await k.KullaniciAsync(p.KullaniciId(), c);
        if (kullanici is null) return Results.NotFound();
        var an = saat.SimdiUtc;
        try
        {
            var id = await d.OturumBaslatAsync(hesapId, istek.Tutar, an, DemoKurallari.BitisSiniri(an, kullanici.SistemSahibi), c);
            return Results.Created($"/api/v1/hesaplar/{hesapId}/demo", new { Id = id });
        }
        catch (ArgumentOutOfRangeException e) { return Results.BadRequest(new HataYaniti(e.Message.Split(" (Parameter")[0])); }
        catch (InvalidOperationException e) { return Results.Conflict(new HataYaniti(e.Message)); }
        catch (Microsoft.EntityFrameworkCore.DbUpdateException) { return Results.Conflict(new HataYaniti("Bu hesapta çalışan bir Demo oturumu var.")); }
    }

    private static async Task<IResult> DurumAsync(Guid hesapId, ClaimsPrincipal p, HesapDeposu h, IslemDeposu d, RiskAyarlari a, IConfiguration ayar, CancellationToken c)
    {
        if (await DemoHesabiAsync(p, hesapId, h, c) is null) return Results.NotFound();
        if (await d.SonDurumAsync(hesapId, c) is not { } son) return Results.NotFound();
        var (oturum, durum) = son;
        var deger = durum.Deger(a);
        // İlk mumdan önce gün başı henüz kurulmadı: o anki tutar gösterilir (sınırlar ondan hesaplanır).
        var gunBasi = durum.Gun is null ? deger : durum.GunBasiTutari;
        var pozisyonlar = durum.Pozisyonlar.Values.OrderBy(x => x.Sembol.Kod).Select(x => new PozisyonYaniti(x.Sembol.Kod, x.Adet, x.OrtalamaMaliyet,
            x.SonFiyat, x.Stop, Math.Round(x.Adet * (x.SonFiyat * (1 - a.Komisyon - a.Kayma) - x.OrtalamaMaliyet), 2), x.GirisZamani, x.UyariId)).ToList();
        var bekleyenler = durum.Bekleyenler.Select(e => new BekleyenEmirYaniti(e.Sembol.Kod, Yon(e.Yon), e.Adet, e.LimitFiyat, e.Verilis, e.Neden)).ToList();
        return Results.Ok(new DemoDurumuYaniti(Oturum(oturum), oturum.Bitis is null, Math.Round(deger, 2), Math.Round(durum.Nakit, 2), durum.YatirimTutari,
            Math.Round(durum.Zirve, 2), Math.Round(gunBasi, 2), durum.Gun is null ? 0 : Math.Round(durum.GunKari(a), 6), durum.KorumaCizgisi,
            Math.Round(gunBasi * (1 - a.GunlukKayipSiniri), 2), Math.Round(durum.Zirve * (1 - a.ToplamKayipSiniri), 2),
            durum.GunKapandi, durum.GunKapanisNedeni, durum.Durduruldu, durum.BugunAlim, pozisyonlar, bekleyenler,
            (ayar["Veri:Kaynak"] ?? "yapay") == "yapay", durum.AlimDurduruldu, durum.Kapatiliyor));
    }

    /// <summary>Durumu kilitli okuyup motor işlemini uygular; çalışan oturum yoksa 409, işlem kuralı reddederse 400.</summary>
    private static async Task<IResult> MotorIslemiAsync(Guid hesapId, ClaimsPrincipal p, HesapDeposu h, IslemDeposu d, RiskAyarlari a,
        Func<IslemMotoru, HesapDurumu, RiskOlayi> islem, CancellationToken c)
    {
        if (await DemoHesabiAsync(p, hesapId, h, c) is null) return Results.NotFound();
        var motor = new IslemMotoru(a);
        try
        {
            var oldu = await d.GuncelleAsync(hesapId, (_, durum) => new Application.Islem.IslemKaydi([], [islem(motor, durum)]), c);
            return oldu ? Results.NoContent() : Results.Conflict(new HataYaniti("Çalışan Demo oturumu yok."));
        }
        catch (InvalidOperationException e) { return Results.BadRequest(new HataYaniti(e.Message)); }
    }

    private static DemoOturumuYaniti Oturum(DemoOturumuKaydi o) =>
        new(o.Id, o.BaslangicTutari, o.Baslangic, o.BitisSiniri, o.Bitis, o.BitisNedeni, o.SonucTutari);

    private static string Yon(IslemYonu y) => y == IslemYonu.Al ? "al" : "sat";

    /// <summary>Hesap kullanıcınınsa ve Demo ise kaydı; değilse null (başkasının hesabı 404 döner).</summary>
    private static async Task<HesapKaydi?> DemoHesabiAsync(ClaimsPrincipal p, Guid hesapId, HesapDeposu h, CancellationToken c) =>
        (await h.KullanicininHesaplariAsync(p.KullaniciId(), c)).SingleOrDefault(x => x.Id == hesapId && x.Tur == HesapTuru.Demo);
}
