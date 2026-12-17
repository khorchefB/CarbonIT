public sealed class RoadtripCacheControlMiddleware(
    RequestDelegate next)
{
    public async Task InvokeAsync(HttpContext httpContext)
    {
        if (httpContext.Request.Path.StartsWithSegments("/api/roadtrip"))
        {
            httpContext.Response.OnStarting(() =>
            {
                httpContext.Response.Headers.CacheControl = "no-store";

                return Task.CompletedTask;
            });
        }

        await next(httpContext);
    }
}
