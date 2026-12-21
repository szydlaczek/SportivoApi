using Microsoft.Extensions.DependencyInjection;

namespace Sportivo.Platform;

public interface IModule
{
    void Register(IServiceCollection services);
}
