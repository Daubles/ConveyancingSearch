using System.Net.Http.Json;
using System.Text.Json;
using System.Text.Json.Serialization;
using Microsoft.AspNetCore.Mvc;

namespace ConveyancingSearch.Api.FunctionalTests.Infrastructure;

internal static class HttpResponseExtensions
{
    // Matches the API's serializer settings, which write enums as strings.
    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web)
    {
        Converters = { new JsonStringEnumConverter() }
    };

    public static async Task<T> ReadAsAsync<T>(this HttpResponseMessage response) =>
        (await response.Content.ReadFromJsonAsync<T>(JsonOptions))!;

    public static Task<ValidationProblemDetails> ReadProblemAsync(this HttpResponseMessage response) =>
        response.ReadAsAsync<ValidationProblemDetails>();
}
