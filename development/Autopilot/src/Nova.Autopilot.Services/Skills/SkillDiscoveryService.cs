using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;

namespace Nova.Autopilot.Services.Skills;

/// <summary>
/// Implementation of <see cref="ISkillDiscoveryService"/> that discovers skills
/// from configured directories containing SKILL.md files with frontmatter metadata.
/// </summary>
public class SkillDiscoveryService : ISkillDiscoveryService
{
    private const string SkillFrontmatterPrefix = "name:";
    private const string SkillFrontmatterSeparator = "---";
    private const int MaxSkillNameLength = 128;
    private readonly string[] _skillDirectories;

    /// <summary>
    /// Initializes a new instance of the <see cref="SkillDiscoveryService"/> class.
    /// </summary>
    /// <param name="skillDirectories">Directories to scan for skills. Defaults to .claude/skills and .agents/skills.</param>
    public SkillDiscoveryService(params string[]? skillDirectories)
    {
        _skillDirectories = skillDirectories ?? new[]
        {
            Path.Combine(AppContext.BaseDirectory, ".claude", "skills"),
            Path.Combine(AppContext.BaseDirectory, ".agents", "skills"),
        };
    }

    /// <inheritdoc/>
    public async Task<IEnumerable<ISkillDefinition>> DiscoverSkillsAsync(CancellationToken cancellationToken)
    {
        var matches = new List<ISkillDefinition>();

        foreach (var baseDir in _skillDirectories)
        {
            if (!Directory.Exists(baseDir))
                continue;

            try
            {
                foreach (var skillDir in Directory.GetDirectories(baseDir, "*", System.IO.SearchOption.TopDirectoryOnly))
                {
                    var skillMdPath = Path.Combine(skillDir, "SKILL.md");
                    if (!File.Exists(skillMdPath))
                        continue;

                    var metadata = ParseSkillMetadata(skillMdPath);
                    if (metadata != null)
                    {
                        var definition = new SkillDefinition(
                            id: Guid.NewGuid().ToString("N"),
                            name: metadata.Name,
                            description: metadata.Description ?? string.Empty,
                            version: metadata.Version ?? "1.0.0",
                            inputParameters: new Dictionary<string, SkillParameter>(),
                            outputParameters: new Dictionary<string, SkillParameter>(),
                            capabilities: metadata.Keywords?.Cast<string>() ?? Enumerable.Empty<string>(),
                            dependencies: Enumerable.Empty<string>(),
                            isEnabled: true,
                            lastUpdated: DateTime.UtcNow);

                        matches.Add(definition);
                    }
                }
            }
            catch (UnauthorizedAccessException)
            {
                // Best-effort discovery: skip directories that cannot be read.
            }
            catch (Exception)
            {
                // Best-effort discovery: skip directories that cannot be read.
            }
        }

        return matches;
    }

    /// <inheritdoc/>
    public async Task<IEnumerable<ISkillDefinition>> DiscoverSkillsByCapabilityAsync(
        IEnumerable<string> capabilities,
        CancellationToken cancellationToken)
    {
        var all = await DiscoverSkillsAsync(cancellationToken);
        if (capabilities == null || !capabilities.Any())
            return all;

        return all.Where(skill =>
            skill.Capabilities.Any(cap =>
                capabilities.Any(req => cap.Contains(req, StringComparison.OrdinalIgnoreCase))));
    }

    /// <inheritdoc/>
    public async Task<ISkillDefinition> LoadSkillDefinitionAsync(string sourcePath, CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(sourcePath))
            throw new ArgumentException("Source path cannot be null or empty.", nameof(sourcePath));

        var fullPath = Path.GetFullPath(sourcePath);
        if (!File.Exists(fullPath))
            throw new FileNotFoundException($"Skill metadata file not found: {sourcePath}", sourcePath);

        var metadata = ParseSkillMetadata(fullPath);
        if (metadata == null)
            throw new InvalidDataException($"Invalid skill metadata in: {sourcePath}");

        return new SkillDefinition(
            id: Guid.NewGuid().ToString("N"),
            name: metadata.Name,
            description: metadata.Description ?? string.Empty,
            version: metadata.Version ?? "1.0.0",
            inputParameters: new Dictionary<string, SkillParameter>(),
            outputParameters: new Dictionary<string, SkillParameter>(),
            capabilities: metadata.Keywords?.Cast<string>() ?? Enumerable.Empty<string>(),
            dependencies: Enumerable.Empty<string>(),
            isEnabled: true,
            lastUpdated: DateTime.UtcNow);
    }

    /// <summary>
    /// Parses SKILL.md frontmatter from a file and returns SkillMetadata.
    /// </summary>
    private static SkillMetadata? ParseSkillMetadata(string skillMdPath)
    {
        try
        {
            var content = File.ReadAllText(skillMdPath);
            var lines = content.Split('\n');
            var name = string.Empty;
            var description = string.Empty;
            var version = string.Empty;
            var compatibility = string.Empty;
            var safety = string.Empty;
            var maintainability = string.Empty;
            var keywords = new List<string>();

            bool inFrontmatter = false;
            for (int i = 0; i < lines.Length; i++)
            {
                var line = lines[i].Trim();

                if (line == SkillFrontmatterSeparator)
                {
                    inFrontmatter = !inFrontmatter;
                    continue;
                }

                if (!inFrontmatter)
                    continue;

                if (line.StartsWith(SkillFrontmatterPrefix))
                {
                    var colonIdx = line.IndexOf(':');
                    if (colonIdx > 0)
                    {
                        var key = line[..colonIdx].Trim().ToLowerInvariant();
                        var value = line[(colonIdx + 1)..].Trim();

                        switch (key)
                        {
                            case "name": name = value; break;
                            case "description": description = value; break;
                            case "version": version = value; break;
                            case "compatibility": compatibility = value; break;
                            case "safety": safety = value; break;
                            case "maintainability": maintainability = value; break;
                            case "keywords": keywords.AddRange(value.Split(',', System.StringSplitOptions.RemoveEmptyEntries)); break;
                        }
                    }
                }
            }

            // A skill must have at least a name to be valid.
            if (string.IsNullOrWhiteSpace(name))
                return null;

            if (name.Length > MaxSkillNameLength)
                return null;

            return new SkillMetadata
            {
                Name = name,
                Description = description,
                Version = version,
                Compatibility = compatibility,
                Safety = safety,
                Maintainability = maintainability,
                Keywords = keywords.Count > 0 ? keywords.AsReadOnly() : new List<string>().AsReadOnly(),
            };
        }
        catch
        {
            return null;
        }
    }
}

/// <summary>
/// Represents metadata for a skill discovered from SKILL.md frontmatter.
/// </summary>
public class SkillMetadata
{
    /// <summary>
    /// Gets or sets the name of the skill.
    /// </summary>
    public string Name { get; set; } = string.Empty;

    /// <summary>
    /// Gets or sets the description of the skill.
    /// </summary>
    public string Description { get; set; } = string.Empty;

    /// <summary>
    /// Gets or sets the version of the skill.
    /// </summary>
    public string Version { get; set; } = string.Empty;

    /// <summary>
    /// Gets or sets the compatibility information.
    /// </summary>
    public string Compatibility { get; set; } = string.Empty;

    /// <summary>
    /// Gets or sets the safety rating.
    /// </summary>
    public string Safety { get; set; } = string.Empty;

    /// <summary>
    /// Gets or sets the maintainability rating.
    /// </summary>
    public string Maintainability { get; set; } = string.Empty;

    /// <summary>
    /// Gets or sets the keywords associated with the skill.
    /// </summary>
    public IReadOnlyList<string> Keywords { get; set; } = new List<string>().AsReadOnly();
}