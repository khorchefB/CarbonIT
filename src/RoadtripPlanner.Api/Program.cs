var builder = WebApplication.CreateBuilder(args);
builder.Services.AddControllers();
builder.Services.AddOpenApi();
builder.Services.AddProblemDetails();
builder.Services.AddExceptionHandler<ApiExceptionHandler>();
builder.Services.AddHttpContextAccessor();
builder.Services.AddScoped<ICurrentUser, HeaderCurrentUser>();
builder.Services.AddApplication();
builder.Services.AddInfrastructure(builder.Configuration);

var app = builder.Build();
app.UseExceptionHandler();
// Private representations must not be stored by shared HTTP caches.
app.UseMiddleware<RoadtripCacheControlMiddleware>();
app.MapOpenApi();
app.MapControllers();
app.MapGet(ApiRoutes.Health, () => Results.Ok(new { status = "up" }));

// In this take-home, a single process performs migrations and seeds before serving requests.
await using (var scope = app.Services.CreateAsyncScope())
{
    var databaseInitializer = scope.ServiceProvider
        .GetRequiredService<DatabaseInitializer>();
    await databaseInitializer.InitializeAsync();
}

await app.RunAsync();

// Accessible to WebApplicationFactory.
public partial class Program { }
