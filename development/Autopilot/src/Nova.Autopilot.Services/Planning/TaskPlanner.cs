using Nova.Autopilot.Storage;
using Nova.Platform.Contracts;
using Nova.Platform.Diagnostics;
using System.Threading;
using System.Threading.Tasks;

namespace Nova.Autopilot.Services.Planning
{
    /// <summary>
    /// Implements task planning functionality for creating structured workflows.
    /// </summary>
    public sealed class TaskPlanner : ITaskPlanner
    {
        private readonly IStorage _storage;
        private readonly ILogger _logger;

        /// <summary>
        /// Creates a new task planner.
        /// </summary>
        /// <param name="storage">Storage for persisting plans.</param>
        /// <param name="logger">Logger for diagnostic output.</param>
        public TaskPlanner(IStorage storage, ILogger logger)
        {
            _storage = storage;
            _logger = logger;
        }

        /// <inheritdoc/>
        public Task<WorkflowPlan> PlanAsync(string complexTask, string context, CancellationToken cancellationToken = default)
        {
            if (string.IsNullOrWhiteSpace(complexTask))
            {
                return Task.FromResult(new WorkflowPlan
                {
                    WorkflowId = string.Empty,
                    Goal = string.Empty,
                    Tasks = new(),
                    Dependencies = new(),
                    RequiredSkills = new(),
                    VerificationSteps = new(),
                    Risks = new(),
                    ApprovalRequirements = new()
                });
            }

            var now = DateTimeOffset.UtcNow;
            var workflowId = Guid.NewGuid().ToString("N");

            // Parse the complex task and break it down into subtasks
            var tasks = DecomposeTask(complexTask, context, workflowId);

            // Build dependency graph
            var dependencies = BuildDependencyGraph(tasks);

            var plan = new WorkflowPlan
            {
                WorkflowId = workflowId,
                Goal = complexTask,
                Priority = 1,
                ProposedProvider = AgentRole.Implementer,
                AcceptanceCriteria = $"Successfully complete: {complexTask}",
                Tasks = tasks,
                Dependencies = dependencies,
                VerificationSteps = new List<VerificationStep>
                {
                    new() { Description = "Validate task completion", ExpectedOutcome = "All tasks completed successfully", Method = "Review task outputs" }
                },
                Risks = new List<Risk>
                {
                    new() { Description = "Task execution failure", Impact = "High", Likelihood = "Medium", Mitigation = "Implement retry logic" }
                },
                ApprovalRequirements = new ApprovalRequirements
                {
                    Level = "Standard",
                    ApproverRoles = new List<string> { "Implementer", "Reviewer" },
                    AdditionalRequirements = "Standard approval required"
                }
            };

            return Task.FromResult(plan);
        }

        /// <inheritdoc/>
        public Task<PlanValidationResult> ValidatePlanAsync(WorkflowPlan workflowPlan, CancellationToken cancellationToken = default)
        {
            var errors = new List<string>();
            var warnings = new List<string>();

            if (string.IsNullOrWhiteSpace(workflowPlan.Goal))
            {
                errors.Add("Workflow plan must have a goal.");
            }

            if (workflowPlan.Tasks.Count == 0)
            {
                errors.Add("Workflow plan must contain at least one task.");
            }

            foreach (var task in workflowPlan.Tasks)
            {
                if (string.IsNullOrWhiteSpace(task.Description))
                {
                    errors.Add($"Task {task.TaskId} must have a description.");
                }

                if (task.Role == AgentRole.Unknown)
                {
                    warnings.Add($"Task {task.TaskId} has no assigned role.");
                }
            }

            // Check for circular dependencies
            var taskIds = new HashSet<string>(workflowPlan.Tasks.Select(t => t.TaskId));
            foreach (var task in workflowPlan.Tasks)
            {
                foreach (var dep in task.Dependencies)
                {
                    if (!taskIds.Contains(dep))
                    {
                        errors.Add($"Task {task.TaskId} depends on unknown task {dep}.");
                    }
                }
            }

            if (HasCircularDependencies(workflowPlan.Tasks))
            {
                errors.Add("Workflow plan contains circular dependencies.");
            }

            return Task.FromResult(new PlanValidationResult
            {
                IsValid = errors.Count == 0,
                Errors = errors,
                Warnings = warnings
            });
        }

        /// <inheritdoc/>
        public Task<TaskDefinition> ConvertToTaskDefinitionAsync(WorkflowPlan workflowPlan, string? taskId = null, CancellationToken cancellationToken = default)
        {
            return Task.FromResult(new TaskDefinition
            {
                TaskId = taskId ?? Guid.NewGuid().ToString("N"),
                Description = workflowPlan.Goal,
                Role = workflowPlan.ProposedProvider,
                Dependencies = taskId != null && workflowPlan.Dependencies.TryGetValue(taskId, out var deps) ? deps : new List<string>(),
                RequiredSkills = workflowPlan.RequiredSkills,
                AcceptanceCriteria = workflowPlan.AcceptanceCriteria
            });
        }

        private List<TaskDefinition> DecomposeTask(string complexTask, string context, string workflowId)
        {
            var tasks = new List<TaskDefinition>();

            // Simple decomposition based on the task description
            // In a real implementation, this would use more sophisticated analysis
            tasks.Add(new TaskDefinition
            {
                TaskId = $"{workflowId}-implement",
                Description = $"Implement: {complexTask}",
                Role = AgentRole.Implementer,
                RequiredSkills = new(),
                AcceptanceCriteria = $"Implementation of {complexTask} complete and verified"
            });

            tasks.Add(new TaskDefinition
            {
                TaskId = $"{workflowId}-review",
                Description = $"Review implementation of: {complexTask}",
                Role = AgentRole.Reviewer,
                Dependencies = new List<string> { $"{workflowId}-implement" },
                RequiredSkills = new(),
                AcceptanceCriteria = $"Implementation review of {complexTask} complete"
            });

            return tasks;
        }

        private Dictionary<string, List<string>> BuildDependencyGraph(List<TaskDefinition> tasks)
        {
            var graph = new Dictionary<string, List<string>>();
            foreach (var task in tasks)
            {
                if (task.Dependencies.Count > 0)
                {
                    graph[task.TaskId] = task.Dependencies;
                }
            }
            return graph;
        }

        private bool HasCircularDependencies(List<TaskDefinition> tasks)
        {
            var visited = new HashSet<string>();
            var recursionStack = new HashSet<string>();

            foreach (var task in tasks)
            {
                if (!visited.Contains(task.TaskId))
                {
                    if (HasCyclicDependency(task.TaskId, tasks, visited, recursionStack))
                    {
                        return true;
                    }
                }
            }
            return false;
        }

        private bool HasCyclicDependency(string taskId, List<TaskDefinition> tasks, HashSet<string> visited, HashSet<string> recursionStack)
        {
            visited.Add(taskId);
            recursionStack.Add(taskId);

            var task = tasks.FirstOrDefault(t => t.TaskId == taskId);
            if (task != null)
            {
                foreach (var dep in task.Dependencies)
                {
                    if (!visited.Contains(dep))
                    {
                        if (HasCyclicDependency(dep, tasks, visited, recursionStack))
                        {
                            return true;
                        }
                    }
                    else if (recursionStack.Contains(dep))
                    {
                        return true;
                    }
                }
            }

            recursionStack.Remove(taskId);
            return false;
        }
    }
}