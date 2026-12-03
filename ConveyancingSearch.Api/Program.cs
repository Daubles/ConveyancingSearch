using System.Text.Json.Serialization;
using ConveyancingSearch.Endpoints;
using ConveyancingSearch.Options;
using ConveyancingSearch.Services;
using ConveyancingSearch.Services.Providers;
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

builder.Services.AddScoped<IConveyancerProvider, SolicitorsWebsiteProvider>();

builder.Services.AddScoped<IConveyancingSearchService, ConveyancingSearchService>();

var app = builder.Build();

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