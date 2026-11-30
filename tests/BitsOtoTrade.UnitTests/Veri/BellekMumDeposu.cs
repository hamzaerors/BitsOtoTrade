using BitsOtoTrade.Application.Veri;
using BitsOtoTrade.Domain.Piyasa;

namespace BitsOtoTrade.UnitTests.Veri;

/// <summary>Birim testleri için bellekte mum deposu (veritabanı entegrasyon testlerinde gerçeği sınanır).</summary>
internal sealed class BellekMumDeposu : IMumDeposu
{
    private readonly Dictionary<(Sembol, ZamanDilimi, DateTimeOffset), Mum> _mumlar = [];

    public IReadOnlyCollection<Mum> Tumu => _mumlar.Values;

    public Task KaydetAsync(IReadOnlyCollection<Mum> mumlar, CancellationToken iptal)
    {
        foreach (var m in mumlar) _mumlar[(m.Sembol, m.Dilim, m.Baslangic)] = m;
        return Task.CompletedTask;
    }

    public Task<IReadOnlyList<Mum>> OkuAsync(Sembol sembol, ZamanDilimi dilim, DateTimeOffset baslangic, DateTimeOffset bitis, CancellationToken iptal) =>
        Task.FromResult<IReadOnlyList<Mum>>([.. _mumlar.Values.Where(m => m.Sembol == sembol && m.Dilim == dilim && m.Baslangic >= baslangic && m.Baslangic < bitis).OrderBy(m => m.Baslangic)]);

    public Task<IReadOnlyList<Mum>> SonMumlarAsync(Sembol sembol, ZamanDilimi dilim, int adet, DateTimeOffset oncesi, CancellationToken iptal) =>
        Task.FromResult<IReadOnlyList<Mum>>([.. _mumlar.Values.Where(m => m.Sembol == sembol && m.Dilim == dilim && m.Baslangic < oncesi).OrderBy(m => m.Baslangic).TakeLast(adet)]);
}
