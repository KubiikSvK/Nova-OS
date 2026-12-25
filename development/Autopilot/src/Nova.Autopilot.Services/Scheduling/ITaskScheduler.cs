using Nova.Autopilot.Services.Orchestration;
using Nova.Autopilot.Services.Planning;
using Nova.Platform.Contracts;
using System.Threading;
using System.Threading.Tasks;

namespace Nova.Autopilot.Services.Scheduling
{
    /// <summary>
    /// Interface for scheduling and executing workflow tasks with dependency management.
    /// </summary>
    public interface ITaskScheduler
    {
        /// <summary>
        /// Schedules a workflow plan for execution.
        /// </summary>
        /// <param name="workflowPlan">The workflow plan to schedule.</param>
        /// <param name="cancellationToken">Cancellation token.</param>
        /// <returns>Scheduling result.</returns>
        Task<ScheduleResult> ScheduleAsync(WorkflowPlan workflowPlan, CancellationToken cancellationToken = default);

        /// <summary>
        /// Gets the status of a scheduled task.
        /// </summary>
        /// <param name="taskId">Task identifier.</param>
        /// <param name="cancellationToken">Cancellation token.</param>
        /// <returns>Task status.</returns>
        Task<TaskScheduleStatus> GetTaskStatusAsync(string taskId, CancellationToken cancellationToken = default);

        /// <summary>
        /// Gets all scheduled task statuses.
        /// </summary>
        /// <param name="cancellationToken">Cancellation token.</param>
        /// <returns>List of task statuses.</returns>
        Task<IReadOnlyList<TaskScheduleStatus>> GetAllTaskStatusesAsync(CancellationToken cancellationToken = default);

        /// <summary>
        /// Cancels a scheduled task.
        /// </summary>
        /// <param name="taskId">Task identifier.</param>
        /// <param name="cancellationToken">Cancellation token.</param>
        /// <returns>Cancellation result.</returns>
        Task<Result> CancelTaskAsync(string taskId, CancellationToken cancellationToken = default);

        /// <summary>
        /// Recovers non-terminal workflow state from persistent storage after a restart
        /// and resumes execution of the workflows that have unfinished tasks.
        /// </summary>
        Task RecoverFromStorageAsync(CancellationToken cancellationToken = default);
    }

    /// <summary>
    /// Result of scheduling a workflow.
    /// </summary>
    public record ScheduleResult
    {
        /// <summary>
        /// Whether scheduling was successful.
        /// </summary>
        public bool IsSuccess { get; init; }

        /// <summary>
        /// Scheduled task IDs.
        /// </summary>
        public List<string> ScheduledTaskIds { get; init; } = new();

        /// <summary>
        /// Error message if scheduling failed.
        /// </summary>
        public string? ErrorMessage { get; init; }
    }

    /// <summary>
    /// Status of a scheduled task.
    /// </summary>
    public record TaskScheduleStatus
    {
        /// <summary>
        /// Task identifier.
        /// </summary>
        public string TaskId { get; init; } = string.Empty;

        /// <summary>
        /// Current execution status.
        /// </summary>
        public Nova.Platform.Contracts.TaskStatus Status { get; init; } = Nova.Platform.Contracts.TaskStatus.Draft;

        /// <summary>
        /// Whether all dependencies are satisfied.
        /// </summary>
        public bool DependenciesSatisfied { get; init; }

        /// <summary>
        /// Execution start time.
        /// </summary>
        public DateTimeOffset? StartedUtc { get; init; }

        /// <summary>
        /// Execution completion time.
        /// </summary>
        public DateTimeOffset? CompletedUtc { get; init; }

        /// <summary>
        /// Execution outcome.
        /// </summary>
        public ExecutionOutcome Outcome { get; init; } = ExecutionOutcome.NotRun;
    }
}