using BitsOtoTrade.Application.Zaman;

namespace BitsOtoTrade.Adapters.Simulation.Zaman;

/// <summary>Elle ilerletilen saat: testler ve Demo oynatımı için. Geri gitmez.</summary>
public sealed class SanalSaat(DateTimeOffset baslangic) : ISaat
{
    private readonly Lock _kilit = new();
    private DateTimeOffset _simdi = baslangic.ToUniversalTime();

    public DateTimeOffset SimdiUtc
    {
        get { lock (_kilit) return _simdi; }
    }

    public void Ilerlet(TimeSpan sure)
    {
        if (sure < TimeSpan.Zero)
            throw new ArgumentOutOfRangeException(nameof(sure), sure, "Sanal saat geri alınamaz.");
        lock (_kilit) _simdi = _simdi.Add(sure);
    }

    public void Ayarla(DateTimeOffset an)
    {
        var utc = an.ToUniversalTime();
        lock (_kilit)
        {
            if (utc < _simdi)
                throw new ArgumentOutOfRangeException(nameof(an), an, "Sanal saat geri alınamaz.");
            _simdi = utc;
        }
    }
}
