using StackExchange.Redis;

namespace DataProcessor.Processing.Matching;

/// <summary>
/// Opens and shares a single Redis connection for the whole app.
/// Mirrors the Docker auto-detection used for RabbitMQ and Postgres so the same code runs locally and inside a container.
/// </summary>
public sealed class RedisConnection : IDisposable
{
    private readonly Lazy<ConnectionMultiplexer> _lazy;

    public RedisConnection()
    {
        bool isDocker = File.Exists("/.dockerenv")
            || Environment.GetEnvironmentVariable("RUNNING_IN_DOCKER") == "true";

        string host = Environment.GetEnvironmentVariable("REDIS_HOST") ?? (isDocker ? "redis" : "localhost");
        string port = Environment.GetEnvironmentVariable("REDIS_PORT") ?? "6379";

        var options = ConfigurationOptions.Parse($"{host}:{port}");
        options.AbortOnConnectFail = false;   // keep retrying instead of throwing at startup
        options.ConnectRetry = 5;
        options.ConnectTimeout = 5000;

        string? redisPassword = Environment.GetEnvironmentVariable("REDIS_PASSWORD");
        if (!string.IsNullOrWhiteSpace(redisPassword))
            options.Password = redisPassword;

        _lazy = new Lazy<ConnectionMultiplexer>(() => ConnectionMultiplexer.Connect(options));
    }

    public IDatabase Db => _lazy.Value.GetDatabase();

    public bool IsConnected => _lazy.IsValueCreated && _lazy.Value.IsConnected;

    public void Dispose()
    {
        if (_lazy.IsValueCreated)
            _lazy.Value.Dispose();
    }
}
