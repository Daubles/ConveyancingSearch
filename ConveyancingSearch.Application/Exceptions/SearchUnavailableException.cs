namespace ConveyancingSearch.Application.Exceptions;

/// <summary>No conveyancer provider could complete the search.</summary>
public class SearchUnavailableException(string message) : Exception(message);
