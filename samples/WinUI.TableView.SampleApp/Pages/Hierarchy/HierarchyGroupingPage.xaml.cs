using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;

namespace WinUI.TableView.SampleApp.Pages;

public sealed partial class HierarchyGroupingPage : Page
{
    public HierarchyGroupingPage()
    {
        Projects = ProjectItem.CreateProjects();

        InitializeComponent();
        ApplyGrouping();
    }

    public List<ProjectItem> Projects { get; }

    private void OnGroupByChanged(object sender, SelectionChangedEventArgs e)
    {
        if (tableView is null) return;

        ApplyGrouping();
    }

    private void ApplyGrouping()
    {
        tableView.GroupDescriptions.Clear();

        if (groupBy.SelectedIndex is 1 or 3)
        {
            tableView.GroupDescriptions.Add(new GroupDescription(nameof(ProjectItem.Team)));
        }

        if (groupBy.SelectedIndex is 2 or 3)
        {
            tableView.GroupDescriptions.Add(new GroupDescription(nameof(ProjectItem.Status)));
        }
    }

    private void OnSortToggled(object sender, RoutedEventArgs e)
    {
        tableView.SortDescriptions.Clear();

        if (sortByBudget.IsOn)
        {
            tableView.SortDescriptions.Add(new SortDescription(nameof(ProjectItem.Budget), SortDirection.Descending));
        }
    }

    private void OnExpandAllClicked(object sender, RoutedEventArgs e)
    {
        tableView.ExpandAll();
    }

    private void OnCollapseAllClicked(object sender, RoutedEventArgs e)
    {
        tableView.CollapseAll();
    }
}

#if WINDOWS
[WinRT.GeneratedBindableCustomProperty]
#endif
public partial class ProjectItem
{
    private static readonly string[] Teams = ["Platform", "Apps", "Data", "Design"];
    private static readonly string[] Statuses = ["Planned", "In progress", "At risk", "Done"];
    private static readonly string[] ProjectNames =
    [
        "Offline mode", "Single sign-on", "Usage analytics", "Design system 2.0", "Billing migration", "Search relevance",
        "Mobile redesign", "Audit log", "Data residency", "Onboarding checklist", "Public API v2", "Accessibility review",
    ];
    private static readonly string[] PackageNames = ["Research", "Architecture", "Implementation", "Testing", "Rollout"];
    private static readonly string[] TaskNames = ["Kick-off", "Prototype", "Review", "Hardening", "Sign-off"];

    public string Name { get; init; } = string.Empty;

    public string Team { get; init; } = string.Empty;

    public string Status { get; init; } = string.Empty;

    public string Owner { get; init; } = string.Empty;

    public decimal Budget { get; set; }

    public List<ProjectItem> Children { get; } = [];

    public static List<ProjectItem> CreateProjects()
    {
        var random = new Random(21);
        var projects = new List<ProjectItem>();

        foreach (var name in ProjectNames)
        {
            var project = new ProjectItem
            {
                Name = name,
                Team = Teams[random.Next(Teams.Length)],
                Status = Statuses[random.Next(Statuses.Length)],
                Owner = DataFaker.FullName()
            };

            foreach (var packageName in PackageNames.Take(random.Next(2, 6)))
            {
                var package = new ProjectItem { Name = packageName, Team = project.Team, Status = Statuses[random.Next(Statuses.Length)], Owner = DataFaker.FullName() };

                foreach (var taskName in TaskNames.Take(random.Next(0, 4)))
                {
                    package.Children.Add(new ProjectItem
                    {
                        Name = taskName,
                        Team = project.Team,
                        Status = Statuses[random.Next(Statuses.Length)],
                        Owner = package.Owner,
                        Budget = random.Next(2, 30) * 1000
                    });
                }

                package.Budget = package.Children.Count > 0 ? package.Children.Sum(x => x.Budget) : random.Next(5, 60) * 1000;
                project.Children.Add(package);
            }

            project.Budget = project.Children.Sum(x => x.Budget);
            projects.Add(project);
        }

        return projects;
    }
}
