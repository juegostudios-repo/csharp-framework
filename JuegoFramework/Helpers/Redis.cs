using System.Text.Json;
using StackExchange.Redis;

namespace JuegoFramework.Helpers;

public class Redis()
{
    private static readonly string redisConnectionString = Environment.GetEnvironmentVariable("REDIS_CONNECTION_STRING") ?? "";
    private static readonly string redisPrefixKey = Environment.GetEnvironmentVariable("REDIS_PREFIX_KEY") ?? "";
    private static readonly Lock _redisLock = new();
    private static volatile ConnectionMultiplexer? _redis;

    /// <summary>
    /// The one connection the process shares, opened on first use. The lock makes callers that
    /// arrive together wait for a single connect: unguarded, each opened a connection of its own
    /// and all but the last were dropped, taking any subscription made on them along once the
    /// garbage collector ran. A connect that throws is not remembered, so the next caller retries.
    /// </summary>
    public static ConnectionMultiplexer Redis2
    {
        get
        {
            var redis = _redis;

            if (redis is not null)
            {
                return redis;
            }

            lock (_redisLock)
            {
                return _redis ??= ConnectionMultiplexer.Connect(redisConnectionString);
            }
        }
    }

    public static IDatabase Database => Redis2.GetDatabase();

    public static async Task Set(RedisKey key, object value, string prefix, TimeSpan? expiry = null)
    {
        IDatabase _db = Database;
        prefix = redisPrefixKey + ":" + prefix;
        string json = JsonSerializer.Serialize(value);
        await _db.StringSetAsync(key.Prepend(prefix + ":"), json, expiry, When.Always);
    }

    public static async Task<T?> Get<T>(RedisKey key, string prefix)
    {
        IDatabase _db = Database;
        prefix = redisPrefixKey + ":" + prefix;
        string? json = await _db.StringGetAsync(key.Prepend(prefix + ":"));
        if (json == null) return default;
        return JsonSerializer.Deserialize<T>(json);
    }

    public static async Task<bool> AcquireLockAsync(string lockName, string lockValue, TimeSpan expiryTime)
    {
        IDatabase db = Database;
        var lockResult = await db.LockTakeAsync(lockName, lockValue, expiryTime);
        return lockResult;
    }

    public static async Task ReleaseLockAsync(string lockName, string lockValue)
    {
        IDatabase db = Database;
        await db.LockReleaseAsync(lockName, lockValue);
    }
}
