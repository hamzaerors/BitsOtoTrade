using BitsOtoTrade.Analysis.Uyarilar;
using BitsOtoTrade.Application.Veri;
using BitsOtoTrade.Application.Zaman;
using BitsOtoTrade.Domain.Piyasa;
using BitsOtoTrade.Domain.Seans;

namespace BitsOtoTrade.Application.Analiz;

/// <summary>
/// Açık uyarıların sonucunu (önce ilk hedef mi stop mu, G-19) kayıtlı mumlarla belirler ve yazar. Arka plan servisi
/// başlangıçta ve her gün sonunda çağırır. Sonuç bir kez yazılır; sonradan değişmez.
/// </summary>
public sealed class UyariSonucServisi(IUyariSonucDeposu depo, IMumDeposu mumlar, SeansTakvimi takvim, ISaat saat)
{
    public async Task<int> SonuclandirAsync(CancellationToken iptal)
    {
        var simdi = saat.SimdiUtc;
        var yazilan = 0;
        foreach (var u in await depo.AciklarAsync(simdi, 5000, iptal))
        {
            var gun = IstanbulSaati.TarihVeSaat(u.MumBaslangici).Tarih;
            var seans = takvim.Saatler(gun);
            var gunKapandi = seans is null || IstanbulSaati.TarihVeSaat(simdi) is var (t, s) && (t > gun || s >= seans.SurekliIslemBitis);
            var sure = u.Dilim switch
            {
                ZamanDilimi.BesDakika => TimeSpan.FromDays(1),
                ZamanDilimi.BirSaat => TimeSpan.FromDays(14),
                _ => TimeSpan.FromDays(45),
            };
            var sonraki = await mumlar.OkuAsync(u.Sembol, u.Dilim, u.MumBaslangici.AddTicks(1), Min(simdi, u.MumBaslangici + sure), iptal);
            // Henüz kapanmamış mum değerlendirilmez.
            var kapanmis = sonraki.Where(m => m.Baslangic + (m.Dilim == ZamanDilimi.BirGun ? TimeSpan.FromDays(1) : m.Dilim.GunIciSure()) <= simdi).ToList();
            var sonuc = UyariSonuclandirici.Degerlendir(u.Yon, u.Giris, u.Stop, u.IlkHedef, u.MumBaslangici, u.Dilim, kapanmis, gunKapandi);
            if (sonuc is null) continue;
            await depo.YazAsync(u.Id, sonuc, iptal);
            yazilan++;
        }
        return yazilan;
    }

    private static DateTimeOffset Min(DateTimeOffset a, DateTimeOffset b) => a < b ? a : b;
}
