using BitsOtoTrade.Adapters.Simulation.Zaman;
using BitsOtoTrade.Application.Bildirim;

namespace BitsOtoTrade.UnitTests.Bildirim;

public sealed class BildirimServisiTestleri
{
    private static readonly DateTimeOffset An = new(2026, 11, 30, 8, 0, 0, TimeSpan.Zero);
    private static readonly Guid Ali = Guid.NewGuid(), Ayse = Guid.NewGuid();

    internal sealed class SahteKanal(string ad, Func<BildirimHedefi, GonderimSonucu>? sonuc = null, bool hazir = true) : IBildirimKanali
    {
        public List<(BildirimHedefi Hedef, BildirimMesaji Mesaj)> Gonderilen { get; } = [];
        public string Ad => ad;
        public bool Hazir => hazir;
        public Task<GonderimSonucu> GonderAsync(BildirimHedefi hedef, BildirimMesaji mesaj, CancellationToken iptal)
        {
            Gonderilen.Add((hedef, mesaj));
            return Task.FromResult(sonuc?.Invoke(hedef) ?? new GonderimSonucu(GonderimDurumu.Gonderildi));
        }
    }

    internal sealed class SahteDepo : IBildirimDeposu
    {
        public List<BildirilecekUyari> Uyarilar { get; } = [];
        public Dictionary<string, List<Guid>> Izleyenler { get; } = [];
        public Dictionary<Guid, List<BildirimHedefi>> Hedefler { get; } = [];
        public List<(long Id, Guid K, long U, string Kanal, KuyrukDurumu Durum, int Deneme, DateTimeOffset Zaman)> Kuyruk { get; } = [];

        public Task<IReadOnlyList<BildirilecekUyari>> YeniUyarilarAsync(DateTimeOffset sonra, CancellationToken iptal) =>
            Task.FromResult<IReadOnlyList<BildirilecekUyari>>([.. Uyarilar.Where(u => u.MumBaslangici > sonra)]);
        public Task<IReadOnlyList<Guid>> PayiIzleyenlerAsync(string sembol, CancellationToken iptal) =>
            Task.FromResult<IReadOnlyList<Guid>>(Izleyenler.TryGetValue(sembol, out var l) ? l : []);
        public List<Guid> Sahipler { get; } = [];
        public Task<IReadOnlyList<Guid>> SistemSahipleriAsync(CancellationToken iptal) => Task.FromResult<IReadOnlyList<Guid>>(Sahipler);
        public Dictionary<Guid, UyariFiltresi> Filtreler { get; } = [];
        public int FiltreOkuma { get; private set; }
        public Task<UyariFiltresi> UyariFiltresiAsync(Guid k, CancellationToken iptal)
        {
            FiltreOkuma++;
            return Task.FromResult(Filtreler.GetValueOrDefault(k, UyariFiltresi.Varsayilan));
        }
        public Task<IReadOnlyList<BildirimHedefi>> HedeflerAsync(Guid k, CancellationToken iptal) =>
            Task.FromResult<IReadOnlyList<BildirimHedefi>>(Hedefler.TryGetValue(k, out var l) ? l : []);
        public Task KuyrugaEkleAsync(Guid k, long u, string kanal, DateTimeOffset an, CancellationToken iptal)
        {
            if (!Kuyruk.Any(x => x.K == k && x.U == u && x.Kanal == kanal)) Kuyruk.Add((Kuyruk.Count + 1, k, u, kanal, KuyrukDurumu.Bekliyor, 0, an));
            return Task.CompletedTask;
        }
        public Task<IReadOnlyList<KuyrukKaydi>> BekleyenlerAsync(Guid k, CancellationToken iptal) =>
            Task.FromResult<IReadOnlyList<KuyrukKaydi>>([.. Kuyruk.Where(x => x.K == k && x.Durum == KuyrukDurumu.Bekliyor).Select(x => new KuyrukKaydi(x.Id, x.K, x.U, x.Kanal, x.Deneme, x.Zaman))]);
        public Task<int> SonSaatteGonderilenAsync(Guid k, string kanal, DateTimeOffset an, CancellationToken iptal) =>
            Task.FromResult(Kuyruk.Count(x => x.K == k && x.Kanal == kanal && x.Durum == KuyrukDurumu.Gonderildi && x.Zaman > an.AddHours(-1)));
        public Task SonucYazAsync(Guid k, long id, KuyrukDurumu durum, int deneme, string? hata, DateTimeOffset an, CancellationToken iptal)
        {
            var i = Kuyruk.FindIndex(x => x.Id == id);
            Kuyruk[i] = Kuyruk[i] with { Durum = durum, Deneme = deneme, Zaman = an };
            return Task.CompletedTask;
        }
        public List<string> SilinenAbonelikler { get; } = [];
        public Task TarayiciAboneliginiSilAsync(Guid k, string adres, CancellationToken iptal)
        {
            SilinenAbonelikler.Add(adres);
            Hedefler[k].RemoveAll(h => h.Adres == adres);
            return Task.CompletedTask;
        }
    }

    private static BildirilecekUyari U(long id, string sembol, DateTimeOffset mum) =>
        new(id, sembol, "5dk", "al", 72m, "orta", 287.5m, 283.2m, 296.1m, mum);

    private static (SahteDepo Depo, SanalSaat Saat) Kur()
    {
        var d = new SahteDepo();
        d.Izleyenler["THYAO"] = [Ali, Ayse];
        d.Hedefler[Ali] = [new(Ali, Kanal.EPosta, "ali@ornek.invalid"), new(Ali, Kanal.Tarayici, "https://push.ornek/1", "p", "a")];
        d.Hedefler[Ayse] = [];   // kanal açmamış: yalnız ekran
        return (d, new SanalSaat(An));
    }

    [Fact]
    public async Task Acik_kanallardan_bir_kez_gonderilir_kapaliysa_gonderilmez()
    {
        var (d, saat) = Kur();
        d.Uyarilar.Add(U(1, "THYAO", An.AddMinutes(-5)));
        var eposta = new SahteKanal(Kanal.EPosta);
        var tarayici = new SahteKanal(Kanal.Tarayici);
        var s = new BildirimServisi(d, [eposta, tarayici], saat);

        Assert.Equal(2, await s.IsleAsync(default));
        Assert.Equal(0, await s.IsleAsync(default));            // aynı uyarı ikinci kez gitmez
        Assert.Single(eposta.Gonderilen);
        Assert.Single(tarayici.Gonderilen);
        Assert.DoesNotContain(d.Kuyruk, x => x.K == Ayse);
        Assert.Equal("AL THYAO · 5 dk · 72 puan", eposta.Gonderilen[0].Mesaj.Baslik);
        Assert.Contains("Stop 283,20", eposta.Gonderilen[0].Mesaj.Govde);
        Assert.Equal("/hisse/THYAO", eposta.Gonderilen[0].Mesaj.Baglanti);
    }

    [Fact]
    public async Task Kullanicinin_filtresinden_gecmeyen_uyari_kuyruga_girmez()
    {
        var (d, saat) = Kur();
        d.Izleyenler["GARAN"] = [Ali];
        d.Uyarilar.Add(U(1, "THYAO", An.AddMinutes(-5)));                                   // 72 puan, orta, 5dk
        d.Uyarilar.Add(U(2, "GARAN", An.AddMinutes(-5)) with { Puan = 81m, Guc = "guclu" });
        d.Uyarilar.Add(U(3, "THYAO", An.AddMinutes(-4)) with { Puan = 90m, Guc = "guclu", Dilim = "1g" });
        d.Filtreler[Ali] = new UyariFiltresi(75m, true, ["5dk", "1s"]);
        var eposta = new SahteKanal(Kanal.EPosta);
        await new BildirimServisi(d, [eposta], saat).IsleAsync(default);
        Assert.Equal([2L], d.Kuyruk.Where(x => x.K == Ali).Select(x => x.U).Distinct());   // 1: puan/güç, 3: dilim süzüldü
        Assert.Single(eposta.Gonderilen);
        Assert.Equal(2, d.FiltreOkuma);                                                      // kullanıcı başına bir okuma (Ali, Ayşe)
    }

    [Fact]
    public void Filtre_kurali_ve_dogrulama()
    {
        Assert.True(UyariFiltresi.Varsayilan.Gecer(60m, "orta", "1g"));
        var f = new UyariFiltresi(70m, false, ["5dk"]);
        Assert.True(f.Gecer(70m, "orta", "5dk"));                 // eşik dahil
        Assert.False(f.Gecer(69.9m, "orta", "5dk"));
        Assert.False(f.Gecer(99m, "guclu", "1s"));
        Assert.False((f with { YalnizGuclu = true }).Gecer(80m, "orta", "5dk"));
        Assert.True(f.GecerliMi(out _));
        Assert.False((f with { EnDusukPuan = 101m }).GecerliMi(out var h1));
        Assert.Contains("0 ile 100", h1);
        Assert.False((f with { Dilimler = [] }).GecerliMi(out var h2));
        Assert.Contains("en az bir", h2, StringComparison.OrdinalIgnoreCase);
        Assert.False((f with { Dilimler = ["2dk"] }).GecerliMi(out _));
    }

    [Fact]
    public async Task Eski_uyari_bildirilmez()
    {
        var (d, saat) = Kur();
        d.Uyarilar.Add(U(1, "THYAO", An.AddMinutes(-30)));
        var eposta = new SahteKanal(Kanal.EPosta);
        Assert.Equal(0, await new BildirimServisi(d, [eposta], saat).IsleAsync(default));
        Assert.Empty(eposta.Gonderilen);
    }

    [Fact]
    public async Task Gecikmeli_kaynakta_geriye_bakis_gecikme_kadar_uzar_ve_mesaj_bunu_soyler()
    {
        var (d, saat) = Kur();
        d.Hedefler[Ali] = [new(Ali, Kanal.EPosta, "ali@ornek.invalid")];
        d.Uyarilar.Add(U(1, "THYAO", An.AddMinutes(-30)));                       // 15 dk gecikme + 15 dk
        d.Uyarilar.Add(U(2, "THYAO", An.AddMinutes(-40)));                       // yine eski
        var eposta = new SahteKanal(Kanal.EPosta);
        Assert.Equal(1, await new BildirimServisi(d, [eposta], saat, veriGecikmesi: TimeSpan.FromMinutes(15)).IsleAsync(default));
        Assert.Contains("~15 dk gecikmeli", BildirimServisi.Mesaj(U(1, "THYAO", An), TimeSpan.FromMinutes(15)).Govde);
        Assert.DoesNotContain("gecikmeli", BildirimServisi.Mesaj(U(1, "THYAO", An)).Govde);
    }

    [Fact]
    public async Task Gecici_hata_yeniden_denenir_sinirdan_sonra_birakilir()
    {
        var (d, saat) = Kur();
        d.Hedefler[Ali] = [new(Ali, Kanal.EPosta, "ali@ornek.invalid")];
        d.Uyarilar.Add(U(1, "THYAO", An.AddMinutes(-1)));
        var eposta = new SahteKanal(Kanal.EPosta, _ => new GonderimSonucu(GonderimDurumu.GeciciHata, "SMTP kapalı"));
        var s = new BildirimServisi(d, [eposta], saat, new BildirimAyarlari { EnCokDeneme = 3 });
        for (var n = 0; n < 5; n++) await s.IsleAsync(default);
        Assert.Equal(3, eposta.Gonderilen.Count);
        Assert.Equal(KuyrukDurumu.Basarisiz, d.Kuyruk.Single().Durum);
    }

    [Fact]
    public async Task Gecersiz_tarayici_aboneligi_silinir()
    {
        var (d, saat) = Kur();
        d.Uyarilar.Add(U(1, "THYAO", An.AddMinutes(-1)));
        var tarayici = new SahteKanal(Kanal.Tarayici, _ => new GonderimSonucu(GonderimDurumu.KaliciHata, "410"));
        await new BildirimServisi(d, [new SahteKanal(Kanal.EPosta), tarayici], saat).IsleAsync(default);
        Assert.Equal(["https://push.ornek/1"], d.SilinenAbonelikler);
    }

    [Fact]
    public async Task Saatlik_sinir_asilmaz_hazir_olmayan_kanal_atlanir()
    {
        var (d, saat) = Kur();
        for (var n = 1; n <= 4; n++) d.Uyarilar.Add(U(n, "THYAO", An.AddMinutes(-n)));
        var eposta = new SahteKanal(Kanal.EPosta);
        var tarayici = new SahteKanal(Kanal.Tarayici, hazir: false);
        await new BildirimServisi(d, [eposta, tarayici], saat, new BildirimAyarlari { SaatlikSinir = 2 }).IsleAsync(default);
        Assert.Equal(2, eposta.Gonderilen.Count);
        Assert.Empty(tarayici.Gonderilen);
        Assert.All(d.Kuyruk.Where(x => x.Kanal == Kanal.Tarayici), x => Assert.Equal(KuyrukDurumu.Atlandi, x.Durum));
        Assert.Equal(2, d.Kuyruk.Count(x => x.Kanal == Kanal.EPosta && x.Durum == KuyrukDurumu.Atlandi));
    }

    [Fact]
    public async Task Bir_kullanicinin_hatasi_digerinin_bildirimini_engellemez()
    {
        var (d, saat) = Kur();
        d.Hedefler[Ali] = [new(Ali, Kanal.EPosta, "ali@ornek.invalid")];
        d.Hedefler[Ayse] = [new(Ayse, Kanal.EPosta, "ayse@ornek.invalid")];
        d.Uyarilar.Add(U(1, "THYAO", An.AddMinutes(-1)));
        var eposta = new SahteKanal(Kanal.EPosta, h => h.KullaniciId == Ali ? throw new InvalidOperationException("kanal patladı") : new GonderimSonucu(GonderimDurumu.Gonderildi));
        Assert.Equal(1, await new BildirimServisi(d, [eposta], saat).IsleAsync(default));
        Assert.Equal(KuyrukDurumu.Gonderildi, d.Kuyruk.Single(x => x.K == Ayse).Durum);
        var ali = d.Kuyruk.Single(x => x.K == Ali);
        Assert.Equal((KuyrukDurumu.Bekliyor, 1), (ali.Durum, ali.Deneme));            // geçici hata: yeniden denenir
    }

    [Fact]
    public async Task Suresi_gecen_bekleyen_kayit_yeni_uyari_olmasa_da_atlandi_olur()
    {
        var (d, saat) = Kur();
        d.Hedefler[Ali] = [new(Ali, Kanal.EPosta, "ali@ornek.invalid")];
        d.Uyarilar.Add(U(1, "THYAO", An.AddMinutes(-1)));
        var calisir = false;
        var eposta = new SahteKanal(Kanal.EPosta, _ => calisir ? new GonderimSonucu(GonderimDurumu.Gonderildi) : new GonderimSonucu(GonderimDurumu.GeciciHata, "SMTP kapalı"));
        var s = new BildirimServisi(d, [eposta], saat);
        await s.IsleAsync(default);
        Assert.Equal(KuyrukDurumu.Bekliyor, d.Kuyruk.Single().Durum);
        saat.Ilerlet(TimeSpan.FromMinutes(30));                                          // uyarı penceresi geçti, yeni uyarı yok
        calisir = true;
        await s.IsleAsync(default);
        Assert.Equal(KuyrukDurumu.Atlandi, d.Kuyruk.Single().Durum);                     // eski uyarı gönderilmez, kayıt kapanır
        Assert.Single(eposta.Gonderilen);
    }
}
