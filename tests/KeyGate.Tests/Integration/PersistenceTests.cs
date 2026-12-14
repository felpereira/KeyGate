using KeyGate.Core.Entities;
using KeyGate.Core.Exceptions;
using KeyGate.Core.Repositories;
using KeyGate.Repository;
using KeyGate.Repository.Repositories;

namespace KeyGate.Tests.Integration;

public sealed class PersistenceTests : IDisposable
{
    private readonly SqliteDatabase _database = new();

    public void Dispose() => _database.Dispose();

    private static Application BuildApplication(string key) => new() { Key = key, Name = key };

    [Fact(DisplayName = "ARCH-04 the generic repository accepts only entities that KeyGate owns")]
    public void CheckGenericConstraint()
    {
        var constraint = typeof(IGenericRepository<>).GetGenericArguments()[0].GetGenericParameterConstraints();

        Assert.Equal([typeof(BaseEntity)], constraint);
        Assert.False(typeof(BaseEntity).IsAssignableFrom(typeof(KeyGateUser)));
        Assert.False(typeof(BaseEntity).IsAssignableFrom(typeof(KeyGateClient)));
    }

    [Fact(DisplayName = "ARCH-04 an owned entity is stored through the generic repository and the unit of work")]
    public async Task SaveThroughRepository()
    {
        var token = TestContext.Current.CancellationToken;
        await using (var context = _database.CreateContext())
        {
            await new GenericRepository<Application>(context).AddAsync(BuildApplication("sales"), token);
            await new UnitOfWork(context).SaveChangesAsync(token);
        }

        await using var reader = _database.CreateContext();
        var stored = await new GenericRepository<Application>(reader)
            .FetchFirstAsync(application => application.Key == "sales", token);

        Assert.Equal("sales", stored?.Name);
    }

    [Fact(DisplayName = "ARCH-04 a refused write rolls the whole transaction back")]
    public async Task RollBackTransaction()
    {
        var token = TestContext.Current.CancellationToken;
        await using var context = _database.CreateContext();
        var repository = new GenericRepository<Application>(context);
        var unitOfWork = new UnitOfWork(context);

        await Assert.ThrowsAsync<PersistenceException>(() => unitOfWork.ExecuteInTransactionAsync(
            async cancellationToken =>
            {
                await repository.AddAsync(BuildApplication("billing"), cancellationToken);
                await unitOfWork.SaveChangesAsync(cancellationToken);
                await repository.AddAsync(BuildApplication("billing"), cancellationToken);
            },
            token));

        Assert.Equal(0, await repository.CountAsync(application => true, token));
    }
}
