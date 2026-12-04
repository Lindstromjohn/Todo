WebApplicationBuilder builder = WebApplication.CreateBuilder(args);
WebApplication app = builder.Build();

// Placeholder endpoint until 2a.3 adds health checks and the API.
app.MapGet("/", () => "TodoApp server");

app.Run();
