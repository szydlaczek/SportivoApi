using Npgsql;
using Sportivo.Directory;
using Sportivo.Host;
using Wolverine;

Program.Build(WebApplication.CreateBuilder(args)).Run();

public partial class Program
{
    public static WebApplication Build(WebApplicationBuilder builder)
    {
        builder.AddKeycloakAuthentication();
        builder.Host.UseWolverine();
        new DirectoryModule().Register(builder.Services);
        builder.Services.AddSingleton(_ =>
        {
            var connection = new NpgsqlConnectionStringBuilder(
                builder.Configuration.GetConnectionString("Postgres")
                ?? throw new InvalidOperationException("Missing ConnectionStrings__Postgres"));
            connection.Timeout = 3;
            connection.CommandTimeout = 3;
            return NpgsqlDataSource.Create(connection.ConnectionString);
        });

        if (builder.Environment.IsDevelopment())
            builder.Services.AddOpenApi();

        var app = builder.Build();
        if (app.Environment.IsDevelopment())
        {
            app.MapOpenApi().AllowAnonymous();
            app.UseSwaggerUI(options => options.SwaggerEndpoint("/openapi/v1.json", "Sportivo v1"));
        }

        app.UseAuthentication();
        app.UseAuthorization();
        app.MapGet("/health/live", () => TypedResults.Ok()).AllowAnonymous();
        app.MapGet("/health/ready", Ready).AllowAnonymous().Produces(200).Produces(503);

        return app;
    }

    private static async Task<IResult> Ready(NpgsqlDataSource database, CancellationToken cancellation)
    {
        using var deadline = CancellationTokenSource.CreateLinkedTokenSource(cancellation);
        deadline.CancelAfter(TimeSpan.FromSeconds(4));
        try
        {
            await using var command = database.CreateCommand("SELECT 1");
            await command.ExecuteScalarAsync(deadline.Token);
            return Results.Ok();
        }
        catch (Exception error) when (error is NpgsqlException or TimeoutException or OperationCanceledException)
        {
            return Results.StatusCode(StatusCodes.Status503ServiceUnavailable);
        }
    }
}
