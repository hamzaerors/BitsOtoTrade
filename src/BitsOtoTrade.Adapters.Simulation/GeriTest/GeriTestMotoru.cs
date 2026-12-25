using System.Globalization;
using System.Text;
using BitsOtoTrade.Adapters.Simulation.Islem;
using BitsOtoTrade.Adapters.Simulation.Zaman;
using BitsOtoTrade.Analysis.Uyarilar;
using BitsOtoTrade.Application.Analiz;
using BitsOtoTrade.Application.Islem;
using BitsOtoTrade.Application.Rapor;
using BitsOtoTrade.Application.Veri;
using BitsOtoTrade.Domain.Islem;
using BitsOtoTrade.Domain.Piyasa;
using BitsOtoTrade.Domain.Seans;

namespace BitsOtoTrade.Adapters.Simulation.GeriTest;

/// <param name="Ayrim">
/// Örneklem dışı dönemin ilk günü (P0-3): parametreler yalnız önceki dönemde ayarlanır, sonraki dönem doğrulama içindir. Boşsa tek dönem.
/// </param>
public sealed record GeriTestAyarlari(
    IReadOnlyList<Sembol> Paylar,
    DateOnly Baslangic,
    DateOnly Bitis,
    decimal Tutar,
    decimal AlimOrani,
    DateOnly? Ayrim = null,
    RiskAyarlari? Risk = null,
    string VeriKaynagi = "yapay",
    StratejiAyarlari? Strateji = null);

public sealed record DonemSonucu(
    string Ad,
    DateOnly Baslangic,
    DateOnly Bitis,
    int UyariSayisi,
    int BesDakikaUyari,
    PerformansOzeti Performans,
    BasariKapisiSonucu Kapi,
    IReadOnlyList<UyariBasariSatiri> UyariSatirlari);

public sealed record GeriTestSonucu(
    GeriTestAyarlari Ayarlar,
    int IslemGunu,
    int IslenenMum,
    int Formasyon,
    int AcikKalanUyari,
    IReadOnlyList<DonemSonucu> Donemler,
    IReadOnlyList<Gerceklesme> Gerceklesmeler,
    IReadOnlyList<RiskOlayi> Olaylar,
    IReadOnlyList<GunlukSonuc> Gunler,
    Kiyas Kiyas);

/// <summary>
/// Geriye dönük test (G-18). Canlıdakiyle aynı analiz döngüsü, Demo servisi, işlem motoru (R-01–R-15, K-032), sanal aracı kurum
/// (kayma ve komisyon dahil) ve uyarı sonuçlandırıcı kullanılır; depolar bellektedir. Aynı girdi aynı sonucu verir.
/// </summary>
public static class GeriTestMotoru
{
    public static async Task<GeriTestSonucu> CalistirAsync(IPiyasaVerisi kaynak, SeansTakvimi takvim, GeriTestAyarlari a, CancellationToken iptal = default)
    {
        if (a.Bitis < a.Baslangic) throw new ArgumentException("Bitiş başlangıçtan önce olamaz.");
        if (a.Paylar.Count == 0) throw new ArgumentException("En az bir pay gerekli.");
        var risk = a.Risk ?? RiskAyarlari.Varsayilan;
        var saat = new SanalSaat(IstanbulSaati.Utc(a.Baslangic, new TimeOnly(9, 0)));
        var mumlar = new BellekMumDeposu();
        var formasyonlar = new BellekFormasyonDeposu();
        var uyarilar = new BellekUyariDeposu();
        var hesap = HesapDurumu.Yeni(Guid.Empty, a.Tutar);
        var islem = new BellekIslemDeposu(hesap, a.Paylar.ToDictionary(p => p, _ => (decimal?)a.AlimOrani));

        foreach (var p in a.Paylar) await new GecmisYukleyici(kaynak, mumlar, takvim, saat).YukleAsync(p, iptal);
        var dongu = new AnalizDongusu(mumlar, formasyonlar, uyarilar, new BellekServisDurumu(), takvim, saat);
        // Sıra durumu testin saatine göre: kaynağın kendi saati (tüm mumlar erişilsin diye bitişe kurulu) kullanılmaz.
        var demo = new DemoServisi(islem, new SanalAraciKurum(risk), new TestSaatliVeri(kaynak, saat, takvim), mumlar, uyarilar, takvim, risk,
            strateji: a.Strateji ?? StratejiAyarlari.Varsayilan);
        await dongu.BaslatAsync(a.Paylar, iptal);

        int gunSayisi = 0, mumSayisi = 0;
        for (var gun = a.Baslangic; gun <= a.Bitis; gun = gun.AddDays(1))
        {
            iptal.ThrowIfCancellationRequested();
            var seans = takvim.Saatler(gun);
            if (seans is null) continue;
            gunSayisi++;
            var bas = IstanbulSaati.Utc(gun, TimeOnly.MinValue);
            var son = IstanbulSaati.Utc(gun.AddDays(1), TimeOnly.MinValue);
            var gunMumlari = new List<Mum>();
            foreach (var p in a.Paylar) gunMumlari.AddRange(await kaynak.GecmisMumlarAsync(p, ZamanDilimi.BesDakika, bas, son, iptal));
            foreach (var m in gunMumlari.OrderBy(m => m.Baslangic).ThenBy(m => m.Sembol.Kod))
            {
                // Saat mum kapanışında: mum canlı gelmiş gibi işlenir (gecikmiş sayılmaz).
                if (m.Baslangic.AddMinutes(5) > saat.SimdiUtc) saat.Ayarla(m.Baslangic.AddMinutes(5));
                var sonuc = await dongu.IsleAsync(m, iptal);
                await demo.MumKapandiAsync(m, sonuc, iptal);
                mumSayisi++;
            }
            var kapanis = IstanbulSaati.Utc(gun, seans.KapanisBitis.Add(TimeSpan.FromMinutes(5)));
            if (kapanis > saat.SimdiUtc) saat.Ayarla(kapanis);
            await dongu.GunuKapatAsync(gun, a.Paylar, iptal);
        }

        // Uyarı sonuçları: süresi dolan uyarılar da sonuçlansın diye saat bitişten sonraya alınır (günlük uyarı için 45 gün).
        var sonuclandirma = new SanalSaat(saat.SimdiUtc.AddDays(45));
        await new UyariSonucServisi(uyarilar, mumlar, takvim, sonuclandirma).SonuclandirAsync(iptal);

        var donemler = new List<DonemSonucu>();
        var tumu = uyarilar.Sonuclanmislar();
        var gunler = islem.Gunluk.Values.ToList();
        IEnumerable<(string Ad, DateOnly Bas, DateOnly Bit)> araliklar = a.Ayrim is { } ayrim && ayrim > a.Baslangic && ayrim <= a.Bitis
            ? [("Örneklem içi", a.Baslangic, ayrim.AddDays(-1)), ("Örneklem dışı", ayrim, a.Bitis)]
            : [("Tüm dönem", a.Baslangic, a.Bitis)];
        foreach (var (ad, b, s) in araliklar)
        {
            var dUyari = tumu.Where(x => Tarih(x.Mum) >= b && Tarih(x.Mum) <= s).Select(x => x.Uyari).ToList();
            var dGun = gunler.Where(g => g.Gun >= b && g.Gun <= s).ToList();
            var dIslem = islem.Gerceklesmeler.Where(g => Tarih(g.Zaman) >= b && Tarih(g.Zaman) <= s).ToList();
            var baslangicTutari = dGun.Count > 0 ? dGun[0].GunBasi : a.Tutar;
            donemler.Add(new DonemSonucu(ad, b, s, dUyari.Count, dUyari.Count(u => u.Dilim == ZamanDilimi.BesDakika),
                Performans.Hesapla(baslangicTutari, dGun, dIslem), BasariKapisi.Hesapla(dUyari, dGun, risk), UyariBasariRaporu.Hesapla(dUyari)));
        }
        return new GeriTestSonucu(a, gunSayisi, mumSayisi, formasyonlar.Sayi, uyarilar.AcikSayisi, donemler, islem.Gerceklesmeler, islem.Olaylar, gunler,
            await KiyasAsync(kaynak, a, risk, iptal));
    }

    /// <summary>Al-tut ve BIST 100: dönemin ilk 5 dakikalık mumunun açılışından son mumunun kapanışına.</summary>
    private static async Task<Kiyas> KiyasAsync(IPiyasaVerisi kaynak, GeriTestAyarlari a, RiskAyarlari risk, CancellationToken iptal)
    {
        async Task<decimal?> Getiri(Sembol s)
        {
            var m = await kaynak.GecmisMumlarAsync(s, ZamanDilimi.BesDakika, IstanbulSaati.Utc(a.Baslangic, TimeOnly.MinValue), IstanbulSaati.Utc(a.Bitis.AddDays(1), TimeOnly.MinValue), iptal);
            return m.Count == 0 ? null : m.MaxBy(x => x.Baslangic)!.Kapanis / m.MinBy(x => x.Baslangic)!.Acilis - 1;
        }
        var paylar = new List<decimal>();
        foreach (var p in a.Paylar) if (await Getiri(p) is { } g) paylar.Add(g);
        var endeks = await Getiri(DemoServisi.EndeksSembolu);
        return new Kiyas(paylar.Count == 0 ? null : Math.Round(paylar.Average() - 2 * (risk.Komisyon + risk.Kayma), 6), endeks is { } e ? Math.Round(e, 6) : null);
    }

    private static DateOnly Tarih(DateTimeOffset an) => IstanbulSaati.TarihVeSaat(an).Tarih;

    /// <summary>Kaynağın pay bilgisini (pazar, tedbir) kullanır; sıra durumunu testin saatine ve seans takvimine göre verir.</summary>
    private sealed class TestSaatliVeri(IPiyasaVerisi ic, SanalSaat saat, SeansTakvimi takvim) : IPiyasaVerisi
    {
        public Task<IReadOnlyList<Mum>> GecmisMumlarAsync(Sembol s, ZamanDilimi d, DateTimeOffset b, DateTimeOffset e, CancellationToken i) => ic.GecmisMumlarAsync(s, d, b, e, i);

        public async Task<PayDurumu?> PayDurumuAsync(Sembol s, CancellationToken i)
        {
            var (tarih, an) = IstanbulSaati.TarihVeSaat(saat.SimdiUtc);
            var surekli = takvim.Saatler(tarih)?.SurekliIslemde(an) == true;
            var pay = (await ic.PayDurumuAsync(s, i))?.Pay ?? new Pay(s, Pazar.YildizPazar);
            return new PayDurumu(pay, surekli ? SiraDurumu.SurekliIslem : SiraDurumu.Kapali, SiraTahmini: true);
        }

        public IAsyncEnumerable<Mum> CanliMumlarAsync(IReadOnlyCollection<Sembol> s, DateTimeOffset sonra, CancellationToken i) => ic.CanliMumlarAsync(s, sonra, i);
    }

    // ---- Rapor ----

    private static readonly CultureInfo Tr = CultureInfo.GetCultureInfo("tr-TR");

    /// <summary>Markdown rapor: parametreler, veri uyarısı, dönem başına performans, başarı kapısı ve uyarı başarısı.</summary>
    public static string RaporMarkdown(GeriTestSonucu s)
    {
        var a = s.Ayarlar;
        var r = new StringBuilder();
        r.AppendLine("# Geriye Dönük Test Raporu (G-18)").AppendLine();
        r.AppendLine($"- Paylar: {string.Join(", ", a.Paylar.Select(p => p.Kod))}");
        r.AppendLine($"- Dönem: {a.Baslangic:dd.MM.yyyy} – {a.Bitis:dd.MM.yyyy} ({s.IslemGunu} işlem günü, {s.IslenenMum.ToString("N0", Tr)} beş dakikalık mum)");
        r.AppendLine($"- Sanal tutar: {a.Tutar.ToString("N2", Tr)} ₺ · alım oranı pay başına %{(a.AlimOrani * 100).ToString("0.##", Tr)}");
        r.AppendLine($"- Ayrım: {(a.Ayrim is { } ay ? $"{ay:dd.MM.yyyy} öncesi örneklem içi (ayar), sonrası örneklem dışı (doğrulama)" : "yok (tek dönem)")}");
        r.AppendLine($"- Veri kaynağı: {a.VeriKaynagi}");
        r.AppendLine($"- Strateji: {StratejiMetni(a.Strateji ?? StratejiAyarlari.Varsayilan)}");
        r.AppendLine($"- Motor: canlıdakiyle aynı (R-01–R-15, K-032 açık risk tavanı); kayma ve komisyon dahil; bekleyen stop yok (kapanışta kontrol).");
        r.AppendLine($"- Formasyon tespiti {s.Formasyon.ToString("N0", Tr)}; sonuçlanmamış uyarı {s.AcikKalanUyari}.").AppendLine();
        if (a.VeriKaynagi == "yapay")
            r.AppendLine("> **Yapay veri:** fiyatlar yazılım testi için üretilmiştir; bu sonuçlar strateji başarısını göstermez.").AppendLine();
        else
            r.AppendLine("> Bu veride (CSV ya da Yahoo) pazar, tedbir ve sıra durumu yoktur: Yıldız Pazar ve tedbirsiz varsayıldı; devre kesici (%5) mumlardan tahmin edildi, endeks devre kesicisi yok.").AppendLine();

        static string Y(decimal? v) => v is { } x ? $"%{(x * 100).ToString("0.##", Tr)}" : "—";
        r.AppendLine("## Hiçbir şey yapmamakla kıyas (tüm dönem)").AppendLine();
        r.AppendLine("| Seçenek | Getiri |").AppendLine("|---|---|");
        r.AppendLine($"| Bu strateji | {Y(s.Gunler.Count == 0 ? 0 : s.Gunler[^1].Son / s.Gunler[0].GunBasi - 1)} |");
        r.AppendLine($"| Payları eşit ağırlıkla al-tut (maliyet dahil) | {Y(s.Kiyas.AlTut)} |");
        r.AppendLine($"| BIST 100 | {Y(s.Kiyas.Endeks)} |").AppendLine();

        foreach (var d in s.Donemler)
        {
            var p = d.Performans;
            r.AppendLine($"## {d.Ad}: {d.Baslangic:dd.MM.yyyy} – {d.Bitis:dd.MM.yyyy}").AppendLine();
            r.AppendLine("| Ölçü | Değer |").AppendLine("|---|---|");
            r.AppendLine($"| Başlangıç → son tutar | {p.BaslangicTutari.ToString("N2", Tr)} → {p.SonTutar.ToString("N2", Tr)} ₺ |");
            r.AppendLine($"| Toplam getiri | %{(p.ToplamGetiri * 100).ToString("0.##", Tr)} |");
            r.AppendLine($"| En büyük düşüş | %{(p.EnBuyukDusus * 100).ToString("0.##", Tr)} |");
            r.AppendLine($"| Kapanan işlem | {p.IslemSayisi} |");
            r.AppendLine($"| Kazanma oranı | {(p.KazanmaOrani is { } k ? $"%{(k * 100).ToString("0.#", Tr)}" : "—")} |");
            r.AppendLine($"| Kâr faktörü | {(p.KarFaktoru is { } f ? f.ToString("0.00", Tr) : "—")} |");
            r.AppendLine($"| Ortalama kazanç / kayıp | {p.OrtalamaKazanc.ToString("N2", Tr)} / {p.OrtalamaKayip.ToString("N2", Tr)} ₺ |");
            r.AppendLine($"| Toplam komisyon | {p.ToplamKomisyon.ToString("N2", Tr)} ₺ |");
            r.AppendLine($"| Uyarı (sonuçlanmış) | {d.UyariSayisi} (5 dk: {d.BesDakikaUyari}) |").AppendLine();
            var karne = GunKarnesi.Hesapla([.. s.Gunler.Where(g => g.Gun >= d.Baslangic && g.Gun <= d.Bitis)]);
            r.AppendLine("**Günü kârla kapatma karnesi**").AppendLine();
            r.AppendLine("| Ölçü | Değer |").AppendLine("|---|---|");
            r.AppendLine($"| Kârlı / zararlı / işlemsiz gün | {karne.KarliGun} / {karne.ZararliGun} / {karne.IslemsizGun} |");
            r.AppendLine($"| Kârlı gün oranı (başabaş için gereken) | {Y(karne.KarliOran)} ({Y(karne.BasabasOrani)}) |");
            r.AppendLine($"| Ortalama kârlı / zararlı gün | {Y(karne.OrtalamaKarliGun)} / {Y(karne.OrtalamaZararliGun)} |");
            r.AppendLine($"| En iyi / en kötü gün | {Y(karne.EnIyiGun)} / {Y(karne.EnKotuGun)} |");
            r.AppendLine($"| Günlük getirinin t değeri (3'ün altı şanstan ayırt edilemez) | {(karne.T is { } t0 ? t0.ToString("0.00", Tr) : "—")} |").AppendLine();
            var sinirlar = s.Olaylar.Where(o => o.Tur is RiskOlayiTuru.GunlukSinir or RiskOlayiTuru.ToplamSinir && Tarih(o.Zaman) >= d.Baslangic && Tarih(o.Zaman) <= d.Bitis).ToList();
            if (sinirlar.Count > 0)
            {
                r.AppendLine("Kayıp sınırı olayları:").AppendLine();
                foreach (var o in sinirlar)
                    r.AppendLine($"- {IstanbulSaati.YereleCevir(o.Zaman):dd.MM.yyyy HH:mm} {(o.Tur == RiskOlayiTuru.ToplamSinir ? "toplam sınır (R-04): bot durdu" : "günlük sınır (R-03)")}" +
                        (o.Tutar is { } t && o.Sinir is { } sn ? $" · tutar {t.ToString("N2", Tr)} ₺, sınır {sn.ToString("N2", Tr)} ₺, sarkma %{(Math.Max(0, sn - t) / sn * 100).ToString("0.##", Tr)}" : ""));
                r.AppendLine();
            }
            r.AppendLine($"**Başarı kapısı (K-031): {Metin(d.Kapi.Genel)}**").AppendLine();
            r.AppendLine("| Ölçüt | Değer | Eşik | Durum |").AppendLine("|---|---|---|---|");
            foreach (var kr in d.Kapi.Kriterler) r.AppendLine($"| {kr.Ad} | {kr.Deger} | {kr.Esik} | {Metin(kr.Durum)} |");
            r.AppendLine();
            var genel = d.UyariSatirlari.Where(x => x.Grup is "genel" or "dilim").ToList();
            if (genel.Count > 0)
            {
                r.AppendLine("| Uyarı grubu | Adet | Hedef | Stop | Süre doldu | İsabet | Beklenen değer (maliyet öncesi) |").AppendLine("|---|---|---|---|---|---|---|");
                foreach (var x in genel)
                    r.AppendLine($"| {(x.Grup == "genel" ? "Tümü" : DilimAdi(x.Deger))} | {x.Adet} | {x.Hedef} | {x.Stop} | {x.SureDoldu} | {(x.Isabet is { } i ? $"%{(i * 100).ToString("0.#", Tr)}" : "—")} | {x.BeklenenDegerR.ToString("+0.00;-0.00", Tr)} R |");
                r.AppendLine();
            }
        }
        return r.ToString();
    }

    /// <summary>Gerçekleşmeler (CSV, ';' ayırıcı, Türkçe ondalık).</summary>
    public static string IslemlerCsv(GeriTestSonucu s)
    {
        var r = new StringBuilder("zaman;sembol;yon;adet;fiyat;komisyon;neden;uyari\n");
        foreach (var g in s.Gerceklesmeler.OrderBy(g => g.Zaman).ThenBy(g => g.Sembol.Kod))
            r.Append(CultureInfo.InvariantCulture, $"{IstanbulSaati.YereleCevir(g.Zaman):yyyy-MM-dd HH:mm};{g.Sembol.Kod};{(g.Yon == IslemYonu.Al ? "al" : "sat")};{g.Adet};")
             .Append(g.Fiyat.ToString("0.00", Tr)).Append(';').Append(g.Komisyon.ToString("0.00", Tr)).Append(';').Append(g.Neden).Append(';').Append(g.UyariId).Append('\n');
        return r.ToString();
    }

    /// <summary>Risk olayları (alım retleri ve nedenleri dahil): bir payda neden işlem açılmadığını görmek için.</summary>
    public static string OlaylarCsv(GeriTestSonucu s)
    {
        var r = new StringBuilder("zaman;tur;sembol;aciklama\n");
        foreach (var o in s.Olaylar.OrderBy(o => o.Zaman))
            r.Append(CultureInfo.InvariantCulture, $"{IstanbulSaati.YereleCevir(o.Zaman):yyyy-MM-dd HH:mm};{o.Tur};{o.Sembol?.Kod};")
             .Append(o.Aciklama.Replace(';', ',').Replace('\n', ' ')).Append('\n');
        return r.ToString();
    }

    /// <summary>Strateji ayarlarının tek satır özeti (rapor ve ekran).</summary>
    public static string StratejiMetni(StratejiAyarlari s) => string.Join(" · ", new[]
    {
        s.Ufuk switch { AnalizUfku.Haftalik => "ufuk haftalık", AnalizUfku.Aylik => "ufuk aylık", _ => "ufuk gün içi" },
        $"en az puan {s.EnAzAlimPuani.ToString("0.#", Tr)}",
        s.VwapFiltresi ? "VWAP üstü alım" : null,
        s.TersSinyal switch { TersSinyalCikisi.Her => "her SAT uyarısında çıkış", TersSinyalCikisi.GucluYaDaVwapAlti => "güçlü SAT ya da VWAP altında çıkış", _ => "SAT uyarısıyla çıkış yok" },
        s.HedefR is { } h ? $"{h.ToString("0.#", Tr)}R'de yarım satış" : null,
        s.IzSurenStopAtr is { } k ? $"{k.ToString("0.#", Tr)} ATR iz süren stop" : null,
        s.GunlukHedef is { } g ? $"günlük hedef %{(g * 100).ToString("0.##", Tr)}" : null,
        s.SonAlimSaati is { } t ? "son alım " + t.ToString("HH:mm", CultureInfo.InvariantCulture) : null,
        s.Endeks switch
        {
            EndeksFiltresi.GunIciMomentum => "BIST 100 5 dk EMA 20 üstünde",
            EndeksFiltresi.GunDegisimi => "BIST 100 bugün artıda",
            EndeksFiltresi.GunlukTrend => "BIST 100 günlük trend yukarı",
            EndeksFiltresi.MomentumVeDegisim => "BIST 100 artıda ve EMA 20 üstünde",
            _ => null,
        },
        s.GeceTasima ? $"gece taşıma ({(s.Tasima == TasimaKosulu.Kardakiler ? "kârdakiler, " : "")}en çok {s.EnCokTasimaGunu} gün)" : "gün içinde kapanış",
        s.Moduller.RejimFiltresi ? "modül: sert düşüşte alım yok" : null,
        s.Moduller.TrendGucu ? $"modül: saatlik trend yukarı ve ADX ≥ {s.Moduller.EnAzAdx.ToString("0.#", Tr)}" : null,
        s.Moduller.GoreceliGuc ? "modül: 20 günde BIST 100'den güçlü" : null,
        s.Moduller.OlaganDisiHacim ? $"modül: hacim olağanın ≥ {s.Moduller.HacimKati.ToString("0.#", Tr)} katı" : null,
        s.Moduller.ZararFreni ? $"modül: üst üste {s.Moduller.EnCokArdisikZarar} zararda gün boyu alım yok" : null,
        s.Moduller.MaliyetFiltresi ? $"modül: maliyet ≤ {s.Moduller.EnCokMaliyetR.ToString("0.##", Tr)} R" : null,
        s.Moduller is { AcikVar: true, Koordinasyon: KoordinasyonKurali.Oylama } ? $"koordinasyon: {s.Moduller.OySayisi} modülden en az {s.Moduller.EnAzOnay} onay" : null,
    }.OfType<string>());

    private static string DilimAdi(string d) => d switch { "BesDakika" => "5 dk", "BirSaat" => "1 saat", "BirGun" => "Günlük", _ => d };

    private static string Metin(KriterDurumu d) => d switch { KriterDurumu.Gecti => "Geçti", KriterDurumu.Kaldi => "Kaldı", _ => "Veri yetersiz" };
}
