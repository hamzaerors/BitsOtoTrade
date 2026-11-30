using System.Text.Json;
using Microsoft.Extensions.Logging;

namespace BitsOtoTrade.Infrastructure.Gunluk;

/// <summary>
/// Yapılandırılmış log (N-09): her satır bir JSON nesnesi, günlük dosya (<c>bitsoto-{servis}-yyyyMMdd.log</c>).
/// Gün değişince <see cref="SaklamaGun"/> günden eski dosyalar silinir (varsayılan 90). Zamanlar UTC.
/// Sır loglanmaz kuralı çağıranlarındır; bu sağlayıcı mesajı olduğu gibi yazar.
/// </summary>
public sealed class DosyaGunlukSaglayici : ILoggerProvider
{
    private readonly string _klasor;
    private readonly string _servis;
    private readonly Func<DateTimeOffset> _saat;
    private readonly object _kilit = new();

    // Türkçe karakterler kaçış dizisine çevrilmez (log dosyası elle okunur; HTML'e gömülmez).
    private static readonly JsonSerializerOptions Secenek = new() { Encoder = System.Text.Encodings.Web.JavaScriptEncoder.UnsafeRelaxedJsonEscaping };
    private DateOnly? _gun;
    private StreamWriter? _yazici;

    public int SaklamaGun { get; }
    public LogLevel EnAz { get; }

    public DosyaGunlukSaglayici(string klasor, string servis, int saklamaGun = 90, LogLevel enAz = LogLevel.Information, Func<DateTimeOffset>? saat = null)
    {
        if (saklamaGun < 1) throw new ArgumentOutOfRangeException(nameof(saklamaGun));
        _klasor = klasor;
        _servis = servis;
        SaklamaGun = saklamaGun;
        EnAz = enAz;
        _saat = saat ?? (() => DateTimeOffset.UtcNow);
        Directory.CreateDirectory(klasor);
    }

    public ILogger CreateLogger(string categoryName) => new Gunlukcu(this, categoryName);

    internal void Yaz(LogLevel seviye, string kategori, EventId olay, string mesaj, Exception? hata)
    {
        var an = _saat();
        var satir = JsonSerializer.Serialize(new
        {
            zaman = an.UtcDateTime.ToString("O"),
            seviye = seviye.ToString(),
            kategori,
            olay = olay.Id == 0 ? null : (int?)olay.Id,
            mesaj,
            hata = hata?.ToString(),
        }, Secenek);
        lock (_kilit)
        {
            // Log yazılamaması (disk dolu, dosya kilitli, izin) asıl işi durdurmaz: hata sayılır, satır konsola düşer,
            // sonraki satırda dosya yeniden açılmaya çalışılır.
            try
            {
                var gun = DateOnly.FromDateTime(an.UtcDateTime);
                if (_gun != gun || _yazici is null)
                {
                    _yazici?.Dispose();
                    _yazici = null;
                    // Paylaşımlı yazma: yeniden başlatmada eski süreç dosyayı henüz bırakmadıysa yeni süreç de ekleyebilir.
                    _yazici = new StreamWriter(new FileStream(Path.Combine(_klasor, $"bitsoto-{_servis}-{gun:yyyyMMdd}.log"),
                        FileMode.Append, FileAccess.Write, FileShare.ReadWrite | FileShare.Delete)) { AutoFlush = true };
                    _gun = gun;
                    Temizle(gun);
                }
                _yazici.WriteLine(satir);
            }
            catch (Exception yazmaHatasi) when (yazmaHatasi is IOException or UnauthorizedAccessException)
            {
                YazmaHatasi++;
                _yazici?.Dispose();
                _yazici = null;
                try { Console.Error.WriteLine(satir); } catch (IOException) { /* konsol da yoksa satır düşer */ }
            }
        }
    }

    /// <summary>Yazılamayan log satırı sayısı.</summary>
    public int YazmaHatasi { get; private set; }

    /// <summary>Bu servisin saklama süresi dolmuş log dosyalarını siler; diğer dosyalara dokunmaz.</summary>
    private void Temizle(DateOnly bugun)
    {
        var sinir = bugun.AddDays(-SaklamaGun);
        foreach (var yol in Directory.EnumerateFiles(_klasor, $"bitsoto-{_servis}-*.log"))
        {
            var ad = Path.GetFileNameWithoutExtension(yol);
            if (ad.Length >= 8 && DateOnly.TryParseExact(ad[^8..], "yyyyMMdd", out var g) && g < sinir)
            {
                try { File.Delete(yol); }
                catch (Exception hata) when (hata is IOException or UnauthorizedAccessException) { /* sonraki gün yeniden denenir */ }
            }
        }
    }

    public void Dispose()
    {
        lock (_kilit) { _yazici?.Dispose(); _yazici = null; }
    }

    private sealed class Gunlukcu(DosyaGunlukSaglayici s, string kategori) : ILogger
    {
        public IDisposable? BeginScope<TState>(TState state) where TState : notnull => null;
        public bool IsEnabled(LogLevel logLevel) => logLevel >= s.EnAz && logLevel != LogLevel.None;
        public void Log<TState>(LogLevel logLevel, EventId eventId, TState state, Exception? exception, Func<TState, Exception?, string> formatter)
        {
            if (IsEnabled(logLevel)) s.Yaz(logLevel, kategori, eventId, formatter(state, exception), exception);
        }
    }
}
