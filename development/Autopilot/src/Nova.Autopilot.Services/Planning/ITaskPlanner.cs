using Nova.Platform.Contracts;
using System.Threading;
using System.Threading.Tasks;

namespace Nova.Autopilot.Services.Planning
{
    /// <summary>
    /// Interface for planning complex tasks into structured workflows.
    /// </summary>
    public interface ITaskPlanner
    {
        /// <summary>
        /// Plans a complex task into a structured workflow.
        /// </summary>
        /// <param name="complexTask">The high-level task description.</param>
        /// <param name="context">Additional planning context.</param>
        /// <param name="cancellationToken">Cancellation token.</param>
        /// <returns>A structured workflow plan.</returns>
        Task<WorkflowPlan> PlanAsync(string complexTask, string context, CancellationToken cancellationToken = default);

        /// <summary>
        /// Validates a workflow plan against requirements.
        /// </summary>
        /// <param name="workflowPlan">The workflow plan to validate.</param>
        /// <param name="cancellationToken">Cancellation token.</param>
        /// <returns>Validation result.</returns>
        Task<PlanValidationResult> ValidatePlanAsync(WorkflowPlan workflowPlan, CancellationToken cancellationToken = default);

        /// <summary>
        /// Converts a workflow plan into a task definition.
        /// </summary>
        /// <param name="workflowPlan">The workflow plan.</param>
        /// <param name="taskId">Optional task identifier.</param>
        /// <param name="cancellationToken">Cancellation token.</param>
        /// <returns>A task definition ready for execution.</returns>
        Task<TaskDefinition> ConvertToTaskDefinitionAsync(WorkflowPlan workflowPlan, string? taskId = null, CancellationToken cancellationToken = default);
    }

    /// <summary>
    /// Represents a structured workflow plan.
    /// </summary>
    public record WorkflowPlan
    {
        /// <summary>
        /// Unique identifier for the workflow.
        /// </summary>
        public string WorkflowId { get; init; } = string.Empty;

        /// <summary>
        /// High-level goal or objective of the workflow.
        /// </summary>
        public string Goal { get; init; } = string.Empty;

        /// <summary>
        /// List of tasks to be executed.
        /// </summary>
        public List<TaskDefinition> Tasks { get; init; } = new();

        /// <summary>
        /// Dependency graph between tasks.
        /// </summary>
        public Dictionary<string, List<string>> Dependencies { get; init; } = new();

        /// <summary>
        /// Required skills for the workflow.
        /// </summary>
        public List<SkillRequirement> RequiredSkills { get; init; } = new();

        /// <summary>
        /// Proposed provider for the workflow.
        /// </summary>
        public AgentRole ProposedProvider { get; init; } = AgentRole.Unknown;

        /// <summary>
        /// Acceptance criteria for the workflow.
        /// </summary>
        public string AcceptanceCriteria { get; init; } = string.Empty;

        /// <summary>
        /// Verification steps to ensure quality.
        /// </summary>
        public List<VerificationStep> VerificationSteps { get; init; } = new();

        /// <summary>
        /// Priority level of the workflow.
        /// </summary>
        public int Priority { get; init; } = 0;

        /// <summary>
        /// Potential risks associated with the workflow.
        /// </summary>
        public List<Risk> Risks { get; init; } = new();

        /// <summary>
        /// Approval requirements for the workflow.
        /// </summary>
        public ApprovalRequirements ApprovalRequirements { get; init; } = new();
    }

    /// <summary>
    /// Represents a task definition within a workflow.
    /// </summary>
    public record TaskDefinition
    {
        /// <summary>
        /// Task identifier.
        /// </summary>
        public string TaskId { get; init; } = string.Empty;

        /// <summary>
        /// Human-readable task description.
        /// </summary>
        public string Description { get; init; } = string.Empty;

        /// <summary>
        /// Role assigned to this task (Implementer/Reviewer).
        /// </summary>
        public AgentRole Role { get; init; } = AgentRole.Unknown;

        /// <summary>
        /// Dependencies on other tasks.
        /// </summary>
        public List<string> Dependencies { get; init; } = new();

        /// <summary>
        /// Required skills for this task.
        /// </summary>
        public List<SkillRequirement> RequiredSkills { get; init; } = new();

        /// <summary>
        /// Acceptance criteria for this task.
        /// </summary>
        public string AcceptanceCriteria { get; init; } = string.Empty;

        /// <summary>
        /// </summary>
    }

    /// <summary>
    /// Represents a skill requirement.
    /// </summary>
    public record SkillRequirement
    {
        /// <summary>
        /// Skill name.
        /// </summary>
        public string Name { get; init; } = string.Empty;

        /// <summary>
        /// Version or identifier.
        /// </summary>
        public string Version { get; init; } = string.Empty;

        /// <summary>
        /// Compatibility information.
        /// </summary>
        public string Compatibility { get; init; } = string.Empty;

        /// <summary>
        /// Safety classification.
        /// </summary>
        public string Safety { get; init; } = string.Empty;
    }

    /// <summary>
    /// Represents a verification step.
    /// </summary>
    public record VerificationStep
    {
        /// <summary>
        /// Step description.
        /// </summary>
        public string Description { get; init; } = string.Empty;

        /// <summary>
        /// Expected outcome.
        /// </summary>
        public string ExpectedOutcome { get; init; } = string.Empty;

        /// <summary>
        /// Method of verification.
        /// </summary>
        public string Method { get; init; } = string.Empty;
    }

    /// <summary>
    /// Represents a risk in the workflow.
    /// </summary>
    public record Risk
    {
        /// <summary>
        /// Risk description.
        /// </summary>
        public string Description { get; init; } = string.Empty;

        /// <summary>
        /// Potential impact.
        /// </summary>
        public string Impact { get; init; } = string.Empty;

        /// <summary>
        /// Likelihood.
        /// </summary>
        public string Likelihood { get; init; } = string.Empty;

        /// <summary>
        /// Mitigation strategy.
        /// </summary>
        public string Mitigation { get; init; } = string.Empty;
    }

    /// <summary>
    /// Represents approval requirements.
    /// </summary>
    public record ApprovalRequirements
    {
        /// <summary>
        /// Required approval level.
        /// </summary>
        public string Level { get; init; } = string.Empty;

        /// <summary>
        /// Approver roles.
        /// </summary>
        public List<string> ApproverRoles { get; init; } = new();

        /// <summary>
        /// Time limit for approval.
        /// </summary>
        public TimeSpan? TimeLimit { get; init; }

        /// <summary>
        /// Additional requirements.
        /// </summary>
        public string AdditionalRequirements { get; init; } = string.Empty;
    }

    /// <summary>
    /// Represents the result of plan validation.
    /// </summary>
    public record PlanValidationResult
    {
        /// <summary>
        /// Whether the plan is valid.
        /// </summary>
        public bool IsValid { get; init; }

        /// <summary>
        /// List of validation errors.
        /// </summary>
        public List<string> Errors { get; init; } = new();

        /// <summary>
        /// List of warnings.
        /// </summary>
        public List<string> Warnings { get; init; } = new();
    }
}