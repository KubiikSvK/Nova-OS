using Nova.Autopilot.Services.Agents;
using Nova.Autopilot.Storage;
using Nova.Platform.Diagnostics;

namespace Nova.Autopilot.Services.Tests;

internal sealed class TestHarness : IDisposable
{
    public SqliteStorage Storage { get; }
    public InMemoryLogger Logger { get; } = new();
    public AgentRegistry Registry { get; } = new();
    public string DatabasePath { get; }

    public TestHarness()
    {
        DatabasePath = Path.Combine(Path.GetTempPath(), "nova-autopilot-tests", Guid.NewGuid().ToString("N") + ".db");
        Directory.CreateDirectory(Path.GetDirectoryName(DatabasePath)!);
        Storage = new SqliteStorage(DatabasePath);
    }

    public async Task InitializeAsync()
    {
        await Storage.MigrateAsync();
    }

    public void Dispose()
    {
        Storage.DisposeAsync().AsTask().GetAwaiter().GetResult();
        try
        {
            File.Delete(DatabasePath);
        }
        catch (IOException)
        {
        }
    }
}
