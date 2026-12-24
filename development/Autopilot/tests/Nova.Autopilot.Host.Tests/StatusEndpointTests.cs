using System.Net;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using Moq;
using Nova.Platform.Contracts;
using Nova.Platform.Diagnostics;

namespace Nova.Autopilot.Host.Tests;

/// <summary>
/// Regression tests for AUTO-SEC-007 (Remediated): the root <c>/status</c> endpoint
/// must not disclose internal configuration (urlPrefix, nonLoopbackBinding,
/// databasePath, rootDirectory), and the operational health endpoints must keep
/// working while disclosing nothing sensitive.
/// </summary>
[TestClass]
public sealed class StatusEndpointTests
{
    private WebApplicationFactory<Program> _factory = null!;

    [TestMethod]
    public async Task Status_ReturnsLivenessOnly()
    {
        _factory = CreateFactory();
        using var client = _factory.CreateClient();

        var response = await client.GetAsync("/status");
        Assert.AreEqual(HttpStatusCode.OK, response.StatusCode, "GET /status should remain available as a liveness check.");
        var body = await response.Content.ReadAsStringAsync();

        // Only the liveness field may be present: no urlPrefix,
        // nonLoopbackBinding, databasePath or rootDirectory.
        using var doc = System.Text.Json.JsonDocument.Parse(body);
        var root = doc.RootElement;
        Assert.AreEqual("ok", root.GetProperty("status").GetString());
        Assert.AreEqual(1, root.EnumerateObject().Count(),
            "GET /status must return only the liveness status field.");
    }

    [TestMethod]
    public async Task Status_DoesNotDiscloseConfigurationFields()
    {
        _factory = CreateFactory();
        using var client = _factory.CreateClient();

        var body = await (await client.GetAsync("/status")).Content.ReadAsStringAsync();

        foreach (var field in new[] { "urlPrefix", "nonLoopbackBinding", "databasePath", "rootDirectory" })
        {
            Assert.IsFalse(body.Contains(field, System.StringComparison.OrdinalIgnoreCase),
                $"GET /status response must not contain configuration field '{field}'.");
        }
    }

    [TestMethod]
    public async Task Health_RemainsAvailable_AndDoesNotDiscloseConfiguration()
    {
        _factory = CreateFactory();
        using var client = _factory.CreateClient();

        var response = await client.GetAsync("/health");
        Assert.AreEqual(HttpStatusCode.OK, response.StatusCode, "GET /health should still return 200.");
        var body = await response.Content.ReadAsStringAsync();

        Assert.IsTrue(body.Contains("\"status\":\"healthy\"", System.StringComparison.Ordinal),
            "GET /health should report healthy storage.");
        Assert.IsTrue(body.Contains("\"check\""), "Response must include the check name.");
        Assert.IsTrue(body.Contains("\"message\""), "Response must include a message.");

        AssertNoConfigurationLeak(body);
    }

    [TestMethod]
    public async Task HealthReady_RemainsAvailable_AndDoesNotDiscloseConfiguration()
    {
        _factory = CreateFactory();
        using var client = _factory.CreateClient();

        var response = await client.GetAsync("/health/ready");
        Assert.AreEqual(HttpStatusCode.OK, response.StatusCode, "GET /health/ready should still return 200.");
        var body = await response.Content.ReadAsStringAsync();

        Assert.IsTrue(body.Contains("\"status\":\"ready\"", System.StringComparison.Ordinal),
            "GET /health/ready should report ready storage.");
        Assert.IsTrue(body.Contains("\"check\""), "Response must include the check name.");
        Assert.IsTrue(body.Contains("\"message\""), "Response must include a message.");

        AssertNoConfigurationLeak(body);
    }

    [TestMethod]
    public async Task Health_UnhealthyStorage_Returns503_WithoutDisclosingConfiguration()
    {
        using var factory = CreateUnhealthyFactory();
        _factory = factory;
        using var client = factory.CreateClient();

        foreach (var path in new[] { "/health", "/health/ready" })
        {
            var response = await client.GetAsync(path);
            Assert.AreEqual(HttpStatusCode.ServiceUnavailable, response.StatusCode,
                $"{path} should return 503 when storage is unhealthy.");

            // The failure path is built by ResultMapper.ToResult and must not carry
            // any configuration value or field name.
            var body = await response.Content.ReadAsStringAsync();
            AssertNoConfigurationLeak(body);
        }
    }

    private void AssertNoConfigurationLeak(string body)
    {
        // The test database path and root directory are unique per run, so a leak
        // of either value would be unambiguous.
        var sensitiveValues = new[]
        {
            _factory.Services.GetRequiredService<global::Nova.Autopilot.Storage.IStorage>().DatabasePath,
            _factory.Services.GetRequiredService<global::Nova.Autopilot.Host.HostOptions>().RootDirectory,
            _factory.Services.GetRequiredService<global::Nova.Autopilot.Host.HostOptions>().UrlPrefix ?? string.Empty,
        };

        foreach (var value in sensitiveValues)
        {
            if (!string.IsNullOrEmpty(value))
            {
                Assert.IsFalse(body.Contains(value, System.StringComparison.OrdinalIgnoreCase),
                    "Health response must not disclose a sensitive configuration value.");
            }
        }

        foreach (var field in new[] { "urlPrefix", "nonLoopbackBinding", "databasePath", "rootDirectory" })
        {
            Assert.IsFalse(body.Contains(field, System.StringComparison.OrdinalIgnoreCase),
                $"Health response must not contain configuration field '{field}'.");
        }
    }

    private WebApplicationFactory<Program> CreateUnhealthyFactory()
    {
        var root = System.IO.Path.Combine(System.IO.Path.GetTempPath(), System.Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(root);
        var dbPath = System.IO.Path.Combine(root, "autopilot.db");

        var storage = new Mock<global::Nova.Autopilot.Storage.IStorage>();
        storage.SetupGet(x => x.DatabasePath).Returns(dbPath);
        storage.Setup(x => x.MigrateAsync(It.IsAny<CancellationToken>())).Returns(Task.FromResult(Result.Success()));
        storage.Setup(x => x.IsMigratedAsync(It.IsAny<CancellationToken>())).ReturnsAsync(false);

        return new WebApplicationFactory<Program>()
            .WithWebHostBuilder(builder =>
            {
                builder.UseEnvironment("Development");
                builder.ConfigureServices(services =>
                {
                    services.AddSingleton<Nova.Platform.Diagnostics.ILogger>(new InMemoryLogger(Severity.Debug));
                    // Last registration wins: the health check sees an unmigrated database.
                    services.AddSingleton<global::Nova.Autopilot.Storage.IStorage>(storage.Object);
                    services.Configure<global::Nova.Autopilot.Host.HostOptions>(options =>
                    {
                        options.RootDirectory = root;
                        options.DatabasePath = dbPath;
                    });
                });
            });
    }

    private WebApplicationFactory<Program> CreateFactory()
    {
        return new WebApplicationFactory<Program>()
            .WithWebHostBuilder(builder =>
            {
                builder.UseEnvironment("Development");
                builder.ConfigureServices(services =>
                {
                    services.AddSingleton<Nova.Platform.Diagnostics.ILogger>(new InMemoryLogger(Severity.Debug));
                    var root = System.IO.Path.Combine(System.IO.Path.GetTempPath(), System.Guid.NewGuid().ToString("N"));
                    Directory.CreateDirectory(root);
                    services.Configure<global::Nova.Autopilot.Host.HostOptions>(options =>
                    {
                        options.RootDirectory = root;
                        options.DatabasePath = System.IO.Path.Combine(root, "autopilot.db");
                    });
                });
            });
    }
}