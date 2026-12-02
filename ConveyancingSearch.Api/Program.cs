using ConveyancingSearch.Endpoints;
using ConveyancingSearch.Services;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddOpenApi();

builder.Services.AddHttpClient("SolicitorsSearch", client =>
{
    client.BaseAddress = new Uri("https://www.solicitors.com/");
    client.DefaultRequestHeaders.UserAgent.ParseAdd("ConveyancingSearch/1.0");
});

builder.Services.AddScoped<IConveyancingSearchService, ConveyancingSearchService>();

var app = builder.Build();

// Configure the HTTP request pipeline.
if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();
}

app.UseHttpsRedirection();

app.MapConveyancingSearchEndpoints();

app.Run();