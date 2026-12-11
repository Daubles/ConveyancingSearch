namespace ConveyancingSearch.Application.Exceptions;

/// <summary>The search history store couldn't be read from or written to.</summary>
public class HistoryUnavailableException(string message, Exception? innerException = null)
    : Exception(message, innerException);
