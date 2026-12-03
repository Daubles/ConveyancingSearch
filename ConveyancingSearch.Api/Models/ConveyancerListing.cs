namespace ConveyancingSearch.Models;

public record ConveyancerListing(
    string Key,
    string Name,
    string? Address,
    string? PhoneNumber,
    int? Rating,
    int? ReviewCount)
{
    public ConveyancerSummaryDto ToDto(bool isNew) =>
        new(Name, Address, PhoneNumber, Rating, ReviewCount, isNew);
}
