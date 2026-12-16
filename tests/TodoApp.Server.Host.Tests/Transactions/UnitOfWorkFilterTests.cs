using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.DependencyInjection;
using Npgsql;
using TodoApp.Server.Host.Tests.Database;
using TodoApp.Server.Host.Transactions;

namespace TodoApp.Server.Host.Tests.Transactions;

/// <summary>
/// The filter against a real PostgreSQL: a handler inserts one row inside the unit of work, and a separate
/// connection checks afterwards whether that row was committed.
/// </summary>
public sealed class UnitOfWorkFilterTests(PostgresFixture postgres) : IAsyncLifetime
{
    // Each test gets its own table, so tests sharing the container never see each other's rows.
    private readonly string _table = $"uow_test_{Guid.NewGuid():N}";
    private NpgsqlDataSource _dataSource = null!;

    public async ValueTask InitializeAsync()
    {
        _dataSource = NpgsqlDataSource.Create(postgres.ConnectionString);
        await using NpgsqlCommand create = _dataSource.CreateCommand($"CREATE TABLE {_table} (id int)");
        await create.ExecuteNonQueryAsync();
    }

    public async ValueTask DisposeAsync()
    {
        await _dataSource.DisposeAsync();
    }

    [Fact]
    public async Task SuccessfulHandler_CommitsItsWrites()
    {
        await RunRequestAsync(handlerResult: TypedResults.Created("/rows/1"));

        Assert.Equal(1, await CountCommittedRowsAsync());
    }

    [Fact]
    public async Task ErrorResult_RollsBackItsWrites()
    {
        await RunRequestAsync(handlerResult: TypedResults.Conflict());

        Assert.Equal(0, await CountCommittedRowsAsync());
    }

    [Fact]
    public async Task ThrowingHandler_RollsBackItsWritesAndRethrows()
    {
        InvalidOperationException failure = new("Handler failed.");

        InvalidOperationException thrown =
            await Assert.ThrowsAsync<InvalidOperationException>(() => RunRequestAsync(handlerResult: null, throwAfterInsert: failure));

        Assert.Same(failure, thrown);
        Assert.Equal(0, await CountCommittedRowsAsync());
    }

    // Simulates one request: a request scope with its own UnitOfWork, the filter, and a handler that inserts a row.
    private async Task RunRequestAsync(object? handlerResult, Exception? throwAfterInsert = null)
    {
        ServiceCollection services = new();
        services.AddSingleton(_dataSource);
        services.AddScoped<UnitOfWork>();
        await using ServiceProvider provider = services.BuildServiceProvider();
        await using AsyncServiceScope requestScope = provider.CreateAsyncScope();

        DefaultHttpContext httpContext = new() { RequestServices = requestScope.ServiceProvider };
        var context = EndpointFilterInvocationContext.Create(httpContext);

        async ValueTask<object?> handler(EndpointFilterInvocationContext invocation)
        {
            UnitOfWork unitOfWork = invocation.HttpContext.RequestServices.GetRequiredService<UnitOfWork>();
            await using NpgsqlCommand insert = new($"INSERT INTO {_table} (id) VALUES (1)", unitOfWork.Connection, unitOfWork.Transaction);
            await insert.ExecuteNonQueryAsync();
            return throwAfterInsert is null ? handlerResult : throw throwAfterInsert;
        }

        await new UnitOfWorkFilter().InvokeAsync(context, handler);
    }

    private async Task<long> CountCommittedRowsAsync()
    {
        await using NpgsqlCommand count = _dataSource.CreateCommand($"SELECT count(*) FROM {_table}");
        return (long)(await count.ExecuteScalarAsync() ?? 0L);
    }
}
