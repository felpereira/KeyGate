namespace KeyGate.Core.Repositories;

public interface IDatabaseProbe
{
    /// <summary>Whether the database answers a query. Throws with the cause when it does not.</summary>
    Task CheckConnectionAsync(CancellationToken cancellationToken);
}
