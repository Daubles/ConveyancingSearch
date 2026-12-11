using System.Text.Json.Serialization;
using ConveyancingSearch.Api.Endpoints;
using ConveyancingSearch.Api.Infrastructure;
using ConveyancingSearch.Application;
using ConveyancingSearch.Infrastructure;
using Microsoft.AspNetCore.HttpOverrides;

var builder = WebApplication.CreateBuilder(args);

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

app.MapConveyancingSearchEndpoints();

app.MapFallback("/api/{**path}", () => Results.NotFound());
app.MapFallbackToFile("index.html");

app.Run();