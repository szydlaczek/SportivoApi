using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.DependencyInjection;
using Sportivo.Platform;
using Wolverine;
using Xunit;

namespace Sportivo.Integration;

public record Probe(Guid Id);
public record Reply(Guid Id, Guid ScopeId);
public class ScopeMarker
{
    public Guid Id { get; } = Guid.NewGuid();
}

public static class ProbeHandler
{
    public static Reply Handle(Probe probe, ScopeMarker marker) => new(probe.Id, marker.Id);
}

internal sealed class ProbeModule : IModule
{
    public void Register(IServiceCollection services)
    {
        services.AddScoped<ScopeMarker>();
        services.ConfigureWolverine(options => options.Discovery.IncludeType(typeof(ProbeHandler)));
    }
}

public class ProbeTests
{
    [Fact]
    public async Task Scoped_bus_dispatches_typed_messages_in_isolated_scopes()
    {
        await using var host = new WebApplicationFactory<Program>().WithWebHostBuilder(builder =>
            builder.ConfigureServices(services => new ProbeModule().Register(services)));

        async Task<Guid> Invoke()
        {
            await using var scope = host.Services.CreateAsyncScope();
            var bus = scope.ServiceProvider.GetRequiredService<IMessageBus>();
            var message = new Probe(Guid.NewGuid());
            var reply = await bus.InvokeAsync<Reply>(message);
            Assert.Equal(message.Id, reply.Id);
            return reply.ScopeId;
        }

        Assert.NotEqual(await Invoke(), await Invoke());
    }
}
