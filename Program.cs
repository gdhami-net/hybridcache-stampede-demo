using Microsoft.Extensions.Caching.Hybrid;
using Microsoft.Extensions.Caching.Memory;

var builder = WebApplication.CreateBuilder(args);
builder.Services.AddMemoryCache();
builder.Services.AddHybridCache();
var app = builder.Build();

// Simulated expensive lookup: ~1 s, and it COUNTS how often it runs.
var dbCalls = 0;
async Task<string> ExpensiveLookupAsync(ILogger log, CancellationToken ct)
{
    var call = Interlocked.Increment(ref dbCalls);
    log.LogInformation("  DB call #{Call} started", call);
    await Task.Delay(1000, ct);
    return $"value (db call #{call})";
}

// 1) Classic IMemoryCache: on a cold key, EVERY concurrent request
//    runs the factory. Fire 50 parallel requests at a cold cache and
//    watch dbCalls hit 50.
app.MapGet("/classic", async (IMemoryCache cache, ILogger<Program> log, CancellationToken ct) =>
{
    var value = await cache.GetOrCreateAsync("classic-key", async _ =>
        await ExpensiveLookupAsync(log, ct));
    return Results.Ok(new { value, dbCalls });
});

// 2) HybridCache: same burst, ONE factory execution. Concurrent
//    callers for the same key share the single flight.
app.MapGet("/hybrid", async (HybridCache cache, ILogger<Program> log, CancellationToken ct) =>
{
    var value = await cache.GetOrCreateAsync("hybrid-key", async token =>
        await ExpensiveLookupAsync(log, token), cancellationToken: ct);
    return Results.Ok(new { value, dbCalls });
});

// Reset the counter and both caches between experiments.
app.MapGet("/reset", async (IMemoryCache cache, HybridCache hybridCache) =>
{
    Interlocked.Exchange(ref dbCalls, 0);
    cache.Remove("classic-key");
    await hybridCache.RemoveAsync("hybrid-key");
    return Results.Ok("counter and both caches reset");
});

app.Run();
