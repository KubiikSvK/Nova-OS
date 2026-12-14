using NovaOS.ControlCenter.Models;

namespace NovaOS.ControlCenter.Services;

public interface IProjectService
{
    BuildProject Current { get; }
    IReadOnlyList<BuildProject> Projects { get; }
    BuildProject CreateProject(string? name = null);
    Task<BuildProject?> LoadProjectAsync(Guid id);
    Task<bool> SaveCurrentAsync();
    Task DeleteProjectAsync(Guid id);
    Task<IReadOnlyList<BuildProject>> ListProjectsAsync();
    void SetCurrent(BuildProject project);
    event EventHandler? CurrentChanged;
}
