using BitsOtoTrade.Application.Mumlar;
using BitsOtoTrade.Application.Zaman;
using BitsOtoTrade.Domain.Piyasa;
using BitsOtoTrade.Domain.Seans;

namespace BitsOtoTrade.Application.Veri;

public sealed record GecmisYuklemeSonucu(Sembol Sembol, int Gunluk, int Saatlik, int BesDakikalik);

/// <summary>
/// İlk açılışta geçmişi yükler (analiz dokümanı, ısınma): her pay için en az 250 günlük, 250 saatlik ve 3 günlük
/// 5 dakikalık mum. Saatlik mumlar 5 dakikalıklardan <see cref="MumToplayici"/> ile üretilir; bu yüzden 5 dakikalık
/// geçmiş saatlik ihtiyaca göre (≈32 işlem günü) alınır.
/// </summary>
public sealed class GecmisYukleyici(IPiyasaVerisi veri, IMumDeposu depo, SeansTakvimi takvim, ISaat saat)
{
    public const int GerekenGunluk = 250;
    public const int GerekenSaatlik = 250;

    /// <summary>Günlük geçmişin takvim günü (250 işlem günü ısınma ve aylık trend için yeterli).</summary>
    public const int GunlukTakvimGunu = 600;

    public async Task<GecmisYuklemeSonucu> YukleAsync(Sembol sembol, CancellationToken iptal)
    {
        var simdi = saat.SimdiUtc;
        // 250 işlem günü ≈ 365 takvim günü; aylık trend (T27, 13 kapanmış ay) için 600 takvim günü alınır.
        var gunluk = await veri.GecmisMumlarAsync(sembol, ZamanDilimi.BirGun, simdi.AddDays(-GunlukTakvimGunu), simdi, iptal);
        var besBaslangic = IslemGunuOncesi(IstanbulSaati.TarihVeSaat(simdi).Tarih, GerekenSaatlik / 8 + 2);
        var bes = await veri.GecmisMumlarAsync(sembol, ZamanDilimi.BesDakika, IstanbulSaati.Utc(besBaslangic, TimeOnly.MinValue), simdi, iptal);

        var toplayici = new MumToplayici(takvim);
        var saatlik = new List<Mum>();
        foreach (var m in bes) saatlik.AddRange(toplayici.Ekle(m).KapananSaatlikMumlar);
        // Bugünün açık saati kapanmadıysa saatliğe eklenmez; önceki günlerin açık kalanları kapatılır.
        var dun = IstanbulSaati.TarihVeSaat(simdi).Tarih.AddDays(-1);
        saatlik.AddRange(toplayici.GunuKapat(dun));

        await depo.KaydetAsync([.. gunluk, .. bes, .. saatlik], iptal);
        return new GecmisYuklemeSonucu(sembol, gunluk.Count, saatlik.Count, bes.Count);
    }

    private DateOnly IslemGunuOncesi(DateOnly bugun, int islemGunu)
    {
        var gun = bugun;
        for (var n = 0; n < islemGunu; )
        {
            gun = gun.AddDays(-1);
            if (takvim.GunTuru(gun) != SeansGunuTuru.Tatil) n++;
        }
        return gun;
    }
}
