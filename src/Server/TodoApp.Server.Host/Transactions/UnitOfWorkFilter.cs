namespace TodoApp.Server.Host.Transactions;

/// <summary>
/// Wraps a write endpoint in a unit of work: begin, run the handler, then commit on success or roll back,
/// all before the response is written. Attach with <c>.WithUnitOfWork()</c>.
/// </summary>
internal sealed class UnitOfWorkFilter : IEndpointFilter
{
    public async ValueTask<object?> InvokeAsync(EndpointFilterInvocationContext context, EndpointFilterDelegate next)
    {
        UnitOfWork unitOfWork = context.HttpContext.RequestServices.GetRequiredService<UnitOfWork>();
        await unitOfWork.BeginAsync(context.HttpContext.RequestAborted);

        // If the handler throws, nothing below runs: the exception propagates and the request scope
        // disposes the unit of work, which rolls the transaction back.
        object? result = await next(context);

        if (IsSuccess(result))
        {
            await unitOfWork.CommitAsync();
        }
        else
        {
            await unitOfWork.RollbackAsync();
        }

        return result;
    }

    /// <summary>
    /// A result commits when it will be sent as a 2xx response. Results with a status code (Ok, Created, Conflict, Problem…)
    /// are judged by it; anything else (a plain object, or nothing) is written as 200 OK.
    /// </summary>
    public static bool IsSuccess(object? result)
    {
        return result switch
        {
            IStatusCodeHttpResult { StatusCode: int statusCode } => statusCode is >= 200 and < 300,
            _ => true,
        };
    }
}
