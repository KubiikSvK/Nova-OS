using System.Collections.ObjectModel;
using NovaOS.ControlCenter.Models;

namespace NovaOS.ControlCenter.Services;

public interface IProjectDataService
{
    ProjectStatus GetStatus();
    WindowsSourceInfo GetSourceInfo();
    BuildConfigInfo GetBuildConfig();
    ObservableCollection<ActivityItem> GetRecentActivity();
}

public class ProjectDataService : IProjectDataService
{
    public ProjectStatus GetStatus() => new();

    public WindowsSourceInfo GetSourceInfo() => new();

    public BuildConfigInfo GetBuildConfig() => new();

    public ObservableCollection<ActivityItem> GetRecentActivity() => new();
}
