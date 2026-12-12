using KeyGate.Core.Entities;
using KeyGate.Repository;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;

namespace KeyGate.Tests.Integration;

/// <summary>A private in-memory database that lives while this object holds its connection open.</summary>
internal sealed class SqliteDatabase : IDisposable
{
    private readonly SqliteConnection _keepAlive;

    public SqliteDatabase()
    {
        ConnectionString = $"Data Source=keygate-{Guid.NewGuid():N};Mode=Memory;Cache=Shared";
        _keepAlive = new SqliteConnection(ConnectionString);
        _keepAlive.Open();
        using var context = CreateContext();
        context.Database.EnsureCreated();
    }

    public string ConnectionString { get; }

    public KeyGateDbContext CreateContext()
    {
        var builder = new DbContextOptionsBuilder<KeyGateDbContext>();
        builder.UseSqlite(ConnectionString);
        builder.UseOpenIddict<KeyGateClient, KeyGateAuthorization, KeyGateScope, KeyGateToken, Guid>();
        return new KeyGateDbContext(builder.Options);
    }

    public void Dispose() => _keepAlive.Dispose();
}
