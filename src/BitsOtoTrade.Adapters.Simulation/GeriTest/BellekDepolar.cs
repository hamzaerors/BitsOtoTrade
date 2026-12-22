using BitsOtoTrade.Analysis.Formasyonlar;
using BitsOtoTrade.Analysis.Uyarilar;
using BitsOtoTrade.Application.Analiz;
using BitsOtoTrade.Application.Islem;
using BitsOtoTrade.Application.Veri;
using BitsOtoTrade.Domain.Islem;
using BitsOtoTrade.Domain.Piyasa;

namespace BitsOtoTrade.Adapters.Simulation.GeriTest;

// Geriye dönük test için bellekte depolar: canlı veritabanına ve ortak uyarı tablosuna geçmiş tarihli kayıt yazılmaz.
// Motor, analiz döngüsü ve Demo servisi canlıdakiyle aynı koddur; yalnız depolar bellektedir.

/// <summary>Pay ve dilim başına başlangıca göre sıralı mumlar; okuma ikili aramayla (aylık testlerde de hızlı).</summary>
public sealed class BellekMumDeposu : IMumDeposu
{
    private readonly Dictionary<(Sembol, ZamanDilimi), SortedList<DateTimeOffset, Mum>> _mumlar = [];

    public Task KaydetAsync(IReadOnlyCollection<Mum> mumlar, CancellationToken iptal)
    {
        foreach (var m in mumlar)
        {
            if (!_mumlar.TryGetValue((m.Sembol, m.Dilim), out var l)) _mumlar[(m.Sembol, m.Dilim)] = l = [];
            l[m.Baslangic] = m;
        }
        return Task.CompletedTask;
    }

    public Task<IReadOnlyList<Mum>> OkuAsync(Sembol sembol, ZamanDilimi dilim, DateTimeOffset baslangic, DateTimeOffset bitis, CancellationToken iptal)
    {
        if (!_mumlar.TryGetValue((sembol, dilim), out var l)) return Task.FromResult<IReadOnlyList<Mum>>([]);
        var sonuc = new List<Mum>();
        for (var i = IlkBuyukEsit(l, baslangic); i < l.Count && l.Keys[i] < bitis; i++) sonuc.Add(l.Values[i]);
        return Task.FromResult<IReadOnlyList<Mum>>(sonuc);
    }

    public Task<IReadOnlyList<Mum>> SonMumlarAsync(Sembol sembol, ZamanDilimi dilim, int adet, DateTimeOffset oncesi, CancellationToken iptal)
    {
        if (!_mumlar.TryGetValue((sembol, dilim), out var l)) return Task.FromResult<IReadOnlyList<Mum>>([]);
        var bitis = IlkBuyukEsit(l, oncesi);
        var bas = Math.Max(0, bitis - adet);
        var sonuc = new List<Mum>(bitis - bas);
        for (var i = bas; i < bitis; i++) sonuc.Add(l.Values[i]);
        return Task.FromResult<IReadOnlyList<Mum>>(sonuc);
    }

    private static int IlkBuyukEsit(SortedList<DateTimeOffset, Mum> l, DateTimeOffset an)
    {
        int a = 0, b = l.Count;
        while (a < b) { var o = (a + b) / 2; if (l.Keys[o] < an) a = o + 1; else b = o; }
        return a;
    }
}

public sealed class BellekFormasyonDeposu : IFormasyonDeposu
{
    public int Sayi { get; private set; }
    public Task KaydetAsync(IReadOnlyCollection<FormasyonTespiti> tespitler, CancellationToken iptal) { Sayi += tespitler.Count; return Task.CompletedTask; }
}

public sealed class BellekServisDurumu : IServisDurumuDeposu
{
    private ServisDurumu? _son;
    public Task YazAsync(ServisDurumu durum, CancellationToken iptal) { _son = durum; return Task.CompletedTask; }
    public Task<ServisDurumu?> OkuAsync(string ad, CancellationToken iptal) => Task.FromResult(_son);
}

/// <summary>Uyarılar ve sonuçları (G-19): kimlik verir, tekrarı engeller, sonucu bir kez yazar.</summary>
public sealed class BellekUyariDeposu : IUyariDeposu, IUyariSonucDeposu
{
    private readonly List<(long Id, Uyari Uyari, bool Gecikmis)> _kayitlar = [];
    private readonly Dictionary<long, UyariSonucu> _sonuclar = [];

    public Task<bool> KaydetAsync(Uyari u, bool gecikmis, DateTimeOffset an, CancellationToken iptal)
    {
        if (_kayitlar.Any(k => k.Uyari.Sembol == u.Sembol && k.Uyari.Dilim == u.Dilim && k.Uyari.Yon == u.Yon && k.Uyari.MumBaslangici == u.MumBaslangici))
            return Task.FromResult(false);
        _kayitlar.Add((_kayitlar.Count + 1, u, gecikmis));
        return Task.FromResult(true);
    }

    public Task<IReadOnlyList<UyariOzeti>> SonrakilerAsync(DateTimeOffset sonra, CancellationToken iptal) =>
        Task.FromResult<IReadOnlyList<UyariOzeti>>([.. _kayitlar.Where(k => k.Uyari.MumBaslangici > sonra)
            .Select(k => new UyariOzeti(k.Uyari.Sembol, k.Uyari.Dilim, k.Uyari.Yon, k.Uyari.MumBaslangici))]);

    public Task<long?> KimlikAsync(Sembol sembol, ZamanDilimi dilim, Yon yon, DateTimeOffset mumBaslangici, CancellationToken iptal) =>
        Task.FromResult(_kayitlar.Where(k => k.Uyari.Sembol == sembol && k.Uyari.Dilim == dilim && k.Uyari.Yon == yon && k.Uyari.MumBaslangici == mumBaslangici)
            .Select(k => (long?)k.Id).FirstOrDefault());

    public Task<IReadOnlyList<AcikUyari>> AciklarAsync(DateTimeOffset oncesi, int adet, CancellationToken iptal) =>
        Task.FromResult<IReadOnlyList<AcikUyari>>([.. _kayitlar.Where(k => !_sonuclar.ContainsKey(k.Id) && k.Uyari.MumBaslangici < oncesi).Take(adet)
            .Select(k => new AcikUyari(k.Id, k.Uyari.Sembol, k.Uyari.Dilim, k.Uyari.Yon, k.Uyari.MumBaslangici, k.Uyari.Giris, k.Uyari.OnerilenStop, k.Uyari.IlkHedef))]);

    public Task YazAsync(long uyariId, UyariSonucu sonuc, CancellationToken iptal)
    {
        _sonuclar.TryAdd(uyariId, sonuc);
        return Task.CompletedTask;
    }

    public int Sayi => _kayitlar.Count;
    public int AcikSayisi => _kayitlar.Count(k => !_sonuclar.ContainsKey(k.Id));

    /// <summary>Sonuçlanmış uyarılar ve uyarı mumunun tarihi (dönemlere ayırmak için).</summary>
    public IReadOnlyList<(DateTimeOffset Mum, SonuclanmisUyari Uyari)> Sonuclanmislar() =>
        [.. _kayitlar.Where(k => _sonuclar.ContainsKey(k.Id)).Select(k => (k.Uyari.MumBaslangici, new SonuclanmisUyari(k.Uyari.Sembol.Kod, k.Uyari.Dilim, k.Uyari.Yon,
            k.Uyari.Puan, k.Uyari.Tetikler, _sonuclar[k.Id], k.Uyari.Giris > 0 ? Math.Abs(k.Uyari.Giris - k.Uyari.OnerilenStop) / k.Uyari.Giris : 0)))];
}

/// <summary>Tek hesaplı işlem deposu: durum, gerçekleşmeler, olaylar ve günlük sonuçlar bellekte.</summary>
public sealed class BellekIslemDeposu(HesapDurumu durum, IReadOnlyDictionary<Sembol, decimal?> oranlar) : IIslemDeposu
{
    public HesapDurumu Durum { get; } = durum;
    public List<Gerceklesme> Gerceklesmeler { get; } = [];
    public List<RiskOlayi> Olaylar { get; } = [];
    public SortedDictionary<DateOnly, GunlukSonuc> Gunluk { get; } = [];
    public bool Calisiyor { get; private set; } = true;

    public Task<IReadOnlyList<AktifDemo>> AktifDemolarAsync(CancellationToken iptal) =>
        Task.FromResult<IReadOnlyList<AktifDemo>>(Calisiyor ? [new AktifDemo(Durum.HesapId, 1, null)] : []);

    public Task<long> OturumBaslatAsync(Guid h, decimal t, DateTimeOffset a, DateTimeOffset? b, CancellationToken i, StratejiSecimi? s = null) => Task.FromResult(1L);

    public Task<bool> GuncelleAsync(Guid hesapId, Func<long, HesapDurumu, IslemKaydi?> islem, CancellationToken iptal)
    {
        if (!Calisiyor) return Task.FromResult(false);
        if (islem(1, Durum) is { } k)
        {
            Gerceklesmeler.AddRange(k.Gerceklesmeler);
            Olaylar.AddRange(k.Olaylar);
            if (k.Gunluk is { } g) Gunluk[g.Gun] = g;
        }
        return Task.FromResult(true);
    }

    public Task OturumuBitirAsync(Guid h, string n, DateTimeOffset a, RiskAyarlari r, CancellationToken i) { Calisiyor = false; return Task.CompletedTask; }

    public Task<IReadOnlyDictionary<Sembol, decimal?>> AlimOranlariAsync(Guid h, CancellationToken i) => Task.FromResult(oranlar);
}

/// <summary>
/// Verilen mumlardan (CSV) piyasa verisi. CSV'de pazar, tedbir ve sıra durumu yoktur: Yıldız Pazar ve tedbirsiz
/// varsayılır, devre kesici mumlardan tahmin edilir (raporda yazılır). Canlı akış yoktur.
/// </summary>
public sealed class ListePiyasaVerisi(IEnumerable<Mum> mumlar) : IPiyasaVerisi
{
    private readonly BellekMumDeposu _depo = Yukle(mumlar);

    private static BellekMumDeposu Yukle(IEnumerable<Mum> mumlar)
    {
        var d = new BellekMumDeposu();
        d.KaydetAsync([.. mumlar], default).GetAwaiter().GetResult();
        return d;
    }

    public Task<IReadOnlyList<Mum>> GecmisMumlarAsync(Sembol sembol, ZamanDilimi dilim, DateTimeOffset baslangic, DateTimeOffset bitis, CancellationToken iptal) =>
        _depo.OkuAsync(sembol, dilim, baslangic, bitis, iptal);

    public Task<PayDurumu?> PayDurumuAsync(Sembol sembol, CancellationToken iptal) =>
        Task.FromResult<PayDurumu?>(new PayDurumu(new Pay(sembol, Pazar.YildizPazar), SiraDurumu.SurekliIslem, SiraTahmini: true));

    public IAsyncEnumerable<Mum> CanliMumlarAsync(IReadOnlyCollection<Sembol> semboller, DateTimeOffset sonra, CancellationToken iptal) =>
        throw new NotSupportedException("Geriye dönük testte canlı akış yoktur.");
}
