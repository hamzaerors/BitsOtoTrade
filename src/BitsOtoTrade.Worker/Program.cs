using BitsOtoTrade.Adapters.Notifications.EPosta;
using BitsOtoTrade.Adapters.Notifications.Tarayici;
using BitsOtoTrade.Adapters.Simulation.Islem;
using BitsOtoTrade.Adapters.Simulation.Veri;
using BitsOtoTrade.Adapters.Yahoo;
using BitsOtoTrade.Domain.Piyasa;
using BitsOtoTrade.Application.Bildirim;
using BitsOtoTrade.Application.Analiz;
using BitsOtoTrade.Application.Bakim;
using BitsOtoTrade.Infrastructure.Gunluk;
using BitsOtoTrade.Application.Islem;
using BitsOtoTrade.Domain.Islem;
using BitsOtoTrade.Application.Veri;
using BitsOtoTrade.Application.Zaman;
using BitsOtoTrade.Domain.Seans;
using BitsOtoTrade.Infrastructure.Depolar;
using BitsOtoTrade.Infrastructure.Isletim;
using BitsOtoTrade.Infrastructure.Veri;
using BitsOtoTrade.Infrastructure.Zaman;
using BitsOtoTrade.Worker;

// Tek seferlik: tarayıcı bildirimi (VAPID) anahtar çifti üretir. Özel anahtarı user-secrets'a siz kaydedersiniz.
if (args.Contains("vapid-uret"))
{
    var (ozel, acik) = Vapid.AnahtarUret();
    Console.WriteLine("Aşağıdakileri kaydedin (özel anahtarı kimseyle paylaşmayın, repoya yazmayın):");
    Console.WriteLine($"  dotnet user-secrets --project src\\BitsOtoTrade.Worker set \"Bildirim:VapidOzel\" \"{ozel}\"");
    Console.WriteLine($"  dotnet user-secrets --project src\\BitsOtoTrade.Api set \"Bildirim:VapidAcik\" \"{acik}\"");
    return;
}

var builder = Host.CreateApplicationBuilder(args);

// Geriye dönük test (G-18): veritabanı gerekmez; sonuç klasöre yazılır.
if (args.Contains("geri-test"))
{
    var takvimAyari = new SeansTakvimi(builder.Configuration.GetSection("Seans:Tatiller").Get<DateOnly[]>() ?? [],
        builder.Configuration.GetSection("Seans:YarimGunler").Get<DateOnly[]>() ?? []);
    Environment.ExitCode = await GeriTestKomutu.CalistirAsync(args, takvimAyari);
    return;
}
// Modül varyantlarını iki hisse grubunda karşılaştırma (PRJ-0004 T33): veritabanı gerekmez.
if (args.Contains("karsilastir"))
{
    var takvimAyari = new SeansTakvimi(builder.Configuration.GetSection("Seans:Tatiller").Get<DateOnly[]>() ?? [],
        builder.Configuration.GetSection("Seans:YarimGunler").Get<DateOnly[]>() ?? []);
    Environment.ExitCode = await KarsilastirKomutu.CalistirAsync(args, takvimAyari);
    return;
}
// Yahoo'dan gecikmeli geçmiş veriyi CSV'ye indirme (PRJ-0004 T25): veritabanı gerekmez.
if (args.Contains("veri-indir"))
{
    var takvimAyari = new SeansTakvimi(builder.Configuration.GetSection("Seans:Tatiller").Get<DateOnly[]>() ?? [],
        builder.Configuration.GetSection("Seans:YarimGunler").Get<DateOnly[]>() ?? []);
    Environment.ExitCode = await VeriIndirKomutu.CalistirAsync(args, takvimAyari);
    return;
}

// Hatalı ayarla açılmaz (PRJ-0004 T12). Bağlantı dizesi user-secrets (geliştirme) ya da ortam değişkeni
// ConnectionStrings__BitsOto ile verilir; repoda yok.
BaslangicDenetimi.Dogrula(builder.Configuration, BaslangicDenetimi.Bilesen.Worker, builder.Environment.IsDevelopment());
var baglanti = builder.Configuration.GetConnectionString("BitsOto")!;
var veriKaynagi = builder.Configuration["Veri:Kaynak"] ?? "yapay";

// Yapılandırılmış log dosyası (N-09): varsayılan klasör uygulama klasöründe "loglar", 90 gün saklanır.
builder.Logging.AddProvider(new DosyaGunlukSaglayici(builder.Configuration["Gunluk:Klasor"] ?? Path.Combine(AppContext.BaseDirectory, "loglar"),
    "worker", builder.Configuration.GetValue("Gunluk:SaklamaGun", 90)));

builder.Services.AddSingleton(new VeriTabaniFabrikasi(baglanti));
builder.Services.AddSingleton<ISaat>(new SistemSaati());
builder.Services.AddSingleton(_ => new SeansTakvimi(
    builder.Configuration.GetSection("Seans:Tatiller").Get<DateOnly[]>() ?? [],
    builder.Configuration.GetSection("Seans:YarimGunler").Get<DateOnly[]>() ?? []));
builder.Services.AddSingleton<IMumDeposu, MumDeposu>();
builder.Services.AddSingleton<IFormasyonDeposu, FormasyonDeposu>();
builder.Services.AddSingleton<IUyariDeposu, UyariDeposu>();
builder.Services.AddSingleton<IServisDurumuDeposu, ServisDurumuDeposu>();
builder.Services.AddSingleton<IIzlenenSemboller, IzlenenSemboller>();
builder.Services.AddSingleton<IPiyasaVerisi>(sp => veriKaynagi switch
{
    // Aracı kurum seçilene kadar (Q-001): yapay veri ya da Yahoo'dan ücretsiz gecikmeli veri (yalnız test ve Demo; T25).
    "yapay" => new YapayPiyasaVerisi(sp.GetRequiredService<SeansTakvimi>(), sp.GetRequiredService<ISaat>()),
    "yahoo" => new YahooPiyasaVerisi(new HttpClient { Timeout = TimeSpan.FromSeconds(30) }, sp.GetRequiredService<SeansTakvimi>(),
        sp.GetRequiredService<ISaat>(), YahooAyarlariOku(builder.Configuration), sp.GetRequiredService<ILogger<YahooPiyasaVerisi>>()),
    _ => throw new InvalidOperationException($"Bilinmeyen veri kaynağı: {veriKaynagi}"),
});
builder.Services.AddSingleton<GecmisYukleyici>();
builder.Services.AddSingleton<IBakimDeposu>(sp => (MumDeposu)sp.GetRequiredService<IMumDeposu>());
builder.Services.AddSingleton(sp => new BakimServisi(sp.GetRequiredService<IBakimDeposu>(), sp.GetRequiredService<IServisDurumuDeposu>(),
    sp.GetRequiredService<ISaat>(), new BakimAyarlari(builder.Configuration.GetValue("Bakim:BesDakikalikSaklamaAy", 24),
        TimeOnly.Parse(builder.Configuration["Bakim:Saat"] ?? "02:30")), sp.GetRequiredService<ILogger<BakimServisi>>()));
builder.Services.AddHostedService<BakimArkaPlanServisi>();
builder.Services.AddSingleton<IUyariSonucDeposu, UyariSonucDeposu>();
builder.Services.AddSingleton<UyariSonucServisi>();
builder.Services.AddSingleton(sp => new AnalizDongusu(
    sp.GetRequiredService<IMumDeposu>(), sp.GetRequiredService<IFormasyonDeposu>(), sp.GetRequiredService<IUyariDeposu>(),
    sp.GetRequiredService<IServisDurumuDeposu>(), sp.GetRequiredService<SeansTakvimi>(), sp.GetRequiredService<ISaat>(),
    log: sp.GetRequiredService<ILogger<AnalizDongusu>>(), veriGecikmesi: sp.GetRequiredService<IPiyasaVerisi>().VeriGecikmesi));
// ---- Demo (T14/T15): aynı işlem motoru, sanal aracı kurum. Gerçek aracı kurum 2. fazda ve kullanıcı onayıyla. ----
builder.Services.AddSingleton(RiskAyarlari.Varsayilan);
// T31: seçimli modüller; hepsi kapalı gelir, yalnız alıma ek koşul getirir.
var moduller = builder.Configuration.GetSection("Moduller").Get<ModulAyarlari>() ?? ModulAyarlari.Kapali;
if (moduller.Dogrula() is { } modulHatasi) throw new InvalidOperationException($"Moduller ayarı: {modulHatasi}");
builder.Services.AddSingleton<IIslemDeposu, IslemDeposu>();
builder.Services.AddSingleton<IEmirDoldurucu>(sp => new SanalAraciKurum(sp.GetRequiredService<RiskAyarlari>()));
builder.Services.AddSingleton(sp => new DemoServisi(sp.GetRequiredService<IIslemDeposu>(), sp.GetRequiredService<IEmirDoldurucu>(),
    sp.GetRequiredService<IPiyasaVerisi>(), sp.GetRequiredService<IMumDeposu>(), sp.GetRequiredService<IUyariDeposu>(),
    sp.GetRequiredService<SeansTakvimi>(), sp.GetRequiredService<RiskAyarlari>(), sp.GetRequiredService<ILogger<DemoServisi>>(), moduller: moduller));
builder.Services.AddHostedService<ArkaPlanServisi>();

// ---- Bildirimler (T13) ----
var ayar = builder.Configuration;
var vapid = string.IsNullOrEmpty(ayar["Bildirim:VapidOzel"]) ? null
    : Vapid.Yukle(ayar["Bildirim:VapidOzel"]!, ayar["Bildirim:Iletisim"] ?? "mailto:bildirim@localhost");
var smtp = string.IsNullOrEmpty(ayar["Smtp:Sunucu"]) ? null : new SmtpAyarlari(ayar["Smtp:Sunucu"]!, ayar.GetValue("Smtp:Port", 587),
    ayar["Smtp:Kullanici"] ?? "", ayar["Smtp:Parola"] ?? "", ayar["Smtp:Gonderen"] ?? "bitsoto@localhost", ayar.GetValue("Smtp:StartTls", true));
// Tek HttpClient: push servisi bağlantıları yeniden kullanılır.
var pushIstemcisi = new HttpClient { Timeout = TimeSpan.FromSeconds(15) };
builder.Services.AddSingleton<IBildirimDeposu, BitsOtoTrade.Infrastructure.Depolar.BildirimDeposu>();
builder.Services.AddSingleton<IBildirimKanali>(sp => new TarayiciKanali(pushIstemcisi, vapid, sp.GetRequiredService<ISaat>()));
builder.Services.AddSingleton<IBildirimKanali>(new EPostaKanali(smtp, ayar["UygulamaAdresi"] ?? "http://localhost:5090"));
builder.Services.AddSingleton<IBildirimKanali, SmsKanali>();
builder.Services.AddSingleton(sp => new BildirimServisi(sp.GetRequiredService<IBildirimDeposu>(), sp.GetServices<IBildirimKanali>(),
    sp.GetRequiredService<ISaat>(), log: sp.GetRequiredService<ILogger<BildirimServisi>>(), veriGecikmesi: sp.GetRequiredService<IPiyasaVerisi>().VeriGecikmesi));
builder.Services.AddHostedService<BildirimArkaPlanServisi>();
builder.Services.AddSingleton(sp => new SistemAlarmServisi(sp.GetRequiredService<IServisDurumuDeposu>(), sp.GetRequiredService<IBildirimDeposu>(),
    sp.GetServices<IBildirimKanali>(), sp.GetRequiredService<SeansTakvimi>(), sp.GetRequiredService<ISaat>(),
    new SistemAlarmAyarlari { TekrarAraligi = TimeSpan.FromMinutes(builder.Configuration.GetValue("Alarm:TekrarDakika", 60)) },
    sp.GetRequiredService<ILogger<SistemAlarmServisi>>(), sp.GetRequiredService<IPiyasaVerisi>().VeriGecikmesi));
builder.Services.AddHostedService<SistemAlarmArkaPlanServisi>();
builder.Services.AddHostedService<MetrikOzetiServisi>();

// ---- Ekrandan başlatılan geriye dönük test (PRJ-0004 T26): veri Yahoo'dan (gecikmeli), canlı veri kaynağından bağımsız. ----
builder.Services.AddSingleton<BitsOtoTrade.Application.Rapor.IGeriTestDeposu, GeriTestDeposu>();
if (builder.Configuration.GetValue("GeriTest:Acik", true)) builder.Services.AddHostedService(sp => ActivatorUtilities.CreateInstance<GeriTestArkaPlanServisi>(sp,
    builder.Environment.IsDevelopment() && builder.Configuration.GetValue("GeriTest:YapayVeri", false)));

builder.Services.AddSingleton<HazirlikDenetimi>();
var host = builder.Build();

// Başlangıç denetimi (PRJ-0004 T12): şeması eski ya da veritabanına ulaşamayan Worker işlem yapmaz (hizmet yöneticisi yeniden dener).
// Saat sapması işlemi durdurmaz ama loga hata olarak yazılır: gecikmiş mum kararı saate bağlıdır.
var baslangicLog = host.Services.GetRequiredService<ILoggerFactory>().CreateLogger("BitsOtoTrade.Worker");
baslangicLog.LogInformation("BitsOtoTrade Worker {Surum} başlıyor ({Ortam}, veri: {Kaynak})", UygulamaSurumu.Metin, builder.Environment.EnvironmentName, veriKaynagi);
foreach (var k in await host.Services.GetRequiredService<HazirlikDenetimi>().CalistirAsync(CancellationToken.None))
{
    if (k.Durum == KontrolDurumu.Iyi) { baslangicLog.LogInformation("Denetim {Ad}: {Aciklama}", k.Ad, k.Aciklama); continue; }
    if (k.Ad is "veritabani" or "migration") throw new InvalidOperationException($"Worker başlatılmadı: {k.Ad}: {k.Aciklama}.");
    baslangicLog.Log(k.Durum == KontrolDurumu.Hata ? LogLevel.Error : LogLevel.Warning, "Denetim {Ad}: {Aciklama}", k.Ad, k.Aciklama);
}
baslangicLog.LogInformation("Modüller: rejim {Rejim}, trend gücü {TrendGucu}, göreceli güç {GoreceliGuc}, olağandışı hacim {Hacim}; koordinasyon {Kural}, en az onay {EnAzOnay}",
    moduller.RejimFiltresi, moduller.TrendGucu, moduller.GoreceliGuc, moduller.OlaganDisiHacim, moduller.Koordinasyon, moduller.EnAzOnay);
// Tatil listesi eksikse yarım gün tam gün sanılır ve pozisyon 12:15'te kapatılmaz (T30, GAP-003): 30 gün önceden uyarılır.
var bugunTarih = IstanbulSaati.TarihVeSaat(DateTimeOffset.UtcNow).Tarih;
foreach (var yil in new[] { bugunTarih.Year, bugunTarih.AddDays(30).Year }.Distinct())
    if (!host.Services.GetRequiredService<SeansTakvimi>().YilTanimli(yil))
        baslangicLog.LogError("{Yil} yılı için tatil listesi boş (Seans:Tatiller, Seans:YarimGunler): Borsa İstanbul duyurusundan girin", yil);
// Yapay ve gerçek (gecikmeli) mumlar aynı veritabanında karışmaz (kırmızı çizgi 7, T25).
await VeriKaynagiBilgisi.DogrulaVeKaydetAsync(host.Services.GetRequiredService<VeriTabaniFabrikasi>(), veriKaynagi, DateTimeOffset.UtcNow, CancellationToken.None);
host.Run();

static YahooAyarlari YahooAyarlariOku(IConfiguration ayar) => new()
{
    YoklamaAraligi = TimeSpan.FromSeconds(ayar.GetValue("Veri:Yahoo:YoklamaSaniye", 60)),
    Pazarlar = ayar.GetSection("Veri:Yahoo:Pazarlar").GetChildren()
        .ToDictionary(c => c.Key.ToUpperInvariant(), c => Enum.Parse<Pazar>(c.Value!, ignoreCase: true)),
};
