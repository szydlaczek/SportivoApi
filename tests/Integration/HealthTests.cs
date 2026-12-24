using System.Net;
using System.Text.Json;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Testcontainers.PostgreSql;
using Xunit;

namespace Sportivo.Integration;

public class HealthTests
{
    [Fact]
    public async Task Database_loss_only_affects_readiness()
    {
        await using var db = new PostgreSqlBuilder("postgres:17-alpine").Build();
        await db.StartAsync();
        await using var host = new WebApplicationFactory<Program>().WithWebHostBuilder(builder =>
            builder.UseEnvironment("Production").UseSetting("ConnectionStrings:Postgres", db.GetConnectionString()));
        using var client = host.CreateClient(new() { AllowAutoRedirect = false });

        async Task Health(string path, HttpStatusCode expected)
        {
            using var response = await client.GetAsync("/health/" + path);
            Assert.Equal(expected, response.StatusCode);
            Assert.Empty(await response.Content.ReadAsByteArrayAsync());
        }

        await Health("live", HttpStatusCode.OK);
        await Health("ready", HttpStatusCode.OK);
        await db.StopAsync();
        await Health("ready", HttpStatusCode.ServiceUnavailable);
        await Health("live", HttpStatusCode.OK);
    }

    [Theory]
    [InlineData("Development", HttpStatusCode.OK)]
    [InlineData("Production", HttpStatusCode.NotFound)]
    [InlineData("Staging", HttpStatusCode.NotFound)]
    public async Task Documentation_is_development_only(string environment, HttpStatusCode expected)
    {
        await using var host = new WebApplicationFactory<Program>().WithWebHostBuilder(builder =>
            builder.UseEnvironment(environment));
        using var client = host.CreateClient(new() { AllowAutoRedirect = false });
        using var ui = await client.GetAsync("/swagger/index.html");
        using var spec = await client.GetAsync("/openapi/v1.json");
        Assert.Equal(HttpStatusCode.NotFound, (await client.GetAsync("/actor")).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await client.GetAsync("/anonymous")).StatusCode);
        Assert.Equal(expected, ui.StatusCode);
        Assert.Equal(expected, spec.StatusCode);
        if (environment == "Development")
        {
            Assert.Contains("index.js", await ui.Content.ReadAsStringAsync());
            Assert.Contains("/openapi/v1.json", await client.GetStringAsync("/swagger/index.js"));
            using var json = JsonDocument.Parse(await spec.Content.ReadAsStringAsync());
            var paths = json.RootElement.GetProperty("paths").EnumerateObject().Select(p => p.Name);
            Assert.Equal(["/health/live", "/health/ready"], paths.Order());
        }
    }
}
