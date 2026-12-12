using System.Collections.ObjectModel;
using NovaOS.Builder.Models;

namespace NovaOS.Builder.Services;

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

    public ObservableCollection<ActivityItem> GetRecentActivity() => new()
    {
        new ActivityItem { Description = "Project initialized: NovaOS Enterprise Edition", TimeAgo = "Just now", Icon = "" },
        new ActivityItem { Description = "Set target to Windows 11 24H2", TimeAgo = "2 minutes ago", Icon = "" },
        new ActivityItem { Description = "Performance preset 'Pure Performance' selected", TimeAgo = "1 hour ago", Icon = "" }
    };
}
