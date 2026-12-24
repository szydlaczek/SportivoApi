using Sportivo.Host;
using Xunit;

namespace Sportivo.Integration.Oidc;

public class KeycloakConfigurationTests
{
    [Theory]
    [InlineData(null, "api", "Production", false)]
    [InlineData("https://issuer.invalid", null, "Production", false)]
    [InlineData("https://issuer.invalid", " ", "Production", false)]
    [InlineData("https://issuer.invalid/?query", "api", "Production", false)]
    [InlineData("http://127.0.0.1:8080", "api", "Production", true)]
    [InlineData("http://127.0.0.1:8080", "api", "Staging", true)]
    [InlineData("http://127.0.0.1:8080", "api", "Development", false)]
    [InlineData("http://issuer.invalid", "api", "Development", true)]
    public void Incomplete_or_unsafe_settings_stop_startup(string? issuer, string? audience,
        string environment, bool allowHttp)
    {
        var builder = BearerProbe.CreateBuilder(issuer, null, audience, environment, allowHttp);
        Assert.Throws<InvalidOperationException>(() => builder.AddKeycloakAuthentication());
    }
}
