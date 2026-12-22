using System.Globalization;
using BitsOtoTrade.Application.Analiz;
using BitsOtoTrade.Application.Zaman;
using BitsOtoTrade.Domain.Seans;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.Abstractions;

namespace BitsOtoTrade.Application.Bildirim;

public sealed record SistemAlarmAyarlari
{
    /// <summary>Gecikme sürerken hatırlatma aralığı (tekrar engeli).</summary>
    public TimeSpan TekrarAraligi { get; init; } = TimeSpan.FromMinutes(60);
}

/// <summary>
/// Sistem alarmı (PRJ-0004 T13): seans içinde analiz gecikirse sistem sahiplerine açtıkları kanallardan (e-posta, tarayıcı) haber
/// verir. Alarm bir kez gider; gecikme sürerse <see cref="SistemAlarmAyarlari.TekrarAraligi"/> aralığında hatırlatılır; düzelince
/// "düzeldi" mesajı gider. Seans kapanınca alarm sessizce kapanır. Kanalı açık sistem sahibi yoksa yalnız loga yazılır.
/// Alarm durumu bellektedir: Worker yeniden başlarsa süren gecikme bir kez daha bildirilir.
/// </summary>
public sealed class SistemAlarmServisi(
    IServisDurumuDeposu servis, IBildirimDeposu depo, IEnumerable<IBildirimKanali> kanallar, SeansTakvimi takvim, ISaat saat,
    SistemAlarmAyarlari? ayarlar = null, ILogger<SistemAlarmServisi>? log = null, TimeSpan veriGecikmesi = default)
{
    private readonly Dictionary<string, IBildirimKanali> _kanallar = kanallar.ToDictionary(k => k.Ad);
    private readonly SistemAlarmAyarlari _a = ayarlar ?? new SistemAlarmAyarlari();
    private readonly ILogger _log = log ?? NullLogger<SistemAlarmServisi>.Instance;
    private static readonly CultureInfo Tr = CultureInfo.GetCultureInfo("tr-TR");
    private DateTimeOffset? _sonAlarm;

    public bool AlarmAcik => _sonAlarm is not null;

    /// <summary>Bir denetim turu; gönderilen mesaj sayısını döner.</summary>
    public async Task<int> DenetleAsync(CancellationToken iptal)
    {
        var simdi = saat.SimdiUtc;
        var durum = await servis.OkuAsync(AnalizDongusu.ServisAdi, iptal);
        var gecikme = AnalizGecikmesi.Gecikme(durum, takvim, simdi, veriGecikmesi);
        var (_, an) = IstanbulSaati.TarihVeSaat(simdi);
        var seansta = takvim.Saatler(IstanbulSaati.TarihVeSaat(simdi).Tarih)?.SurekliIslemde(an) == true;

        if (gecikme is { } g)
        {
            if (_sonAlarm is { } son && simdi - son < _a.TekrarAraligi) return 0;
            var ilk = _sonAlarm is null;
            _sonAlarm = simdi;
            var sonMum = durum?.SonMum is { } sm ? IstanbulSaati.YereleCevir(sm).ToString("dd.MM HH:mm", Tr) : "yok";
            _log.LogError("Sistem alarmı: analiz {Dakika} dakikadır gecikmede (son mum {SonMum}, durum {Durum})", (int)g.TotalMinutes, sonMum, durum?.Durum);
            return await GonderAsync(new BildirimMesaji(
                $"{(ilk ? "ALARM" : "Sürüyor")}: analiz {(int)g.TotalMinutes} dk gecikmede",
                $"Seans içinde analiz servisi {(int)g.TotalMinutes} dakikadır yeni mum işlemedi. Son işlenen mum: {sonMum}. " +
                $"Servis durumu: {durum?.Durum ?? "hiç çalışmadı"}. Uyarılar ve Demo kararları güncel değil; veri bağlantısını ve Worker'ı kontrol edin.",
                "/"), iptal);
        }

        if (_sonAlarm is null) return 0;
        _sonAlarm = null;
        if (!seansta)
        {
            _log.LogWarning("Sistem alarmı seans kapandığı için kapatıldı");
            return 0;
        }
        _log.LogInformation("Sistem alarmı: analiz yeniden güncel");
        return await GonderAsync(new BildirimMesaji("Düzeldi: analiz yeniden güncel",
            $"Analiz servisi yeniden mum işliyor. Son işlenen mum: {(durum?.SonMum is { } s2 ? IstanbulSaati.YereleCevir(s2).ToString("dd.MM HH:mm", Tr) : "yok")}.", "/"), iptal);
    }

    private async Task<int> GonderAsync(BildirimMesaji mesaj, CancellationToken iptal)
    {
        var gonderilen = 0;
        var sahipler = await depo.SistemSahipleriAsync(iptal);
        foreach (var k in sahipler)
        foreach (var h in await depo.HedeflerAsync(k, iptal))
        {
            if (!_kanallar.TryGetValue(h.Kanal, out var kanal) || !kanal.Hazir) continue;
            try
            {
                if ((await kanal.GonderAsync(h, mesaj, iptal)).Durum == GonderimDurumu.Gonderildi)
                {
                    gonderilen++;
                    Isletim.Metrikler.SistemAlarmi.Add(1);
                }
            }
            catch (Exception e) when (e is not OperationCanceledException || !iptal.IsCancellationRequested)
            {
                _log.LogError(e, "Sistem alarmı {Kanal} kanalından gönderilemedi", h.Kanal);
            }
        }
        if (gonderilen == 0) _log.LogWarning("Sistem alarmı hiçbir kanaldan gönderilemedi ({Sahip} sistem sahibi): bildirim kanalı açın", sahipler.Count);
        return gonderilen;
    }
}
