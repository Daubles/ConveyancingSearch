using ConveyancingSearch.Domain.Locations;
using FluentValidation;

namespace ConveyancingSearch.Application.Search;

public class ConveyancerSearchValidator : AbstractValidator<ConveyancerSearchRequest>
{
    public ConveyancerSearchValidator()
    {
        // Stop at the first failing rule, so e.g. an unsupported city isn't also reported as having a neighbourhood
        // it isn't allowed.
        ClassLevelCascadeMode = CascadeMode.Stop;

        RuleFor(request => request.City)
            .IsInEnum()
            .WithMessage("Request city must be from provided list.");

        RuleFor(request => request.Neighbourhood)
            .Null()
            .When(request => request.City != City.London)
            .WithMessage("Neighbourhood field only required when London is selected.");

        RuleFor(request => request.Neighbourhood)
            .NotNull()
            .IsInEnum()
            .When(request => request.City == City.London)
            .WithMessage("Neighbourhood field required when London is selected.");
    }
}
