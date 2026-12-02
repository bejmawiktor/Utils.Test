using Utils.Persistence;

namespace Utils.Test.Tests.Unit.Persistence.TestDoubles;

public class UnitOfWorkStub : IAsyncUnitOfWork
{
    public Task<IAsyncTransactionScope> BeginTransactionAsync() =>
        Task.FromResult<IAsyncTransactionScope>(new TransactionScopeStub());

    private sealed class TransactionScopeStub : IAsyncTransactionScope
    {
        public Task CompleteAsync() => Task.CompletedTask;

        public ValueTask DisposeAsync() => ValueTask.CompletedTask;
    }
}
