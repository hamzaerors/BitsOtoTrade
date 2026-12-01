using System.Runtime.CompilerServices;
using BitsOtoTrade.Application.Veri;
using BitsOtoTrade.Application.Zaman;
using BitsOtoTrade.Domain.Piyasa;
using BitsOtoTrade.Domain.Seans;

namespace BitsOtoTrade.Adapters.Simulation.Veri;

/// <summary>
/// Tohumdan üretilen yapay piyasa verisi: yalnız YAZILIM TESTİ için (K-016). Formasyon ve göstergelerin öngörü gücü
/// yoktur; ekranda her zaman "yapay" etiketiyle gösterilir. Aynı tohum ve sembol her zaman aynı seriyi üretir.
/// 5 dakikalık mumlar seans takvimine göre (tam gün 96, yarım gün 30); günlük mum günün 5 dakikalıklarından.
/// </summary>
public sealed class YapayPiyasaVerisi(SeansTakvimi takvim, ISaat saat, int tohum = 20261130) : IPiyasaVerisi
{
    public Task<IReadOnlyList<Mum>> GecmisMumlarAsync(Sembol sembol, ZamanDilimi dilim, DateTimeOffset baslangic, DateTimeOffset bitis, CancellationToken iptal)
    {
        var sinir = bitis < saat.SimdiUtc ? bitis : saat.SimdiUtc;
        var sonuc = new List<Mum>();
        var gun = IstanbulSaati.TarihVeSaat(baslangic).Tarih;
        var sonGun = IstanbulSaati.TarihVeSaat(sinir).Tarih;
        for (; gun <= sonGun; gun = gun.AddDays(1))
        {
            var gunMumlari = GunMumlari(sembol, gun);
            if (gunMumlari.Count == 0) continue;
            if (dilim == ZamanDilimi.BesDakika)
                sonuc.AddRange(gunMumlari.Where(m => m.Baslangic >= baslangic && m.Baslangic.AddMinutes(5) <= sinir));
            else if (dilim == ZamanDilimi.BirGun)
            {
                var gunluk = MumBirlestirici.Birlestir(gunMumlari, ZamanDilimi.BirGun, IstanbulSaati.Utc(gun, TimeOnly.MinValue));
                var kapanis = IstanbulSaati.Utc(gun, takvim.Saatler(gun)!.KapanisBitis);
                if (kapanis <= sinir) sonuc.Add(gunluk);
            }
            else throw new NotSupportedException("Saatlik mum 5 dakikalıklardan üretilir (MumToplayici).");
        }
        return Task.FromResult<IReadOnlyList<Mum>>(sonuc);
    }

    public Task<PayDurumu?> PayDurumuAsync(Sembol sembol, CancellationToken iptal)
    {
        var (tarih, s) = IstanbulSaati.TarihVeSaat(saat.SimdiUtc);
        var sira = takvim.Saatler(tarih)?.SurekliIslemde(s) == true ? SiraDurumu.SurekliIslem : SiraDurumu.Kapali;
        return Task.FromResult<PayDurumu?>(new PayDurumu(new Pay(sembol, Pazar.YildizPazar), sira));
    }

    /// <summary>
    /// Kapanışı <paramref name="sonra"/>'dan sonra olan mumları verir: önce geçmişte kalanlar (tamamlama), sonra sanal saat
    /// ilerledikçe kapananlar; saat ilerlemezse bekler (yoklama aralığı 50 ms).
    /// </summary>
    public async IAsyncEnumerable<Mum> CanliMumlarAsync(IReadOnlyCollection<Sembol> semboller, DateTimeOffset sonra, [EnumeratorCancellation] CancellationToken iptal)
    {
        var son = sonra < saat.SimdiUtc ? sonra : saat.SimdiUtc;
        while (!iptal.IsCancellationRequested)
        {
            var simdi = saat.SimdiUtc;
            if (simdi > son)
            {
                foreach (var s in semboller)
                foreach (var m in (await GecmisMumlarAsync(s, ZamanDilimi.BesDakika, son.AddMinutes(-5), simdi, iptal))
                         .Where(m => m.Baslangic.AddMinutes(5) > son && m.Baslangic.AddMinutes(5) <= simdi))
                    yield return m;
                son = simdi;
            }
            await Task.Delay(TimeSpan.FromMilliseconds(50), iptal).ContinueWith(_ => { }, TaskScheduler.Default);
        }
    }

    /// <summary>Bir günün 5 dakikalık mumları; tatilde boş. Günün açılışı bir önceki günün üretim sonucuna bağlı değildir.</summary>
    internal IReadOnlyList<Mum> GunMumlari(Sembol sembol, DateOnly gun)
    {
        var seans = takvim.Saatler(gun);
        if (seans is null) return [];
        // Günlük başlangıç fiyatı sembol ve tarihten türeyen yavaş bir dalga + gürültü: geçmiş istenen tarihten
        // bağımsız aynı çıkar (önceki günleri üretmeden).
        var r = new Random(KararliKarma(sembol.Kod, gun.DayNumber, tohum));
        var tabanFiyat = 20m + KararliKarma(sembol.Kod, 0, tohum) % 300;
        var dalga = (decimal)Math.Sin(gun.DayNumber / 40.0) * 0.15m + (decimal)Math.Sin(gun.DayNumber / 9.0) * 0.05m;
        var fiyat = tabanFiyat * (1 + dalga);
        var liste = new List<Mum>(96);
        foreach (var t in SeansDilimleri.BesDakikalikBaslangiclar(seans))
        {
            var acilis = FiyatAdimi.Yuvarla(fiyat, YuvarlamaYonu.Asagi);
            var degisim = (decimal)(r.NextDouble() - 0.5) * 0.006m * acilis;
            var kapanis = FiyatAdimi.Yuvarla(Math.Max(0.05m, acilis + degisim), YuvarlamaYonu.Asagi);
            var fitil = (decimal)r.NextDouble() * 0.002m * acilis;
            var yuksek = FiyatAdimi.Yuvarla(Math.Max(acilis, kapanis) + fitil, YuvarlamaYonu.Yukari);
            var dusuk = FiyatAdimi.Yuvarla(Math.Max(0.01m, Math.Min(acilis, kapanis) - fitil), YuvarlamaYonu.Asagi);
            var hacim = 1000L + r.Next(0, 9000) + (t.Hour == 10 || t.Hour == 17 ? 5000 : 0);
            liste.Add(new Mum(sembol, ZamanDilimi.BesDakika, IstanbulSaati.Utc(gun, t), acilis, yuksek, dusuk, kapanis, hacim));
            fiyat = kapanis;
        }
        return liste;
    }

    /// <summary>string.GetHashCode süreç başına değişir; burada her çalıştırmada aynı sonucu veren FNV-1a.</summary>
    private static int KararliKarma(string metin, int sayi, int tohum)
    {
        unchecked
        {
            var h = 2166136261u ^ (uint)tohum;
            foreach (var c in metin) h = (h ^ c) * 16777619u;
            h = (h ^ (uint)sayi) * 16777619u;
            return (int)(h & 0x7FFFFFFF);
        }
    }
}
