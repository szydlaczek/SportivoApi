using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;
using Microsoft.Extensions.DependencyInjection;
using Npgsql;
using Npgsql.EntityFrameworkCore.PostgreSQL.Infrastructure;
using Sportivo.Platform;

namespace Sportivo.Directory;

public sealed class DirectoryModule : IModule
{
    public void Register(IServiceCollection services)
    {
        services.AddDbContext<DirectoryDbContext>((provider, options) =>
            options.UseNpgsql(provider.GetRequiredService<NpgsqlDataSource>(), ConfigureHistory));
        services.AddScoped<MembershipReader>();
    }

    internal static void ConfigureHistory(NpgsqlDbContextOptionsBuilder options) =>
        options.MigrationsHistoryTable("__EFMigrationsHistory", DirectoryDbContext.Schema);
}

// Generating SQL must not require credentials or a running database.
internal sealed class DirectoryDesignFactory : IDesignTimeDbContextFactory<DirectoryDbContext>
{
    public DirectoryDbContext CreateDbContext(string[] args) =>
        new(new DbContextOptionsBuilder<DirectoryDbContext>()
            .UseNpgsql(DirectoryModule.ConfigureHistory).Options);
}
