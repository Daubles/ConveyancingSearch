using System.Reflection;
using ConveyancingSearch.Domain.Abstractions;

namespace ConveyancingSearch.ArchitectureTests;

internal static class Layers
{
    public static readonly Assembly Domain = typeof(Result).Assembly;
    public static readonly Assembly Application = typeof(Application.DependencyInjection).Assembly;
    public static readonly Assembly Infrastructure = typeof(Infrastructure.DependencyInjection).Assembly;
    public static readonly Assembly Api = typeof(Program).Assembly;

    public const string DomainNamespace = "ConveyancingSearch.Domain";
    public const string ApplicationNamespace = "ConveyancingSearch.Application";
    public const string InfrastructureNamespace = "ConveyancingSearch.Infrastructure";
    public const string ApiNamespace = "ConveyancingSearch.Api";
}
