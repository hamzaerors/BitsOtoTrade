using System.Globalization;
using BitsOtoTrade.Application.Isletim;
using BitsOtoTrade.Application.Zaman;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.Abstractions;

namespace BitsOtoTrade.Application.Bildirim;

/// <summary>
/// Uyarıları kullanıcıların açtığı kanallardan gönderir (G-07, N-07). Önce kuyruğa yazılır (aynı uyarı aynı kanala
/// bir kez), sonra gönderilir; geçici hata yeniden denenir. Kanal başına saatlik üst sınır SMS maliyetini ve
/// rahatsızlığı sınırlar. Gecikmiş uyarılar bildirilmez (işlem kararı değildir). Demo hesabın alım-satım olayları bu
/// servise hiç gelmez; yalnız ekranda gösterilir (G-11). Gecikmeli kaynak anlık veri gibi işlenir (K-039): geriye bakış
/// kaynağın gecikmesi kadar uzar ve mesajda verinin gecikmeli olduğu yazar.
/// </summary>
public sealed class BildirimServisi(
    IBildirimDeposu depo, IEnumerable<IBildirimKanali> kanallar, ISaat saat, BildirimAyarlari? ayarlar = null, ILogger<BildirimServisi>? log = null,
    TimeSpan veriGecikmesi = default)
{
    private readonly Dictionary<string, IBildirimKanali> _kanallar = kanallar.ToDictionary(k => k.Ad);
    private readonly BildirimAyarlari _a = ayarlar ?? new BildirimAyarlari();
    private readonly TimeSpan _geriyeBakis = (ayarlar ?? new BildirimAyarlari()).GeriyeBakis + veriGecikmesi;
    private readonly ILogger _log = log ?? NullLogger<BildirimServisi>.Instance;
    private static readonly CultureInfo Tr = CultureInfo.GetCultureInfo("tr-TR");

    // Bekleyen kaydı kalan kullanıcılar: yeni uyarısı olmasa da sonraki turda işlenir; süresi geçen kayıt "atlandı" olur.
    private readonly HashSet<Guid> _bekleyenler = [];

    /// <summary>Son <see cref="BildirimAyarlari.GeriyeBakis"/> içindeki uyarıları kuyruğa alır ve bekleyenleri gönderir.</summary>
    public async Task<int> IsleAsync(CancellationToken iptal)
    {
        var simdi = saat.SimdiUtc;
        var kullanicilar = new HashSet<Guid>();
        var filtreler = new Dictionary<Guid, UyariFiltresi>();
        foreach (var u in await depo.YeniUyarilarAsync(simdi - _geriyeBakis, iptal))
        foreach (var k in await depo.PayiIzleyenlerAsync(u.Sembol, iptal))
        {
            kullanicilar.Add(k);
            // Kullanıcının filtresi (P2-5): geçmeyen uyarı kuyruğa hiç girmez; filtre sonradan gevşetilirse eski uyarı gönderilmez.
            if (!filtreler.TryGetValue(k, out var filtre)) filtreler[k] = filtre = await depo.UyariFiltresiAsync(k, iptal);
            if (!filtre.Gecer(u.Puan, u.Guc, u.Dilim)) continue;
            foreach (var kanal in (await depo.HedeflerAsync(k, iptal)).Select(h => h.Kanal).Distinct())
                await depo.KuyrugaEkleAsync(k, u.Id, kanal, simdi, iptal);
        }

        kullanicilar.UnionWith(_bekleyenler);
        var gonderilen = 0;
        foreach (var k in kullanicilar)
        {
            try
            {
                gonderilen += await GonderAsync(k, iptal);
            }
            catch (Exception hata) when (hata is not OperationCanceledException || !iptal.IsCancellationRequested)
            {
                // Bir kullanıcının hatası diğerlerinin bildirimini engellemez.
                _bekleyenler.Add(k);
                _log.LogError(hata, "Kullanıcı {Kullanici} bildirimleri işlenemedi", k);
            }
        }
        return gonderilen;
    }

    private async Task<int> GonderAsync(Guid kullanici, CancellationToken iptal)
    {
        var simdi = saat.SimdiUtc;
        var hedefler = await depo.HedeflerAsync(kullanici, iptal);
        var uyarilar = (await depo.YeniUyarilarAsync(simdi - _geriyeBakis, iptal)).ToDictionary(u => u.Id);
        var gonderilen = 0;
        foreach (var kayit in await depo.BekleyenlerAsync(kullanici, iptal))
        {
            if (!uyarilar.TryGetValue(kayit.UyariId, out var uyari) || !_kanallar.TryGetValue(kayit.Kanal, out var kanal) || !kanal.Hazir)
            {
                await depo.SonucYazAsync(kullanici, kayit.Id, KuyrukDurumu.Atlandi, kayit.Deneme, "kanal hazır değil ya da uyarı süresi geçti", simdi, iptal);
                continue;
            }
            if (await depo.SonSaatteGonderilenAsync(kullanici, kayit.Kanal, simdi, iptal) >= _a.SaatlikSinir)
            {
                await depo.SonucYazAsync(kullanici, kayit.Id, KuyrukDurumu.Atlandi, kayit.Deneme, $"saatlik sınır ({_a.SaatlikSinir})", simdi, iptal);
                continue;
            }

            var mesaj = Mesaj(uyari, veriGecikmesi);
            var basarili = false;
            string? sonHata = null;
            foreach (var hedef in hedefler.Where(h => h.Kanal == kayit.Kanal).ToList())
            {
                GonderimSonucu sonuc;
                try { sonuc = await kanal.GonderAsync(hedef, mesaj, iptal); }
                catch (Exception hata) when (hata is not OperationCanceledException || !iptal.IsCancellationRequested)
                {
                    // Kanal sözleşmesi sonuç döndürmektir; yine de beklenmeyen hata o hedefle sınırlı kalır.
                    sonuc = new GonderimSonucu(GonderimDurumu.GeciciHata, hata.GetType().Name);
                }
                Metrikler.Bildirim.Add(1, new KeyValuePair<string, object?>("kanal", hedef.Kanal), new KeyValuePair<string, object?>("sonuc", sonuc.Durum.ToString()));
                if (sonuc.Durum == GonderimDurumu.Gonderildi) basarili = true;
                else if (sonuc.Durum == GonderimDurumu.KaliciHata && hedef.Kanal == Kanal.Tarayici)
                    await depo.TarayiciAboneliginiSilAsync(kullanici, hedef.Adres, iptal);
                else sonHata = sonuc.Hata;
            }

            var deneme = kayit.Deneme + 1;
            var durum = basarili ? KuyrukDurumu.Gonderildi : deneme >= _a.EnCokDeneme ? KuyrukDurumu.Basarisiz : KuyrukDurumu.Bekliyor;
            await depo.SonucYazAsync(kullanici, kayit.Id, durum, deneme, basarili ? null : sonHata, simdi, iptal);
            if (basarili) gonderilen++;
            else _log.LogWarning("Bildirim gönderilemedi: kanal {Kanal}, deneme {Deneme}, durum {Durum}", kayit.Kanal, deneme, durum);
        }
        if ((await depo.BekleyenlerAsync(kullanici, iptal)).Count > 0) _bekleyenler.Add(kullanici);
        else _bekleyenler.Remove(kullanici);
        return gonderilen;
    }

    public static BildirimMesaji Mesaj(BildirilecekUyari u, TimeSpan veriGecikmesi = default)
    {
        var yon = u.Yon == "al" ? "AL" : "SAT";
        var dilim = u.Dilim switch { "5dk" => "5 dk", "1s" => "1 saat", _ => "günlük" };
        return new BildirimMesaji(
            $"{yon} {u.Sembol} · {dilim} · {u.Puan.ToString("0", Tr)} puan",
            $"Giriş {u.Giris.ToString("N2", Tr)} · Stop {u.Stop.ToString("N2", Tr)} · İlk hedef {u.IlkHedef.ToString("N2", Tr)} ({(u.Guc == "guclu" ? "güçlü" : "orta")}). {(veriGecikmesi > TimeSpan.Zero ? $"Fiyatlar ~{(int)veriGecikmesi.TotalMinutes} dk gecikmeli. " : "")}Yatırım tavsiyesi değildir.",
            $"/hisse/{u.Sembol}");
    }
}

public sealed record BildirimAyarlari
{
    /// <summary>Bu süreden eski uyarılar bildirilmez (geçerliliği geçmiştir).</summary>
    public TimeSpan GeriyeBakis { get; init; } = TimeSpan.FromMinutes(20);
    public int SaatlikSinir { get; init; } = 20;
    public int EnCokDeneme { get; init; } = 5;
}
