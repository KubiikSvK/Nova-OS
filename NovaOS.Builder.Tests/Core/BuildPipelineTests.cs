using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using NovaOS.Builder.Core;

namespace NovaOS.Builder.Tests.Core;

/// <summary>
/// Unit tests for the build pipeline infrastructure.
/// </summary>
[TestClass]
public sealed class BuildPipelineTests
{
    /// <summary>
    /// Tests that BuildStepResult.Success creates a valid success result.
    /// </summary>
    [TestMethod]
    public void BuildStepResult_Success_CreatesValidResult()
    {
        var result = BuildStepResult.Success("TestStep", "Operation completed", new Dictionary<string, object?> { { "key", "value" } });

        Assert.IsTrue(result.IsSuccess);
        Assert.AreEqual("TestStep", result.StepName);
        Assert.AreEqual("Operation completed", result.Message);
        Assert.IsNull(result.Exception);
        Assert.AreEqual("value", result.Metadata["key"]);
    }

    /// <summary>
    /// Tests that BuildStepResult.Failure creates a valid failure result.
    /// </summary>
    [TestMethod]
    public void BuildStepResult_Failure_CreatesValidResult()
    {
        var exception = new InvalidOperationException("Test error");
        var result = BuildStepResult.Failure("TestStep", "Operation failed", exception, new Dictionary<string, object?> { { "key", "value" } });

        Assert.IsFalse(result.IsSuccess);
        Assert.AreEqual("TestStep", result.StepName);
        Assert.AreEqual("Operation failed", result.Message);
        Assert.AreSame(exception, result.Exception);
        Assert.AreEqual("value", result.Metadata["key"]);
    }

    /// <summary>
    /// Tests BuildProgress.Running creates a valid running progress.
    /// </summary>
    [TestMethod]
    public void BuildProgress_Running_CreatesValidProgress()
    {
        var progress = BuildProgress.Running("Step 1", 50, 1, 2, "Processing...");

        Assert.AreEqual("Step 1", progress.CurrentStep);
        Assert.AreEqual(50, progress.PercentComplete);
        Assert.AreEqual(1, progress.StepsCompleted);
        Assert.AreEqual(2, progress.TotalSteps);
        Assert.AreEqual("Processing...", progress.Message);
        Assert.IsTrue(progress.IsRunning);
        Assert.IsFalse(progress.IsCompleted);
        Assert.IsNull(progress.IsSuccess);
    }

    /// <summary>
    /// Tests BuildProgress.Completed creates a valid completed progress.
    /// </summary>
    [TestMethod]
    public void BuildProgress_Completed_CreatesValidProgress()
    {
        var progress = BuildProgress.Completed(2, true, "All done");

        Assert.AreEqual(string.Empty, progress.CurrentStep);
        Assert.AreEqual(100, progress.PercentComplete);
        Assert.AreEqual(2, progress.StepsCompleted);
        Assert.AreEqual(2, progress.TotalSteps);
        Assert.AreEqual("All done", progress.Message);
        Assert.IsFalse(progress.IsRunning);
        Assert.IsTrue(progress.IsCompleted);
        Assert.IsTrue(progress.IsSuccess);
    }

    /// <summary>
    /// Tests BuildContext stores and retrieves shared data correctly.
    /// </summary>
    [TestMethod]
    public void BuildContext_SharedData_StoresAndRetrievesValues()
    {
        using var cts = new CancellationTokenSource();
        var context = new BuildContext(cts.Token);

        context.SetData("testKey", "testValue");
        var retrieved = context.GetData<string>("testKey");

        Assert.AreEqual("testValue", retrieved);
    }

    /// <summary>
    /// Tests BuildContext returns null for non-existent keys.
    /// </summary>
    [TestMethod]
    public void BuildContext_SharedData_ReturnsNullForMissingKey()
    {
        using var cts = new CancellationTokenSource();
        var context = new BuildContext(cts.Token);

        var retrieved = context.GetData<string>("nonExistent");

        Assert.IsNull(retrieved);
    }

    /// <summary>
    /// Tests BuildContext removes data when setting null.
    /// </summary>
    [TestMethod]
    public void BuildContext_SharedData_RemovesValueWhenSettingNull()
    {
        using var cts = new CancellationTokenSource();
        var context = new BuildContext(cts.Token);

        context.SetData("testKey", "testValue");
        context.SetData<string>("testKey", null);
        var retrieved = context.GetData<string>("testKey");

        Assert.IsNull(retrieved);
    }

    /// <summary>
    /// Tests BuildContext tracks step results correctly.
    /// </summary>
    [TestMethod]
    public void BuildContext_StepResults_TracksResults()
    {
        using var cts = new CancellationTokenSource();
        var context = new BuildContext(cts.Token);

        var result1 = BuildStepResult.Success("Step1");
        var result2 = BuildStepResult.Failure("Step2", "Error");

        context.AddStepResult(result1);
        context.AddStepResult(result2);

        Assert.AreEqual(2, context.StepResults.Count);
        Assert.AreSame(result1, context.StepResults[0]);
        Assert.AreSame(result2, context.StepResults[1]);
    }

    /// <summary>
    /// Tests BuildContext cancellation token is propagated.
    /// </summary>
    [TestMethod]
    public void BuildContext_CancellationToken_PropagatesCancellation()
    {
        using var cts = new CancellationTokenSource();
        var context = new BuildContext(cts.Token);

        Assert.IsFalse(context.IsCancellationRequested);
        Assert.IsFalse(context.CancellationToken.IsCancellationRequested);

        cts.Cancel();

        Assert.IsTrue(context.IsCancellationRequested);
        Assert.IsTrue(context.CancellationToken.IsCancellationRequested);
    }

    /// <summary>
    /// Tests PipelineValidationResult.Valid creates valid result.
    /// </summary>
    [TestMethod]
    public void PipelineValidationResult_Valid_CreatesValidResult()
    {
        var result = PipelineValidationResult.Valid(new List<string> { "Warning 1" });

        Assert.IsTrue(result.IsValid);
        Assert.AreEqual(0, result.Errors.Count);
        Assert.AreEqual(1, result.Warnings.Count);
        Assert.AreEqual("Warning 1", result.Warnings[0]);
    }

    /// <summary>
    /// Tests PipelineValidationResult.Invalid creates invalid result.
    /// </summary>
    [TestMethod]
    public void PipelineValidationResult_Invalid_CreatesInvalidResult()
    {
        var result = PipelineValidationResult.Invalid(new List<string> { "Error 1" }, new List<string> { "Warning 1" });

        Assert.IsFalse(result.IsValid);
        Assert.AreEqual(1, result.Errors.Count);
        Assert.AreEqual(1, result.Warnings.Count);
        Assert.AreEqual("Error 1", result.Errors[0]);
        Assert.AreEqual("Warning 1", result.Warnings[0]);
    }

    /// <summary>
    /// Tests BuildPipelineBase executes steps in order.
    /// </summary>
    [TestMethod]
    public async Task BuildPipelineBase_ExecuteAsync_ExecutesStepsInOrder()
    {
        var step1 = new TestBuildStep("Step1", 1);
        var step2 = new TestBuildStep("Step2", 2);
        var step3 = new TestBuildStep("Step3", 3);

        var pipeline = new TestPipeline([step1, step2, step3]);
        using var cts = new CancellationTokenSource();
        var context = new BuildContext(cts.Token);

        await pipeline.ExecuteAsync(context, null, cts.Token);

        Assert.AreEqual(3, context.StepResults.Count);
        Assert.AreEqual("Step1", context.StepResults[0].StepName);
        Assert.AreEqual("Step2", context.StepResults[1].StepName);
        Assert.AreEqual("Step3", context.StepResults[2].StepName);
    }

    /// <summary>
    /// Tests BuildPipelineBase stops on step failure.
    /// </summary>
    [TestMethod]
    public async Task BuildPipelineBase_ExecuteAsync_StopsOnFailure()
    {
        var step1 = new TestBuildStep("Step1", 1);
        var step2 = new FailingBuildStep("Step2", 2);
        var step3 = new TestBuildStep("Step3", 3);

        var pipeline = new TestPipeline([step1, step2, step3]);
        using var cts = new CancellationTokenSource();
        var context = new BuildContext(cts.Token);

        await pipeline.ExecuteAsync(context, null, cts.Token);

        Assert.AreEqual(2, context.StepResults.Count);
        Assert.IsTrue(context.StepResults[0].IsSuccess);
        Assert.IsFalse(context.StepResults[1].IsSuccess);
    }

    /// <summary>
    /// Tests BuildPipelineBase respects cancellation.
    /// </summary>
    [TestMethod]
    public async Task BuildPipelineBase_ExecuteAsync_RespectsCancellation()
    {
        var step1 = new TestBuildStep("Step1", 1);
        var step2 = new DelayedBuildStep("Step2", 2, TimeSpan.FromSeconds(2));
        var step3 = new TestBuildStep("Step3", 3);

        var pipeline = new TestPipeline([step1, step2, step3]);
        using var cts = new CancellationTokenSource();
        var context = new BuildContext(cts.Token);

        // Cancel after a short delay
        _ = Task.Run(async () =>
        {
            await Task.Delay(100);
            cts.Cancel();
        });

        await pipeline.ExecuteAsync(context, null, cts.Token);

        // Should have completed step1, maybe step2, but not step3
        Assert.IsTrue(context.StepResults.Count >= 1);
        Assert.IsTrue(context.StepResults.Count <= 2);
        Assert.IsTrue(context.IsCancellationRequested);
    }

    /// <summary>
    /// Tests BuildPipelineBase skips steps that return false from ShouldExecuteAsync.
    /// </summary>
    [TestMethod]
    public async Task BuildPipelineBase_ExecuteAsync_SkipsStepsWhenShouldExecuteReturnsFalse()
    {
        var step1 = new TestBuildStep("Step1", 1);
        var step2 = new SkippableBuildStep("Step2", 2, false);
        var step3 = new TestBuildStep("Step3", 3);

        var pipeline = new TestPipeline([step1, step2, step3]);
        using var cts = new CancellationTokenSource();
        var context = new BuildContext(cts.Token);

        await pipeline.ExecuteAsync(context, null, cts.Token);

        // Skipped steps don't add results, only executed steps do
        Assert.AreEqual(2, context.StepResults.Count);
        Assert.IsTrue(context.StepResults[0].IsSuccess);
        Assert.AreEqual("Step1", context.StepResults[0].StepName);
        Assert.IsTrue(context.StepResults[1].IsSuccess);
        Assert.AreEqual("Step3", context.StepResults[1].StepName);
    }

    /// <summary>
    /// Tests BuildPipelineBase reports progress correctly.
    /// </summary>
    [TestMethod]
    public async Task BuildPipelineBase_ExecuteAsync_ReportsProgress()
    {
        var step1 = new TestBuildStep("Step1", 1);
        var step2 = new TestBuildStep("Step2", 2);

        var pipeline = new TestPipeline([step1, step2]);
        using var cts = new CancellationTokenSource();
        var context = new BuildContext(cts.Token);

        var progressReports = new List<BuildProgress>();
        // Use a simple action instead of Progress<T> to avoid sync context issues in tests
        var progress = new Progress<BuildProgress>(p =>
        {
            lock (progressReports)
            {
                progressReports.Add(p);
            }
        });

        await pipeline.ExecuteAsync(context, progress, cts.Token);

        // Give a moment for progress to be reported
        await Task.Delay(50);

        Assert.IsTrue(progressReports.Count > 0, "Expected at least one progress report");
        // Should have at least a final completed report
        Assert.IsTrue(progressReports.Any(p => p.IsCompleted), "Expected a completed progress report");
        var finalReport = progressReports.Last(p => p.IsCompleted);
        Assert.IsTrue(finalReport.IsSuccess);
    }

    // Test step implementations
    private sealed class TestBuildStep : IBuildStep
    {
        private readonly string _name;
        private readonly int _order;

        public TestBuildStep(string name, int order)
        {
            _name = name;
            _order = order;
        }

        public string Name => _name;
        public string DisplayName => _name;
        public string Description => $"Test step {_name}";
        public int Order => _order;

        public Task<BuildStepResult> ExecuteAsync(IBuildContext context, IProgress<BuildProgress>? progress, CancellationToken cancellationToken)
        {
            return Task.FromResult(BuildStepResult.Success(_name));
        }

        public Task<bool> ShouldExecuteAsync(IBuildContext context) => Task.FromResult(true);
    }

    private sealed class FailingBuildStep : IBuildStep
    {
        private readonly string _name;
        private readonly int _order;

        public FailingBuildStep(string name, int order)
        {
            _name = name;
            _order = order;
        }

        public string Name => _name;
        public string DisplayName => _name;
        public string Description => $"Failing step {_name}";
        public int Order => _order;

        public Task<BuildStepResult> ExecuteAsync(IBuildContext context, IProgress<BuildProgress>? progress, CancellationToken cancellationToken)
        {
            return Task.FromResult(BuildStepResult.Failure(_name, "Intentional failure"));
        }

        public Task<bool> ShouldExecuteAsync(IBuildContext context) => Task.FromResult(true);
    }

    private sealed class DelayedBuildStep : IBuildStep
    {
        private readonly string _name;
        private readonly int _order;
        private readonly TimeSpan _delay;

        public DelayedBuildStep(string name, int order, TimeSpan delay)
        {
            _name = name;
            _order = order;
            _delay = delay;
        }

        public string Name => _name;
        public string DisplayName => _name;
        public string Description => $"Delayed step {_name}";
        public int Order => _order;

        public async Task<BuildStepResult> ExecuteAsync(IBuildContext context, IProgress<BuildProgress>? progress, CancellationToken cancellationToken)
        {
            try
            {
                await Task.Delay(_delay, cancellationToken);
            }
            catch (OperationCanceledException)
            {
                // Re-throw to be caught by pipeline
                throw;
            }
            return BuildStepResult.Success(_name);
        }

        public Task<bool> ShouldExecuteAsync(IBuildContext context) => Task.FromResult(true);
    }

    private sealed class SkippableBuildStep : IBuildStep
    {
        private readonly string _name;
        private readonly int _order;
        private readonly bool _shouldExecute;

        public SkippableBuildStep(string name, int order, bool shouldExecute)
        {
            _name = name;
            _order = order;
            _shouldExecute = shouldExecute;
        }

        public string Name => _name;
        public string DisplayName => _name;
        public string Description => $"Skippable step {_name}";
        public int Order => _order;

        public Task<BuildStepResult> ExecuteAsync(IBuildContext context, IProgress<BuildProgress>? progress, CancellationToken cancellationToken)
        {
            return Task.FromResult(BuildStepResult.Success(_name));
        }

        public Task<bool> ShouldExecuteAsync(IBuildContext context) => Task.FromResult(_shouldExecute);
    }

    private sealed class TestPipeline : BuildPipelineBase
    {
        public TestPipeline(IEnumerable<IBuildStep> steps)
            : base("TestPipeline", "Test Pipeline", "A test pipeline", steps)
        {
        }
    }
}