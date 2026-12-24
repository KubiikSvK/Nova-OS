using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;

namespace Nova.Autopilot.Services.Skills;

/// <summary>
/// Registry for managing skill definitions and instances.
/// </summary>
public interface ISkillRegistry
{
    /// <summary>
    /// Gets all registered skill definitions.
    /// </summary>
    IEnumerable<ISkillDefinition> GetAllDefinitions();

    /// <summary>
    /// Gets a skill definition by its unique identifier.
    /// </summary>
    ISkillDefinition GetDefinition(string skillId);

    /// <summary>
    /// Gets a skill instance by its unique identifier.
    /// </summary>
    ISkill GetSkill(string skillId);

    /// <summary>
    /// Registers a new skill definition.
    /// </summary>
    void RegisterSkill(ISkillDefinition definition);

    /// <summary>
    /// Unregisters a skill definition.
    /// </summary>
    void UnregisterSkill(string skillId);

    /// <summary>
    /// Gets the count of registered skills.
    /// </summary>
    int GetSkillCount();

    /// <summary>
    /// Checks if a skill is registered.
    /// </summary>
    bool ContainsSkill(string skillId);

    /// <summary>
    /// Validates a skill definition against system constraints.
    /// </summary>
    ValidationResult ValidateDefinition(ISkillDefinition definition);
}