namespace TodoApp.Server.Host.Transactions;

internal static class UnitOfWorkExtensions
{
    /// <summary>Runs the endpoint (or every endpoint in the group) inside one database transaction (ADR-0016).</summary>
    public static TBuilder WithUnitOfWork<TBuilder>(this TBuilder builder)
        where TBuilder : IEndpointConventionBuilder
    {
        builder.AddEndpointFilter<TBuilder, UnitOfWorkFilter>();
        return builder;
    }
}
