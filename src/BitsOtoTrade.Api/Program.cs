using BitsOtoTrade.Contracts;

var builder = WebApplication.CreateBuilder(args);
var app = builder.Build();

// Web ve mobil istemciler yalnız bu API'yi kullanır (K-025); tüm uçlar /api/v1 altında.
var v1 = app.MapGroup("/api/v1");
v1.MapGet("/saglik", () => new SaglikYaniti("hazir", "v1"));

app.Run();

/// <summary>Entegrasyon testlerinde WebApplicationFactory için görünür giriş noktası.</summary>
public partial class Program;
