using System.IO;
using System.Text.Json;
using NovaOS.Builder.Models;

namespace NovaOS.Builder.Services;

public class ProjectService : IProjectService
{
    private readonly string _projectsDir;
    private readonly string _indexFile;
    private readonly List<BuildProject> _projects = new();
    private BuildProject _current = new();

    public BuildProject Current => _current;
    public IReadOnlyList<BuildProject> Projects => _projects;

    public event EventHandler? CurrentChanged;

    public ProjectService()
    {
        var folder = Windows.Storage.ApplicationData.Current.LocalFolder.Path;
        _projectsDir = Path.Combine(folder, "Projects");
        _indexFile = Path.Combine(_projectsDir, "index.json");
        Directory.CreateDirectory(_projectsDir);
    }

    public BuildProject CreateProject(string? name = null)
    {
        var project = new BuildProject { Name = name ?? $"Project {_projects.Count + 1}" };
        _projects.Add(project);
        _current = project;
        CurrentChanged?.Invoke(this, EventArgs.Empty);
        _ = SaveCurrentAsync();
        return project;
    }

    public void SetCurrent(BuildProject project)
    {
        _current = project;
        CurrentChanged?.Invoke(this, EventArgs.Empty);
    }

    public async Task<BuildProject?> LoadProjectAsync(Guid id)
    {
        try
        {
            var path = Path.Combine(_projectsDir, $"{id}.json");
            if (!File.Exists(path)) return null;
            var json = await File.ReadAllTextAsync(path);
            var project = JsonSerializer.Deserialize<BuildProject>(json, BuildProjectJsonContext.Default.BuildProject);
            if (project is null) return null;
            SetCurrent(project);
            return project;
        }
        catch (Exception ex)
        {
            System.Diagnostics.Debug.WriteLine($"[ProjectService] Load failed: {ex}");
            return null;
        }
    }

    public async Task<bool> SaveCurrentAsync()
    {
        try
        {
            _current.ModifiedAt = DateTime.UtcNow;
            Directory.CreateDirectory(_projectsDir);
            var path = Path.Combine(_projectsDir, $"{_current.Id}.json");
            var tmp = path + ".tmp";
            var json = JsonSerializer.Serialize(_current, BuildProjectJsonContext.Default.BuildProject);
            await File.WriteAllTextAsync(tmp, json);
            if (File.Exists(path)) File.Replace(tmp, path, path + ".bak", ignoreMetadataErrors: true);
            else File.Move(tmp, path);
            if (!_projects.Contains(_current)) _projects.Add(_current);
            await SaveIndexAsync();
            return true;
        }
        catch (Exception ex)
        {
            System.Diagnostics.Debug.WriteLine($"[ProjectService] Save failed: {ex}");
            return false;
        }
    }

    public async Task DeleteProjectAsync(Guid id)
    {
        try
        {
            var path = Path.Combine(_projectsDir, $"{id}.json");
            if (File.Exists(path)) File.Delete(path);
            var project = _projects.FirstOrDefault(p => p.Id == id);
            if (project != null) _projects.Remove(project);
            if (_current.Id == id) _current = new BuildProject();
            await SaveIndexAsync();
            CurrentChanged?.Invoke(this, EventArgs.Empty);
        }
        catch (Exception ex)
        {
            System.Diagnostics.Debug.WriteLine($"[ProjectService] Delete failed: {ex}");
        }
    }

    public async Task<IReadOnlyList<BuildProject>> ListProjectsAsync()
    {
        try
        {
            if (!File.Exists(_indexFile)) return _projects;
            var json = await File.ReadAllTextAsync(_indexFile);
            var ids = JsonSerializer.Deserialize(json, BuildProjectJsonContext.Default.ListGuid);
            if (ids is null) return _projects;
            foreach (var id in ids)
            {
                if (_projects.Any(p => p.Id == id)) continue;
                var path = Path.Combine(_projectsDir, $"{id}.json");
                if (!File.Exists(path)) continue;
                var pj = await File.ReadAllTextAsync(path);
                var p = JsonSerializer.Deserialize<BuildProject>(pj, BuildProjectJsonContext.Default.BuildProject);
                if (p != null) _projects.Add(p);
            }
        }
        catch (Exception ex)
        {
            System.Diagnostics.Debug.WriteLine($"[ProjectService] List failed: {ex}");
        }
        return _projects;
    }

    private async Task SaveIndexAsync()
    {
        try
        {
            var ids = _projects.Select(p => p.Id).ToList();
            var json = JsonSerializer.Serialize(ids, BuildProjectJsonContext.Default.ListGuid);
            await File.WriteAllTextAsync(_indexFile, json);
        }
        catch (Exception ex)
        {
            System.Diagnostics.Debug.WriteLine($"[ProjectService] Index save failed: {ex}");
        }
    }
}
