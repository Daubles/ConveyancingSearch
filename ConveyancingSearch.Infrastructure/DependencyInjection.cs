using ConveyancingSearch.Application.Abstractions;
using ConveyancingSearch.Infrastructure.Persistence;
using ConveyancingSearch.Infrastructure.Providers.Solicitors;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;

namespace ConveyancingSearch.Infrastructure;

public static class DependencyInjection
{
    public static IServiceCollection AddInfrastructure(this IServiceCollection services, IConfiguration configuration)
    {
        services.AddHybridCache();

        var historyConnectionString = configuration.GetConnectionString(ConveyancingSearchDbContext.ConnectionStringName)
            ?? throw new InvalidOperationException(
                $"Connection string '{ConveyancingSearchDbContext.ConnectionStringName}' is not configured.");

        services.AddDbContextFactory<ConveyancingSearchDbContext>(options =>
            options.UseNpgsql(historyConnectionString));

        services.AddScoped<ISearchHistoryRepository, ConveyancerHistoryRepository>();

        services.AddHealthChecks()
            .AddDbContextCheck<ConveyancingSearchDbContext>("database", tags: ["ready"]);

        services.AddSolicitorsWebsiteProvider(configuration);

        return services;
    }

    /// <summary>Applies any pending EF Core migrations to the history database.</summary>
    public static async Task MigrateDatabaseAsync(this IServiceProvider services, CancellationToken ct = default)
    {
        await using var db = await services.GetRequiredService<IDbContextFactory<ConveyancingSearchDbContext>>()
            .CreateDbContextAsync(ct);
        await db.Database.MigrateAsync(ct);
    }

    private static void AddSolicitorsWebsiteProvider(this IServiceCollection services, IConfiguration configuration)
    {
        services.AddOptions<SolicitorsSearchOptions>()
            .BindConfiguration(SolicitorsSearchOptions.SectionName)
            .ValidateDataAnnotations()
            .ValidateOnStart();

        services.AddHttpClient(SolicitorsWebsiteProvider.HttpClientName, (sp, client) =>
        {
            var options = sp.GetRequiredService<IOptions<SolicitorsSearchOptions>>().Value;
            client.BaseAddress = new Uri(options.BaseAddress);
            client.DefaultRequestHeaders.UserAgent.ParseAdd("ConveyancingSearch/1.0");
        })
        .AddStandardResilienceHandler(configuration.GetSection(SolicitorsSearchOptions.ResilienceSectionName));

        services.AddScoped<IConveyancerProvider, SolicitorsWebsiteProvider>();
    }
}
