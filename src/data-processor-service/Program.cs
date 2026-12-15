using DataProcessor.Model;
using Microsoft.EntityFrameworkCore;
using DataProcessor;

// Load .env for local runs
// In Docker, compose injects these as real env vars, so Load() does nothing
DotNetEnv.Env.TraversePath().Load();

var builder = Host.CreateApplicationBuilder(args);

// Auto-detect Docker so the same code works locally and in a container
bool isDocker = File.Exists("/.dockerenv")
    || Environment.GetEnvironmentVariable("RUNNING_IN_DOCKER") == "true";

string host     = Environment.GetEnvironmentVariable("POSTGRES_HOST") ?? (isDocker ? "postgres" : "localhost");
string port     = Environment.GetEnvironmentVariable("POSTGRES_PORT") ?? "5432";
string database = Environment.GetEnvironmentVariable("POSTGRES_NAME") ?? "football_dwh";
string user     = Environment.GetEnvironmentVariable("POSTGRES_USER")
    ?? throw new InvalidOperationException("Missing POSTGRES_USER environment variable.");
string password = Environment.GetEnvironmentVariable("POSTGRES_PASSWORD")
    ?? throw new InvalidOperationException("Missing POSTGRES_PASSWORD environment variable.");

string dwhConnection =
    $"Host={host};Port={port};Database={database};Username={user};Password={password}";

builder.Services.AddDbContext<FootballDwhContext>(options =>
    options.UseNpgsql(dwhConnection));

// Focused replay modes for fast matching verification
//   capology-only      -> Capology slice for club/player matching and salary mapping
//   player-match-only  -> Transfermarkt slice for player matching only
//   team-match-only    -> Capology slice for club matching only
//   match-only         -> Both of the above, for full matching verification
bool capologyOnly     = args.Contains("capology-only");
bool playerMatchOnly  = args.Contains("player-match-only");
bool teamMatchOnly    = args.Contains("team-match-only");
bool matchOnly        = args.Contains("match-only");

bool anyReplay = capologyOnly || playerMatchOnly || teamMatchOnly || matchOnly;

// Register the Worker as a hosted service only for a normal run.
// The replay drives the processor itself, so it must not also have the Worker draining the queue.
if (!anyReplay)
    builder.Services.AddHostedService<Worker>();

// Scoped: one ClaimCheckProcessor per message-processing scope.
builder.Services.AddScoped<DataProcessor.Processing.ClaimCheckProcessor>();

// Singleton: the Wyscout player match index is built once and reused across all TM messages
builder.Services.AddSingleton<DataProcessor.Processing.Matching.PlayerMatchIndex>();

// Singleton: the Capology club match index is built once and reused across all Capology messages
builder.Services.AddSingleton<DataProcessor.Processing.Matching.CapologyClubIndex>();

// Singleton: one shared Redis connection for the whole app
builder.Services.AddSingleton<DataProcessor.Processing.Matching.RedisConnection>();

// Singleton: one shared Redis-backed cache for Wyscout player-match results
builder.Services.AddSingleton<DataProcessor.Processing.Matching.PlayerMatchCache>();

var host_app = builder.Build();

// Apply migrations at start so the worker updates the dwh-db schema
using (var scope = host_app.Services.CreateScope())
{
    var db = scope.ServiceProvider.GetRequiredService<FootballDwhContext>();
    db.Database.Migrate();
}

if (anyReplay)
{
    using var cts = new CancellationTokenSource();
    Console.CancelKeyPress += (_, e) => { e.Cancel = true; cts.Cancel(); };

    if (capologyOnly)
        await CapologyReplay.RunAsync(host_app.Services, cts.Token);
    else if (playerMatchOnly)
        await MatchReplay.RunAsync(host_app.Services, MatchReplay.Mode.Player, cts.Token);
    else if (teamMatchOnly)
        await MatchReplay.RunAsync(host_app.Services, MatchReplay.Mode.Team, cts.Token);
    else if (matchOnly)
        await MatchReplay.RunAsync(host_app.Services, MatchReplay.Mode.Both, cts.Token);

    return;
}

host_app.Run();