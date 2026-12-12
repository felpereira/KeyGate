namespace KeyGate.Core.Services;

public interface IAdminSeeder
{
    Task SeedAsync(CancellationToken cancellationToken);
}
