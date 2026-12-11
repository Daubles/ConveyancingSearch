using ConveyancingSearch.Application.Search;
using ConveyancingSearch.Domain.Locations;
using FluentValidation.TestHelper;
using Microsoft.Extensions.Options;

namespace ConveyancingSearch.Application.UnitTests.Search;

public class ConveyancerSearchValidatorTests
{
    private const int MaxLocations = 3;

    private readonly ConveyancerSearchValidator _validator =
        new(Options.Create(new ConveyancingSearchOptions { MaxLocationsPerSearch = MaxLocations }));

    [Fact]
    public void ASingleCity_IsValid()
    {
        var result = _validator.TestValidate(new ConveyancerSearchRequest([City.Leeds], []));

        result.ShouldNotHaveAnyValidationErrors();
    }

    [Fact]
    public void LondonWithNeighbourhoods_IsValid()
    {
        var result = _validator.TestValidate(
            new ConveyancerSearchRequest([City.London, City.Leeds], [LondonNeighbourhood.Soho]));

        result.ShouldNotHaveAnyValidationErrors();
    }

    [Fact]
    public void NoCities_IsInvalid()
    {
        var result = _validator.TestValidate(new ConveyancerSearchRequest([], []));

        result.ShouldHaveValidationErrorFor(r => r.Cities)
            .WithErrorMessage("Choose at least one city.");
    }

    [Fact]
    public void AnUndefinedCity_IsInvalid()
    {
        var result = _validator.TestValidate(new ConveyancerSearchRequest([(City)99], []));

        result.ShouldHaveValidationErrorFor("Cities[0]")
            .WithErrorMessage("Each city must be from the provided list.");
    }

    [Fact]
    public void AnUndefinedNeighbourhood_IsInvalid()
    {
        var result = _validator.TestValidate(
            new ConveyancerSearchRequest([City.London], [(LondonNeighbourhood)9999]));

        result.ShouldHaveValidationErrorFor("Neighbourhoods[0]")
            .WithErrorMessage("Each neighbourhood must be from the provided list.");
    }

    [Fact]
    public void LondonWithoutNeighbourhoods_IsInvalid()
    {
        var result = _validator.TestValidate(new ConveyancerSearchRequest([City.London], []));

        result.ShouldHaveValidationErrorFor(r => r.Neighbourhoods)
            .WithErrorMessage("London has no city-wide results, so choose at least one of its neighbourhoods.");
    }

    [Fact]
    public void NeighbourhoodsWithoutLondon_IsInvalid()
    {
        var result = _validator.TestValidate(
            new ConveyancerSearchRequest([City.Leeds], [LondonNeighbourhood.Soho]));

        result.ShouldHaveValidationErrorFor(r => r.Neighbourhoods)
            .WithErrorMessage("Neighbourhoods can only be chosen when London is selected.");
    }

    [Fact]
    public void MoreLocationsThanAllowed_IsInvalid()
    {
        var result = _validator.TestValidate(new ConveyancerSearchRequest(
            [City.Leeds, City.London],
            [LondonNeighbourhood.Soho, LondonNeighbourhood.Camden, LondonNeighbourhood.Chelsea]));

        result.ShouldHaveValidationErrorFor("Locations")
            .WithErrorMessage($"A search can cover at most {MaxLocations} locations; 4 were chosen.");
    }

    [Fact]
    public void ExactlyTheMaximumLocations_IsValid()
    {
        var result = _validator.TestValidate(new ConveyancerSearchRequest(
            [City.Leeds, City.Bristol, City.Liverpool], []));

        result.ShouldNotHaveAnyValidationErrors();
    }

    [Fact]
    public void DuplicateLocations_CountOnceTowardsTheMaximum()
    {
        var result = _validator.TestValidate(new ConveyancerSearchRequest(
            [City.Leeds, City.Leeds, City.Bristol, City.Bristol, City.Liverpool], []));

        result.ShouldNotHaveAnyValidationErrors();
    }

    [Fact]
    public void ValidationStopsAtTheFirstFailingRule()
    {
        // An undefined city also isn't London, so without cascading this would report the neighbourhoods too.
        var result = _validator.TestValidate(
            new ConveyancerSearchRequest([(City)99], [LondonNeighbourhood.Soho]));

        result.Errors.Count.ShouldBe(1);
    }
}
