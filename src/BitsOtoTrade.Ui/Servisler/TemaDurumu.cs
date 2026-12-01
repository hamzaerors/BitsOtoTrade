using Microsoft.JSInterop;

namespace BitsOtoTrade.Ui.Servisler;

/// <summary>Açık/koyu tema seçimi (P3-1). "sistem" cihazın ayarını izler; seçim tarayıcıda saklanır (yalnız görünüm tercihi).</summary>
public sealed class TemaDurumu(IJSRuntime js)
{
    public const string Sistem = "sistem", Acik = "acik", Koyu = "koyu";
    private const string Anahtar = "bitsoto.tema";

    public string Mod { get; private set; } = Sistem;
    public bool SistemKoyu { get; set; }
    public bool KoyuMu => Mod == Koyu || (Mod == Sistem && SistemKoyu);
    public event Action? Degisti;

    public async Task YukleAsync()
    {
        try
        {
            var m = await js.InvokeAsync<string?>("localStorage.getItem", Anahtar);
            Mod = m is Acik or Koyu ? m : Sistem;
        }
        catch (JSException) { Mod = Sistem; }        // depolama kapalı (gizli pencere): varsayılan
        Degisti?.Invoke();
    }

    /// <summary>Sırayla sistem → açık → koyu → sistem.</summary>
    public async Task DegistirAsync()
    {
        Mod = Mod switch { Sistem => Acik, Acik => Koyu, _ => Sistem };
        try { await js.InvokeVoidAsync("localStorage.setItem", Anahtar, Mod); }
        catch (JSException) { }
        Degisti?.Invoke();
    }

    public void SistemDegisti(bool koyu)
    {
        SistemKoyu = koyu;
        Degisti?.Invoke();
    }

    public string Simge => Mod switch { Acik => MudBlazor.Icons.Material.Filled.LightMode, Koyu => MudBlazor.Icons.Material.Filled.DarkMode, _ => MudBlazor.Icons.Material.Filled.BrightnessAuto };
    public string Aciklama => Mod switch { Acik => "Tema: açık", Koyu => "Tema: koyu", _ => "Tema: sistem" };
}
