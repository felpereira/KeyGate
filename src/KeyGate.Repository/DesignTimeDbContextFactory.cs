using KeyGate.Core.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;

namespace KeyGate.Repository;

/// <summary>Used by `dotnet ef` to build the model. Generating a migration never connects.</summary>
public class DesignTimeDbContextFactory : IDesignTimeDbContextFactory<KeyGateDbContext>
{
    public KeyGateDbContext CreateDbContext(string[] args)
    {
        var builder = new DbContextOptionsBuilder<KeyGateDbContext>();
        builder.UseSqlServer("Server=design-time;Database=KeyGate;Integrated Security=true");
        builder.UseOpenIddict<KeyGateClient, KeyGateAuthorization, KeyGateScope, KeyGateToken, Guid>();
        return new KeyGateDbContext(builder.Options);
    }
}
