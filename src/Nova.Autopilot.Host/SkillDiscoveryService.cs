namespace Nova.Autopilot.Host;

using System.IO;
using System.Text.Json;
using Nova.Platform.Contracts;

/// <summary>
/// Discovers skills by scanning configured directories for SKILL.md files
/// and parsing their frontmatter metadata.
/// </summary>
public sealed class SkillDiscoveryService
{
    private const string SkillFrontmatterPrefix = "name:";
    private const string SkillFrontmatterSeparator = "---";
    private const int MaxSkillNameLength = 128;

    /// <summary>Directories to scan for skills (relative to the host root).</summary>
    private static readonly string[] SkillDirectories =
    {
        Path.Combine(AppContext.BaseDirectory, ".claude", "skills"),
        Path.Combine(AppContext.BaseDirectory, ".agents", "skills"),
    };

    /// <summary>
    /// Discovers all skills available in the configured directories.
    /// </summary>
    /// <returns>A discovery result containing matched skills or an error.</returns>
    public SkillDiscoveryResult Discover()
    {
        var matches = new System.Collections.Generic.List<SkillMetadata>();

        foreach (var baseDir in SkillDirectories)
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
                        matches.Add(metadata.Value);
                    }
                }
            }
            catch
            {
                // Best‑effort discovery: skip directories that cannot be read.
            }
        }

        if (matches.Count == 0)
        {
            return new SkillDiscoveryResult
            {
                Error = "No skills found in configured directories.",
                Matches = System.ReadOnlyEmpty<string>.Value,
            };
        }

        return new SkillDiscoveryResult { Matches = matches };
    }

    /// <summary>
    /// Searches for skills matching the given query keyword(s).
    /// </summary>
    /// <param name="query">Search term(s) to match against skill metadata.</param>
    /// <returns>A discovery result with matching skills.</returns>
    public SkillDiscoveryResult Search(string query)
    {
        var all = Discover();
        if (all.HasMatches == false)
            return all;

        var terms = query.Split(new[] { ' ', '+', ',' }, StringSplitOptions.RemoveEmptyEntries);
        var matches = all.Matches.Where(skill =>
            terms.All(term =>
                skill.Name.IndexOf(term, System.StringComparison.OrdinalIgnoreCase) >= 0 ||
                skill.Description.IndexOf(term, System.StringComparison.OrdinalIgnoreCase) >= 0 ||
                skill.Keywords.Any(k => k.IndexOf(term, System.StringComparison.OrdinalIgnoreCase) >= 0) ||
                skill.Compatibility.IndexOf(term, System.StringComparison.OrdinalIgnoreCase) >= 0 ||
                skill.Safety.IndexOf(term, System.StringComparison.OrdinalIgnoreCase) >= 0 ||
                skill.Maintainability.IndexOf(term, System.StringComparison.OrdinalIgnoreCase) >= 0))
            .ToList();

        return new SkillDiscoveryResult { Matches = matches };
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
            var keywords = new System.Collections.Generic.List<string>();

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
                Keywords = keywords.Count > 0 ? keywords.AsReadOnly() : System.ReadOnlyEmpty<string>.Value,
            };
        }
        catch
        {
            return null;
        }
    }
}