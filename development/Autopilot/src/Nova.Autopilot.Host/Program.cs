using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Nova.Autopilot.Host;
using Nova.Autopilot.Storage;
using Nova.Autopilot.Services.Agents;
using Nova.Autopilot.Services.Orchestration;
using Nova.Autopilot.Services.Planning;
using Nova.Autopilot.Services.Scheduling;
using Nova.Platform.Contracts;
using Nova.Platform.Diagnostics;
using Nova.Platform.Processes;
using Nova.Platform.Security;

// NØVA Autopilot web host.
// - Binds to loopback only unless AllowNonLoopbackBinding / UrlPrefix says otherwise
//   (PROMPT.md §9: local/private-network binding by default, no public admin API).
// - Runs pending SQLite migrations at startup and refuses to serve when they fail.
// - Maps task lifecycle, skill registry, and status/health endpoints with a single
//   consistent error contract (ProblemDetails + errorCode extension).

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddEndpointsApiExplorer();
builder.Services.ConfigureHttpJsonOptions(options =>
{
    options.SerializerOptions.PropertyNamingPolicy = System.Text.Json.JsonNamingPolicy.CamelCase;
});

var logger = builder.Services.AddSingleton<Nova.Platform.Diagnostics.ILogger>(sp =>
{
    var level = builder.Environment.IsDevelopment() ? Severity.Debug : Severity.Information;
    return new ConsoleLogger(new LoggerOptions(level));
});

builder.Services.AddSingleton<global::Nova.Autopilot.Host.HostOptions>(sp =>
{
    var configured = builder.Configuration["Autopilot:UrlPrefix"];
    var nonLoopback = builder.Configuration.GetValue<bool>("Autopilot:AllowNonLoopbackBinding");

    return new global::Nova.Autopilot.Host.HostOptions
    {
        DatabasePath = builder.Configuration["Autopilot:DatabasePath"]
            ?? Path.Combine(AppContext.BaseDirectory, "data", "autopilot.db"),
        RootDirectory = builder.Configuration["Autopilot:RootDirectory"] ?? AppContext.BaseDirectory,
        UrlPrefix = configured,
        AllowNonLoopbackBinding = nonLoopback,
    };
});

builder.Services.AddSingleton<IPathValidator>(sp =>
{
    var options = sp.GetRequiredService<global::Nova.Autopilot.Host.HostOptions>();
    return new WindowsPathValidator(options.RootDirectory);
});

builder.Services.AddSingleton<IStorage>(sp =>
{
    var options = sp.GetRequiredService<global::Nova.Autopilot.Host.HostOptions>();
    var directory = Path.GetDirectoryName(options.DatabasePath);
    if (!string.IsNullOrEmpty(directory))
    {
        Directory.CreateDirectory(directory);
    }

    return new SqliteStorage(options.DatabasePath);
});

builder.Services.AddSingleton<TaskService>();
builder.Services.AddSingleton<InputValidator>();
builder.Services.AddSingleton<IPolicyEngine, FailClosedPolicyEngine>();
builder.Services.AddSingleton<ISafeProcessRunner, StreamingProcessRunner>();
builder.Services.AddSingleton<ISkillWorkflow, SkillWorkflow>();
builder.Services.AddSingleton<AgentRegistry>();
builder.Services.AddSingleton<IAgentProvider, ClaudeCodeProvider>();
builder.Services.AddSingleton<IAgentProvider, CodexProvider>();
builder.Services.AddSingleton<IAgentOrchestrator, AgentOrchestrator>();
builder.Services.AddSingleton<ITaskPlanner, TaskPlanner>();
builder.Services.AddSingleton<ITaskScheduler, Nova.Autopilot.Services.Scheduling.TaskScheduler>();
builder.Services.AddSingleton<StorageHealthCheck>();

var app = builder.Build();

app.UseExceptionHandler(new ExceptionHandlerOptions
{
    ExceptionHandler = async context =>
    {
        var errorLogger = context.RequestServices.GetRequiredService<Nova.Platform.Diagnostics.ILogger>();
        var exception = context.Features.Get<Microsoft.AspNetCore.Diagnostics.IExceptionHandlerFeature>()?.Error;
        errorLogger.Log(new LogEvent(
            DateTimeOffset.UtcNow,
            "Nova.Autopilot.Host",
            "ExceptionHandler",
            Severity.Error,
            "UnhandledException",
            exception?.Message ?? "An unexpected error occurred.",
            CorrelationId.From(context.Request.Headers["X-Correlation-Id"].ToString()).Value,
            properties: new Dictionary<string, string>
            {
                ["path"] = context.Request.Path.Value ?? string.Empty,
            }));
        await Results.Problem(
            statusCode: StatusCodes.Status500InternalServerError,
            title: "Internal server error",
            detail: "An unexpected error occurred. The correlation ID is available in the server logs.")
            .ExecuteAsync(context);
    },
});

app.UseStaticFiles();

// Blazor/control-panel shell if present; API routes take precedence via order.
app.MapFallbackToFile("/_framework/Blazor.webapp.js");

app.MapHealthEndpoints();

// Task endpoints
app.MapTaskEndpoints();

// Skill registry endpoints (backed by the skill_registry table and ISkillRegistryStore).
app.MapSkillEndpoints();

// Root reports liveness only. (Previously returned urlPrefix,
// nonLoopbackBinding, databasePath and rootDirectory; that configuration
// disclosure was remediated under AUTO-SEC-007 — see NovaOS_Blueprint.md.)
app.MapGet("/status", () => Results.Ok(new { status = "ok" }))
.WithName("GetStatus")
.WithTags("Status");

// Graceful shutdown: on SIGTERM/SIGINT, complete in-flight requests then stop.
var lifetime = app.Services.GetRequiredService<IHostApplicationLifetime>();
var cts = new CancellationTokenSource();
lifetime.ApplicationStopping.Register(() => cts.Cancel());

// Run pending migrations at startup.
var storage = app.Services.GetRequiredService<IStorage>();
var serviceLogger = app.Services.GetRequiredService<Nova.Platform.Diagnostics.ILogger>();
var migrateResult = await storage.MigrateAsync(cts.Token);
if (migrateResult.IsFailure)
{
    serviceLogger.Log(new LogEvent(
        DateTimeOffset.UtcNow,
        "Nova.Autopilot.Host",
        "Program",
        Severity.Critical,
        "MigrationFailed",
        $"Startup migration failed: {migrateResult.Message}",
        CorrelationId.New().Value,
        properties: new Dictionary<string, string>
        {
            ["errorCode"] = migrateResult.ErrorCode,
            ["databasePath"] = storage.DatabasePath,
        }));
    await app.StopAsync();
    return 1;
}

var hostOptions = app.Services.GetRequiredService<global::Nova.Autopilot.Host.HostOptions>();
if (!hostOptions.AllowNonLoopbackBinding
    && !IsLoopbackUrl(hostOptions.UrlPrefix))
{
    serviceLogger.Log(new LogEvent(
        DateTimeOffset.UtcNow,
        "Nova.Autopilot.Host",
        "Program",
        Severity.Critical,
        "NonLoopbackBindingDenied",
        "Refusing to start on a non-loopback address without Autopilot:AllowNonLoopbackBinding=true.",
        CorrelationId.New().Value,
        properties: new Dictionary<string, string>
        {
            ["urlPrefix"] = hostOptions.UrlPrefix ?? string.Empty,
        }));
    await app.StopAsync();
    return 1;
}

if (!string.IsNullOrWhiteSpace(hostOptions.UrlPrefix))
{
    app.Urls.Add(hostOptions.UrlPrefix);
}

serviceLogger.Log(new LogEvent(
    DateTimeOffset.UtcNow,
    "Nova.Autopilot.Host",
    "Program",
    Severity.Information,
    "HostStarted",
    "NØVA Autopilot host started.",
    CorrelationId.New().Value,
    properties: new Dictionary<string, string>
    {
        ["databasePath"] = storage.DatabasePath,
        ["urlPrefix"] = hostOptions.UrlPrefix ?? "loopback-default",
    }));

await app.RunAsync(cts.Token);

serviceLogger.Log(new LogEvent(
    DateTimeOffset.UtcNow,
    "Nova.Autopilot.Host",
    "Program",
    Severity.Information,
    "HostStopped",
    "NØVA Autopilot host stopped.",
    CorrelationId.New().Value));

return 0;

static bool IsLoopbackUrl(string? url)
{
    if (string.IsNullOrWhiteSpace(url))
    {
        return true; // default Kestrel binding when no URL is configured: localhost
    }

    var value = url.TrimEnd('/');
    return value.Equals("http://localhost", StringComparison.OrdinalIgnoreCase)
        || value.Equals("http://127.0.0.1", StringComparison.OrdinalIgnoreCase)
        || value.StartsWith("http://localhost:", StringComparison.OrdinalIgnoreCase)
        || value.StartsWith("http://127.0.0.1:", StringComparison.OrdinalIgnoreCase)
        || value.Equals("https://localhost", StringComparison.OrdinalIgnoreCase)
        || value.StartsWith("https://localhost:", StringComparison.OrdinalIgnoreCase);
}

public partial class Program
{
    // Exists so the host can be exercised through WebApplicationFactory in integration tests.
}