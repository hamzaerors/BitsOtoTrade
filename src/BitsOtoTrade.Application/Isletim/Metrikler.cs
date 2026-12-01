using System.Diagnostics.Metrics;

namespace BitsOtoTrade.Application.Isletim;

/// <summary>
/// Uygulama metrikleri (PRJ-0004 T16), .NET <see cref="Meter"/> ile. Canlı izleme: <c>dotnet-counters monitor -n BitsOtoTrade.Worker
/// --counters BitsOtoTrade</c>; Worker ayrıca belirli aralıkla loga özet yazar (<see cref="MetrikOzeti"/>). Etiketlerde kişisel veri,
/// hesap kimliği ya da tutar yoktur (yalnız dilim, durum, kanal, tür gibi sınırlı değerler).
/// </summary>
public static class Metrikler
{
    public const string Ad = "BitsOtoTrade";
    public static readonly Meter Olcer = new(Ad, "1.0");

    public static readonly Counter<long> MumIslendi = Olcer.CreateCounter<long>("bitsoto.mum.islenen", "{mum}", "Analize gelen 5 dakikalık mum (etiket: durum)");
    public static readonly Histogram<double> MumIslemeSuresi = Olcer.CreateHistogram<double>("bitsoto.mum.isleme_suresi", "ms", "Bir mumun analiz ve kayıt süresi");
    public static readonly Histogram<double> MumGecikmesi = Olcer.CreateHistogram<double>("bitsoto.mum.gecikme", "s", "Mum kapanışından işlenmesine kadar geçen süre");
    public static readonly Counter<long> UyariUretildi = Olcer.CreateCounter<long>("bitsoto.uyari.uretilen", "{uyari}", "Kaydedilen uyarı (etiket: dilim, guc, gecikmis)");
    public static readonly Counter<long> DemoIslendi = Olcer.CreateCounter<long>("bitsoto.demo.islenen", "{hesap}", "Mumda işlenen Demo hesabı");
    public static readonly Counter<long> DemoHatasi = Olcer.CreateCounter<long>("bitsoto.demo.hata", "{hesap}", "Mumda işlenemeyen Demo hesabı");
    public static readonly Counter<long> Gerceklesme = Olcer.CreateCounter<long>("bitsoto.demo.gerceklesme", "{islem}", "Demo alım/satım gerçekleşmesi (etiket: yon)");
    public static readonly Counter<long> RiskOlayi = Olcer.CreateCounter<long>("bitsoto.demo.risk_olayi", "{olay}", "Risk olayı (etiket: tur)");
    public static readonly Counter<long> Bildirim = Olcer.CreateCounter<long>("bitsoto.bildirim.gonderim", "{mesaj}", "Bildirim gönderim denemesi (etiket: kanal, sonuc)");
    public static readonly Counter<long> SistemAlarmi = Olcer.CreateCounter<long>("bitsoto.alarm.gonderilen", "{mesaj}", "Gönderilen sistem alarmı mesajı");
}

/// <summary>
/// Metriklerin süreç içi özeti: sayaç toplamları, dağılımların adedi/ortalaması/en büyüğü. Worker bunu belirli aralıkla loga yazar;
/// testler de aynı dinleyiciyle ölçümü doğrular.
/// </summary>
public sealed class MetrikOzeti : IDisposable
{
    private readonly MeterListener _dinleyici = new();
    private readonly Lock _kilit = new();
    private readonly Dictionary<string, long> _sayaclar = [];
    private readonly Dictionary<string, (long Adet, double Toplam, double EnCok)> _dagilimlar = [];

    public MetrikOzeti()
    {
        _dinleyici.InstrumentPublished = (aygit, d) => { if (aygit.Meter.Name == Metrikler.Ad) d.EnableMeasurementEvents(aygit); };
        _dinleyici.SetMeasurementEventCallback<long>((aygit, deger, etiketler, _) => Ekle(aygit, deger, etiketler));
        _dinleyici.SetMeasurementEventCallback<double>((aygit, deger, etiketler, _) => Ekle(aygit, deger, etiketler));
        _dinleyici.Start();
    }

    private void Ekle(Instrument aygit, double deger, ReadOnlySpan<KeyValuePair<string, object?>> etiketler)
    {
        var anahtar = aygit.Name;
        if (etiketler.Length > 0)
        {
            var parcalar = new List<string>(etiketler.Length);
            foreach (var e in etiketler) parcalar.Add($"{e.Key}={e.Value}");
            parcalar.Sort(StringComparer.Ordinal);
            anahtar += "{" + string.Join(",", parcalar) + "}";
        }
        lock (_kilit)
        {
            if (aygit is Histogram<double>)
            {
                var (a, t, m) = _dagilimlar.GetValueOrDefault(aygit.Name);
                _dagilimlar[aygit.Name] = (a + 1, t + deger, Math.Max(m, deger));
            }
            else _sayaclar[anahtar] = _sayaclar.GetValueOrDefault(anahtar) + (long)deger;
        }
    }

    /// <summary>Sayaç toplamı; <paramref name="etiket"/> verilirse yalnız o etiketli seri ("durum=Kabul").</summary>
    public long Sayac(string ad, string? etiket = null)
    {
        lock (_kilit)
            return _sayaclar.Where(k => k.Key == ad || k.Key.StartsWith(ad + "{", StringComparison.Ordinal))
                .Where(k => etiket is null || k.Key.Contains(etiket, StringComparison.Ordinal)).Sum(k => k.Value);
    }

    public (long Adet, double Ortalama, double EnCok) Dagilim(string ad)
    {
        lock (_kilit)
            return _dagilimlar.TryGetValue(ad, out var d) ? (d.Adet, d.Adet == 0 ? 0 : d.Toplam / d.Adet, d.EnCok) : (0, 0, 0);
    }

    /// <summary>Sıfırlamadan tek satırlık özet (tanı ve test).</summary>
    public string OzetVeSifirlamadan()
    {
        lock (_kilit) return string.Join("; ", _sayaclar.OrderBy(k => k.Key, StringComparer.Ordinal).Select(k => $"{k.Key}={k.Value}"));
    }

    /// <summary>Tek satırlık özet ve sıfırlama (aralık başına değerler).</summary>
    public string OzetVeSifirla()
    {
        lock (_kilit)
        {
            var parcalar = _sayaclar.OrderBy(k => k.Key, StringComparer.Ordinal).Select(k => $"{k.Key}={k.Value}")
                .Concat(_dagilimlar.OrderBy(k => k.Key, StringComparer.Ordinal)
                    .Select(k => $"{k.Key}: adet {k.Value.Adet}, ort {k.Value.Toplam / Math.Max(1, k.Value.Adet):0.#}, en çok {k.Value.EnCok:0.#}"));
            var metin = string.Join("; ", parcalar);
            _sayaclar.Clear();
            _dagilimlar.Clear();
            return metin.Length == 0 ? "ölçüm yok" : metin;
        }
    }

    public void Dispose() => _dinleyici.Dispose();
}
