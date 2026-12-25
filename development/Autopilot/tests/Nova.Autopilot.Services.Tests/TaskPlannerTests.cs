using Microsoft.VisualStudio.TestTools.UnitTesting;
using Nova.Autopilot.Services.Planning;
using Nova.Autopilot.Storage;
using Nova.Platform.Contracts;
using Nova.Platform.Diagnostics;
using TaskScheduler = Nova.Autopilot.Services.Scheduling.TaskScheduler;

namespace Nova.Autopilot.Services.Tests;

[TestClass]
public sealed class TaskPlannerTests : IDisposable
{
    private SqliteStorage _storage = null!;
    private TaskPlanner _planner = null!;
    private string _databasePath = string.Empty;

    [TestInitialize]
    public async Task InitializeAsync()
    {
        _databasePath = Path.Combine(Path.GetTempPath(), "nova-autopilot-planner-tests", Guid.NewGuid().ToString("N") + ".db");
        Directory.CreateDirectory(Path.GetDirectoryName(_databasePath)!);
        _storage = new SqliteStorage(_databasePath);
        await _storage.MigrateAsync();
        _planner = new TaskPlanner(_storage, new InMemoryLogger());
    }

    [TestMethod]
    public async Task PlanAsync_WithWhitespaceInput_ReturnsEmptyPlan()
    {
        var plan = await _planner.PlanAsync("   ", string.Empty);

        Assert.AreEqual(string.Empty, plan.WorkflowId);
        Assert.AreEqual(string.Empty, plan.Goal);
        Assert.AreEqual(0, plan.Tasks.Count);
        Assert.AreEqual(0, plan.Dependencies.Count);
    }

    [TestMethod]
    public async Task PlanAsync_WithInput_ProducesDecomposedImplementationAndReviewWorkflow()
    {
        var plan = await _planner.PlanAsync("Build the CI pipeline", string.Empty);

        Assert.AreEqual("Build the CI pipeline", plan.Goal);
        Assert.AreEqual(2, plan.Tasks.Count);
        Assert.AreEqual("Implementer", plan.Tasks[0].Role.ToString());
        Assert.AreEqual("Reviewer", plan.Tasks[1].Role.ToString());

        Assert.AreEqual(0, plan.Tasks[0].Dependencies.Count);
        Assert.AreEqual(1, plan.Tasks[1].Dependencies.Count);
        Assert.AreEqual(plan.Tasks[0].TaskId, plan.Tasks[1].Dependencies[0]);
        Assert.IsTrue(plan.Dependencies.ContainsKey(plan.Tasks[1].TaskId));
        Assert.AreEqual(plan.Tasks[0].TaskId, plan.Dependencies[plan.Tasks[1].TaskId][0]);

        Assert.IsTrue(plan.AcceptanceCriteria.Contains("Build the CI pipeline"));
        Assert.AreEqual(1, plan.VerificationSteps.Count);
        Assert.AreEqual(1, plan.Risks.Count);
        Assert.AreEqual("Standard", plan.ApprovalRequirements.Level);

        var validation = await _planner.ValidatePlanAsync(plan);
        Assert.IsTrue(validation.IsValid, string.Join("; ", validation.Errors));
        Assert.AreEqual(0, validation.Warnings.Count);
    }

    [TestMethod]
    public async Task ValidatePlanAsync_WithEmptyGoal_ReportsError()
    {
        var plan = new WorkflowPlan
        {
            WorkflowId = Guid.NewGuid().ToString("N"),
            Goal = string.Empty,
            Tasks = new List<TaskDefinition>
            {
                new() { TaskId = "t1", Description = "Do something", Role = AgentRole.Implementer }
            },
            Dependencies = new()
        };

        var result = await _planner.ValidatePlanAsync(plan);

        Assert.IsFalse(result.IsValid);
        CollectionAssert.Contains(result.Errors, "Workflow plan must have a goal.");
    }

    [TestMethod]
    public async Task ValidatePlanAsync_WithNoTasks_ReportsError()
    {
        var plan = new WorkflowPlan
        {
            WorkflowId = Guid.NewGuid().ToString("N"),
            Goal = "Goal",
            Tasks = new List<TaskDefinition>(),
            Dependencies = new()
        };

        var result = await _planner.ValidatePlanAsync(plan);

        Assert.IsFalse(result.IsValid);
        CollectionAssert.Contains(result.Errors, "Workflow plan must contain at least one task.");
    }

    [TestMethod]
    public async Task ValidatePlanAsync_WithUnknownDependency_ReportsError()
    {
        var plan = new WorkflowPlan
        {
            WorkflowId = Guid.NewGuid().ToString("N"),
            Goal = "Goal",
            Tasks = new List<TaskDefinition>
            {
                new() { TaskId = "t1", Description = "First", Role = AgentRole.Implementer },
                new()
                {
                    TaskId = "t2",
                    Description = "Second",
                    Role = AgentRole.Reviewer,
                    Dependencies = new List<string> { "missing-task" }
                }
            },
            Dependencies = new()
        };

        var result = await _planner.ValidatePlanAsync(plan);

        Assert.IsFalse(result.IsValid);
        CollectionAssert.Contains(result.Errors, "Task t2 depends on unknown task missing-task.");
    }

    [TestMethod]
    public async Task ValidatePlanAsync_WithCircularDependency_ReportsError()
    {
        var plan = new WorkflowPlan
        {
            WorkflowId = Guid.NewGuid().ToString("N"),
            Goal = "Goal",
            Tasks = new List<TaskDefinition>
            {
                new()
                {
                    TaskId = "t1",
                    Description = "First",
                    Role = AgentRole.Implementer,
                    Dependencies = new List<string> { "t2" }
                },
                new()
                {
                    TaskId = "t2",
                    Description = "Second",
                    Role = AgentRole.Reviewer,
                    Dependencies = new List<string> { "t1" }
                }
            },
            Dependencies = new()
        };

        var result = await _planner.ValidatePlanAsync(plan);

        Assert.IsFalse(result.IsValid);
        CollectionAssert.Contains(result.Errors, "Workflow plan contains circular dependencies.");
    }

    [TestMethod]
    public async Task ValidatePlanAsync_WithLongerCycleBehindDiamond_ReportsError()
    {
        var plan = new WorkflowPlan
        {
            WorkflowId = Guid.NewGuid().ToString("N"),
            Goal = "Goal",
            Tasks = new List<TaskDefinition>
            {
                new() { TaskId = "t1", Description = "Root", Role = AgentRole.Implementer, Dependencies = new() { "t2" } },
                new() { TaskId = "t2", Description = "A", Role = AgentRole.Implementer, Dependencies = new() { "t3" } },
                new() { TaskId = "t3", Description = "B", Role = AgentRole.Reviewer, Dependencies = new() { "t1" } },
                new() { TaskId = "t4", Description = "Side", Role = AgentRole.Implementer, Dependencies = new() { "t2" } }
            },
            Dependencies = new()
        };

        var result = await _planner.ValidatePlanAsync(plan);

        Assert.IsFalse(result.IsValid);
        CollectionAssert.Contains(result.Errors, "Workflow plan contains circular dependencies.");
    }

    [TestMethod]
    public async Task ValidatePlanAsync_WithTaskWithoutRole_ProducesWarning()
    {
        var plan = new WorkflowPlan
        {
            WorkflowId = Guid.NewGuid().ToString("N"),
            Goal = "Goal",
            Tasks = new List<TaskDefinition>
            {
                new() { TaskId = "t1", Description = "Do something", Role = AgentRole.Unknown }
            },
            Dependencies = new()
        };

        var result = await _planner.ValidatePlanAsync(plan);

        Assert.IsTrue(result.IsValid);
        CollectionAssert.Contains(result.Warnings, "Task t1 has no assigned role.");
    }

    [TestMethod]
    public async Task ConvertToTaskDefinitionAsync_CopiesGoalProviderAndDependencies()
    {
        var plan = new WorkflowPlan
        {
            WorkflowId = Guid.NewGuid().ToString("N"),
            Goal = "Build the thing",
            Priority = 3,
            ProposedProvider = AgentRole.Reviewer,
            AcceptanceCriteria = "Everything works",
            Tasks = new List<TaskDefinition> { new() { TaskId = "t1", Description = "Do it", Role = AgentRole.Implementer } },
            Dependencies = new() { ["t1"] = new List<string> { "root" } },
            RequiredSkills = new List<SkillRequirement>
            {
                new() { Name = "git", Version = "1.0", Compatibility = "all", Safety = "safe" }
            }
        };

        var definition = await _planner.ConvertToTaskDefinitionAsync(plan, "t1");

        Assert.AreEqual("Build the thing", definition.Description);
        Assert.AreEqual(AgentRole.Reviewer, definition.Role);
        CollectionAssert.AreEqual(new[] { "root" }, definition.Dependencies);
        Assert.AreEqual("Everything works", definition.AcceptanceCriteria);
        Assert.AreEqual(1, definition.RequiredSkills.Count);
        Assert.AreEqual("git", definition.RequiredSkills[0].Name);

        var withoutId = await _planner.ConvertToTaskDefinitionAsync(plan);
        Assert.AreNotEqual("t1", withoutId.TaskId);
        Assert.AreEqual(0, withoutId.Dependencies.Count);
        Assert.IsTrue(withoutId.TaskId.Length == 32);
    }

    public void Dispose()
    {
        _storage.DisposeAsync().AsTask().GetAwaiter().GetResult();
        try
        {
            File.Delete(_databasePath);
        }
        catch (IOException)
        {
        }
    }
}