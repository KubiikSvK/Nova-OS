namespace Nova.Autopilot.Host;

using System.Text.Json;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using Nova.Autopilot.Storage;
using Nova.Platform.Contracts;
using Nova.Platform.Security;

/// <summary>
/// Minimal API endpoints for task lifecycle operations. All endpoints require
/// correlation IDs for distributed tracing and return structured <see cref="Result"/>
/// responses.
/// </summary>
public static class TasksController
{
    /// <summary>Maps task endpoints on the given route builder.</summary>
    public static IEndpointRouteBuilder MapTaskEndpoints(this IEndpointRouteBuilder endpoints)
    {
        var group = endpoints.MapGroup("/api/tasks")
            .WithTags("Tasks");

        group.MapPost("", CreateTask)
            .WithName("CreateTask")
            .Produces<TaskDto>(StatusCodes.Status201Created)
            .Produces(StatusCodes.Status400BadRequest)
            .Produces(StatusCodes.Status500InternalServerError);

        group.MapGet("/{taskId}", GetTask)
            .WithName("GetTask")
            .Produces<TaskDto>(StatusCodes.Status200OK)
            .Produces(StatusCodes.Status404NotFound)
            .Produces(StatusCodes.Status500InternalServerError);

        group.MapGet("", ListTasks)
            .WithName("ListTasks")
            .Produces<List<TaskDto>>(StatusCodes.Status200OK)
            .Produces(StatusCodes.Status500InternalServerError);

        group.MapPatch("/{taskId}/status", UpdateTaskStatus)
            .WithName("UpdateTaskStatus")
            .Produces(StatusCodes.Status204NoContent)
            .Produces(StatusCodes.Status400BadRequest)
            .Produces(StatusCodes.Status404NotFound)
            .Produces(StatusCodes.Status500InternalServerError);

        group.MapPost("/{taskId}/cancel", CancelTask)
            .WithName("CancelTask")
            .Produces(StatusCodes.Status204NoContent)
            .Produces(StatusCodes.Status404NotFound)
            .Produces(StatusCodes.Status500InternalServerError);

        group.MapPost("/execute", ExecuteSkill)
            .WithName("ExecuteSkill")
            .Produces(StatusCodes.Status200OK)
            .Produces(StatusCodes.Status400BadRequest)
            .Produces(StatusCodes.Status403Forbidden)
            .Produces(StatusCodes.Status409Conflict)
            .Produces(StatusCodes.Status500InternalServerError);

        return endpoints;
    }

    private static async Task<IResult> CreateTask(
        HttpContext context,
        TaskService taskService,
        CancellationToken cancellationToken)
    {
        var correlationId = CorrelationId.New();
        var body = await context.Request.ReadFromJsonAsync<CreateTaskRequest>(cancellationToken: cancellationToken);
        if (body is null)
        {
            return Results.Problem(
                statusCode: StatusCodes.Status400BadRequest,
                title: "Invalid request",
                detail: "Request body is required.",
                extensions: new Dictionary<string, object?> { ["errorCode"] = ErrorCodes.InvalidArgument });
        }

        var result = await taskService.CreateTaskAsync(
            correlationId,
            body.Description,
            Enum.TryParse<AgentRole>(body.Role, ignoreCase: true, out var parsedRole) ? parsedRole : AgentRole.Implementer,
            body.WorkspacePath,
            body.TargetBranch,
            cancellationToken);

        if (result.IsFailure)
        {
            return Results.Problem(
                statusCode: StatusCodes.Status400BadRequest,
                title: "Create task failed",
                detail: result.Message,
                extensions: new Dictionary<string, object?> { ["errorCode"] = result.ErrorCode });
        }

        var dto = ToDto(result.Value);
        return Results.Created($"/api/tasks/{dto.TaskId}", dto);
    }

    private static async Task<IResult> GetTask(
        string taskId,
        TaskService taskService,
        CancellationToken cancellationToken)
    {
        var result = await taskService.GetTaskAsync(taskId, cancellationToken);
        if (result.IsFailure)
        {
            var status = result.ErrorCode == ErrorCodes.NotFound
                ? StatusCodes.Status404NotFound
                : StatusCodes.Status500InternalServerError;
            return Results.Problem(
                statusCode: status,
                title: "Get task failed",
                detail: result.Message,
                extensions: new Dictionary<string, object?> { ["errorCode"] = result.ErrorCode });
        }

        return Results.Ok(ToDto(result.Value));
    }

    private static async Task<IResult> ListTasks(
        TaskService taskService,
        CancellationToken cancellationToken,
        string? status = null)
    {
        TaskStatus? filter = null;
        if (!string.IsNullOrWhiteSpace(status) &&
            Enum.TryParse<TaskStatus>(status, ignoreCase: true, out var parsed))
        {
            filter = parsed;
        }

        var tasksResult = await taskService.ListTasksAsync(filter, cancellationToken);
        if (tasksResult.IsFailure)
        {
            return Results.Problem(
                statusCode: StatusCodes.Status500InternalServerError,
                title: "List tasks failed",
                detail: tasksResult.Message);
        }
        return Results.Ok(tasksResult.Value!.Select(ToDto).ToList());
    }

    private static async Task<IResult> UpdateTaskStatus(
        string taskId,
        TaskService taskService,
        CancellationToken cancellationToken,
        UpdateTaskStatusRequest body)
    {
        if (!Enum.TryParse<TaskStatus>(body.Status, ignoreCase: true, out var status))
        {
            return Results.Problem(
                statusCode: StatusCodes.Status400BadRequest,
                title: "Invalid status",
                detail: $"Status '{body.Status}' is not a valid task status.",
                extensions: new Dictionary<string, object?> { ["errorCode"] = ErrorCodes.InvalidArgument });
        }

        var result = await taskService.UpdateTaskStatusAsync(taskId, status, cancellationToken);
        if (result.IsFailure)
        {
            var statusCode = result.ErrorCode == ErrorCodes.NotFound
                ? StatusCodes.Status404NotFound
                : StatusCodes.Status500InternalServerError;
            return Results.Problem(
                statusCode: statusCode,
                title: "Update task status failed",
                detail: result.Message,
                extensions: new Dictionary<string, object?> { ["errorCode"] = result.ErrorCode });
        }

        return Results.NoContent();
    }

    private static async Task<IResult> CancelTask(
        string taskId,
        TaskService taskService,
        CancellationToken cancellationToken)
    {
        var result = await taskService.CancelTaskAsync(taskId, cancellationToken);
        if (result.IsFailure)
        {
            var statusCode = result.ErrorCode == ErrorCodes.NotFound
                ? StatusCodes.Status404NotFound
                : StatusCodes.Status500InternalServerError;
            return Results.Problem(
                statusCode: statusCode,
                title: "Cancel task failed",
                detail: result.Message,
                extensions: new Dictionary<string, object?> { ["errorCode"] = result.ErrorCode });
        }

        return Results.NoContent();
    }

    private static async Task<IResult> ExecuteSkill(
        HttpContext context,
        TaskService taskService,
        ISkillWorkflow skillWorkflow,
        CancellationToken cancellationToken)
    {
        var correlationId = CorrelationId.New();
        ExecuteSkillRequest? body;
        try
        {
            body = await context.Request.ReadFromJsonAsync<ExecuteSkillRequest>(cancellationToken: cancellationToken);
        }
        catch (JsonException)
        {
            return Results.Problem(
                statusCode: StatusCodes.Status400BadRequest,
                title: "Invalid request",
                detail: "Request body is required.",
                extensions: new Dictionary<string, object?> { ["errorCode"] = ErrorCodes.InvalidArgument });
        }
        if (body is null)
        {
            return Results.Problem(
                statusCode: StatusCodes.Status400BadRequest,
                title: "Invalid request",
                detail: "Request body is required.",
                extensions: new Dictionary<string, object?> { ["errorCode"] = ErrorCodes.InvalidArgument });
        }

        var result = await skillWorkflow.ExecuteAsync(
            body.SkillName,
            body.Description,
            body.WorkspacePath,
            cancellationToken);

        if (result.IsFailure)
        {
            var statusCode = result.ErrorCode switch
            {
                ErrorCodes.InvalidArgument => StatusCodes.Status400BadRequest,
                ErrorCodes.PolicyDenied => StatusCodes.Status403Forbidden,
                ErrorCodes.InvalidState => StatusCodes.Status409Conflict,
                _ => StatusCodes.Status500InternalServerError,
            };
            return Results.Problem(
                statusCode: statusCode,
                title: "Skill execution failed",
                detail: result.Message,
                extensions: new Dictionary<string, object?> { ["errorCode"] = result.ErrorCode });
        }

        return Results.Ok(new { status = "completed", correlationId = correlationId.Value });
    }

    private static TaskDto ToDto(TaskRecord record) => new(
        record.TaskId,
        record.CorrelationId,
        record.Status.ToString(),
        record.Role.ToString(),
        record.Description,
        record.WorkspacePath,
        record.TargetBranch,
        record.CreatedUtc,
        record.UpdatedUtc);
}

/// <summary>Request to create a new task.</summary>
public record CreateTaskRequest(
    string Description,
    string Role,
    string WorkspacePath,
    string? TargetBranch = null);

/// <summary>Request to execute a skill workflow.</summary>
public record ExecuteSkillRequest(
    string SkillName,
    string Description,
    string WorkspacePath);

/// <summary>Request to update a task's status.</summary>
public record UpdateTaskStatusRequest(string Status);

/// <summary>Data transfer object for a task record.</summary>
public record TaskDto(
    string TaskId,
    string CorrelationId,
    string Status,
    string Role,
    string Description,
    string WorkspacePath,
    string? TargetBranch,
    DateTimeOffset CreatedUtc,
    DateTimeOffset UpdatedUtc);
