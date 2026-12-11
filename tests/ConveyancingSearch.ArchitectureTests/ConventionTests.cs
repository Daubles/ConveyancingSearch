using ConveyancingSearch.Application.Abstractions;
using FluentValidation;
using NetArchTest.Rules;

namespace ConveyancingSearch.ArchitectureTests;

public class ConventionTests
{
    // Abstractions are ports for outer layers to implement; implementations don't belong in the application layer.
    [Fact]
    public void ApplicationAbstractions_AreImplementedOutsideTheApplicationLayer()
    {
        var implementations = Types.InAssembly(Layers.Application)
            .That().ImplementInterface(typeof(IConveyancerProvider))
            .Or().ImplementInterface(typeof(ISearchHistoryRepository))
            .GetTypes();

        implementations.ShouldBeEmpty();
    }

    [Fact]
    public void Validators_LiveInTheApplicationLayerAndEndInValidator()
    {
        var result = Types.InAssemblies([Layers.Domain, Layers.Infrastructure, Layers.Api])
            .ShouldNot().Inherit(typeof(AbstractValidator<>))
            .GetResult();
        result.ShouldBeSuccessful();

        var naming = Types.InAssembly(Layers.Application)
            .That().Inherit(typeof(AbstractValidator<>))
            .Should().HaveNameEndingWith("Validator")
            .GetResult();
        naming.ShouldBeSuccessful();
    }

    [Fact]
    public void Exceptions_EndInException()
    {
        var result = Types.InAssemblies([Layers.Domain, Layers.Application, Layers.Infrastructure, Layers.Api])
            .That().Inherit(typeof(Exception))
            .Should().HaveNameEndingWith("Exception")
            .GetResult();

        result.ShouldBeSuccessful();
    }
}
