using BitsOtoTrade.Analysis.Gostergeler;
using BitsOtoTrade.Domain.Islem;
using BitsOtoTrade.Domain.Piyasa;

namespace BitsOtoTrade.Analysis.Uyarilar;

/// <summary>
/// BIST 100'ün rejimi (PRJ-0004 T31). Elle denetlenebilir ölçülerle, yalnız karar anında bilinen veriden: kapanmış günlük mumlar ve
/// endeksin son fiyatı. Sıra: sert düşüş (bugün ≤ −%3 ya da 5 günde ≤ −%7) → gergin (ATR ÷ kapanış, son 120 günün ortancasının
/// ≥ 1,5 katı) → yatay (ADX &lt; 20) → sakin. Veri yetmezse null. Eşikler ilk tahmindir; gerçek veriyle ölçülmedi (GAP-001).
/// </summary>
public static class PiyasaRejimiTespiti
{
    public const decimal GunlukSertDusus = -0.03m;
    public const decimal BesGunlukSertDusus = -0.07m;
    public const decimal GerginlikKati = 1.5m;
    public const decimal YatayAdx = 20m;
    private const int OrtancaGunu = 120, EnAzOynaklikGunu = 60;

    /// <param name="gunluk">Endeksin bugünden önce kapanmış günlük mumları, eskiden yeniye.</param>
    /// <param name="son">Endeksin karar anındaki son fiyatı.</param>
    public static PiyasaRejimi? Hesapla(IReadOnlyList<Mum> gunluk, decimal son)
    {
        if (gunluk.Count < 5) return null;
        if (son / gunluk[^1].Kapanis - 1 <= GunlukSertDusus || son / gunluk[^5].Kapanis - 1 <= BesGunlukSertDusus) return PiyasaRejimi.SertDusus;

        var atr = Atr.Hesapla(gunluk);
        var oynaklik = Enumerable.Range(0, gunluk.Count).Where(i => atr[i].HasValue).Select(i => atr[i]!.Value / gunluk[i].Kapanis).TakeLast(OrtancaGunu).ToList();
        var adx = Adx.Hesapla(gunluk).Adx;
        if (oynaklik.Count < EnAzOynaklikGunu || !Isinma.Isindi(adx, gunluk.Count - 1, Isinma.Adx14)) return null;
        var bugunku = oynaklik[^1];
        var sirali = oynaklik.Order().ToList();
        var ortanca = (sirali[(sirali.Count - 1) / 2] + sirali[sirali.Count / 2]) / 2;
        if (bugunku >= GerginlikKati * ortanca) return PiyasaRejimi.Gergin;
        return adx[^1]!.Value < YatayAdx ? PiyasaRejimi.Yatay : PiyasaRejimi.Sakin;
    }
}
