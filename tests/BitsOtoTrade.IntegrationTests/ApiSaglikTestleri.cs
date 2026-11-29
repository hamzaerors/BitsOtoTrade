using System.Net.Http.Json;
using BitsOtoTrade.Contracts;
using Microsoft.AspNetCore.Mvc.Testing;

namespace BitsOtoTrade.IntegrationTests;

/// <summary>API'nin ayağa kalktığını ve sürümlü uç yapısını doğrular (veritabanı gerekmez).</summary>
public sealed class ApiSaglikTestleri(WebApplicationFactory<Program> fabrika) : IClassFixture<WebApplicationFactory<Program>>
{
    [Fact]
    public async Task Saglik_ucu_v1_altinda_hazir_doner()
    {
        using var istemci = fabrika.CreateClient();

        var yanit = await istemci.GetFromJsonAsync<SaglikYaniti>("/api/v1/saglik");

        Assert.Equal(new SaglikYaniti("hazir", "v1"), yanit);
    }
}
