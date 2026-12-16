using Microsoft.AspNetCore.Http;
using TodoApp.Server.Host.Transactions;

namespace TodoApp.Server.Host.Tests.Transactions;

/// <summary>Which handler results commit the unit of work (2xx) and which roll it back.</summary>
public sealed class UnitOfWorkFilterSuccessTests
{
    public static TheoryData<string, object?, bool> Results => new()
    {
        { "200 Ok", TypedResults.Ok(), true },
        { "201 Created", TypedResults.Created("/workspaces/1"), true },
        { "204 NoContent", TypedResults.NoContent(), true },
        { "plain object (written as 200)", "a value", true },
        { "nothing (written as 200)", null, true },
        { "404 NotFound", TypedResults.NotFound(), false },
        { "409 Conflict", TypedResults.Conflict(), false },
        { "500 Problem", TypedResults.Problem(), false },
    };

    [Theory]
    [MemberData(nameof(Results))]
    public void IsSuccess_CommitsOnlyFor2xxResults(string description, object? result, bool expected)
    {
        Assert.True(UnitOfWorkFilter.IsSuccess(result) == expected, $"{description}: expected IsSuccess = {expected}.");
    }
}
