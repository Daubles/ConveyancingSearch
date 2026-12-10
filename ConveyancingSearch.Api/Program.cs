using System.Text.Json.Serialization;
using ConveyancingSearch.Api.Endpoints;
using ConveyancingSearch.Application;
using ConveyancingSearch.Infrastructure;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddOpenApi();

builder.Services.ConfigureHttpJsonOptions(options =>
    options.SerializerOptions.Converters.Add(new JsonStringEnumConverter()));

builder.Services
    .AddApplication()
    .AddInfrastructure(builder.Configuration);

var app = builder.Build();

// Single instance app, so applying migrations at startup is simpler than a separate deployment step
await app.Services.MigrateDatabaseAsync();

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