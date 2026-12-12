namespace KeyGate.Core.Exceptions;

/// <summary>The database refused a write, for example because of a unique index.</summary>
public class PersistenceException(Exception innerException)
    : Exception("The change could not be saved.", innerException);
