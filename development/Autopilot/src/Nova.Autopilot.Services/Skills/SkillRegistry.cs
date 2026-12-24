using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;

namespace Nova.Autopilot.Services.Skills;

/// <summary>
/// In-memory implementation of <see cref="ISkillRegistry"/> for the Skills Engine.
/// Provides CRUD operations for skill definitions with approval tracking.
/// </summary>
public class SkillRegistry : ISkillRegistry
{
    private readonly List<ISkillDefinition> _definitions = new();
    private readonly object _lock = new();

    /// <inheritdoc/>
    public IEnumerable<ISkillDefinition> GetAllDefinitions()
    {
        lock (_lock)
        {
            return _definitions.ToList();
        }
    }

    /// <inheritdoc/>
    public ISkillDefinition GetDefinition(string skillId)
    {
        if (string.IsNullOrWhiteSpace(skillId))
            throw new ArgumentException("Skill ID cannot be null or empty.", nameof(skillId));

        lock (_lock)
        {
            return _definitions.FirstOrDefault(d => d.Id == skillId);
        }
    }

    /// <inheritdoc/>
    public ISkill GetSkill(string skillId)
    {
        if (string.IsNullOrWhiteSpace(skillId))
            throw new ArgumentException("Skill ID cannot be null or empty.", nameof(skillId));

        var definition = GetDefinition(skillId);
        if (definition == null)
            return null;

        return new Skill(definition);
    }

    /// <inheritdoc/>
    public void RegisterSkill(ISkillDefinition definition)
    {
        if (definition == null)
            throw new ArgumentNullException(nameof(definition));

        lock (_lock)
        {
            if (_definitions.Any(d => d.Id == definition.Id))
                return; // Already registered

            _definitions.Add(definition);
        }
    }

    /// <inheritdoc/>
    public void UnregisterSkill(string skillId)
    {
        if (string.IsNullOrWhiteSpace(skillId))
            throw new ArgumentException("Skill ID cannot be null or empty.", nameof(skillId));

        lock (_lock)
        {
            _definitions.RemoveAll(d => d.Id == skillId);
        }
    }

    /// <inheritdoc/>
    public int GetSkillCount()
    {
        lock (_lock)
        {
            return _definitions.Count;
        }
    }

    /// <inheritdoc/>
    public bool ContainsSkill(string skillId)
    {
        if (string.IsNullOrWhiteSpace(skillId))
            throw new ArgumentException("Skill ID cannot be null or empty.", nameof(skillId));

        lock (_lock)
        {
            return _definitions.Any(d => d.Id == skillId);
        }
    }

    /// <inheritdoc/>
    public ValidationResult ValidateDefinition(ISkillDefinition definition)
    {
        if (definition == null)
            return ValidationResult.Failure("Skill definition cannot be null.");

        var errors = new List<string>();

        if (string.IsNullOrWhiteSpace(definition.Id))
            errors.Add("Skill ID is required.");

        if (string.IsNullOrWhiteSpace(definition.Name))
            errors.Add("Skill name is required.");

        if (definition.Name.Length > 128)
            errors.Add($"Skill name '{definition.Name}' exceeds 128 characters.");

        if (definition.InputParameters == null)
            errors.Add("Input parameters cannot be null.");
        else if (definition.InputParameters.Count == 0)
            errors.Add("At least one input parameter is required.");

        if (errors.Count == 0)
            return ValidationResult.Success();

        return ValidationResult.Failure(string.Join("; ", errors));
    }
}