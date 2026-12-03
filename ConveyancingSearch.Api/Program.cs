using System.Text.Json.Serialization;
using ConveyancingSearch.Data;
using ConveyancingSearch.Endpoints;
using ConveyancingSearch.Options;
using ConveyancingSearch.Services;
using ConveyancingSearch.Services.History;
using ConveyancingSearch.Services.Providers;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddOpenApi();

builder.Services.ConfigureHttpJsonOptions(options =>
    options.SerializerOptions.Converters.Add(new JsonStringEnumConverter()));

builder.Services.AddOptions<ConveyancingSearchOptions>()
    .BindConfiguration(ConveyancingSearchOptions.SectionName)
    .ValidateDataAnnotations()
    .ValidateOnStart();

builder.Services.AddOptions<SolicitorsSearchOptions>()
    .BindConfiguration(SolicitorsSearchOptions.SectionName)
    .ValidateDataAnnotations()
    .ValidateOnStart();

builder.Services.AddHttpClient(SolicitorsWebsiteProvider.HttpClientName, (sp, client) =>
{
    var options = sp.GetRequiredService<IOptions<SolicitorsSearchOptions>>().Value;
    client.BaseAddress = new Uri(options.BaseAddress);
    client.DefaultRequestHeaders.UserAgent.ParseAdd("ConveyancingSearch/1.0");
});

builder.Services.AddHybridCache();

var historyConnectionString = builder.Configuration.GetConnectionString(ConveyancingSearchDbContext.ConnectionStringName)
    ?? throw new InvalidOperationException($"Connection string '{ConveyancingSearchDbContext.ConnectionStringName}' is not configured.");

builder.Services.AddDbContextFactory<ConveyancingSearchDbContext>(options =>
    options.UseNpgsql(historyConnectionString));

builder.Services.AddSingleton(TimeProvider.System);
builder.Services.AddScoped<ISearchHistoryRepository, ConveyancerHistoryRepository>();
builder.Services.AddScoped<IConveyancerHistoryService, ConveyancerHistoryService>();

builder.Services.AddScoped<IConveyancerProvider, SolicitorsWebsiteProvider>();

builder.Services.AddScoped<IConveyancingSearchService, ConveyancerSearchService>();

var app = builder.Build();

// Single instance app, so applying migrations at startup is simpler than a separate deployment step
await using (var db = await app.Services.GetRequiredService<IDbContextFactory<ConveyancingSearchDbContext>>()
                 .CreateDbContextAsync())
{
    await db.Database.MigrateAsync();
}

// Configure the HTTP request pipeline.
if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();
    
    app.UseSwaggerUI(options =>
    {
        options.SwaggerEndpoint("/openapi/v1.json", "ConveyancingSearch v1");
    });
}

app.UseHttpsRedirection();

// Serve the built React client from wwwroot (copied in by the Dockerfile)
app.UseDefaultFiles();
app.UseStaticFiles();

app.MapConveyancingSearchEndpoints();

app.MapFallback("/api/{**path}", () => Results.NotFound());
app.MapFallbackToFile("index.html");

app.Run();