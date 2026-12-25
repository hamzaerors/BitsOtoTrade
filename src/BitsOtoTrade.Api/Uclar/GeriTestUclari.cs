using System.Security.Claims;
using BitsOtoTrade.Api.Guvenlik;
using BitsOtoTrade.Application.Rapor;
using BitsOtoTrade.Application.Zaman;
using BitsOtoTrade.Contracts;
using BitsOtoTrade.Domain.Islem;
using BitsOtoTrade.Domain.Seans;
using BitsOtoTrade.Infrastructure.Depolar;

namespace BitsOtoTrade.Api.Uclar;

/// <summary>
/// Ekrandan geriye dönük test (PRJ-0004 T26). API testi yalnız kaydeder; Worker çalıştırıp sonucu yazar (API geri test motoruna
/// ve dış veri kaynağına bağlanmaz). Testler kullanıcıya aittir: başkasının testi 404 döner (RLS).
/// </summary>
public static class GeriTestUclari
{
    public static void Esle(RouteGroupBuilder k)
    {
        var g = k.MapGroup("/geri-testler");
        g.MapGet("", async (ClaimsPrincipal p, GeriTestDeposu d, CancellationToken c) =>
            (await d.ListeAsync(p.KullaniciId(), c)).Select(Ozet)).Produces<GeriTestOzetiYaniti[]>();
        g.MapPost("", async (GeriTestIstegi istek, ClaimsPrincipal p, GeriTestDeposu d, ISaat saat, CancellationToken c) =>
        {
            var bugun = IstanbulSaati.TarihVeSaat(saat.SimdiUtc).Tarih;
            if (GeriTestKurallari.Dogrula(istek.Paylar ?? [], istek.Baslangic, istek.Bitis, istek.Tutar, istek.AlimOrani, bugun, out var talep) is { } hata)
                return Results.BadRequest(new HataYaniti(hata));
            var (secim, secimHatasi) = RaporDonusumu.Secim(istek.Ufuk, istek.Strateji, istek.BistFiltresi, istek.GeceTasima, istek.Moduller);
            if (secim is null) return Results.BadRequest(new HataYaniti(secimHatasi!));
            var id = await d.EkleAsync(p.KullaniciId(), talep! with { Strateji = secim }, saat.SimdiUtc, c);
            return id is null
                ? Results.Conflict(new HataYaniti("Bekleyen ya da çalışan bir testiniz var; bitmesini bekleyin."))
                : Results.Created($"/api/v1/geri-testler/{id}", new { Id = id });
        }).Produces(StatusCodes.Status201Created).Produces<HataYaniti>(StatusCodes.Status400BadRequest).Produces<HataYaniti>(StatusCodes.Status409Conflict);
        g.MapGet("/{id:long}", async (long id, ClaimsPrincipal p, GeriTestDeposu d, CancellationToken c) =>
        {
            if (await d.GetirAsync(p.KullaniciId(), id, c) is not { } x) return Results.NotFound();
            if (x.Rapor is not { } r) return Results.Conflict(new HataYaniti("Test henüz tamamlanmadı."));
            return Results.Ok(new GeriTestYaniti(Ozet(x.Ozet), r.VeriKaynagi, r.Baslangic, r.Bitis, r.IslemGunu, r.UyariSayisi,
                RaporDonusumu.Performans(r.Performans, r.Gunler),
                [.. r.Islemler.Select(i => new GidisDonusYaniti(i.Sembol, i.Alis, i.AlisFiyati, i.Satis, i.SatisFiyati, i.Adet, i.Brut, i.Komisyon, i.Net,
                    i.CikisNedeni, i.SatisSayisi, i.UyariId))],
                [.. r.Gerceklesmeler.Select((x, n) => new IslemYaniti(n + 1, x.Sembol, x.Yon, x.Adet, x.Fiyat, x.Komisyon, x.Zaman, x.Neden, x.UyariId))],
                [.. r.Olaylar.Select((o, n) => new RiskOlayiYaniti(n + 1, o.Zaman, o.Tur, o.Sembol, o.Aciklama))], r.Strateji,
                r.Kiyas?.AlTut, r.Kiyas?.Endeks));
        }).Produces<GeriTestYaniti>().Produces(StatusCodes.Status404NotFound).Produces<HataYaniti>(StatusCodes.Status409Conflict);
        g.MapGet("/{id:long}/mumlar/{sembol}", async (long id, string sembol, ClaimsPrincipal p, GeriTestDeposu d, CancellationToken c) =>
        {
            if (await d.GetirAsync(p.KullaniciId(), id, c) is not { Rapor: { } r }) return Results.NotFound();
            var kod = sembol.Trim().ToUpperInvariant();
            if (!r.Paylar.Contains(kod)) return Results.NotFound();
            return Results.Ok(r.Mumlar.Where(m => m.Sembol == kod)
                .Select(m => new MumYaniti(m.Baslangic, m.Acilis, m.EnYuksek, m.EnDusuk, m.Kapanis, m.Hacim, false)));
        }).Produces<MumYaniti[]>().Produces(StatusCodes.Status404NotFound);
        g.MapDelete("/{id:long}", async (long id, ClaimsPrincipal p, GeriTestDeposu d, CancellationToken c) =>
            await d.SilAsync(p.KullaniciId(), id, c) ? Results.NoContent() : Results.NotFound())
            .Produces(StatusCodes.Status204NoContent).Produces(StatusCodes.Status404NotFound);
    }

    private static GeriTestOzetiYaniti Ozet(GeriTestKaydiOzeti o) =>
        new(o.Id, Durum(o.Durum), o.Paylar, o.Baslangic, o.Bitis, o.Tutar, o.AlimOrani, o.Olusturma, o.Guncelleme, o.Hata,
            StratejiSecimi.UfukKodu((o.Strateji ?? StratejiSecimi.Varsayilan).Ufuk), StratejiSecimi.ProfilKodu((o.Strateji ?? StratejiSecimi.Varsayilan).Profil),
            (o.Strateji ?? StratejiSecimi.Varsayilan).BistFiltresi, (o.Strateji ?? StratejiSecimi.Varsayilan).GeceTasima,
            o.Strateji?.Moduller is { } m ? ModulKodu.Yaz(m) : null);

    private static string Durum(GeriTestDurumu d) => d switch
    {
        GeriTestDurumu.Bekliyor => "bekliyor",
        GeriTestDurumu.Calisiyor => "calisiyor",
        GeriTestDurumu.Tamamlandi => "tamamlandi",
        _ => "hata",
    };
}
