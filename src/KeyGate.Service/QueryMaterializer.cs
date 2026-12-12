namespace KeyGate.Service;

/// <summary>Reads the queries of UserManager without a reference to Entity Framework.</summary>
internal static class QueryMaterializer
{
    public static async Task<List<T>> MaterializeAsync<T>(
        this IQueryable<T> query, CancellationToken cancellationToken) =>
        await ((IAsyncEnumerable<T>)query).ToListAsync(cancellationToken);
}
