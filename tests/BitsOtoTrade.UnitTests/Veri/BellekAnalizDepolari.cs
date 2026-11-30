using BitsOtoTrade.Domain.Piyasa;
using BitsOtoTrade.Analysis.Formasyonlar;
using BitsOtoTrade.Analysis.Uyarilar;
using BitsOtoTrade.Application.Analiz;

namespace BitsOtoTrade.UnitTests.Veri;

internal sealed class BellekFormasyonDeposu : IFormasyonDeposu
{
    public List<FormasyonTespiti> Kayitlar { get; } = [];

    public Task KaydetAsync(IReadOnlyCollection<FormasyonTespiti> tespitler, CancellationToken iptal)
    {
        foreach (var t in tespitler)
            if (!Kayitlar.Any(k => k.Sembol == t.Sembol && k.Dilim == t.Dilim && k.Tur == t.Tur && k.TamamlanmaZamani == t.TamamlanmaZamani))
                Kayitlar.Add(t);
        return Task.CompletedTask;
    }
}

internal sealed class BellekUyariDeposu : IUyariDeposu
{
    public List<(Uyari Uyari, bool Gecikmis)> Kayitlar { get; } = [];

    public Task<bool> KaydetAsync(Uyari uyari, bool gecikmis, DateTimeOffset an, CancellationToken iptal)
    {
        if (Kayitlar.Any(k => k.Uyari.Sembol == uyari.Sembol && k.Uyari.Dilim == uyari.Dilim && k.Uyari.Yon == uyari.Yon && k.Uyari.MumBaslangici == uyari.MumBaslangici))
            return Task.FromResult(false);
        Kayitlar.Add((uyari, gecikmis));
        return Task.FromResult(true);
    }

    public Task<IReadOnlyList<UyariOzeti>> SonrakilerAsync(DateTimeOffset sonra, CancellationToken iptal) =>
        Task.FromResult<IReadOnlyList<UyariOzeti>>([.. Kayitlar.Where(k => k.Uyari.MumBaslangici > sonra)
            .Select(k => new UyariOzeti(k.Uyari.Sembol, k.Uyari.Dilim, k.Uyari.Yon, k.Uyari.MumBaslangici))]);

    public Task<long?> KimlikAsync(Sembol sembol, ZamanDilimi dilim, Yon yon, DateTimeOffset mumBaslangici, CancellationToken iptal)
    {
        var i = Kayitlar.FindIndex(k => k.Uyari.Sembol == sembol && k.Uyari.Dilim == dilim && k.Uyari.Yon == yon && k.Uyari.MumBaslangici == mumBaslangici);
        return Task.FromResult<long?>(i < 0 ? null : i + 1);
    }
}

internal sealed class BellekServisDurumu : IServisDurumuDeposu
{
    public Dictionary<string, ServisDurumu> Kayitlar { get; } = [];

    public Task YazAsync(ServisDurumu durum, CancellationToken iptal)
    {
        Kayitlar[durum.Ad] = durum;
        return Task.CompletedTask;
    }

    public Task<ServisDurumu?> OkuAsync(string ad, CancellationToken iptal) =>
        Task.FromResult(Kayitlar.TryGetValue(ad, out var d) ? d : null);
}
