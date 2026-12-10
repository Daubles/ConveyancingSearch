namespace ConveyancingSearch.Application.Exceptions;

/// <summary>The search request asked for something that can't be searched.</summary>
public class SearchValidationException(string message) : Exception(message);
