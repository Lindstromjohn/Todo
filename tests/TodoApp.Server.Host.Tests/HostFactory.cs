using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using TodoApp.Server.Host.Tests.Logging;

namespace TodoApp.Server.Host.Tests;

/// <summary>
/// Starts the real server in memory with its real configuration (appsettings.json, Development environment),
/// plus a <see cref="CapturingLoggerProvider"/> so tests can inspect what was logged.
/// </summary>
public sealed class HostFactory : WebApplicationFactory<Program>
{
    internal CapturingLoggerProvider Logs { get; } = new();

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.ConfigureTestServices(services => services.AddSingleton<ILoggerProvider>(Logs));
    }
}
