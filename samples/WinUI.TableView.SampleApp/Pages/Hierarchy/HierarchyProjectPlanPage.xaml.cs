using CommunityToolkit.Mvvm.ComponentModel;
using Microsoft.UI.Xaml.Controls;
using System.Collections.ObjectModel;
using System.ComponentModel;

namespace WinUI.TableView.SampleApp.Pages;

public sealed partial class HierarchyProjectPlanPage : Page
{
    public HierarchyProjectPlanPage()
    {
        Plan = PlanTask.CreatePlan(People);

        foreach (var phase in Plan)
        {
            phase.PropertyChanged += OnPhaseChanged;
        }

        InitializeComponent();
        UpdateTotals();
    }

    public List<string> People { get; } = ["Amina", "Bilal", "Chen", "Dana", "Elif", "Farid"];

    public ObservableCollection<PlanTask> Plan { get; }

    private void OnBeginningEdit(object? sender, TableViewBeginningEditEventArgs e)
    {
        // A summary task only has a name, an assignee and notes of its own.
        if (e.DataItem is PlanTask { IsSummary: true } && e.Column != taskColumn && e.Column != assigneeColumn && e.Column.Header is not "Notes")
        {
            e.Cancel = true;
        }
    }

    private void OnPhaseChanged(object? sender, PropertyChangedEventArgs e)
    {
        UpdateTotals();
    }

    private void UpdateTotals()
    {
        var days = Plan.Sum(phase => phase.Days);
        var done = Plan.Sum(phase => phase.Days * phase.Progress / 100d);

        totals.Text = $"{days:N0} days of work, {(days > 0 ? done / days : 0):P0} done.";
    }
}

#if WINDOWS
[WinRT.GeneratedBindableCustomProperty]
#endif
public partial class PlanTask : ObservableObject
{
    private PlanTask? _parent;

    [ObservableProperty]
    public partial string Name { get; set; } = string.Empty;

    [ObservableProperty]
    public partial string Assignee { get; set; } = string.Empty;

    [ObservableProperty]
    public partial string Notes { get; set; } = string.Empty;

    [ObservableProperty]
    public partial DateTimeOffset Start { get; set; }

    [ObservableProperty]
    public partial double Days { get; set; }

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(ProgressText))]
    public partial double Progress { get; set; }

    public string ProgressText => $"{Progress:N0}%";

    public bool IsSummary => Children.Count > 0;

    public ObservableCollection<PlanTask> Children { get; } = [];

    public PlanTask Add(params PlanTask[] tasks)
    {
        foreach (var task in tasks)
        {
            task._parent = this;
            Children.Add(task);
        }

        Summarize();

        return this;
    }

    partial void OnDaysChanged(double value) => _parent?.Summarize();

    partial void OnProgressChanged(double value) => _parent?.Summarize();

    partial void OnStartChanged(DateTimeOffset value) => _parent?.Summarize();

    /// <summary>
    /// Works out the days, the progress and the start of a summary task from its subtasks. Setting them tells
    /// the task above it to do the same.
    /// </summary>
    private void Summarize()
    {
        if (Children.Count == 0) return;

        var days = Children.Sum(task => task.Days);

        Start = Children.Min(task => task.Start);
        Progress = days > 0 ? Math.Round(Children.Sum(task => task.Days * task.Progress) / days) : 0d;
        Days = days;
    }

    public static ObservableCollection<PlanTask> CreatePlan(List<string> people)
    {
        var random = new Random(5);
        var day = new DateTimeOffset(DateTime.Today.AddDays(-30));

        PlanTask Task(string name, double days, double progress, string notes = "")
        {
            var task = new PlanTask { Name = name, Days = days, Progress = progress, Notes = notes, Start = day, Assignee = people[random.Next(people.Count)] };
            day = day.AddDays(days);

            return task;
        }

        PlanTask Summary(string name, params PlanTask[] tasks)
        {
            return new PlanTask { Name = name, Assignee = people[random.Next(people.Count)] }.Add(tasks);
        }

        return
        [
            Summary("Discovery",
                Task("Interview customers", 5, 100, "12 interviews"),
                Task("Review support tickets", 3, 100),
                Summary("Competitive analysis",
                    Task("Feature comparison", 2, 100),
                    Task("Pricing comparison", 2, 80))),
            Summary("Design",
                Summary("Wireframes",
                    Task("Onboarding flow", 4, 100),
                    Task("Dashboard", 5, 60, "Waiting for the chart library"),
                    Task("Settings", 2, 20)),
                Task("Visual design", 8, 30),
                Task("Usability test", 3, 0)),
            Summary("Build",
                Summary("Backend",
                    Task("Data model", 4, 50),
                    Task("Sync service", 9, 10),
                    Task("Public API", 6, 0)),
                Summary("Apps",
                    Task("Windows app", 12, 5),
                    Task("Web app", 10, 0),
                    Task("Mobile apps", 14, 0))),
            Summary("Launch",
                Task("Beta program", 10, 0),
                Task("Documentation", 6, 0),
                Task("Release", 1, 0, "Go or no-go meeting the day before")),
        ];
    }
}
