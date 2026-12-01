using System.Net;
using BitsOtoTrade.Contracts;
using BitsOtoTrade.Ui.Sayfalar;
using BitsOtoTrade.Ui.Servisler;
using Bunit;
using Microsoft.Extensions.DependencyInjection;
using MudBlazor.Services;

namespace BitsOtoTrade.UnitTests.Ui;

/// <summary>P3-1 (PRJ-0004 T10): grafik etiket birleştirme, formasyon katmanı, tema seçimi, yön simgeleri.</summary>
public sealed class GorunumTestleri
{
    private static readonly DateTimeOffset An = new(2026, 11, 30, 7, 0, 0, TimeSpan.Zero);

    private static FormasyonYaniti F(string tur, string yon, int dk) =>
        new(tur, yon, An.AddMinutes(dk), 0.8m, [new CizimNoktasiYaniti("A", An, 100m), new CizimNoktasiYaniti("B", An.AddMinutes(dk), 101m)], null, null);

    private static UyariYaniti U(string yon, int dk, decimal puan = 72.4m) =>
        new(1, "THYAO", "5dk", yon, An.AddMinutes(dk), An.AddMinutes(dk + 20), puan, "orta", [], [], 100m, 98m, 104m, false);

    private static readonly DateTimeOffset[] Mumlar = [.. Enumerable.Range(0, 12).Select(i => An.AddMinutes(5 * i))];

    [Fact]
    public void Ayni_mumdaki_formasyon_ve_uyari_etiketleri_tek_isarette_birlesir()
    {
        var i = GrafikIsaretleri.Olustur([F("BogaBayragi", "al", 25), F("IkiliDip", "al", 25), F("IkiliTepe", "sat", 25)], [U("al", 25)], Mumlar, formasyonKatmani: true);
        var alt = Assert.Single(i, x => x.Time == An.AddMinutes(25).ToUnixTimeSeconds() && x.Position == "belowBar");
        Assert.Equal("Boğa bayrağı · İkili dip · AL 72", alt.Text);   // Türkçe görünen ad
        Assert.Equal("#1b5e20", alt.Color);                              // uyarı varsa renk uyarıdan (karar veren)
        var ust = Assert.Single(i, x => x.Time == An.AddMinutes(25).ToUnixTimeSeconds() && x.Position == "aboveBar");
        Assert.Equal("İkili tepe", ust.Text);
        // Formasyonun başlangıç noktası yazısız küçük daire; tamamlanma mumundaki nokta etiketli işaretle çakışmaz.
        Assert.Single(i, x => x.Time == An.ToUnixTimeSeconds() && x.Position == "belowBar" && x.Shape == "circle" && x.Text == "");
        Assert.Equal(i.OrderBy(x => x.Time).Select(x => x.Time), i.Select(x => x.Time));   // kütüphane sıralı ister
    }

    [Fact]
    public void Formasyon_katmani_kapaninca_yalniz_uyarilar_kalir_ve_mum_disi_isaret_atilir()
    {
        var i = GrafikIsaretleri.Olustur([F("Bayrak", "al", 25)], [U("sat", 30), U("al", 500)], Mumlar, formasyonKatmani: false);
        var tek = Assert.Single(i);
        Assert.Equal(("SAT 72", "aboveBar", "arrowDown", "#b71c1c"), (tek.Text, tek.Position, tek.Shape, tek.Color));
        Assert.Equal("#ef5350", GrafikIsaretleri.Olustur([], [U("sat", 30)], Mumlar, false, koyu: true).Single().Color);   // koyu temada açık ton
    }

    [Fact]
    public async Task Tema_sistem_acik_koyu_doner_ve_saklanir()
    {
        await using var b = new BunitContext();
        b.JSInterop.Setup<string?>("localStorage.getItem", "bitsoto.tema").SetResult("koyu");
        b.JSInterop.SetupVoid("localStorage.setItem", _ => true).SetVoidResult();
        var t = new TemaDurumu(b.JSInterop.JSRuntime);
        await t.YukleAsync();
        Assert.True(t.KoyuMu);
        await t.DegistirAsync();                                        // koyu → sistem
        Assert.Equal(TemaDurumu.Sistem, t.Mod);
        Assert.False(t.KoyuMu);
        t.SistemDegisti(true);
        Assert.True(t.KoyuMu);                                          // sistem modunda cihazı izler
        await t.DegistirAsync();                                        // sistem → açık
        Assert.False(t.KoyuMu);
        Assert.Equal(["sistem", "acik"], b.JSInterop.Invocations["localStorage.setItem"].Select(x => (string)x.Arguments[1]!));
    }

    [Fact]
    public async Task Tema_depolama_kapaliysa_sistem_varsayilir()
    {
        await using var b = new BunitContext();
        b.JSInterop.Setup<string?>("localStorage.getItem", "bitsoto.tema").SetException(new Microsoft.JSInterop.JSException("engelli"));
        var t = new TemaDurumu(b.JSInterop.JSRuntime);
        await t.YukleAsync();
        Assert.Equal(TemaDurumu.Sistem, t.Mod);
    }

    [Fact]
    public async Task Hisse_sayfasinda_formasyon_katmani_anahtari_isaretleri_degistirir()
    {
        await using var b = new BunitContext();
        b.JSInterop.Mode = JSRuntimeMode.Loose;
        b.Services.AddMudServices();
        var api = new SahteApi()
            .Yanit("GET api/v1/paylar/THYAO/mumlar", HttpStatusCode.OK, Mumlar.Select(t => new MumYaniti(t, 100m, 101m, 99m, 100.5m, 1000, true)).ToArray())
            .Yanit("GET api/v1/paylar/THYAO/formasyonlar", HttpStatusCode.OK, new[] { F("BogaBayragi", "al", 25) })
            .Yanit("GET api/v1/uyarilar", HttpStatusCode.OK, new[] { U("al", 30) });
        b.Services.AddSingleton(api.Istemci());
        b.Services.AddSingleton(new TemaDurumu(b.JSInterop.JSRuntime));
        var k = b.Render<Hisse>(p => p.Add(x => x.Sembol, "THYAO"));
        k.WaitForAssertion(() => Assert.Contains(k.Instance.Isaretler, x => x.Text == "Boğa bayrağı"));
        k.Find("input[data-test=formasyon-katmani], [data-test=formasyon-katmani] input").Change(false);
        k.WaitForAssertion(() => Assert.Equal(["AL 72"], k.Instance.Isaretler.Select(x => x.Text)));
        Assert.True(b.JSInterop.Invocations.Count(x => x.Identifier == "ciz") >= 2);   // anahtar grafiği yeniden çizer
    }

    [Fact]
    public void Yon_simgesi_renge_ek_olarak_gosterilir()
    {
        Assert.Equal(MudBlazor.Icons.Material.Filled.TrendingUp, Bicim.YonSimgesi("al"));
        Assert.Equal(MudBlazor.Icons.Material.Filled.TrendingDown, Bicim.YonSimgesi("sat"));
        Assert.Equal("+1,25%", Bicim.Degisim(0.0125m));
        Assert.Equal("-0,4%", Bicim.Degisim(-0.004m));
        Assert.Equal("—", Bicim.Degisim(null));
    }
}
