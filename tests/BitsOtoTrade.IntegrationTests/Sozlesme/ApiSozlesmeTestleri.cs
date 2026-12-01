using System.Net;
using System.Reflection;
using System.Runtime.CompilerServices;
using System.Text;
using System.Text.Json;
using System.Text.RegularExpressions;
using BitsOtoTrade.Contracts;
using Microsoft.AspNetCore.Mvc.Testing;

namespace BitsOtoTrade.IntegrationTests.Sozlesme;

/// <summary>
/// API sözleşme testleri (PRJ-0004 T20). Web ve mobil aynı <see cref="ApiIstemcisi"/>'ni kullanır; sunucu tarafındaki bir değişiklik
/// istemcileri sessizce bozmamalı.
///  1. OpenAPI belgesinin okunur özeti (uç, yöntem, gövde, yanıt kodu; şema alanları ve türleri) repodaki anlık görüntüyle aynı olmalı.
///     Bilinçli değişiklikte: BITSOTO_SOZLESME_GUNCELLE=1 dotnet test ... (dosya yeniden yazılır; diff kod incelemesinde görünür).
///  2. ApiIstemcisi'nin gönderdiği her istek (yöntem + yol) sunucuda tanımlı bir uca karşılık gelmeli.
/// </summary>
public sealed class ApiSozlesmeTestleri(WebApplicationFactory<Program> fabrika) : IClassFixture<WebApplicationFactory<Program>>
{
    private static readonly string AnlikGoruntu = Path.Combine(KaynakKlasoru(), "api-v1.sozlesme.txt");

    private static string KaynakKlasoru([CallerFilePath] string yol = "") => Path.GetDirectoryName(yol)!;

    private async Task<JsonDocument> OpenApiAsync()
    {
        using var istemci = fabrika.CreateClient();
        return JsonDocument.Parse(await istemci.GetStringAsync("/openapi/v1.json"));
    }

    [Fact]
    public async Task OpenApi_ozeti_anlik_goruntuyle_ayni()
    {
        var ozet = Ozet(await OpenApiAsync());
        if (Environment.GetEnvironmentVariable("BITSOTO_SOZLESME_GUNCELLE") == "1")
        {
            await File.WriteAllTextAsync(AnlikGoruntu, ozet);
            return;
        }
        Assert.True(File.Exists(AnlikGoruntu), $"Anlık görüntü yok: {AnlikGoruntu} (BITSOTO_SOZLESME_GUNCELLE=1 ile oluşturun).");
        var beklenen = (await File.ReadAllTextAsync(AnlikGoruntu)).ReplaceLineEndings("\n");
        if (beklenen == ozet) return;
        var eski = beklenen.Split('\n').ToHashSet();
        var yeni = ozet.Split('\n').ToHashSet();
        var fark = string.Join("\n", eski.Except(yeni).Select(s => "- " + s).Concat(yeni.Except(eski).Select(s => "+ " + s)));
        Assert.Fail($"API sözleşmesi değişti. Bilinçli bir değişiklikse BITSOTO_SOZLESME_GUNCELLE=1 ile anlık görüntüyü güncelleyin " +
            $"ve kaldırılan (-) satırların mobil/web istemcisini bozmadığını doğrulayın:\n{fark}");
    }

    [Fact]
    public async Task Istemcinin_her_istegi_sunucuda_tanimli()
    {
        using var openApi = await OpenApiAsync();
        var uclar = new List<(string Yontem, Regex Yol, string Sablon)>();
        foreach (var yol in openApi.RootElement.GetProperty("paths").EnumerateObject())
            foreach (var yontem in yol.Value.EnumerateObject())
                uclar.Add((yontem.Name.ToUpperInvariant(), new Regex("^" + Regex.Replace(Regex.Escape(yol.Name), @"\\\{[^}]+}", "[^/]+") + "$"), yol.Name));

        var kayit = new KaydediciIsleyici();
        var api = new ApiIstemcisi(new HttpClient(kayit) { BaseAddress = new Uri("http://sozlesme/") });
        var metotlar = typeof(ApiIstemcisi).GetMethods(BindingFlags.Public | BindingFlags.Instance | BindingFlags.DeclaredOnly)
            .Where(m => typeof(Task).IsAssignableFrom(m.ReturnType)).ToList();
        Assert.True(metotlar.Count >= 30, $"yalnız {metotlar.Count} metot bulundu");
        var sessiz = new List<string>();
        foreach (var m in metotlar)
        {
            var once = kayit.Istekler.Count;
            try { await (Task)m.Invoke(api, [.. m.GetParameters().Select(OrnekDeger)])!; }
            catch (Exception) { /* 404 ya da boş yanıt beklenir; yalnız giden istek önemli */ }
            if (kayit.Istekler.Count == once) sessiz.Add(m.Name);
        }
        Assert.Empty(sessiz);                                         // her metot en az bir istek gönderir

        var eslesmeyen = kayit.Istekler
            .Where(i => !uclar.Any(u => u.Yontem == i.Yontem && u.Yol.IsMatch(i.Yol)))
            .Select(i => $"{i.Yontem} {i.Yol}").Distinct().ToList();
        Assert.True(eslesmeyen.Count == 0, "Sunucuda karşılığı olmayan istemci istekleri:\n" + string.Join("\n", eslesmeyen));
    }

    private static object? OrnekDeger(ParameterInfo p)
    {
        var t = Nullable.GetUnderlyingType(p.ParameterType) ?? p.ParameterType;
        if (t == typeof(CancellationToken)) return CancellationToken.None;
        if (t == typeof(Guid)) return Guid.NewGuid();
        if (t == typeof(string)) return p.Name switch { "tur" => "islemler", "kanal" => "eposta", "dilim" => "5dk", _ => "THYAO" };
        if (t == typeof(bool)) return false;
        if (t == typeof(int)) return 10;
        if (t == typeof(long)) return 1L;
        if (t == typeof(decimal)) return 1000m;
        if (t.IsValueType) return Activator.CreateInstance(t);
        if (t.IsArray) return Array.CreateInstance(t.GetElementType()!, 0);
        // İstek kayıtları: alanları boş örnek (yalnız yol ve yöntem denetlenir).
        return RuntimeHelpers.GetUninitializedObject(t);
    }

    private sealed class KaydediciIsleyici : HttpMessageHandler
    {
        public List<(string Yontem, string Yol)> Istekler { get; } = [];

        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage istek, CancellationToken iptal)
        {
            lock (Istekler) Istekler.Add((istek.Method.Method, istek.RequestUri!.AbsolutePath));
            return Task.FromResult(new HttpResponseMessage(HttpStatusCode.NotFound));
        }
    }

    /// <summary>OpenAPI belgesinin satır satır, sıralı ve okunur özeti (sürüm ve açıklama metinleri hariç).</summary>
    internal static string Ozet(JsonDocument belge)
    {
        var satirlar = new List<string>();
        foreach (var yol in belge.RootElement.GetProperty("paths").EnumerateObject())
            foreach (var y in yol.Value.EnumerateObject())
            {
                var govde = y.Value.TryGetProperty("requestBody", out var rb) ? " gövde " + Tur(IcerikSemasi(rb)) : "";
                var parametreler = y.Value.TryGetProperty("parameters", out var ps)
                    ? " (" + string.Join(", ", ps.EnumerateArray().Select(p => $"{p.GetProperty("in").GetString()}:{p.GetProperty("name").GetString()}{(p.TryGetProperty("required", out var z) && z.GetBoolean() ? "!" : "")}")) + ")"
                    : "";
                var yanitlar = y.Value.TryGetProperty("responses", out var rs)
                    ? string.Join(", ", rs.EnumerateObject().Select(r => r.Name + (r.Value.TryGetProperty("content", out _) ? " " + Tur(IcerikSemasi(r.Value)) : "")))
                    : "";
                satirlar.Add($"UÇ {y.Name.ToUpperInvariant()} {yol.Name}{parametreler}{govde} -> {yanitlar}");
            }
        if (belge.RootElement.TryGetProperty("components", out var c) && c.TryGetProperty("schemas", out var semalar))
            foreach (var s in semalar.EnumerateObject())
            {
                var zorunlu = s.Value.TryGetProperty("required", out var r) ? r.EnumerateArray().Select(x => x.GetString()).ToHashSet() : [];
                if (s.Value.TryGetProperty("properties", out var alanlar))
                    foreach (var a in alanlar.EnumerateObject())
                        satirlar.Add($"ŞEMA {s.Name}.{a.Name} ({Tur(a.Value)}{(zorunlu.Contains(a.Name) ? ", zorunlu" : "")})");
                else satirlar.Add($"ŞEMA {s.Name} ({Tur(s.Value)})");
            }
        satirlar.Sort(StringComparer.Ordinal);
        return string.Join("\n", satirlar) + "\n";
    }

    private static JsonElement IcerikSemasi(JsonElement e) =>
        e.TryGetProperty("content", out var c) && c.EnumerateObject().FirstOrDefault() is { Value: var ilk } && ilk.ValueKind == JsonValueKind.Object
            && ilk.TryGetProperty("schema", out var s) ? s : default;

    private static string Tur(JsonElement s)
    {
        if (s.ValueKind != JsonValueKind.Object) return "?";
        if (s.TryGetProperty("$ref", out var r)) return r.GetString()!.Split('/')[^1];
        var sb = new StringBuilder();
        if (s.TryGetProperty("type", out var t))
            sb.Append(t.ValueKind == JsonValueKind.Array ? string.Join("|", t.EnumerateArray().Select(x => x.GetString())) : t.GetString());
        if (s.TryGetProperty("format", out var f)) sb.Append('(').Append(f.GetString()).Append(')');
        if (s.TryGetProperty("items", out var i)) sb.Append('[').Append(Tur(i)).Append(']');
        if (s.TryGetProperty("additionalProperties", out var ap) && ap.ValueKind == JsonValueKind.Object) sb.Append('{').Append(Tur(ap)).Append('}');
        foreach (var bilesik in new[] { "oneOf", "anyOf", "allOf" })
            if (s.TryGetProperty(bilesik, out var b)) sb.Append(bilesik).Append('(').Append(string.Join("|", b.EnumerateArray().Select(Tur))).Append(')');
        return sb.Length == 0 ? "nesne" : sb.ToString();
    }
}
