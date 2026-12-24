using System;
using System.Collections.Generic;
using System.IO;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using Nova.Autopilot.Host;
using Nova.Platform.Diagnostics;
using Nova.Platform.Contracts;

namespace Nova.Autopilot.Host.Tests;

/// <summary>
/// Regression tests for the Mission 3.1B logging redaction fixes.
///
/// Verifies that <see cref="Redactor"/>, <see cref="LogEvent"/>,
/// <see cref="ConsoleLogger"/> and <see cref="InMemoryLogger"/> redact
/// secret keys and embedded secret patterns so secrets never reach
/// structured log output, and that the original property dictionary is
/// never mutated by redaction.
/// </summary>
[TestClass]
public sealed class LoggingRegressionTests
{
    [TestMethod]
    public void Redact_Null_ReturnsEmptyDictionary()
    {
        var result = Redactor.Redact(null);
        Assert.IsNotNull(result);
        Assert.AreEqual(0, result.Count);
    }

    [TestMethod]
    public void Redact_Empty_ReturnsEmptyDictionary()
    {
        var result = Redactor.Redact(new Dictionary<string, string>());
        Assert.AreEqual(0, result.Count);
    }

    [TestMethod]
    public void Redact_SensitiveKeys_AreRedacted()
    {
        var properties = new Dictionary<string, string>
        {
            ["Password"] = "s3cret",
            ["api-key"] = "ak-123",
            ["Authorization"] = "Bearer eyJhbGciOiJIUzI1NiIsInR5cCI6IkpXVCJ9",
            ["ConnectionString"] = "Server=db;Password=pwd;",
            ["normal"] = "visible",
        };

        var result = Redactor.Redact(properties);

        // Key names that contain secret substrings (password, api-key, authorization)
        // are redacted via IsSecretKey.
        Assert.AreEqual("[REDACTED]", result["Password"]);
        Assert.AreEqual("[REDACTED]", result["api-key"]);
        Assert.AreEqual("[REDACTED]", result["Authorization"]);
        // Value containing a secret substring plus a '=' delimiter is redacted by RedactValue.
        Assert.AreEqual("[REDACTED]", result["ConnectionString"]);
        Assert.AreEqual("visible", result["normal"]);
    }

    [TestMethod]
    public void Redact_EmbeddedSecretPatterns_AreRedacted()
    {
        // Values containing secret-key-like patterns embedded in longer strings
        // (with = : or " delimiters) are redacted as a whole.
        var properties = new Dictionary<string, string>
        {
            ["config"] = "Database=Server=db;Password=hidden;",
            ["header"] = "Authorization: Bearer abc123",
            ["json"] = "{\"token\":\"secret\"}",
            ["safe"] = "just a regular value",
        };

        var result = Redactor.Redact(properties);

        Assert.AreEqual("[REDACTED]", result["config"]);
        Assert.AreEqual("[REDACTED]", result["header"]);
        Assert.AreEqual("[REDACTED]", result["json"]);
        Assert.AreEqual("just a regular value", result["safe"]);
    }

    [TestMethod]
    public void Redact_DoesNotMutateSourceDictionary()
    {
        var source = new Dictionary<string, string>
        {
            ["Password"] = "s3cret",
            ["normal"] = "visible",
        };
        var copy = new Dictionary<string, string>(source);

        _ = Redactor.Redact(source);

        Assert.AreEqual("s3cret", copy["Password"]);
        Assert.AreEqual("visible", copy["normal"]);
        Assert.AreEqual(2, source.Count);
    }

    [TestMethod]
    public void LogEvent_Constructor_RedactsProperties()
    {
        var properties = new Dictionary<string, string>
        {
            ["Password"] = "s3cret",
            ["normal"] = "visible",
        };
        var original = new Dictionary<string, string>(properties);

        var @event = new LogEvent(
            DateTimeOffset.UtcNow, "app", "component", Severity.Information,
            "event", "message", properties: properties);

        Assert.AreEqual("[REDACTED]", @event.Properties["Password"]);
        Assert.AreEqual("visible", @event.Properties["normal"]);
        Assert.AreEqual("s3cret", original["Password"]);
    }

    [TestMethod]
    public void LogEvent_NullProperties_ReturnsEmptyDictionary()
    {
        var @event = new LogEvent(
            DateTimeOffset.UtcNow, "app", "component", Severity.Information,
            "event", "message", properties: null);

        Assert.IsNotNull(@event.Properties);
        Assert.AreEqual(0, @event.Properties.Count);
    }

    [TestMethod]
    public void ConsoleLogger_Output_DoesNotContainSecrets()
    {
        using var writer = new StringWriter();
        var originalOut = Console.Out;
        try
        {
            Console.SetOut(writer);

            var logger = new ConsoleLogger(new LoggerOptions(Severity.Debug));
            var properties = new Dictionary<string, string>
            {
                ["Password"] = "s3cret",
                ["normal"] = "visible",
            };
            var @event = new LogEvent(
                DateTimeOffset.UtcNow, "app", "component", Severity.Information,
                "event", "message", properties: properties);

            logger.Log(@event);

            var output = writer.ToString();
            Assert.IsFalse(output.Contains("s3cret"));
            Assert.IsFalse(output.Contains("Password=s3cret"));
            Assert.IsTrue(output.Contains("[REDACTED]"));
            Assert.IsTrue(output.Contains("normal=visible"));
        }
        finally
        {
            Console.SetOut(originalOut);
        }
    }

    [TestMethod]
    public void InMemoryLogger_StoredEvents_AreRedacted()
    {
        var logger = new InMemoryLogger(Severity.Debug);
        var properties = new Dictionary<string, string>
        {
            ["token"] = "secret-token",
            ["normal"] = "visible",
        };

        var @event = new LogEvent(
            DateTimeOffset.UtcNow, "app", "component", Severity.Information,
            "event", "message", properties: properties);

        logger.Log(@event);

        var events = logger.Events;
        Assert.AreEqual(1, events.Count);
        Assert.AreEqual("[REDACTED]", events[0].Properties["token"]);
        Assert.AreEqual("visible", events[0].Properties["normal"]);

        // Source dictionary must not be mutated.
        Assert.AreEqual("secret-token", properties["token"]);
    }

    [TestMethod]
    public void InMemoryLogger_BelowMinimumSeverity_NotStored()
    {
        var logger = new InMemoryLogger(Severity.Warning);
        var @event = new LogEvent(
            DateTimeOffset.UtcNow, "app", "component", Severity.Debug,
            "event", "message");

        logger.Log(@event);

        Assert.AreEqual(0, logger.Events.Count);
    }
}
