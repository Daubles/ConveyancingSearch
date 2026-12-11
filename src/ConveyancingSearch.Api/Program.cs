using System.Text.Json.Serialization;
using ConveyancingSearch.Api.Endpoints;
using ConveyancingSearch.Api.Infrastructure;
using ConveyancingSearch.Application;
using ConveyancingSearch.Infrastructure;
using Microsoft.AspNetCore.Diagnostics.HealthChecks;
using Serilog;

// Logs startup until the configured logger replaces it, so failures before then (e.g. migrations) are recorded.
Log.Logger = new LoggerConfiguration()
    .WriteTo.Console()
    .CreateBootstrapLogger();

try
{
    var builder = WebApplication.CreateBuilder(args);

    builder.Services.AddSerilog((services, configuration) => configuration
        .ReadFrom.Configuration(builder.Configuration)
        .ReadFrom.Services(services));

    builder.Services.AddOpenApi();

    builder.Services.ConfigureHttpJsonOptions(options =>
        options.SerializerOptions.Converters.Add(new JsonStringEnumConverter()));

    builder.Services
        .AddApplication()
        .AddInfrastructure(builder.Configuration);

    builder.Services.AddExceptionHandler<GlobalExceptionHandler>();
    builder.Services.AddProblemDetails();

    var app = builder.Build();

    // Single instance app, so applying migrations at startup is simpler than a separate deployment step
    await app.Services.MigrateDatabaseAsync();

    if (app.Environment.IsDevelopment())
    {
        app.MapOpenApi();
    }
    else
    {
        app.UseExceptionHandler();
        app.UseHsts();
    }

    app.UseHttpsRedirection();

    // Serve the built React client from wwwroot (copied in by the Dockerfile)
    app.UseDefaultFiles();
    app.UseStaticFiles();

    app.UseSerilogRequestLogging();

    app.MapConveyancingSearchEndpoints();

    // Liveness: the process is up and serving requests; runs no dependency checks.
    app.MapHealthChecks("/health/live", new HealthCheckOptions { Predicate = _ => false });

    // Readiness: dependencies the app can't serve without (e.g. the database) are reachable.
    app.MapHealthChecks("/health/ready", new HealthCheckOptions
    {
        Predicate = check => check.Tags.Contains("ready")
    });

    app.MapFallback("/api/{**path}", () => Results.NotFound());
    app.MapFallbackToFile("index.html");

    app.Run();
}
// HostAbortedException is how the EF Core tools stop the app after reading its configuration; it isn't a crash.
catch (Exception ex) when (ex is not HostAbortedException)
{
    Log.Fatal(ex, "The application failed to start or stopped unexpectedly");

    Environment.ExitCode = 1;
}
finally
{
    await Log.CloseAndFlushAsync();
}

// Lets the functional tests start the app with WebApplicationFactory<Program>.
public partial class Program;
