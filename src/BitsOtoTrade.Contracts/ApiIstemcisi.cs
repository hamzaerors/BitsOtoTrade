using System.Net;
using System.Net.Http.Json;

namespace BitsOtoTrade.Contracts;

/// <summary>API çağrısı başarısız olduğunda: durum kodu ve sunucunun Türkçe hata mesajı.</summary>
public sealed class ApiHatasi(HttpStatusCode durum, string mesaj) : Exception(mesaj)
{
    public HttpStatusCode Durum { get; } = durum;
}

/// <summary>
/// /api/v1 tipli istemcisi. Web ve mobil aynı istemciyi kullanır; kimlik bilgisini taşıma biçimi (tarayıcı çerezi ya da
/// belirteç) istemcinin HttpClient'ına aittir. Oturum yoksa <see cref="ApiHatasi"/> (401) fırlatılır.
/// </summary>
public sealed class ApiIstemcisi(HttpClient http)
{
    public Task<SaglikYaniti?> SaglikAsync(CancellationToken iptal = default) => Al<SaglikYaniti>("api/v1/saglik", iptal);

    public Task<IkiAdimDurumuYaniti?> IkiAdimDurumuAsync(CancellationToken iptal = default) => Al<IkiAdimDurumuYaniti>("api/v1/profil/iki-adim", iptal);

    public async Task<IkiAdimKurulumYaniti?> IkiAdimBaslatAsync(string parola, CancellationToken iptal = default)
    {
        using var yanit = await Gonder(HttpMethod.Post, "api/v1/profil/iki-adim/baslat", new IkiAdimBaslatIstegi(parola), iptal);
        return await yanit.Content.ReadFromJsonAsync<IkiAdimKurulumYaniti>(iptal);
    }

    public async Task IkiAdimOnaylaAsync(string kod, CancellationToken iptal = default) =>
        await Gonder(HttpMethod.Post, "api/v1/profil/iki-adim/onayla", new IkiAdimOnayIstegi(kod), iptal);

    public async Task IkiAdimKapatAsync(string parola, string kod, CancellationToken iptal = default) =>
        await Gonder(HttpMethod.Post, "api/v1/profil/iki-adim/kapat", new IkiAdimKapatIstegi(parola, kod), iptal);

    public Task<OturumSecenekleriYaniti?> OturumSecenekleriAsync(CancellationToken iptal = default) =>
        Al<OturumSecenekleriYaniti>("api/v1/oturum/secenekler", iptal);

    public async Task GirisAsync(string ePosta, string parola, string kod, CancellationToken iptal = default) =>
        await Gonder(HttpMethod.Post, "api/v1/oturum/giris", new GirisIstegi(ePosta, parola, kod, "web"), iptal);

    /// <summary>Bu oturumu kapatır; <paramref name="tumu"/> true ise kullanıcının bütün cihazlardaki oturumlarını.</summary>
    public async Task CikisAsync(bool tumu = false, CancellationToken iptal = default) =>
        await Gonder(HttpMethod.Post, tumu ? "api/v1/oturum/cikis?tumu=true" : "api/v1/oturum/cikis", null, iptal);

    public Task<KullaniciYaniti?> BenAsync(CancellationToken iptal = default) => Al<KullaniciYaniti>("api/v1/kullanici/ben", iptal);

    public async Task<IReadOnlyList<HesapYaniti>> HesaplarAsync(CancellationToken iptal = default) =>
        await Al<List<HesapYaniti>>("api/v1/hesaplar", iptal) ?? [];

    public async Task<HesapYaniti> HesapAcAsync(string ad, decimal yatirimTutari, CancellationToken iptal = default) =>
        (await (await Gonder(HttpMethod.Post, "api/v1/hesaplar", new HesapIstegi(ad, "demo", yatirimTutari), iptal)).Content.ReadFromJsonAsync<HesapYaniti>(iptal))!;

    public async Task<IReadOnlyList<IzlemeYaniti>> IzlemeAsync(Guid hesap, CancellationToken iptal = default) =>
        await Al<List<IzlemeYaniti>>($"api/v1/hesaplar/{hesap}/izleme", iptal) ?? [];

    public async Task IzlemeyeEkleAsync(Guid hesap, string sembol, decimal? alimOrani, CancellationToken iptal = default) =>
        await Gonder(HttpMethod.Put, $"api/v1/hesaplar/{hesap}/izleme/{Uri.EscapeDataString(sembol)}", new IzlemeIstegi(alimOrani), iptal);

    public async Task IzlemedenCikarAsync(Guid hesap, string sembol, CancellationToken iptal = default) =>
        await Gonder(HttpMethod.Delete, $"api/v1/hesaplar/{hesap}/izleme/{Uri.EscapeDataString(sembol)}", null, iptal);

    public async Task<IReadOnlyList<MumYaniti>> MumlarAsync(string sembol, string dilim, int adet = 300, CancellationToken iptal = default) =>
        await Al<List<MumYaniti>>($"api/v1/paylar/{Uri.EscapeDataString(sembol)}/mumlar?dilim={dilim}&adet={adet}", iptal) ?? [];

    public Task<GostergeYaniti?> GostergelerAsync(string sembol, string dilim, int adet = 300, CancellationToken iptal = default) =>
        Al<GostergeYaniti>($"api/v1/paylar/{Uri.EscapeDataString(sembol)}/gostergeler?dilim={dilim}&adet={adet}", iptal);

    public async Task<IReadOnlyList<FormasyonYaniti>> FormasyonlarAsync(string sembol, string dilim, int gun = 5, CancellationToken iptal = default) =>
        await Al<List<FormasyonYaniti>>($"api/v1/paylar/{Uri.EscapeDataString(sembol)}/formasyonlar?dilim={dilim}&gun={gun}", iptal) ?? [];

    public Task<GenelDurumYaniti?> OzetAsync(string sembol, string dilim, CancellationToken iptal = default) =>
        Al<GenelDurumYaniti>($"api/v1/paylar/{Uri.EscapeDataString(sembol)}/ozet?dilim={dilim}", iptal);

    /// <summary>İzlenen payların uyarıları; <paramref name="tumu"/> false ise kullanıcının uyarı filtresi uygulanır (pano).</summary>
    public async Task<IReadOnlyList<UyariYaniti>> UyarilarAsync(int adet = 50, bool tumu = false, CancellationToken iptal = default) =>
        await Al<List<UyariYaniti>>($"api/v1/uyarilar?adet={adet}{(tumu ? "&tumu=true" : "")}", iptal) ?? [];

    public Task<UyariFiltresiYaniti?> UyariFiltresiAsync(CancellationToken iptal = default) => Al<UyariFiltresiYaniti>("api/v1/profil/uyari-filtresi", iptal);

    public async Task<UyariFiltresiYaniti?> UyariFiltresiYazAsync(UyariFiltresiIstegi istek, CancellationToken iptal = default)
    {
        using var yanit = await Gonder(HttpMethod.Put, "api/v1/profil/uyari-filtresi", istek, iptal);
        return await yanit.Content.ReadFromJsonAsync<UyariFiltresiYaniti>(iptal);
    }

    public async Task<IReadOnlyList<AyarDegisikligiYaniti>> UyariFiltresiGecmisiAsync(CancellationToken iptal = default) =>
        await Al<List<AyarDegisikligiYaniti>>("api/v1/profil/uyari-filtresi/gecmis", iptal) ?? [];

    public async Task<IReadOnlyList<ParametreYaniti>> ParametrelerAsync(CancellationToken iptal = default) =>
        await Al<List<ParametreYaniti>>("api/v1/ayarlar/parametreler", iptal) ?? [];

    public Task<OrtamYaniti?> OrtamAsync(CancellationToken iptal = default) => Al<OrtamYaniti>("api/v1/ortam", iptal);

    public Task<BildirimTercihleriYaniti?> BildirimTercihleriAsync(CancellationToken iptal = default) =>
        Al<BildirimTercihleriYaniti>("api/v1/profil/bildirim", iptal);

    public async Task TercihYazAsync(string kanal, bool acik, CancellationToken iptal = default) =>
        await Gonder(HttpMethod.Put, $"api/v1/profil/bildirim/{kanal}", new TercihIstegi(acik), iptal);

    public async Task TarayiciAboneligiEkleAsync(TarayiciAboneligiIstegi abonelik, CancellationToken iptal = default) =>
        await Gonder(HttpMethod.Post, "api/v1/profil/tarayici-aboneligi", abonelik, iptal);

    public async Task TarayiciAboneliginiSilAsync(string adres, CancellationToken iptal = default) =>
        await Gonder(HttpMethod.Delete, $"api/v1/profil/tarayici-aboneligi?adres={Uri.EscapeDataString(adres)}", null, iptal);

    public Task<ServisDurumuYaniti?> ServisAsync(CancellationToken iptal = default) => Al<ServisDurumuYaniti>("api/v1/servis", iptal);

    public Task<BasariKapisiYaniti?> BasariKapisiAsync(Guid? hesap, CancellationToken iptal = default) =>
        Al<BasariKapisiYaniti>($"api/v1/rapor/basari-kapisi{(hesap is { } h ? $"?hesap={h}" : "")}", iptal);

    public Task<UyariBasariRaporuYaniti?> UyariBasarisiAsync(int gun = 30, CancellationToken iptal = default) =>
        Al<UyariBasariRaporuYaniti>($"api/v1/rapor/uyari-basarisi?gun={gun}", iptal);

    // ---- Demo ----
    public Task<DemoDurumuYaniti?> DemoDurumuAsync(Guid hesap, CancellationToken iptal = default) =>
        Al<DemoDurumuYaniti>($"api/v1/hesaplar/{hesap}/demo", iptal);

    public async Task DemoBaslatAsync(Guid hesap, decimal tutar, CancellationToken iptal = default) =>
        await Gonder(HttpMethod.Post, $"api/v1/hesaplar/{hesap}/demo", new DemoBaslatIstegi(tutar), iptal);

    /// <summary>T27: analiz ufku ve strateji profiliyle başlatma.</summary>
    public async Task DemoBaslatAsync(Guid hesap, DemoBaslatIstegi istek, CancellationToken iptal = default) =>
        await Gonder(HttpMethod.Post, $"api/v1/hesaplar/{hesap}/demo", istek, iptal);

    public async Task DemoDurdurAsync(Guid hesap, CancellationToken iptal = default) =>
        await Gonder(HttpMethod.Post, $"api/v1/hesaplar/{hesap}/demo/durdur", null, iptal);

    public async Task DemoParaHareketiAsync(Guid hesap, decimal tutar, CancellationToken iptal = default) =>
        await Gonder(HttpMethod.Post, $"api/v1/hesaplar/{hesap}/demo/para", new ParaHareketiIstegi(tutar), iptal);

    public async Task DemoAlimDurdurAsync(Guid hesap, CancellationToken iptal = default) =>
        await Gonder(HttpMethod.Post, $"api/v1/hesaplar/{hesap}/demo/alim-durdur", null, iptal);

    public async Task DemoAlimAcAsync(Guid hesap, CancellationToken iptal = default) =>
        await Gonder(HttpMethod.Post, $"api/v1/hesaplar/{hesap}/demo/alim-ac", null, iptal);

    public async Task DemoHepsiniSatAsync(Guid hesap, CancellationToken iptal = default) =>
        await Gonder(HttpMethod.Post, $"api/v1/hesaplar/{hesap}/demo/hepsini-sat", null, iptal);

    public async Task DemoYenidenBaslatAsync(Guid hesap, CancellationToken iptal = default) =>
        await Gonder(HttpMethod.Post, $"api/v1/hesaplar/{hesap}/demo/yeniden-baslat", null, iptal);

    public async Task<IReadOnlyList<DemoOturumuYaniti>> DemoOturumlariAsync(Guid hesap, CancellationToken iptal = default) =>
        await Al<List<DemoOturumuYaniti>>($"api/v1/hesaplar/{hesap}/demo/oturumlar", iptal) ?? [];

    public async Task<IReadOnlyList<IslemYaniti>> DemoIslemleriAsync(Guid hesap, long? oturum = null, CancellationToken iptal = default) =>
        await Al<List<IslemYaniti>>($"api/v1/hesaplar/{hesap}/demo/islemler{(oturum is { } o ? $"?oturum={o}" : "")}", iptal) ?? [];

    public async Task<IReadOnlyList<GunlukSonucYaniti>> DemoGunlukAsync(Guid hesap, long? oturum = null, CancellationToken iptal = default) =>
        await Al<List<GunlukSonucYaniti>>($"api/v1/hesaplar/{hesap}/demo/gunluk{(oturum is { } o ? $"?oturum={o}" : "")}", iptal) ?? [];

    public Task<PerformansYaniti?> DemoPerformansAsync(Guid hesap, long? oturum = null, CancellationToken iptal = default) =>
        Al<PerformansYaniti>($"api/v1/hesaplar/{hesap}/demo/performans{(oturum is { } o ? $"?oturum={o}" : "")}", iptal);

    /// <summary>Dışa aktarma dosyasının baytları (tür: "islemler" ya da "olaylar"); istemci kendi yolu ile kaydeder (web: indirme, mobil: paylaş).</summary>
    public async Task<byte[]> DemoDisaAktarAsync(Guid hesap, string tur, CancellationToken iptal = default)
    {
        using var yanit = await Gonder(HttpMethod.Get, $"api/v1/hesaplar/{hesap}/demo/disa-aktar/{tur}.csv", null, iptal);
        return await yanit.Content.ReadAsByteArrayAsync(iptal);
    }

    public async Task<IReadOnlyList<RiskOlayiYaniti>> DemoOlaylariAsync(Guid hesap, long? oturum = null, int adet = 200, CancellationToken iptal = default) =>
        await Al<List<RiskOlayiYaniti>>($"api/v1/hesaplar/{hesap}/demo/olaylar?adet={adet}{(oturum is { } o ? $"&oturum={o}" : "")}", iptal) ?? [];

    // ---- Geriye dönük test (T26) ----
    public async Task<IReadOnlyList<GeriTestOzetiYaniti>> GeriTestlerAsync(CancellationToken iptal = default) =>
        await Al<List<GeriTestOzetiYaniti>>("api/v1/geri-testler", iptal) ?? [];

    public async Task<long> GeriTestBaslatAsync(GeriTestIstegi istek, CancellationToken iptal = default)
    {
        using var yanit = await Gonder(HttpMethod.Post, "api/v1/geri-testler", istek, iptal);
        return (await yanit.Content.ReadFromJsonAsync<KimlikYaniti>(iptal))!.Id;
    }

    public Task<GeriTestYaniti?> GeriTestAsync(long id, CancellationToken iptal = default) => Al<GeriTestYaniti>($"api/v1/geri-testler/{id}", iptal);

    public async Task<IReadOnlyList<MumYaniti>> GeriTestMumlariAsync(long id, string sembol, CancellationToken iptal = default) =>
        await Al<List<MumYaniti>>($"api/v1/geri-testler/{id}/mumlar/{Uri.EscapeDataString(sembol)}", iptal) ?? [];

    public async Task GeriTestSilAsync(long id, CancellationToken iptal = default) =>
        (await Gonder(HttpMethod.Delete, $"api/v1/geri-testler/{id}", null, iptal)).Dispose();

    private sealed record KimlikYaniti(long Id);

    private async Task<T?> Al<T>(string yol, CancellationToken iptal)
    {
        using var yanit = await http.GetAsync(yol, iptal);
        if (yanit.StatusCode == HttpStatusCode.NotFound) return default;
        await Denetle(yanit, iptal);
        return await yanit.Content.ReadFromJsonAsync<T>(iptal);
    }

    private async Task<HttpResponseMessage> Gonder(HttpMethod yontem, string yol, object? govde, CancellationToken iptal)
    {
        var istek = new HttpRequestMessage(yontem, yol) { Content = govde is null ? null : JsonContent.Create(govde) };
        var yanit = await http.SendAsync(istek, iptal);
        await Denetle(yanit, iptal);
        return yanit;
    }

    private static async Task Denetle(HttpResponseMessage yanit, CancellationToken iptal)
    {
        if (yanit.IsSuccessStatusCode) return;
        string mesaj;
        try { mesaj = (await yanit.Content.ReadFromJsonAsync<HataYaniti>(iptal))?.Hata ?? yanit.ReasonPhrase ?? "Hata"; }
        catch (System.Text.Json.JsonException) { mesaj = yanit.ReasonPhrase ?? "Hata"; }
        throw new ApiHatasi(yanit.StatusCode, yanit.StatusCode == HttpStatusCode.Unauthorized && mesaj == "Unauthorized" ? "Oturum açın." : mesaj);
    }
}
