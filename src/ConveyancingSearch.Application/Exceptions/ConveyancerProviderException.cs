namespace ConveyancingSearch.Application.Exceptions;

/// <summary>A conveyancer provider couldn't be reached or returned a response that couldn't be used.</summary>
public class ConveyancerProviderException(string message, Exception? innerException = null)
    : Exception(message, innerException);
