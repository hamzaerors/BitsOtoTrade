using System.Security.Claims;
using BitsOtoTrade.Analysis.Formasyonlar;
using BitsOtoTrade.Analysis.Uyarilar;
using BitsOtoTrade.Api.Guvenlik;
using BitsOtoTrade.Application.Analiz;
using BitsOtoTrade.Application.Veri;
using BitsOtoTrade.Application.Zaman;
using BitsOtoTrade.Contracts;
using BitsOtoTrade.Domain.Piyasa;
using BitsOtoTrade.Domain.Seans;
using BitsOtoTrade.Infrastructure.Depolar;
using BitsOtoTrade.Infrastructure.Isletim;
using BitsOtoTrade.Infrastructure.Veri.Kayitlar;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.BearerToken;
using Microsoft.Extensions.Options;

namespace BitsOtoTrade.Api.Uclar;

/// <summary>/api/v1 uçları. İstemciler yalnız bunları kullanır; veritabanına ya da motora doğrudan erişmez (K-025).</summary>
public static class Uclar
{
    public const string CerezSemasi = "Cerez";
    public const string BelirtecSemasi = "Belirtec";
    public const string GirisSiniri = "giris";

    public static void Esle(WebApplication app)
    {
        var v1 = app.MapGroup("/api/v1");
        v1.MapGet("/saglik", () => new SaglikYaniti("hazir", "v1")).AllowAnonymous();
        // Canlılık: süreç ayakta mı (yeniden başlatma kararı). Hazırlık: istek almaya hazır mı (veritabanı, şema, saat).
        // Anonimdir; yanıtta bağlantı dizesi, sunucu adı ya da kullanıcı verisi yoktur.
        var baslangic = DateTimeOffset.UtcNow;
        v1.MapGet("/saglik/canli", () => new CanlilikYaniti("canli", UygulamaSurumu.Metin, baslangic)).AllowAnonymous();
        v1.MapGet("/saglik/hazir", async (HazirlikDenetimi d, CancellationToken c) =>
        {
            var k = await d.CalistirAsync(c);
            var durum = k.Any(x => x.Durum == KontrolDurumu.Hata) ? "hazir-degil" : k.Any(x => x.Durum == KontrolDurumu.Uyari) ? "uyari" : "hazir";
            var yanit = new HazirlikYaniti(durum, UygulamaSurumu.Metin,
                [.. k.Select(x => new KontrolYaniti(x.Ad, x.Durum.ToString().ToLowerInvariant(), x.Aciklama))]);
            return durum == "hazir-degil" ? Results.Json(yanit, statusCode: StatusCodes.Status503ServiceUnavailable) : Results.Ok(yanit);
        }).Produces<HazirlikYaniti>().Produces<HazirlikYaniti>(StatusCodes.Status503ServiceUnavailable).AllowAnonymous();

        // ---- Kurulum ve oturum (hız sınırlı) ----
        var acik = v1.MapGroup("").AllowAnonymous().RequireRateLimiting(GirisSiniri);
        acik.MapPost("/kurulum/kullanici", KurulumAsync).Produces<KurulumYaniti>().Produces<HataYaniti>(StatusCodes.Status400BadRequest).Produces(StatusCodes.Status404NotFound).Produces<HataYaniti>(StatusCodes.Status409Conflict);
        acik.MapPost("/kurulum/totp-onay", TotpOnayAsync).Produces(StatusCodes.Status204NoContent).Produces<HataYaniti>(StatusCodes.Status401Unauthorized);
        acik.MapPost("/oturum/giris", GirisAsync).Produces<Microsoft.AspNetCore.Authentication.BearerToken.AccessTokenResponse>().Produces<HataYaniti>(StatusCodes.Status401Unauthorized);
        acik.MapPost("/oturum/yenile", YenileAsync).Produces<Microsoft.AspNetCore.Authentication.BearerToken.AccessTokenResponse>().Produces(StatusCodes.Status401Unauthorized);
        v1.MapGet("/oturum/secenekler", (KimlikServisi k) => new OturumSecenekleriYaniti(k.IkiAdimZorunlu)).AllowAnonymous();

        // ---- Oturum gerektirenler ----
        var k = v1.MapGroup("").RequireAuthorization();
        // Çıkış bu oturumu (tumu=true ise kullanıcının bütün oturumlarını) iptal eder: eski çerez, erişim ve yenileme belirteci geçersizleşir.
        k.MapPost("/oturum/cikis", async (bool? tumu, HttpContext h, OturumDeposu oturumlar, OturumDenetimi denetim, ISaat saat, CancellationToken c) =>
        {
            var iptaller = await oturumlar.IptalAsync(h.User.KullaniciId(), tumu == true ? null : h.User.OturumId(), saat.SimdiUtc, c);
            denetim.Dusur(iptaller);
            if (h.User.Identity?.AuthenticationType == CerezSemasi) await h.SignOutAsync(CerezSemasi);
            return Results.NoContent();
        }).Produces(StatusCodes.Status204NoContent);
        // Kullanıcının kendi 2FA ayarı (Profil). Zorunluyken kapatma reddedilir.
        k.MapGet("/profil/iki-adim", async (ClaimsPrincipal p, KimlikDeposu d, KimlikServisi ks, CancellationToken c) =>
            await d.KullaniciAsync(p.KullaniciId(), c) is { } u ? Results.Ok(new IkiAdimDurumuYaniti(KimlikServisi.IkiAdimAcik(u), ks.IkiAdimZorunlu)) : Results.NotFound())
            .Produces<IkiAdimDurumuYaniti>().Produces(StatusCodes.Status404NotFound);
        k.MapPost("/profil/iki-adim/baslat", async (IkiAdimBaslatIstegi istek, ClaimsPrincipal p, KimlikServisi ks, CancellationToken c) =>
        {
            try { return Results.Ok(await ks.IkiAdimBaslatAsync(p.KullaniciId(), istek.Parola, c)); }
            catch (KimlikHatasi e) { return Results.BadRequest(new HataYaniti(e.Message)); }
        }).RequireRateLimiting(GirisSiniri).Produces<IkiAdimKurulumYaniti>().Produces<HataYaniti>(StatusCodes.Status400BadRequest);
        k.MapPost("/profil/iki-adim/onayla", async (IkiAdimOnayIstegi istek, ClaimsPrincipal p, KimlikServisi ks, CancellationToken c) =>
        {
            try { await ks.IkiAdimOnaylaAsync(p.KullaniciId(), istek.Kod, c); return Results.NoContent(); }
            catch (KimlikHatasi e) { return Results.BadRequest(new HataYaniti(e.Message)); }
        }).RequireRateLimiting(GirisSiniri).Produces(StatusCodes.Status204NoContent).Produces<HataYaniti>(StatusCodes.Status400BadRequest);
        k.MapPost("/profil/iki-adim/kapat", async (IkiAdimKapatIstegi istek, ClaimsPrincipal p, KimlikServisi ks, CancellationToken c) =>
        {
            try { await ks.IkiAdimKapatAsync(p.KullaniciId(), istek.Parola, istek.Kod, c); return Results.NoContent(); }
            catch (KimlikHatasi e) { return Results.BadRequest(new HataYaniti(e.Message)); }
        }).RequireRateLimiting(GirisSiniri).Produces(StatusCodes.Status204NoContent).Produces<HataYaniti>(StatusCodes.Status400BadRequest);
        k.MapGet("/kullanici/ben", async (ClaimsPrincipal p, KimlikDeposu d, CancellationToken c) =>
            await d.KullaniciAsync(p.KullaniciId(), c) is { } u ? Results.Ok(new KullaniciYaniti(u.Id, u.Ad, u.EPosta)) : Results.NotFound()).Produces<KullaniciYaniti>().Produces(StatusCodes.Status404NotFound);

        k.MapGet("/hesaplar", async (ClaimsPrincipal p, HesapDeposu d, CancellationToken c) =>
            (await d.KullanicininHesaplariAsync(p.KullaniciId(), c)).Select(Donusum.Hesap));
        k.MapPost("/hesaplar", HesapAcAsync).Produces<HesapYaniti>(StatusCodes.Status201Created).Produces<HataYaniti>(StatusCodes.Status400BadRequest);
        k.MapGet("/hesaplar/{hesapId:guid}/izleme", IzlemeAsync).Produces<IzlemeYaniti[]>().Produces(StatusCodes.Status404NotFound);
        k.MapPut("/hesaplar/{hesapId:guid}/izleme/{sembol}", IzlemeyeEkleAsync).Produces(StatusCodes.Status204NoContent).Produces<HataYaniti>(StatusCodes.Status400BadRequest).Produces(StatusCodes.Status404NotFound);
        k.MapDelete("/hesaplar/{hesapId:guid}/izleme/{sembol}", async (Guid hesapId, string sembol, ClaimsPrincipal p, HesapDeposu d, IslemDeposu islem, CancellationToken c) =>
        {
            if (!await SahipMi(p, hesapId, d, c) || !SembolMu(sembol, out var s)) return Results.NotFound();
            // Elde ya da emirde olan pay çıkarılırsa analiz akışı o payı bırakır; stop, emir iptali ve gün sonu kapatma
            // çalışmaz. Önce pozisyon kapanmalı (ya da Demo durdurulmalı).
            if (await islem.SonDurumAsync(hesapId, c) is { } son && son.Oturum.Bitis is null
                && (son.Durum.Pozisyonlar.ContainsKey(s) || son.Durum.Bekleyenler.Any(e => e.Sembol == s)))
                return Results.Conflict(new HataYaniti($"{s} Demo'da elde ya da emirde; pozisyon kapanmadan izleme listesinden çıkarılamaz."));
            await d.IzlemedenCikarAsync(hesapId, s, c);
            return Results.NoContent();
        }).Produces(StatusCodes.Status204NoContent).Produces(StatusCodes.Status404NotFound).Produces<HataYaniti>(StatusCodes.Status409Conflict);

        DemoUclari.Esle(k);
        AyarUclari.Esle(k);
        GeriTestUclari.Esle(k);

        k.MapGet("/paylar/{sembol}/mumlar", MumlarAsync).Produces<MumYaniti[]>().Produces<HataYaniti>(StatusCodes.Status400BadRequest);
        k.MapGet("/paylar/{sembol}/formasyonlar", FormasyonlarAsync).Produces<FormasyonYaniti[]>().Produces<HataYaniti>(StatusCodes.Status400BadRequest);
        k.MapGet("/paylar/{sembol}/ozet", OzetAsync).Produces<GenelDurumYaniti>().Produces<HataYaniti>(StatusCodes.Status400BadRequest).Produces(StatusCodes.Status404NotFound);
        k.MapGet("/paylar/{sembol}/gostergeler", GostergelerAsync).Produces<GostergeYaniti>().Produces<HataYaniti>(StatusCodes.Status400BadRequest);
        k.MapGet("/uyarilar", UyarilarAsync).Produces<UyariYaniti[]>();
        k.MapGet("/servis", ServisAsync).Produces<ServisDurumuYaniti>();
        k.MapGet("/rapor/uyari-basarisi", UyariBasarisiAsync).Produces<UyariBasariRaporuYaniti>();
        k.MapGet("/rapor/basari-kapisi", BasariKapisiAsync).Produces<BasariKapisiYaniti>().Produces(StatusCodes.Status404NotFound);

        // ---- Bildirim tercihleri (G-07): varsayılan kapalı; kullanıcı profilden açar ----
        k.MapGet("/profil/bildirim", async (ClaimsPrincipal p, BildirimDeposu d, IConfiguration ayar, CancellationToken c) =>
            new BildirimTercihleriYaniti(await d.TercihlerAsync(p.KullaniciId(), c), ayar["Bildirim:VapidAcik"], SmsHazir: false));
        k.MapPut("/profil/bildirim/{kanal}", async (string kanal, TercihIstegi istek, ClaimsPrincipal p, BildirimDeposu d, CancellationToken c) =>
        {
            if (!Application.Bildirim.Kanal.Hepsi.Contains(kanal)) return Results.NotFound();
            if (kanal == Application.Bildirim.Kanal.Sms && istek.Acik) return Results.BadRequest(new HataYaniti("SMS sağlayıcısı henüz seçilmedi."));
            await d.TercihYazAsync(p.KullaniciId(), kanal, istek.Acik, c);
            return Results.NoContent();
        }).Produces(StatusCodes.Status204NoContent).Produces<HataYaniti>(StatusCodes.Status400BadRequest).Produces(StatusCodes.Status404NotFound);
        k.MapPost("/profil/tarayici-aboneligi", async (TarayiciAboneligiIstegi istek, ClaimsPrincipal p, BildirimDeposu d, ISaat saat, CancellationToken c) =>
        {
            if (!Uri.TryCreate(istek.Adres, UriKind.Absolute, out var adres) || adres.Scheme != Uri.UriSchemeHttps || istek.Adres.Length > 1000)
                return Results.BadRequest(new HataYaniti("Geçersiz tarayıcı aboneliği: adres HTTPS olmalı."));
            if (!Application.Bildirim.AbonelikDogrulama.GecerliMi(istek.P256dh, istek.Auth, out var anahtarHatasi))
                return Results.BadRequest(new HataYaniti($"Geçersiz tarayıcı aboneliği: {anahtarHatasi}"));
            await d.TarayiciAboneligiEkleAsync(p.KullaniciId(), istek.Adres, istek.P256dh, istek.Auth, saat.SimdiUtc, c);
            return Results.NoContent();
        }).Produces(StatusCodes.Status204NoContent).Produces<HataYaniti>(StatusCodes.Status400BadRequest);
        k.MapDelete("/profil/tarayici-aboneligi", async (string adres, ClaimsPrincipal p, BildirimDeposu d, CancellationToken c) =>
        {
            await d.TarayiciAboneliginiSilAsync(p.KullaniciId(), adres, c);
            return Results.NoContent();
        }).Produces(StatusCodes.Status204NoContent);
        k.MapGet("/ortam", async (VeriKaynagiBilgisi vk, CancellationToken c) =>
        {
            var kaynak = await vk.KaynakAsync(c);
            return new OrtamYaniti(kaynak, VeriKaynagiBilgisi.YapayMi(kaynak));
        });
    }

    private static async Task<IResult> KurulumAsync(KurulumIstegi istek, HttpRequest h, KimlikServisi kimlik, CancellationToken c)
    {
        if (!kimlik.KurulumAnahtariDogruMu(h.Headers["X-Kurulum-Anahtari"])) return Results.NotFound();
        try { return Results.Ok(await kimlik.KullaniciKurAsync(istek, c)); }
        catch (KimlikHatasi e) { return Results.BadRequest(new HataYaniti(e.Message)); }
        catch (Microsoft.EntityFrameworkCore.DbUpdateException) { return Results.Conflict(new HataYaniti("Bu e-posta zaten kayıtlı.")); }
    }

    private static async Task<IResult> TotpOnayAsync(TotpOnayIstegi istek, KimlikServisi kimlik, CancellationToken c)
    {
        try { await kimlik.TotpOnaylaAsync(istek, c); return Results.NoContent(); }
        catch (KimlikHatasi e) { return Results.Json(new HataYaniti(e.Message), statusCode: StatusCodes.Status401Unauthorized); }
    }

    private static async Task<IResult> GirisAsync(GirisIstegi istek, KimlikServisi kimlik, OturumDeposu oturumlar, ISaat saat, CancellationToken c)
    {
        var k = await kimlik.DogrulaAsync(istek.EPosta, istek.Parola, istek.Kod, onayGerekli: true, c);
        if (k is null) return Results.Json(new HataYaniti("E-posta, parola ya da kod hatalı."), statusCode: StatusCodes.Status401Unauthorized);
        var mobil = istek.Istemci == "mobil";
        var oturum = await oturumlar.AcAsync(k.Id, mobil ? "mobil" : "web", saat.SimdiUtc, c);
        var sema = mobil ? BelirtecSemasi : CerezSemasi;
        return Results.SignIn(KimlikServisi.Kimlik(k, sema, oturum), authenticationScheme: sema);
    }

    /// <summary>Mobil yenileme belirteci: geçerliyse ve kullanıcı hâlâ etkinse yeni erişim belirteci verilir.</summary>
    private static async Task<IResult> YenileAsync(YenilemeIstegi istek, IOptionsMonitor<BearerTokenOptions> secenek, KimlikDeposu d, OturumDeposu oturumlar, ISaat saat, CancellationToken c)
    {
        var bilet = secenek.Get(BelirtecSemasi).RefreshTokenProtector.Unprotect(istek.YenilemeBelirteci);
        if (bilet?.Properties.ExpiresUtc is not { } bitis || bitis < saat.SimdiUtc || bilet.Principal.Identity?.IsAuthenticated != true)
            return Results.Challenge(authenticationSchemes: [BelirtecSemasi]);
        var kullanici = await d.KullaniciAsync(bilet.Principal.KullaniciId(), c);
        if (kullanici is null || !kullanici.TotpOnayli) return Results.Challenge(authenticationSchemes: [BelirtecSemasi]);
        // Çıkışta iptal edilen oturumun yenileme belirteci yeni belirteç alamaz (PRJ-0004 T14).
        if (bilet.Principal.OturumId() is not { } oturum || !await oturumlar.YenileAsync(kullanici.Id, oturum, saat.SimdiUtc, c))
            return Results.Challenge(authenticationSchemes: [BelirtecSemasi]);
        return Results.SignIn(KimlikServisi.Kimlik(kullanici, BelirtecSemasi, oturum), authenticationScheme: BelirtecSemasi);
    }

    private static async Task<IResult> HesapAcAsync(HesapIstegi istek, ClaimsPrincipal p, HesapDeposu d, ISaat saat, CancellationToken c)
    {
        // Kırmızı çizgi 1: gerçek hesap 2. fazdadır ve açılması kullanıcının ayrı onayını ister; API'den açılmaz.
        if (istek.Tur != "demo") return Results.BadRequest(new HataYaniti("Şimdilik yalnız Demo hesap açılabilir (gerçek hesap 2. fazda)."));
        if (istek.YatirimTutari <= 0) return Results.BadRequest(new HataYaniti("Yatırım tutarı pozitif olmalı."));
        var id = await d.HesapOlusturAsync(p.KullaniciId(), istek.Ad, HesapTuru.Demo, istek.YatirimTutari, saat.SimdiUtc, c);
        return Results.Created($"/api/v1/hesaplar/{id}", Donusum.Hesap((await d.HesapAsync(id, c))!));
    }

    private static async Task<IResult> IzlemeyeEkleAsync(Guid hesapId, string sembol, IzlemeIstegi istek, ClaimsPrincipal p, HesapDeposu d, ISaat saat, CancellationToken c)
    {
        if (!await SahipMi(p, hesapId, d, c)) return Results.NotFound();
        if (!SembolMu(sembol, out var s)) return Results.BadRequest(new HataYaniti("Geçersiz pay kodu."));
        try
        {
            await d.IzlemeyeEkleAsync(hesapId, s, istek.AlimOrani, saat.SimdiUtc, c);
            return Results.NoContent();
        }
        catch (Exception e) when (e is InvalidOperationException or ArgumentOutOfRangeException)
        {
            return Results.BadRequest(new HataYaniti(e.Message));
        }
    }

    private static async Task<IResult> MumlarAsync(string sembol, string? dilim, int? adet, IMumDeposu d, ISaat saat, CancellationToken c)
    {
        if (!SembolMu(sembol, out var s) || Donusum.Dilim(dilim) is not { } z) return Results.BadRequest(new HataYaniti("Geçersiz pay ya da dilim."));
        var mumlar = await d.SonMumlarAsync(s, z, Math.Clamp(adet ?? 300, 1, 1000), saat.SimdiUtc, c);
        return Results.Ok(mumlar.Select(Donusum.Mum));
    }

    private static async Task<IResult> FormasyonlarAsync(string sembol, string? dilim, int? gun, FormasyonDeposu d, ISaat saat, CancellationToken c)
    {
        if (!SembolMu(sembol, out var s) || Donusum.Dilim(dilim) is not { } z) return Results.BadRequest(new HataYaniti("Geçersiz pay ya da dilim."));
        var kayitlar = await d.OkuAsync(s, z, saat.SimdiUtc.AddDays(-Math.Clamp(gun ?? 5, 1, 365)), c);
        return Results.Ok(kayitlar.Select(Donusum.Formasyon));
    }

    private static async Task<IResult> OzetAsync(string sembol, string? dilim, IMumDeposu d, ISaat saat, VeriKaynagiBilgisi vk, CancellationToken c)
    {
        if (!SembolMu(sembol, out var s) || Donusum.Dilim(dilim ?? "1g") is not { } z) return Results.BadRequest(new HataYaniti("Geçersiz pay ya da dilim."));
        var mumlar = await d.SonMumlarAsync(s, z, AnalizDongusu.GecmisMumSayisi, saat.SimdiUtc, c);
        if (mumlar.Count == 0) return Results.NotFound();
        var o = GenelDurumOzeti.Hesapla(new AnalizSerisi(mumlar), FormasyonTarayici.Tumu());
        return Results.Ok(new GenelDurumYaniti(s.Kod, Donusum.Dilim(z), o.Trend.ToString(), o.Fiyat, o.Ema50, o.Ema100, o.Ema200,
            o.Rsi, o.RsiBolgesi, o.MacdSinyalUstunde, o.HacimKati, await vk.YapayMiAsync(c)));
    }

    /// <summary>Grafikteki göstergeler: mumlarla aynı zamanlarda EMA 50/100/200, RSI 14, MACD 12-26-9 (ısınmamış değer null).</summary>
    private static async Task<IResult> GostergelerAsync(string sembol, string? dilim, int? adet, IMumDeposu d, ISaat saat, CancellationToken c)
    {
        if (!SembolMu(sembol, out var s) || Donusum.Dilim(dilim) is not { } z) return Results.BadRequest(new HataYaniti("Geçersiz pay ya da dilim."));
        var istenen = Math.Clamp(adet ?? 300, 1, 1000);
        // EMA 200'ün ısınması için istenenden 260 mum fazla okunur; yalnız istenen kadarı döner.
        var mumlar = await d.SonMumlarAsync(s, z, istenen + AnalizDongusu.GecmisMumSayisi, saat.SimdiUtc, c);
        var kapanislar = mumlar.Select(m => m.Kapanis).ToList();
        var bas = Math.Max(0, mumlar.Count - istenen);
        IReadOnlyList<decimal?> Kes(decimal?[] seri) => seri.Skip(bas).ToList();
        var macd = Analysis.Gostergeler.Macd.Hesapla(kapanislar);
        return Results.Ok(new GostergeYaniti(mumlar.Skip(bas).Select(m => m.Baslangic).ToList(),
            Kes(Analysis.Gostergeler.Ema.Hesapla(kapanislar, 50)), Kes(Analysis.Gostergeler.Ema.Hesapla(kapanislar, 100)), Kes(Analysis.Gostergeler.Ema.Hesapla(kapanislar, 200)),
            Kes(Analysis.Gostergeler.Rsi.Hesapla(kapanislar)), Kes(macd.Macd), Kes(macd.Sinyal), Kes(macd.Histogram)));
    }

    /// <summary>İzleme listesi; her satırda son fiyat, önceki kapanışa göre değişim ve son uyarı (P3-1).</summary>
    private static async Task<IResult> IzlemeAsync(Guid hesapId, ClaimsPrincipal p, HesapDeposu d, IMumDeposu mumlar, UyariDeposu u, ISaat saat, CancellationToken c)
    {
        if (!await SahipMi(p, hesapId, d, c)) return Results.NotFound();
        var liste = await d.IzlemeListesiAsync(hesapId, c);
        var sonUyari = (await u.PayBasinaSonUyariAsync(liste.Select(i => i.Sembol).ToList(), c)).ToDictionary(x => x.Sembol);
        var satirlar = new List<IzlemeYaniti>(liste.Count);
        foreach (var i in liste)
        {
            var (fiyat, degisim) = Application.Analiz.FiyatOzeti.Hesapla(
                await mumlar.SonMumlarAsync(new Sembol(i.Sembol), ZamanDilimi.BesDakika, Application.Analiz.FiyatOzeti.OkunacakMum, saat.SimdiUtc, c));
            var su = sonUyari.GetValueOrDefault(i.Sembol);
            satirlar.Add(new IzlemeYaniti(i.Sembol, i.AlimOrani, i.Eklenme, fiyat, degisim,
                su is null ? null : new SonUyariOzetiYaniti(su.Id, Donusum.Yon(su.Yon), su.Puan, (UyariGucu)su.Guc == UyariGucu.Guclu ? "guclu" : "orta", su.MumBaslangici)));
        }
        return Results.Ok(satirlar);
    }

    /// <summary>İzlenen payların uyarıları; kullanıcının uyarı filtresi uygulanır (<paramref name="tumu"/> = true ise uygulanmaz, ör. hisse sayfası).</summary>
    private static async Task<IResult> UyarilarAsync(int? adet, bool? tumu, ClaimsPrincipal p, HesapDeposu h, UyariDeposu u, KullaniciAyarDeposu ayar, CancellationToken c)
    {
        var semboller = new HashSet<string>();
        foreach (var hesap in await h.KullanicininHesaplariAsync(p.KullaniciId(), c))
            foreach (var i in await h.IzlemeListesiAsync(hesap.Id, c)) semboller.Add(i.Sembol);
        var filtre = tumu == true ? null : await AyarUclari.FiltreAsync(p.KullaniciId(), ayar, c);
        var kayitlar = await u.SonUyarilarAsync(semboller, Math.Clamp(adet ?? 50, 1, 500), c, filtre is null ? null
            : new UyariSorgusu(filtre.EnDusukPuan, filtre.YalnizGuclu, [.. filtre.Dilimler.Select(d => (short)Donusum.Dilim(d)!.Value)]));
        return Results.Ok(kayitlar.Select(Donusum.Uyari));
    }

    /// <summary>G-19: kullanıcının izlediği paylarda son <paramref name="gun"/> günün uyarı başarısı.</summary>
    private static async Task<IResult> UyariBasarisiAsync(int? gun, ClaimsPrincipal p, HesapDeposu h, UyariSonucDeposu d, ISaat saat, VeriKaynagiBilgisi vk, CancellationToken c)
    {
        var semboller = new HashSet<string>();
        foreach (var hesap in await h.KullanicininHesaplariAsync(p.KullaniciId(), c))
            foreach (var i in await h.IzlemeListesiAsync(hesap.Id, c)) semboller.Add(i.Sembol);
        var bas = saat.SimdiUtc.AddDays(-Math.Clamp(gun ?? 30, 1, 365));
        var (sonuclanan, acik) = await d.RaporVerisiAsync(semboller, bas, c);
        var satirlar = UyariBasariRaporu.Hesapla(sonuclanan).Select(x =>
            new UyariBasariSatiriYaniti(x.Grup, x.Grup == "dilim" ? Donusum.Dilim(Enum.Parse<ZamanDilimi>(x.Deger)) : x.Deger, x.Adet, x.Hedef, x.Stop,
                x.SureDoldu, x.Isabet, x.OrtalamaGetiri, x.BeklenenDegerR)).ToList();
        return Results.Ok(new UyariBasariRaporuYaniti(bas, sonuclanan.Count, acik, satirlar, await vk.YapayMiAsync(c)));
    }

    /// <summary>K-031: uyarılar izlenen paylardan (son <paramref name="gun"/> gün), düşüş ve ihlal verilen Demo hesabın son denemesinden.</summary>
    private static async Task<IResult> BasariKapisiAsync(Guid? hesap, int? gun, ClaimsPrincipal p, HesapDeposu h, UyariSonucDeposu d, IslemDeposu islem,
        Domain.Islem.RiskAyarlari risk, ISaat saat, VeriKaynagiBilgisi vk, CancellationToken c)
    {
        var hesaplar = await h.KullanicininHesaplariAsync(p.KullaniciId(), c);
        if (hesap is { } hid && hesaplar.All(x => x.Id != hid)) return Results.NotFound();
        var semboller = new HashSet<string>();
        foreach (var x in hesaplar) foreach (var i in await h.IzlemeListesiAsync(x.Id, c)) semboller.Add(i.Sembol);
        var (sonuclanan, _) = await d.RaporVerisiAsync(semboller, saat.SimdiUtc.AddDays(-Math.Clamp(gun ?? 90, 1, 365)), c);
        var gunler = new List<Domain.Islem.GunlukSonuc>();
        if (hesap is { } secili && await islem.SonDurumAsync(secili, c) is { } son)
            gunler.AddRange((await islem.GunlukSonuclarAsync(secili, son.Oturum.Id, c))
                .Select(g => new Domain.Islem.GunlukSonuc(g.Gun, g.GunBasi, g.Son, g.EnYuksek, g.EnDusuk, g.Zirve)));
        var s = Application.Rapor.BasariKapisi.Hesapla(sonuclanan, gunler, risk);
        static string Durum(Application.Rapor.KriterDurumu k) => k switch
        {
            Application.Rapor.KriterDurumu.Gecti => "gecti",
            Application.Rapor.KriterDurumu.Kaldi => "kaldi",
            _ => "veri-yetersiz",
        };
        return Results.Ok(new BasariKapisiYaniti(Durum(s.Genel), [.. s.Kriterler.Select(x => new KapiKriteriYaniti(x.Kod, x.Ad, x.Deger, x.Esik, Durum(x.Durum)))],
            gunler.Count, await vk.YapayMiAsync(c)));
    }

    private static async Task<IResult> ServisAsync(IServisDurumuDeposu d, SeansTakvimi takvim, ISaat saat, VeriKaynagiBilgisi vk, CancellationToken c)
    {
        var s = await d.OkuAsync(AnalizDongusu.ServisAdi, c);
        var veriGecikmesi = KaynakGecikmesi.Bul(await vk.KaynakAsync(c));
        if (s is null) return Results.Ok(new ServisDurumuYaniti(AnalizDongusu.ServisAdi, null, DateTimeOffset.MinValue, "hiç çalışmadı",
            AnalizGecikmesi.GecikmedeMi(null, takvim, saat.SimdiUtc, veriGecikmesi)));
        // Sistem alarmıyla aynı kural (seans başı dikkate alınır).
        var gecikmede = AnalizGecikmesi.GecikmedeMi(s, takvim, saat.SimdiUtc, veriGecikmesi);
        return Results.Ok(new ServisDurumuYaniti(s.Ad, s.SonMum, s.SonCalisma, s.Durum, gecikmede));
    }

    private static async Task<bool> SahipMi(ClaimsPrincipal p, Guid hesapId, HesapDeposu d, CancellationToken c) =>
        (await d.KullanicininHesaplariAsync(p.KullaniciId(), c)).Any(h => h.Id == hesapId);

    private static bool SembolMu(string metin, out Sembol sembol)
    {
        try { sembol = new Sembol(metin); return true; }
        catch (ArgumentException) { sembol = default; return false; }
    }
}
