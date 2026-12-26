using BitsOtoTrade.Contracts;
using BitsOtoTrade.Domain.Islem;
using BitsOtoTrade.Ui.Bilesenler;
using BitsOtoTrade.Ui.Servisler;
using Bunit;
using MudBlazor;
using MudBlazor.Services;

namespace BitsOtoTrade.UnitTests.Ui;

/// <summary>PRJ-0004 T33: modül seçici ve gün karnesi bileşenleri.</summary>
public sealed class ModulSecimiTestleri
{
    [Fact]
    public void Ekranin_urettigi_her_kod_sunucuda_gecerli()
    {
        for (var b = 0; b < 64; b++)
        for (var onay = 0; onay <= 3; onay++)
        {
            var s = new ModulSecimi { Rejim = (b & 1) > 0, Trend = (b & 2) > 0, Goreceli = (b & 4) > 0, Hacim = (b & 8) > 0, Fren = (b & 16) > 0, Maliyet = (b & 32) > 0, Onay = onay };
            var (ayar, hata) = ModulKodu.Coz(s.Kod);
            Assert.True(hata is null, $"{s.Kod}: {hata}");
            Assert.Equal(s.Kod, ModulKodu.Yaz(ayar!));
        }
    }

    [Fact]
    public void Ozet_okunur_adlari_yazar()
    {
        Assert.Equal("", ModulSecimi.Ozet(null));
        Assert.Equal(" · modüller: rejim, trend ≥ 20, zarar freni 3, maliyet ≤ 0,25 R", ModulSecimi.Ozet("rejim;adx=20;fren=3;maliyet=0.25"));
    }

    private static BunitContext Baglam()
    {
        var b = new BunitContext();
        b.JSInterop.Mode = JSRuntimeMode.Loose;
        b.Services.AddMudServices();
        return b;
    }

    [Fact]
    public async Task Secici_isaretlenen_modulu_koda_yazar_klasikte_kapalidir()
    {
        await using var b = Baglam();
        b.Render<MudPopoverProvider>();
        var secim = new ModulSecimi();
        var k = b.Render<ModulSecici>(p => p.Add(x => x.Secim, secim).Add(x => x.Onek, "t"));
        var kutular = k.FindComponents<MudCheckBox<bool>>();
        Assert.Equal(6, kutular.Count);
        await k.InvokeAsync(() => kutular[4].Instance.ValueChanged.InvokeAsync(true));
        Assert.Equal("fren=3", secim.Kod);
        var kapali = b.Render<ModulSecici>(p => p.Add(x => x.Secim, secim).Add(x => x.Kapali, true)).FindAll("input[type=checkbox]");
        Assert.Equal(6, kapali.Count);
        Assert.All(kapali, x => Assert.True(x.HasAttribute("disabled") && !x.HasAttribute("checked")));
    }

    [Fact]
    public async Task Karne_basabas_oranini_ve_kiyasi_gosterir()
    {
        await using var b = Baglam();
        var karne = new GunKarnesiYaniti(4, 1, 1, 0.8m, 0.8571m, 0.005m, -0.03m, 0.005m, -0.03m, 1, -0.4m);
        var k = b.Render<GunKarnesiPaneli>(p => p.Add(x => x.Karne, karne).Add(x => x.KiyasGoster, true).Add(x => x.AlTut, 0.021m));
        Assert.Equal("80%", k.Find("[data-test=karne-oran]").TextContent);
        Assert.Contains("asagi", k.Find("[data-test=karne-oran]").ClassName);      // %80 kârlı gün, başabaşın altında
        Assert.Contains("başabaş: 85,71%", k.Markup);
        Assert.Contains("şans olabilir", k.Markup);
        Assert.Contains("kalıcı zarar", b.Render<GunKarnesiPaneli>(p => p.Add(x => x.Karne, karne with { T = -5.75m })).Markup);
        Assert.Contains("+2,1%", k.Find("[data-test=kiyas]").TextContent);
        Assert.NotNull(b.Render<GunKarnesiPaneli>().Find("[data-test=karne-yok]"));
    }
}
