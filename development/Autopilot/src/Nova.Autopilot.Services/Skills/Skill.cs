using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;

namespace Nova.Autopilot.Services.Skills;

/// <summary>
/// Default implementation of <see cref="ISkill"/>.
/// Executes a skill based on its definition and input parameters.
/// </summary>
public class Skill : ISkill
{
    private readonly ISkillDefinition _definition;

    /// <inheritdoc/>
    public ISkillDefinition Definition => _definition;

    /// <summary>
    /// Creates a new <see cref="Skill"/> instance.
    /// </summary>
    /// <param name="definition">The skill definition.</param>
    public Skill(ISkillDefinition definition)
    {
        _definition = definition ?? throw new ArgumentNullException(nameof(definition));
    }

    /// <inheritdoc/>
    public async Task<ExecutionResult> ExecuteAsync(SkillInput input, CancellationToken cancellationToken)
    {
        if (input == null)
            throw new ArgumentNullException(nameof(input));

        if (input.Parameters == null || !input.Parameters.Any())
            return ExecutionResult.Failure("No input parameters provided.", exitCode: 1, standardError: "No input parameters provided.");

        // Build the execution arguments from input parameters
        var args = new List<string>();

        foreach (var param in input.Parameters)
        {
            // Check if this parameter is defined in the skill definition
            if (_definition.InputParameters.TryGetValue(param.Key, out var paramDef))
            {
                var value = param.Value;
                if (value is string strValue)
                    args.Add($"{param.Key}={strValue}");
                else if (value is bool boolValue)
                    args.Add($"{param.Key}={(boolValue ? "true" : "false")}");
                else
                    args.Add($"{param.Key}={value?.ToString() ?? string.Empty}");
            }
            else
            {
                // Parameter not defined in skill definition, but still pass it
                args.Add($"{param.Key}={param.Value?.ToString() ?? string.Empty}");
            }
        }

        // Build standard output and error (in a real implementation, this would
        // execute the skill process; for now we return success with the args)
        var standardOutput = string.Join(" ", args);
        var standardError = string.Empty;

        return new ExecutionResult
        {
            Succeeded = true,
            ExitCode = 0,
            StandardOutput = standardOutput,
            StandardError = standardError,
            Evidence = _definition,
            Duration = DateTime.UtcNow - DateTime.UtcNow, // Will be set by caller
            CompletionTime = DateTime.UtcNow
        };
    }

    /// <inheritdoc/>
    public async Task<ValidationResult> ValidateInputAsync(SkillInput input, CancellationToken cancellationToken)
    {
        if (input == null)
            return ValidationResult.Failure("Input cannot be null.");

        var errors = new List<string>();

        // Check required parameters
        if (input.Parameters == null)
        {
            errors.Add("Input parameters cannot be null.");
            return ValidationResult.Failure(string.Join("; ", errors));
        }

        // Validate each defined required parameter
        foreach (var paramDef in _definition.InputParameters)
        {
            if (paramDef.Value.IsRequired)
            {
                if (!input.Parameters.ContainsKey(paramDef.Key))
                {
                    errors.Add($"Required parameter '{paramDef.Key}' is missing.");
                }
                else
                {
                    var value = input.Parameters[paramDef.Key];
                    if (value == null)
                    {
                        errors.Add($"Required parameter '{paramDef.Key}' has null value.");
                    }
                }
            }
        }

        if (errors.Count == 0)
            return ValidationResult.Success();

        return ValidationResult.Failure(string.Join("; ", errors));
    }
}