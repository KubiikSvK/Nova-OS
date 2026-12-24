using System;
using System.Collections.Generic;
using System.IO;
using System.Threading.Tasks;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using Nova.Autopilot.Host;
using Nova.Autopilot.Storage;
using Nova.Platform.Contracts;
using Nova.Platform.Diagnostics;

namespace Nova.Autopilot.Host.Tests
{
    /// <summary>
    /// Regression guards for secret redaction in structured logging
    /// (Security finding: redaction was bypassed at several logging paths;
    /// fixes applied in LogEvent constructor, InMemoryLogger and ConsoleLogger).
    /// </summary>
    [TestClass]
    public sealed class RedactionTests : IDisposable
    {
        private const string TestComponent = "RedactionTests";
        private const string TestApplication = "Nova.Autopilot.Host";

        private readonly string _dbPath;
        private readonly SqliteStorage _storage;
        private readonly InMemoryLogger _logger;
        private readonly string _tempDir;

        public RedactionTests()
        {
            _dbPath = Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString("N") + ".db");
            _storage = new SqliteStorage(_dbPath);
            var migrateResult = _storage.MigrateAsync().GetAwaiter().GetResult();
            Assert.IsTrue(migrateResult.IsSuccess, migrateResult.Message);

            _logger = new InMemoryLogger(Severity.Debug);
            _tempDir = Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(_tempDir);
        }

        public void Dispose()
        {
            _storage.DisposeAsync().AsTask().GetAwaiter().GetResult();
            try { File.Delete(_dbPath); } catch { /* best effort */ }
            try { Directory.Delete(_tempDir, true); } catch { /* best effort */ }
        }

        [TestMethod]
        public async Task LogEvent_Constructor_RedactsProvidedProperties()
        {
            // LogEvent must redact provided (non-null) properties, not only null ones.
            var secretProps = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase)
            {
                ["apiKey"] = "sk-1234567890abcdef"
            };

            var logEvent = new LogEvent(
                DateTimeOffset.UtcNow,
                TestApplication,
                TestComponent,
                Severity.Information,
                "ConstructorTest",
                "Test message",
                properties: secretProps);

            Assert.AreEqual("[REDACTED]", logEvent.Properties["apiKey"],
                "LogEvent constructor should redact 'apiKey' even when provided non-null");
        }

        [TestMethod]
        public async Task LogEvent_Constructor_NullProperties_GetsRedactedEmptyDict()
        {
            var logEvent = new LogEvent(
                DateTimeOffset.UtcNow,
                TestApplication,
                TestComponent,
                Severity.Information,
                "NullPropsTest",
                "Test message",
                properties: null);

            Assert.IsNotNull(logEvent.Properties);
            Assert.AreEqual(0, logEvent.Properties.Count,
                "LogEvent constructor with null properties should produce empty dictionary");
        }

        [TestMethod]
        public async Task InMemoryLogger_StoresRedactedEvents()
        {
            var secretProps = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase)
            {
                ["connectionString"] = "Server=myServer;Database=myDb;User Id=myUser;Password=myPass;"
            };

            var logEvent = new LogEvent(
                DateTimeOffset.UtcNow,
                TestApplication,
                TestComponent,
                Severity.Information,
                "InMemoryTest",
                "Test message",
                properties: secretProps);

            _logger.Log(logEvent);

            var storedEvents = _logger.Events;
            Assert.AreEqual(1, storedEvents.Count);
            var storedProps = storedEvents[0].Properties;

            Assert.IsTrue(storedProps["connectionString"].Contains("[REDACTED]"),
                $"InMemoryLogger should redact connection string, got: {storedProps["connectionString"]}");
        }

        [TestMethod]
        public async Task InMemoryLogger_BenignProperties_Preserved()
        {
            var benignProps = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase)
            {
                ["userId"] = "u-12345",
                ["requestId"] = "req-67890"
            };

            var logEvent = new LogEvent(
                DateTimeOffset.UtcNow,
                TestApplication,
                TestComponent,
                Severity.Information,
                "BenignTest",
                "Test message",
                properties: benignProps);

            _logger.Log(logEvent);

            var storedProps = _logger.Events[0].Properties;
            Assert.AreEqual("u-12345", storedProps["userId"],
                "InMemoryLogger should preserve 'userId' unchanged");
            Assert.AreEqual("req-67890", storedProps["requestId"],
                "InMemoryLogger should preserve 'requestId' unchanged");
        }

        [TestMethod]
        public async Task ConsoleLogger_DoesNotEmitPlaintextSecrets()
        {
            // ConsoleLogger must redact before printing; plaintext secrets must
            // not appear on stdout even when a caller logs an event with secrets.
            var secretProps = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase)
            {
                ["password"] = "secret123",
                ["token"] = "abc-def-ghi",
                ["normalKey"] = "benign-value"
            };

            var logEvent = new LogEvent(
                DateTimeOffset.UtcNow,
                TestApplication,
                TestComponent,
                Severity.Information,
                "ConsoleTest",
                "Test message",
                properties: secretProps);

            var originalOut = Console.Out;
            var writer = new StringWriter();
            try
            {
                Console.SetOut(writer);
                var consoleLogger = new ConsoleLogger();
                consoleLogger.Log(logEvent);
            }
            finally
            {
                Console.SetOut(originalOut);
            }

            var output = writer.ToString();
            Assert.IsFalse(output.Contains("secret123"),
                "ConsoleLogger must not print raw password values");
            Assert.IsFalse(output.Contains("abc-def-ghi"),
                "ConsoleLogger must not print raw token values");
            Assert.IsTrue(output.Contains("[REDACTED]"),
                "ConsoleLogger should print [REDACTED] for secret keys");
            Assert.IsTrue(output.Contains("benign-value"),
                "ConsoleLogger should preserve non-secret property values");
        }
    }
}