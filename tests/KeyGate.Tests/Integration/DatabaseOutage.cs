using System.Data.Common;
using Microsoft.EntityFrameworkCore.Diagnostics;

namespace KeyGate.Tests.Integration;

/// <summary>While active, every command fails as it would with the database gone.</summary>
internal sealed class DatabaseOutage : DbCommandInterceptor
{
    public const string Cause = "the database server cannot be reached";

    public bool IsActive { get; set; }

    public override ValueTask<InterceptionResult<int>> NonQueryExecutingAsync(
        DbCommand command, CommandEventData eventData, InterceptionResult<int> result,
        CancellationToken cancellationToken = default) =>
        IsActive ? throw new InvalidOperationException(Cause) : new(result);

    public override ValueTask<InterceptionResult<DbDataReader>> ReaderExecutingAsync(
        DbCommand command, CommandEventData eventData, InterceptionResult<DbDataReader> result,
        CancellationToken cancellationToken = default) =>
        IsActive ? throw new InvalidOperationException(Cause) : new(result);
}
