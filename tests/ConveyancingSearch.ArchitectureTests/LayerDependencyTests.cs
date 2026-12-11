using NetArchTest.Rules;

namespace ConveyancingSearch.ArchitectureTests;

/// <summary>Dependencies must point inwards: Api → Infrastructure → Application → Domain.</summary>
public class LayerDependencyTests
{
    [Fact]
    public void Domain_DependsOnNoOtherLayer()
    {
        var result = Types.InAssembly(Layers.Domain)
            .ShouldNot()
            .HaveDependencyOnAny(Layers.ApplicationNamespace, Layers.InfrastructureNamespace, Layers.ApiNamespace)
            .GetResult();

        result.ShouldBeSuccessful();
    }

    [Fact]
    public void Domain_DependsOnNoFrameworks()
    {
        var result = Types.InAssembly(Layers.Domain)
            .ShouldNot()
            .HaveDependencyOnAny("Microsoft.EntityFrameworkCore", "Microsoft.AspNetCore", "Npgsql", "FluentValidation",
                "Microsoft.Extensions")
            .GetResult();

        result.ShouldBeSuccessful();
    }

    [Fact]
    public void Application_DoesNotDependOnInfrastructureOrApi()
    {
        var result = Types.InAssembly(Layers.Application)
            .ShouldNot()
            .HaveDependencyOnAny(Layers.InfrastructureNamespace, Layers.ApiNamespace)
            .GetResult();

        result.ShouldBeSuccessful();
    }

    [Fact]
    public void Application_DoesNotDependOnPersistenceOrWebFrameworks()
    {
        var result = Types.InAssembly(Layers.Application)
            .ShouldNot()
            .HaveDependencyOnAny("Microsoft.EntityFrameworkCore", "Npgsql", "Microsoft.AspNetCore", "System.Net.Http",
                "Polly")
            .GetResult();

        result.ShouldBeSuccessful();
    }

    [Fact]
    public void Infrastructure_DoesNotDependOnApi()
    {
        var result = Types.InAssembly(Layers.Infrastructure)
            .ShouldNot()
            .HaveDependencyOn(Layers.ApiNamespace)
            .GetResult();

        result.ShouldBeSuccessful();
    }

    [Fact]
    public void Api_DoesNotUseInfrastructureTypesBeyondItsRegistration()
    {
        // The API composes the app with AddInfrastructure/MigrateDatabaseAsync, but its endpoints should only talk to
        // the application layer.
        var result = Types.InAssembly(Layers.Api)
            .That().ResideInNamespace($"{Layers.ApiNamespace}.Endpoints")
            .ShouldNot()
            .HaveDependencyOn(Layers.InfrastructureNamespace)
            .GetResult();

        result.ShouldBeSuccessful();
    }
}
