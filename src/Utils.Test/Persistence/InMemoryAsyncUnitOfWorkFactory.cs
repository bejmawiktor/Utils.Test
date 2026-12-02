using Utils.Persistence;

namespace Utils.Test.Persistence;

/// <summary>
/// Hands out the unit of work a test prepared. A service's application service takes a
/// factory and nothing else, so this is what a unit test passes it.
/// </summary>
/// <typeparam name="TUnitOfWork">The service's unit-of-work port.</typeparam>
public class InMemoryAsyncUnitOfWorkFactory<TUnitOfWork> : IAsyncUnitOfWorkFactory<TUnitOfWork>
    where TUnitOfWork : IAsyncUnitOfWork
{
    private Func<TUnitOfWork> CreateUnitOfWorkFunc { get; }

    /// <summary>
    /// Initializes a factory creating a unit of work per call.
    /// </summary>
    /// <param name="createUnitOfWorkFunc">Creates the unit of work.</param>
    /// <exception cref="ArgumentNullException"><paramref name="createUnitOfWorkFunc"/> is <see langword="null"/>.</exception>
    public InMemoryAsyncUnitOfWorkFactory(Func<TUnitOfWork> createUnitOfWorkFunc)
    {
        ArgumentNullException.ThrowIfNull(createUnitOfWorkFunc);

        this.CreateUnitOfWorkFunc = createUnitOfWorkFunc;
    }

    /// <summary>
    /// Initializes a factory handing out <paramref name="unitOfWork"/> every time, which
    /// is what a test asserting on the repositories it holds needs.
    /// </summary>
    /// <param name="unitOfWork">The unit of work every call returns.</param>
    /// <exception cref="ArgumentNullException"><paramref name="unitOfWork"/> is <see langword="null"/>.</exception>
    public InMemoryAsyncUnitOfWorkFactory(TUnitOfWork unitOfWork)
    {
        ArgumentNullException.ThrowIfNull(unitOfWork);

        this.CreateUnitOfWorkFunc = () => unitOfWork;
    }

    /// <inheritdoc/>
    public Task<TUnitOfWork> CreateAsync() => Task.FromResult(this.CreateUnitOfWorkFunc());
}
