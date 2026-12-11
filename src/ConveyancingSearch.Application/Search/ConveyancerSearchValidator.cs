using ConveyancingSearch.Domain.Locations;
using FluentValidation;
using Microsoft.Extensions.Options;

namespace ConveyancingSearch.Application.Search;

public class ConveyancerSearchValidator : AbstractValidator<ConveyancerSearchRequest>
{
    public ConveyancerSearchValidator(IOptions<ConveyancingSearchOptions> options)
    {
        var maxLocations = options.Value.MaxLocationsPerSearch;

        // Stop at the first failing rule, so e.g. an unsupported city isn't also reported as having neighbourhoods
        // it isn't allowed.
        ClassLevelCascadeMode = CascadeMode.Stop;

        RuleFor(request => request.Cities)
            .NotEmpty()
            .WithMessage("Choose at least one city.");

        // Numeric query values (e.g. "?cities=99") parse as enums without being one of the defined values.
        RuleForEach(request => request.Cities)
            .IsInEnum()
            .WithMessage("Each city must be from the provided list.");

        RuleForEach(request => request.Neighbourhoods)
            .IsInEnum()
            .WithMessage("Each neighbourhood must be from the provided list.");

        RuleFor(request => request.Neighbourhoods)
            .NotEmpty()
            .When(request => request.Cities.Contains(City.London))
            .WithMessage("London has no city-wide results, so choose at least one of its neighbourhoods.");

        RuleFor(request => request.Neighbourhoods)
            .Empty()
            .When(request => !request.Cities.Contains(City.London))
            .WithMessage("Neighbourhoods can only be chosen when London is selected.");

        // Each location is a separate request to the provider's site, so keep a single search to a polite size.
        RuleFor(request => request.ToLocations().Count)
            .LessThanOrEqualTo(maxLocations)
            .OverridePropertyName("Locations")
            .WithMessage(request =>
                $"A search can cover at most {maxLocations} locations; {request.ToLocations().Count} were chosen.");
    }
}
