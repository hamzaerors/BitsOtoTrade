using System.Xml.Linq;

namespace BitsOtoTrade.UnitTests.Mimari;

/// <summary>
/// rules/architecture-rules.md proje tablosunu koda bağlar: referans yönü, yasak paketler,
/// sürümsüz paket ve tabloda olmayan proje bu testlerle yakalanır.
/// </summary>
public sealed class MimariTestleri
{
    // Kaynak: rules/architecture-rules.md "Referans verebileceği projeler" sütunu (K-026).
    private static readonly Dictionary<string, string[]> IzinliReferanslar = new()
    {
        ["BitsOtoTrade.Domain"] = [],
        ["BitsOtoTrade.Analysis"] = ["BitsOtoTrade.Domain"],
        ["BitsOtoTrade.Application"] = ["BitsOtoTrade.Domain", "BitsOtoTrade.Analysis"],
        ["BitsOtoTrade.Infrastructure"] = ["BitsOtoTrade.Application"],
        ["BitsOtoTrade.Adapters.Simulation"] = ["BitsOtoTrade.Application"],
        ["BitsOtoTrade.Adapters.Notifications"] = ["BitsOtoTrade.Application"],
        ["BitsOtoTrade.Adapters.Yahoo"] = ["BitsOtoTrade.Application"],
        ["BitsOtoTrade.Contracts"] = [],
        ["BitsOtoTrade.Api"] = ["BitsOtoTrade.Application", "BitsOtoTrade.Infrastructure", "BitsOtoTrade.Contracts"],
        ["BitsOtoTrade.Worker"] =
        [
            "BitsOtoTrade.Application", "BitsOtoTrade.Infrastructure",
            "BitsOtoTrade.Adapters.Simulation", "BitsOtoTrade.Adapters.Notifications", "BitsOtoTrade.Adapters.Yahoo",
        ],
        ["BitsOtoTrade.Ui"] = ["BitsOtoTrade.Contracts"],
        ["BitsOtoTrade.Web"] = ["BitsOtoTrade.Ui", "BitsOtoTrade.Contracts"],
        ["BitsOtoTrade.Mobile"] = ["BitsOtoTrade.Ui", "BitsOtoTrade.Contracts"],
    };

    // Çekirdek ve sözleşme projeleri altyapıya bağlanamaz (rules/architecture-rules.md).
    private static readonly string[] SafProjeler =
        ["BitsOtoTrade.Domain", "BitsOtoTrade.Analysis", "BitsOtoTrade.Application", "BitsOtoTrade.Contracts"];

    private static readonly string[] YasakPaketOnekleri =
        ["Microsoft.EntityFrameworkCore", "Microsoft.AspNetCore", "Npgsql"];

    [Fact]
    public void Her_kaynak_projesi_mimari_tabloda_tanimli()
    {
        var tanimsiz = KaynakProjeleri().Select(p => p.Ad).Where(ad => !IzinliReferanslar.ContainsKey(ad)).ToList();
        Assert.True(tanimsiz.Count == 0,
            $"Mimari tabloda olmayan proje: {string.Join(", ", tanimsiz)}. Önce rules/architecture-rules.md güncellenir (kullanıcı onayı).");
    }

    [Fact]
    public void Proje_referanslari_yalniz_izinli_yonde()
    {
        var ihlaller = new List<string>();
        foreach (var (ad, xml) in KaynakProjeleri())
        {
            if (!IzinliReferanslar.TryGetValue(ad, out var izinli)) continue;
            foreach (var hedef in ProjeReferanslari(xml).Where(h => !izinli.Contains(h)))
                ihlaller.Add($"{ad} -> {hedef}");
        }
        Assert.True(ihlaller.Count == 0, $"İzinsiz proje referansı: {string.Join("; ", ihlaller)}");
    }

    [Fact]
    public void Cekirdek_ve_sozlesme_projeleri_altyapi_paketine_baglanmaz()
    {
        var ihlaller = KaynakProjeleri()
            .Where(p => SafProjeler.Contains(p.Ad))
            .SelectMany(p => PaketReferanslari(p.Xml)
                .Where(paket => YasakPaketOnekleri.Any(o => paket.Ad.StartsWith(o, StringComparison.OrdinalIgnoreCase)))
                .Select(paket => $"{p.Ad} -> {paket.Ad}"))
            .ToList();
        var sdkIhlali = KaynakProjeleri()
            .Where(p => SafProjeler.Contains(p.Ad) && (string?)p.Xml.Root?.Attribute("Sdk") != "Microsoft.NET.Sdk")
            .Select(p => $"{p.Ad} SDK'sı Microsoft.NET.Sdk olmalı");
        ihlaller.AddRange(sdkIhlali);
        Assert.True(ihlaller.Count == 0, $"Çekirdekte altyapı bağımlılığı: {string.Join("; ", ihlaller)}");
    }

    [Fact]
    public void Her_paket_kesin_surumle_eklenir()
    {
        var ihlaller = TumProjeler()
            .SelectMany(p => PaketReferanslari(p.Xml)
                .Where(paket => string.IsNullOrWhiteSpace(paket.Surum) || paket.Surum.IndexOfAny(['*', '[', '(', ',']) >= 0)
                .Select(paket => $"{p.Ad} -> {paket.Ad} '{paket.Surum}'"))
            .ToList();
        Assert.True(ihlaller.Count == 0, $"Sürümsüz ya da aralıklı paket: {string.Join("; ", ihlaller)}");
    }

    [Fact]
    public void Cozum_dosyasi_tum_projeleri_icerir()
    {
        var cozum = XDocument.Load(Path.Combine(RepoKoku(), "BitsOtoTrade.slnx"));
        var kayitli = cozum.Descendants("Project")
            .Select(e => Path.GetFileNameWithoutExtension((string?)e.Attribute("Path") ?? ""))
            .ToHashSet();
        var eksik = TumProjeler().Select(p => p.Ad).Where(ad => !kayitli.Contains(ad)).ToList();
        Assert.True(eksik.Count == 0, $"Çözüm dosyasında olmayan proje: {string.Join(", ", eksik)}");
    }

    private static IEnumerable<(string Ad, XDocument Xml)> KaynakProjeleri() => Projeler("src");

    private static IEnumerable<(string Ad, XDocument Xml)> TumProjeler() => Projeler("src").Concat(Projeler("tests"));

    private static IEnumerable<(string Ad, XDocument Xml)> Projeler(string klasor) =>
        Directory.GetFiles(Path.Combine(RepoKoku(), klasor), "*.csproj", SearchOption.AllDirectories)
            .Where(yol => !yol.Contains($"{Path.DirectorySeparatorChar}obj{Path.DirectorySeparatorChar}"))
            .Select(yol => (Path.GetFileNameWithoutExtension(yol), XDocument.Load(yol)));

    private static IEnumerable<string> ProjeReferanslari(XDocument xml) =>
        xml.Descendants("ProjectReference")
            .Select(e => ((string?)e.Attribute("Include") ?? "").Replace('\\', '/'))
            .Select(yol => Path.GetFileNameWithoutExtension(yol));

    private static IEnumerable<(string Ad, string Surum)> PaketReferanslari(XDocument xml) =>
        xml.Descendants("PackageReference")
            .Select(e => ((string?)e.Attribute("Include") ?? "", (string?)e.Attribute("Version") ?? ""));

    private static string RepoKoku()
    {
        var dizin = new DirectoryInfo(AppContext.BaseDirectory);
        while (dizin is not null && !File.Exists(Path.Combine(dizin.FullName, "BitsOtoTrade.slnx")))
            dizin = dizin.Parent;
        return dizin?.FullName ?? throw new InvalidOperationException("Repo kökü (BitsOtoTrade.slnx) bulunamadı.");
    }
}
