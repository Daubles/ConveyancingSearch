using ConveyancingSearch.Application.History;
using ConveyancingSearch.Application.Search;
using FluentValidation;
using Microsoft.Extensions.DependencyInjection;

namespace ConveyancingSearch.Application;

public static class DependencyInjection
{
    public static IServiceCollection AddApplication(this IServiceCollection services)
    {
        services.AddOptions<ConveyancingSearchOptions>()
            .BindConfiguration(ConveyancingSearchOptions.SectionName)
            .ValidateDataAnnotations()
            .ValidateOnStart();
        
        services.AddValidatorsFromAssembly(typeof(DependencyInjection).Assembly);
        
        services.AddSingleton(TimeProvider.System);
        services.AddScoped<IConveyancerHistoryService, ConveyancerHistoryService>();
        services.AddScoped<IConveyancingSearchService, ConveyancerSearchService>();

        return services;
    }
}
