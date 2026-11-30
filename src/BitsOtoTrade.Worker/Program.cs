using BitsOtoTrade.Adapters.Simulation.Veri;
using BitsOtoTrade.Application.Analiz;
using BitsOtoTrade.Application.Veri;
using BitsOtoTrade.Application.Zaman;
using BitsOtoTrade.Domain.Seans;
using BitsOtoTrade.Infrastructure.Depolar;
using BitsOtoTrade.Infrastructure.Veri;
using BitsOtoTrade.Infrastructure.Zaman;
using BitsOtoTrade.Worker;

var builder = Host.CreateApplicationBuilder(args);

// Bağlantı dizesi user-secrets (geliştirme) ya da ortam değişkeni ConnectionStrings__BitsOto ile verilir; repoda yok.
var baglanti = builder.Configuration.GetConnectionString("BitsOto")
    ?? throw new InvalidOperationException("ConnectionStrings:BitsOto tanımlı değil (dotnet user-secrets set \"ConnectionStrings:BitsOto\" \"...\").");
var veriKaynagi = builder.Configuration["Veri:Kaynak"] ?? "yapay";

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
    // Aracı kurum seçilene kadar (Q-001) yalnız yapay veri; gerçek veri adaptörü T19'da.
    "yapay" => new YapayPiyasaVerisi(sp.GetRequiredService<SeansTakvimi>(), sp.GetRequiredService<ISaat>()),
    _ => throw new InvalidOperationException($"Bilinmeyen veri kaynağı: {veriKaynagi}"),
});
builder.Services.AddSingleton<GecmisYukleyici>();
builder.Services.AddSingleton(sp => new AnalizDongusu(
    sp.GetRequiredService<IMumDeposu>(), sp.GetRequiredService<IFormasyonDeposu>(), sp.GetRequiredService<IUyariDeposu>(),
    sp.GetRequiredService<IServisDurumuDeposu>(), sp.GetRequiredService<SeansTakvimi>(), sp.GetRequiredService<ISaat>(),
    log: sp.GetRequiredService<ILogger<AnalizDongusu>>()));
builder.Services.AddHostedService<ArkaPlanServisi>();

var host = builder.Build();
host.Run();
