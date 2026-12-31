using CommunityToolkit.Mvvm.ComponentModel;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using System.Collections.ObjectModel;

namespace WinUI.TableView.SampleApp.Pages;

public sealed partial class HierarchyChangingDataPage : Page
{
    private static readonly string[] Verbs = ["Design", "Build", "Review", "Test", "Document", "Ship", "Plan", "Measure", "Fix", "Refine"];
    private static readonly string[] Things = ["sign-in", "search", "billing", "onboarding", "reports", "settings", "export", "notifications", "sync", "dashboard"];
    private readonly DispatcherTimer _timer = new() { Interval = TimeSpan.FromSeconds(1) };
    private readonly Random _random = new(3);

    public HierarchyChangingDataPage()
    {
        for (var i = 0; i < 5; i++)
        {
            var task = CreateTask();
            Tasks.Add(task);

            for (var j = _random.Next(2, 5); j > 0; j--)
            {
                var subtask = CreateTask();
                task.Subtasks.Add(subtask);

                for (var k = _random.Next(0, 3); k > 0; k--)
                {
                    subtask.Subtasks.Add(CreateTask());
                }
            }
        }

        InitializeComponent();

        _timer.Tick += OnTimerTick;
        tableView.FilterDescriptions.Add(new FilterDescription(nameof(OutlineTask.IsDone), item => !openOnly.IsOn || item is OutlineTask { IsDone: false }));
    }

    public ObservableCollection<OutlineTask> Tasks { get; } = [];

    private OutlineTask? Selected => tableView.SelectedItem as OutlineTask;

    /// <summary>
    /// The collection a task is in: the subtasks of the task above it in the tree, or the roots.
    /// </summary>
    private ObservableCollection<OutlineTask> SiblingsOf(OutlineTask task)
    {
        return tableView.GetParentItem(task) is OutlineTask parent ? parent.Subtasks : Tasks;
    }

    private OutlineTask CreateTask()
    {
        return new OutlineTask
        {
            Title = $"{Verbs[_random.Next(Verbs.Length)]} {Things[_random.Next(Things.Length)]}",
            Owner = DataFaker.FullName(),
            Hours = _random.Next(1, 40)
        };
    }

    private void OnAddSiblingClicked(object sender, RoutedEventArgs e)
    {
        var task = CreateTask();

        if (Selected is { } selected)
        {
            var siblings = SiblingsOf(selected);
            siblings.Insert(siblings.IndexOf(selected) + 1, task);
        }
        else
        {
            Tasks.Add(task);
        }

        Select(task);
        Report($"Added \"{task.Title}\".");
    }

    private void OnAddChildClicked(object sender, RoutedEventArgs e)
    {
        if (Selected is not { } parent) return;

        var task = CreateTask();

        parent.Subtasks.Add(task);
        tableView.ExpandItem(parent);
        Select(task);
        Report($"Added \"{task.Title}\" below \"{parent.Title}\".");
    }

    private void OnDeleteClicked(object sender, RoutedEventArgs e)
    {
        if (Selected is not { } task) return;

        SiblingsOf(task).Remove(task);
        Report($"Deleted \"{task.Title}\" and what was below it.");
    }

    private void OnMoveUpClicked(object sender, RoutedEventArgs e)
    {
        Move(-1);
    }

    private void OnMoveDownClicked(object sender, RoutedEventArgs e)
    {
        Move(1);
    }

    private void Move(int offset)
    {
        if (Selected is not { } task) return;

        var siblings = SiblingsOf(task);
        var index = siblings.IndexOf(task);

        if (index + offset < 0 || index + offset >= siblings.Count) return;

        siblings.Move(index, index + offset);
        Select(task);
        Report($"Moved \"{task.Title}\" {(offset < 0 ? "up" : "down")}.");
    }

    private void OnIndentClicked(object sender, RoutedEventArgs e)
    {
        if (Selected is not { } task) return;

        var siblings = SiblingsOf(task);
        var index = siblings.IndexOf(task);

        if (index == 0) return;

        // The task above it becomes its parent.
        var parent = siblings[index - 1];

        siblings.RemoveAt(index);
        parent.Subtasks.Add(task);
        tableView.ExpandItem(parent);
        Select(task);
        Report($"\"{task.Title}\" is now below \"{parent.Title}\".");
    }

    private void OnOutdentClicked(object sender, RoutedEventArgs e)
    {
        if (Selected is not { } task || tableView.GetParentItem(task) is not OutlineTask parent) return;

        // It moves out to follow the task it was below.
        var parentSiblings = SiblingsOf(parent);

        parent.Subtasks.Remove(task);
        parentSiblings.Insert(parentSiblings.IndexOf(parent) + 1, task);
        Select(task);
        Report($"\"{task.Title}\" moved out of \"{parent.Title}\".");
    }

    private void Select(OutlineTask task)
    {
        tableView.SelectedItem = task;
        tableView.ScrollIntoView(task);
    }

    private void OnSelectionChanged(object sender, SelectionChangedEventArgs e)
    {
        UpdateButtons();
    }

    private void UpdateButtons()
    {
        var task = Selected;
        var isSorted = sortByTitle.IsOn;

        addChildButton.IsEnabled = deleteButton.IsEnabled = indentButton.IsEnabled = task is not null;
        outdentButton.IsEnabled = task is not null && tableView.GetItemLevel(task) > 0;

        // A sort decides the order, so moving a task in its collection would not show.
        moveUpButton.IsEnabled = moveDownButton.IsEnabled = task is not null && !isSorted;
    }

    private void OnSortToggled(object sender, RoutedEventArgs e)
    {
        tableView.SortDescriptions.Clear();

        if (sortByTitle.IsOn)
        {
            tableView.SortDescriptions.Add(new SortDescription(nameof(OutlineTask.Title), SortDirection.Ascending));
        }

        UpdateButtons();
    }

    private void OnFilterToggled(object sender, RoutedEventArgs e)
    {
        tableView.RefreshFilter();
        UpdateCounts();
    }

    private void OnSimulateToggled(object sender, RoutedEventArgs e)
    {
        if (simulate.IsOn)
        {
            _timer.Start();
        }
        else
        {
            _timer.Stop();
        }
    }

    private void OnTimerTick(object? sender, object e)
    {
        var all = Flatten(Tasks).ToList();
        var task = all.Count > 0 ? all[_random.Next(all.Count)] : null;

        switch (task is null ? 0 : _random.Next(4))
        {
            case 0:
                var added = CreateTask();
                (task?.Subtasks ?? Tasks).Add(added);
                Report(task is null ? $"Added \"{added.Title}\"." : $"Added \"{added.Title}\" below \"{task.Title}\".");
                break;

            case 1 when all.Count > 12 && task!.Subtasks.Count == 0:
                (all.FirstOrDefault(x => x.Subtasks.Contains(task))?.Subtasks ?? Tasks).Remove(task);
                Report($"Deleted \"{task.Title}\".");
                break;

            case 2:
                task!.IsDone = !task.IsDone;
                Report($"\"{task.Title}\" is {(task.IsDone ? "done" : "open again")}.");
                break;

            default:
                var oldTitle = task!.Title;
                task.Title = $"{Verbs[_random.Next(Verbs.Length)]} {Things[_random.Next(Things.Length)]}";
                Report($"Renamed \"{oldTitle}\" to \"{task.Title}\".");
                break;
        }
    }

    private static IEnumerable<OutlineTask> Flatten(IEnumerable<OutlineTask> tasks)
    {
        foreach (var task in tasks)
        {
            yield return task;

            foreach (var subtask in Flatten(task.Subtasks))
            {
                yield return subtask;
            }
        }
    }

    private void Report(string message)
    {
        lastChange.Text = message;
        UpdateCounts();
    }

    private void UpdateCounts()
    {
        counts.Text = $"{Flatten(Tasks).Count():N0} tasks, {tableView.Items.Count:N0} rows";
    }

    private void OnLoaded(object sender, RoutedEventArgs e)
    {
        UpdateCounts();
    }

    private void OnUnloaded(object sender, RoutedEventArgs e)
    {
        _timer.Stop();
        simulate.IsOn = false;
    }
}

#if WINDOWS
[WinRT.GeneratedBindableCustomProperty]
#endif
public partial class OutlineTask : ObservableObject
{
    [ObservableProperty]
    public partial string Title { get; set; } = string.Empty;

    [ObservableProperty]
    public partial string Owner { get; set; } = string.Empty;

    [ObservableProperty]
    public partial double Hours { get; set; }

    [ObservableProperty]
    public partial bool IsDone { get; set; }

    public ObservableCollection<OutlineTask> Subtasks { get; } = [];
}
