using Npgsql;

namespace TodoApp.Server.Host.Transactions;

/// <summary>
/// The one database connection and transaction of a write request (ADR-0016). Created per request (scoped);
/// begun and finished by <see cref="UnitOfWorkFilter"/>. Module code uses <see cref="Connection"/> and <see cref="Transaction"/>.
/// </summary>
internal sealed class UnitOfWork(NpgsqlDataSource dataSource) : IAsyncDisposable
{
    private NpgsqlConnection? _connection;
    private NpgsqlTransaction? _transaction;

    public NpgsqlConnection Connection => _connection ?? throw NotBegun();

    public NpgsqlTransaction Transaction => _transaction ?? throw NotBegun();

    public async Task BeginAsync(CancellationToken cancellationToken)
    {
        if (_connection is not null)
        {
            throw new InvalidOperationException("The unit of work has already begun.");
        }

        // Borrows an open connection from the pool, then starts the request's single transaction.
        _connection = await dataSource.OpenConnectionAsync(cancellationToken);
        _transaction = await _connection.BeginTransactionAsync(cancellationToken);
    }

    // Commit and rollback are deliberately not cancellable: once the handler has finished,
    // the outcome is decided and must be applied even if the client disconnects.
    public Task CommitAsync()
    {
        return Transaction.CommitAsync(CancellationToken.None);
    }

    public Task RollbackAsync()
    {
        return Transaction.RollbackAsync(CancellationToken.None);
    }

    // Runs when the request ends. Disposing an uncommitted transaction rolls it back (e.g. after an exception);
    // disposing the connection returns it to the pool.
    public async ValueTask DisposeAsync()
    {
        if (_transaction is not null)
        {
            await _transaction.DisposeAsync();
        }

        if (_connection is not null)
        {
            await _connection.DisposeAsync();
        }
    }

    private static InvalidOperationException NotBegun()
    {
        return new InvalidOperationException("The unit of work has not begun: the endpoint needs .WithUnitOfWork().");
    }
}
