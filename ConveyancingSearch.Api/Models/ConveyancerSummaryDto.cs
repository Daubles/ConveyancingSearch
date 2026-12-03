namespace ConveyancingSearch.Models;

public record ConveyancerSummaryDto(
    string Name,
    string? Address,
    string? PhoneNumber,
    int? Rating,
    int? ReviewCount,
    bool IsNew);
