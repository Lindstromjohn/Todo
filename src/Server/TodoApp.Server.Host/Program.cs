using TodoApp.Server.Host.Database;
using TodoApp.Server.Host.Health;
using TodoApp.Server.Host.Observability;

// The server's composition root: registers services, then builds the request pipeline in order.

WebApplicationBuilder builder = WebApplication.CreateBuilder(args);
builder.AddObservability();
builder.Services.AddHealth();
builder.Services.AddDatabase();
builder.Services.AddProblemDetails();
builder.Services.AddOpenApi();

WebApplication app = builder.Build();
app.EnsureDatabaseConfigured();
app.UseObservability();
app.UseExceptionHandler();
app.MapHealthEndpoints();
if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();
}

app.Run();
