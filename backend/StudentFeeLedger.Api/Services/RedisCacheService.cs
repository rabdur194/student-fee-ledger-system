// Services/RedisCacheService.cs
// Simple wrapper around Redis. All caching goes through here.
// If Redis is down, we return null / do nothing - API still works, just slower.
// That's called "graceful degradation".

using StackExchange.Redis;
using System.Text.Json;

namespace StudentFeeLedger.Api.Services;

public class RedisCacheService
{
    private readonly IConnectionMultiplexer? _redis;
    private readonly IDatabase? _db;

    public RedisCacheService(IConnectionMultiplexer? redis)
    {
        _redis = redis;
        // GetDatabase() = "Give me the default Redis DB (DB 0)"
        _db = redis?.GetDatabase();
    }

    // Get cached value. Returns null if not found or Redis down.
    // Get cached value. Returns null if not found or Redis down.
public async Task<T?> GetAsync<T>(string key)
{
    if (_db == null) return default;

    try
    {
        var value = await _db.StringGetAsync(key);
        if (!value.HasValue) return default;

        // FIX: RedisValue -> string
        // .ToString() converts RedisValue to normal C# string
        // Then Deserialize can read it
        var json = value.ToString();
        return JsonSerializer.Deserialize<T>(json);
    }
    catch
    {
        // Redis down -> return null, caller will load from Postgres
        return default;
    }
}

    // Save value with expiry. Example: SetAsync("due:branch:1", report, TimeSpan.FromSeconds(30))
    public async Task SetAsync<T>(string key, T value, TimeSpan expiry)
    {
        if (_db == null) return;

        try
        {
            var json = JsonSerializer.Serialize(value);
            await _db.StringSetAsync(key, json, expiry);
        }
        catch
        {
            // Redis down -> ignore, don't crash API
        }
    }

    // Delete a key. Use after payment/reversal, because due changed.
    public async Task RemoveAsync(string key)
    {
        if (_db == null) return;
        try { await _db.KeyDeleteAsync(key); } catch { }
    }

    // Remove all keys starting with prefix. Example: RemoveByPrefix("due:")
    // We use SCAN, not KEYS, because KEYS blocks Redis.
    public async Task RemoveByPrefixAsync(string prefix)
    {
        if (_redis == null) return;
        try
        {
            var server = _redis.GetServer(_redis.GetEndPoints().First());
            // SCAN is safe, KEYS is dangerous on big Redis.
            await foreach (var key in server.KeysAsync(pattern: prefix + "*"))
            {
                await _db!.KeyDeleteAsync(key);
            }
        }
        catch { }
    }
}