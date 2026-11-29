using BitsOtoTrade.Application.Zaman;

namespace BitsOtoTrade.Infrastructure.Zaman;

/// <summary>Gerçek saat. ISaat'in tek gerçek uygulaması; TimeProvider üzerinden okunur ki testte değiştirilebilsin.</summary>
public sealed class SistemSaati(TimeProvider? saglayici = null) : ISaat
{
    private readonly TimeProvider _saglayici = saglayici ?? TimeProvider.System;

    public DateTimeOffset SimdiUtc => _saglayici.GetUtcNow();
}
