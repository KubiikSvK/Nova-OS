using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Builder;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using Moq;
using Nova.Autopilot.Host;
using Nova.Autopilot.Storage;
using Nova.Platform.Contracts;
using Nova.Platform.Diagnostics;
using Nova.Platform.Processes;
using Nova.Platform.Security;

namespace Nova.Autopilot.Host.Tests;

/// <summary>
/// Controller-level tests for the task lifecycle endpoints. Uses
/// <see cref="WebApplication"/> to host the minimal API on a real loopback
/// port, with real SQLite storage and a mocked <see cref="ISkillWorkflow"/>
/// for execute endpoint tests.
/// </summary>
[TestClass]
public sealed class TasksControllerTests : IDisposable
{
    private const string SkillName = "dotnet";
    private const string Description = "Build the solution";

    private readonly string _dbPath;
    private readonly string _tempDir;
    private readonly SqliteStorage _storage;
    private readonly InMemoryLogger _logger;
    private readonly Mock<ISkillWorkflow> _skillWorkflow;
    private readonly WebApplication _app;
    private readonly HttpClient _client;

    public TasksControllerTests()
    {
        _dbPath = Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString("N") + ".db");
        _storage = new SqliteStorage(_dbPath);
        var migrateResult = _storage.MigrateAsync().GetAwaiter().GetResult();
        Assert.IsTrue(migrateResult.IsSuccess, migrateResult.Message);

        _tempDir = Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(_tempDir);

        _logger = new InMemoryLogger(Severity.Debug);
        _skillWorkflow = new Mock<ISkillWorkflow>(MockBehavior.Strict);

        var taskService = new TaskService(_storage, _logger);

        var builder = WebApplication.CreateBuilder(new[] { "--urls", "http://127.0.0.1:54321" });
        builder.Services.AddSingleton<Nova.Platform.Diagnostics.ILogger>(_logger);
        builder.Services.AddSingleton<IStorage>(_storage);
        builder.Services.AddSingleton<TaskService>(taskService);
        builder.Services.AddSingleton<ISkillWorkflow>(_skillWorkflow.Object);

        _app = builder.Build();
        _app.MapTaskEndpoints();
        _app.StartAsync().GetAwaiter().GetResult();

        _client = new HttpClient { BaseAddress = new Uri("http://127.0.0.1:54321/") };
    }

    public void Dispose()
    {
        _client.Dispose();
        _app.StopAsync().GetAwaiter().GetResult();
        _app.DisposeAsync().GetAwaiter().GetResult();
        _storage.DisposeAsync().AsTask().GetAwaiter().GetResult();
        try { File.Delete(_dbPath); } catch { /* best effort */ }
        try { Directory.Delete(_tempDir, true); } catch { /* best effort */ }
    }

    private async Task<string> CreateTaskAsync(string description = Description)
    {
        var response = await _client.PostAsJsonAsync("/api/tasks", new
        {
            description,
            role = "Implementer",
            workspacePath = _tempDir
        });
        Assert.AreEqual(HttpStatusCode.Created, response.StatusCode);
        using var doc = await JsonDocument.ParseAsync(await response.Content.ReadAsStreamAsync());
        return doc.RootElement.GetProperty("taskId").GetString()!;
    }

    [TestMethod]
    public async Task CancelTask_ExistingTask_TransitionsToCancelled()
    {
        // Arrange
        var taskId = await CreateTaskAsync();

        // Act
        var response = await _client.PostAsync($"/api/tasks/{taskId}/cancel", null);

        // Assert
        Assert.AreEqual(HttpStatusCode.NoContent, response.StatusCode);

        var getResponse = await _client.GetAsync($"/api/tasks/{taskId}");
        Assert.AreEqual(HttpStatusCode.OK, getResponse.StatusCode);
        using var doc = await JsonDocument.ParseAsync(await getResponse.Content.ReadAsStreamAsync());
        Assert.AreEqual("Cancelled", doc.RootElement.GetProperty("status").GetString());
    }

    [TestMethod]
    public async Task CancelTask_NonexistentTask_ReturnsNotFound()
    {
        // Act
        var response = await _client.PostAsync("/api/tasks/nonexistent-task-id/cancel", null);

        // Assert
        Assert.AreEqual(HttpStatusCode.NotFound, response.StatusCode);
    }

    [TestMethod]
    public async Task ExecuteSkill_ValidRequest_ReturnsOk()
    {
        // Arrange
        _skillWorkflow
            .Setup(w => w.ExecuteAsync(SkillName, Description, _tempDir, It.IsAny<CancellationToken>()))
            .ReturnsAsync(Result.Success());

        // Act
        var response = await _client.PostAsJsonAsync("/api/tasks/execute", new
        {
            skillName = SkillName,
            description = Description,
            workspacePath = _tempDir
        });

        // Assert
        Assert.AreEqual(HttpStatusCode.OK, response.StatusCode);
    }

    [TestMethod]
    public async Task ExecuteSkill_InvalidArgument_ReturnsBadRequest()
    {
        // Arrange
        _skillWorkflow
            .Setup(w => w.ExecuteAsync(SkillName, Description, _tempDir, It.IsAny<CancellationToken>()))
            .ReturnsAsync(Result.Failure(ErrorCodes.InvalidArgument, "Invalid argument"));

        // Act
        var response = await _client.PostAsJsonAsync("/api/tasks/execute", new
        {
            skillName = SkillName,
            description = Description,
            workspacePath = _tempDir
        });

        // Assert
        Assert.AreEqual(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [TestMethod]
    public async Task ExecuteSkill_PolicyDenied_ReturnsForbidden()
    {
        // Arrange
        _skillWorkflow
            .Setup(w => w.ExecuteAsync(SkillName, Description, _tempDir, It.IsAny<CancellationToken>()))
            .ReturnsAsync(Result.Failure(ErrorCodes.PolicyDenied, "Policy denied"));

        // Act
        var response = await _client.PostAsJsonAsync("/api/tasks/execute", new
        {
            skillName = SkillName,
            description = Description,
            workspacePath = _tempDir
        });

        // Assert
        Assert.AreEqual(HttpStatusCode.Forbidden, response.StatusCode);
    }

    [TestMethod]
    public async Task ExecuteSkill_InvalidState_ReturnsConflict()
    {
        // Arrange
        _skillWorkflow
            .Setup(w => w.ExecuteAsync(SkillName, Description, _tempDir, It.IsAny<CancellationToken>()))
            .ReturnsAsync(Result.Failure(ErrorCodes.InvalidState, "Invalid state"));

        // Act
        var response = await _client.PostAsJsonAsync("/api/tasks/execute", new
        {
            skillName = SkillName,
            description = Description,
            workspacePath = _tempDir
        });

        // Assert
        Assert.AreEqual(HttpStatusCode.Conflict, response.StatusCode);
    }

    [TestMethod]
    public async Task ExecuteSkill_UnexpectedError_ReturnsInternalServerError()
    {
        // Arrange
        _skillWorkflow
            .Setup(w => w.ExecuteAsync(SkillName, Description, _tempDir, It.IsAny<CancellationToken>()))
            .ReturnsAsync(Result.Failure(ErrorCodes.StorageFailed, "Storage failed"));

        // Act
        var response = await _client.PostAsJsonAsync("/api/tasks/execute", new
        {
            skillName = SkillName,
            description = Description,
            workspacePath = _tempDir
        });

        // Assert
        Assert.AreEqual(HttpStatusCode.InternalServerError, response.StatusCode);
    }

    [TestMethod]
    public async Task ExecuteSkill_NullBody_ReturnsBadRequest()
    {
        // Act
        var response = await _client.PostAsync(
            "/api/tasks/execute",
            new StringContent(string.Empty, System.Text.Encoding.UTF8, "application/json"));

        // Assert
        Assert.AreEqual(HttpStatusCode.BadRequest, response.StatusCode);
        _skillWorkflow.VerifyNoOtherCalls();
    }
}
