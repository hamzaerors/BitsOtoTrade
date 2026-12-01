using System.Globalization;
using BitsOtoTrade.Contracts;
using BitsOtoTrade.Ui.Servisler;
using BitsOtoTrade.Web;
using Microsoft.AspNetCore.Components.Web;
using Microsoft.AspNetCore.Components.WebAssembly.Hosting;
using MudBlazor.Services;

var builder = WebAssemblyHostBuilder.CreateDefault(args);
builder.RootComponents.Add<BitsOtoTrade.Ui.Kok>("#app");
builder.RootComponents.Add<HeadOutlet>("head::after");

CultureInfo.DefaultThreadCurrentCulture = CultureInfo.DefaultThreadCurrentUICulture = CultureInfo.GetCultureInfo("tr-TR");

// API adresi wwwroot/appsettings.json'dan; aynı sunucudan yayımlanıyorsa boş bırakılır.
var apiAdresi = new Uri(new Uri(builder.HostEnvironment.BaseAddress), builder.Configuration["ApiAdresi"] ?? "/");
builder.Services.AddScoped(_ => new HttpClient(new CerezIsleyicisi { InnerHandler = new HttpClientHandler() }) { BaseAddress = apiAdresi });
builder.Services.AddScoped<ApiIstemcisi>();
builder.Services.AddScoped<OturumDurumu>();
builder.Services.AddScoped<TemaDurumu>();
builder.Services.AddScoped(_ => new CanliUyariServisi(new Uri(apiAdresi, CanliHub.Yol.TrimStart('/')), h => new CerezIsleyicisi { InnerHandler = h }));
builder.Services.AddMudServices();

await builder.Build().RunAsync();
