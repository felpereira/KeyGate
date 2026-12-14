using KeyGate.Core.Entities;
using Microsoft.AspNetCore.DataProtection.EntityFrameworkCore;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;

namespace KeyGate.Repository;

/// <summary>No role tables: roles are KeyGate entities that belong to an application.</summary>
public class KeyGateDbContext(DbContextOptions<KeyGateDbContext> options)
    : IdentityUserContext<KeyGateUser, Guid>(options), IDataProtectionKeyContext
{
    public DbSet<Application> Applications => Set<Application>();

    public DbSet<ApplicationRole> ApplicationRoles => Set<ApplicationRole>();

    public DbSet<UserRoleAssignment> UserRoleAssignments => Set<UserRoleAssignment>();

    public DbSet<AuditEntry> AuditEntries => Set<AuditEntry>();

    public DbSet<DataProtectionKey> DataProtectionKeys => Set<DataProtectionKey>();

    protected override void OnModelCreating(ModelBuilder builder)
    {
        base.OnModelCreating(builder);
        builder.UseOpenIddict<KeyGateClient, KeyGateAuthorization, KeyGateScope, KeyGateToken, Guid>();
        builder.ApplyConfigurationsFromAssembly(typeof(KeyGateDbContext).Assembly);
    }
}
