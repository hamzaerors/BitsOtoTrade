using System.Security.Claims;
using System.Text.Json;
using BitsOtoTrade.Analysis.Uyarilar;
using BitsOtoTrade.Api.Guvenlik;
using BitsOtoTrade.Application.Bildirim;
using BitsOtoTrade.Application.Zaman;
using BitsOtoTrade.Contracts;
using BitsOtoTrade.Domain.Islem;
using BitsOtoTrade.Infrastructure.Depolar;

namespace BitsOtoTrade.Api.Uclar;

/// <summary>
/// Ayarlar ekranı (PRJ-0004 T11). Uyarı filtresi kullanıcı başınadır ve geçmişiyle saklanır. Risk ve analiz parametreleri
/// burada yalnız okunur: değiştirmek kullanıcı onayı ve test ister (kırmızı çizgi 2), ekrandan değiştirilemez.
/// </summary>
public static class AyarUclari
{
    public static void Esle(RouteGroupBuilder k)
    {
        k.MapGet("/profil/uyari-filtresi", async (ClaimsPrincipal p, KullaniciAyarDeposu d, CancellationToken c) =>
            Yanit(await FiltreAsync(p.KullaniciId(), d, c)));
        k.MapPut("/profil/uyari-filtresi", async (UyariFiltresiIstegi istek, ClaimsPrincipal p, KullaniciAyarDeposu d, ISaat saat, CancellationToken c) =>
        {
            var f = new UyariFiltresi(istek.EnDusukPuan, istek.YalnizGuclu, [.. (istek.Dilimler ?? []).Distinct()]);
            if (!f.GecerliMi(out var hata)) return Results.BadRequest(new HataYaniti(hata!));
            await d.YazAsync(p.KullaniciId(), UyariFiltresi.Anahtar, f, saat.SimdiUtc, c);
            return Results.Ok(Yanit(f));
        }).Produces<UyariFiltresiYaniti>().Produces<HataYaniti>(StatusCodes.Status400BadRequest);
        k.MapGet("/profil/uyari-filtresi/gecmis", async (ClaimsPrincipal p, KullaniciAyarDeposu d, CancellationToken c) =>
            (await d.GecmisAsync(p.KullaniciId(), UyariFiltresi.Anahtar, 20, c)).Select(g =>
                new AyarDegisikligiYaniti(g.Zaman, g.EskiDeger is null ? null : Ozet(g.EskiDeger), Ozet(g.YeniDeger))));
        k.MapGet("/ayarlar/parametreler", (RiskAyarlari r) => Parametreler(r, UyariAyarlari.Varsayilan));
    }

    public static async Task<UyariFiltresi> FiltreAsync(Guid kullanici, KullaniciAyarDeposu d, CancellationToken c) =>
        await d.OkuAsync<UyariFiltresi>(kullanici, UyariFiltresi.Anahtar, c) ?? UyariFiltresi.Varsayilan;

    private static UyariFiltresiYaniti Yanit(UyariFiltresi f) =>
        new(f.EnDusukPuan, f.YalnizGuclu, f.Dilimler, UyariAyarlari.Varsayilan.Esik, UyariAyarlari.Varsayilan.GucluEsigi);

    /// <summary>Geçmiş satırı için okunur özet: "en düşük 70 · yalnız güçlü · 5dk, 1s".</summary>
    internal static string Ozet(string json)
    {
        var f = JsonSerializer.Deserialize<UyariFiltresi>(json)!;
        return $"en düşük {f.EnDusukPuan:0.#}{(f.YalnizGuclu ? " · yalnız güçlü" : "")} · {string.Join(", ", f.Dilimler)}";
    }

    internal static IReadOnlyList<ParametreYaniti> Parametreler(RiskAyarlari r, UyariAyarlari u) =>
    [
        new("risk", "R-03", "Günlük kayıp sınırı (gün başına göre)", r.GunlukKayipSiniri, "oran"),
        new("risk", "R-04", "Toplam kayıp sınırı (zirveye göre)", r.ToplamKayipSiniri, "oran"),
        new("risk", "R-05", "Koruma çizgisinin kurulduğu gün içi kâr", r.KorumaEsigi, "oran"),
        new("risk", "R-05", "Koruma çizgisinin zirve kârdan geri verme payı", r.KorumaGeriVerme, "oran"),
        new("risk", "R-06", "Yarı satışın yapıldığı kâr", r.KismiSatisEsigi, "oran"),
        new("risk", "R-11", "İşlem başına risk", r.IslemBasiRisk, "oran"),
        new("risk", "K-032", "Açık risk tavanı", r.AcikRiskTavani, "oran"),
        new("risk", "R-10", "Stopun başaşa çekildiği kâr (R)", r.BasabasRKati, "kat"),
        new("risk", "R-10", "Giriş ile stop arası en çok", r.StopEnCok, "oran"),
        new("risk", "R-12", "Eşzamanlı en çok pozisyon", r.EnCokPozisyon, "adet"),
        new("risk", "R-13", "Günde en çok alım", r.GunlukEnCokAlim, "adet"),
        new("risk", "R-14", "Limit alım payı (son fiyatın üstü)", r.LimitPayi, "oran"),
        new("risk", "R-14", "Dolmayan limit alımın iptali", r.EmirIptalMum, "mum"),
        new("risk", "R-08", "Aracı kurum komisyonu", r.KomisyonOrani, "hassasoran"),
        new("risk", "R-08", "BSMV (komisyon üzerinden)", r.Bsmv, "oran"),
        new("risk", "R-08", "Borsa payı", r.BorsaPayi, "hassasoran"),
        new("risk", "R-08", "Bir yönde toplam maliyet", r.Komisyon, "hassasoran"),
        new("risk", "R-08", "Kayma (alışta, fiyat adımı)", r.KaymaAdimi, "adim"),
        new("risk", "Piyasa", "Tavana bu kadar yakınsa alım yok", r.TavanYakinligi, "oran"),
        new("risk", "Piyasa", "En düşük ortalama günlük işlem tutarı", r.LikiditeEsigi, "tl"),
        new("analiz", "Uyarı", "Uyarı üretim eşiği", u.Esik, "puan"),
        new("analiz", "Uyarı", "Güçlü uyarı eşiği", u.GucluEsigi, "puan"),
        new("analiz", "Puan", "Tetik (formasyon) ağırlığı", u.TetikAgirligi, "puan"),
        new("analiz", "Puan", "Trend ağırlığı", u.TrendAgirligi, "puan"),
        new("analiz", "Puan", "RSI ağırlığı", u.RsiAgirligi, "puan"),
        new("analiz", "Puan", "MACD histogram ağırlığı", u.MacdHistogramAgirligi, "puan"),
        new("analiz", "Puan", "Hacim ağırlığı", u.HacimAgirligi, "puan"),
        new("analiz", "Puan", "Üst dilim uyumu ağırlığı", u.UstDilimAgirligi, "puan"),
        new("analiz", "Gösterge", "Hacim onayı (ortalamanın katı)", u.HacimKati, "kat"),
        new("analiz", "Gösterge", "Formasyon güven eşiği", u.FormasyonGuvenEsigi, "oran"),
        new("analiz", "Gösterge", "RSI aşırı alım", u.RsiAsiriAlim, "puan"),
        new("analiz", "Gösterge", "RSI aşırı satım", u.RsiAsiriSatim, "puan"),
        new("analiz", "Seviye", "Stop (ATR katı)", u.StopAtrKati, "kat"),
        new("analiz", "Seviye", "Stop en az", u.StopEnAz, "oran"),
        new("analiz", "Seviye", "Stop en çok", u.StopEnCok, "oran"),
        new("analiz", "Seviye", "İlk hedef (riskin katı)", u.HedefRiskKati, "kat"),
    ];
}
