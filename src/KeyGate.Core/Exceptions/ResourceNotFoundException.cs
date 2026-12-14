namespace KeyGate.Core.Exceptions;

public class ResourceNotFoundException(string resource) : Exception($"The {resource} was not found.");
