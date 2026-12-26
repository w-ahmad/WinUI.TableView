using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using System.Collections.ObjectModel;

namespace WinUI.TableView.SampleApp.Pages;

public sealed partial class ChangingDataPage : Page
{
    private readonly DispatcherTimer _timer = new() { Interval = TimeSpan.FromSeconds(1) };
    private int _nextId = 1;

    public ChangingDataPage()
    {
        for (var i = 0; i < 40; i++)
        {
            People.Add(CreatePerson());
        }

        InitializeComponent();

        _timer.Tick += OnTimerTick;
    }

    public ObservableCollection<ExampleModel> People { get; } = [];

    private ExampleModel CreatePerson()
    {
        var firstName = DataFaker.FirstName();
        var lastName = DataFaker.LastName();

        return new ExampleModel
        {
            Id = _nextId++,
            FirstName = firstName,
            LastName = lastName,
            Email = DataFaker.Email(firstName, lastName),
            Department = DataFaker.Department(),
            IsActive = DataFaker.Boolean()
        };
    }

    private void OnAddClicked(object sender, RoutedEventArgs e)
    {
        var person = CreatePerson();

        People.Add(person);
        tableView.SelectedItem = person;
        tableView.ScrollIntoView(person);
        Report($"Added {person.FullName}.");
    }

    private void OnInsertClicked(object sender, RoutedEventArgs e)
    {
        if (tableView.SelectedItem is not ExampleModel selected) return;

        var person = CreatePerson();

        People.Insert(People.IndexOf(selected), person);
        Report($"Inserted {person.FullName} above {selected.FullName}.");
    }

    private void OnMoveUpClicked(object sender, RoutedEventArgs e)
    {
        MoveSelected(-1);
    }

    private void OnMoveDownClicked(object sender, RoutedEventArgs e)
    {
        MoveSelected(1);
    }

    private void MoveSelected(int offset)
    {
        if (tableView.SelectedItem is not ExampleModel selected) return;

        var index = People.IndexOf(selected);

        if (index + offset < 0 || index + offset >= People.Count) return;

        People.Move(index, index + offset);
        tableView.SelectedItem = selected;
        Report($"Moved {selected.FullName} from {index + 1} to {index + offset + 1}.");
    }

    private void OnDeleteClicked(object sender, RoutedEventArgs e)
    {
        var selected = tableView.SelectedItems.OfType<ExampleModel>().ToList();

        foreach (var person in selected)
        {
            People.Remove(person);
        }

        Report(selected.Count == 1 ? $"Deleted {selected[0].FullName}." : $"Deleted {selected.Count} people.");
    }

    private void OnSelectionChanged(object sender, SelectionChangedEventArgs e)
    {
        UpdateButtons();
    }

    private void UpdateButtons()
    {
        var count = tableView.SelectedItems.Count;

        insertButton.IsEnabled = count == 1;
        deleteButton.IsEnabled = count > 0;

        // A sort decides the order, so moving an item in the collection would not show.
        moveUpButton.IsEnabled = moveDownButton.IsEnabled = count == 1 && !sortByLastName.IsOn;
    }

    private void OnSortToggled(object sender, RoutedEventArgs e)
    {
        tableView.SortDescriptions.Clear();

        if (sortByLastName.IsOn)
        {
            tableView.SortDescriptions.Add(new SortDescription(nameof(ExampleModel.LastName), SortDirection.Ascending));
        }

        UpdateButtons();
    }

    private void OnFilterToggled(object sender, RoutedEventArgs e)
    {
        tableView.FilterDescriptions.Clear();

        if (activeOnly.IsOn)
        {
            tableView.FilterDescriptions.Add(new FilterDescription(nameof(ExampleModel.IsActive), item => item is ExampleModel { IsActive: true }));
        }

        ShowCounts();
    }

    private void OnGroupToggled(object sender, RoutedEventArgs e)
    {
        tableView.UngroupAll();

        if (groupByDepartment.IsOn)
        {
            tableView.GroupDescriptions.Add(new GroupDescription(nameof(ExampleModel.Department)));
        }
    }

    private void OnAllowLiveShapingToggled(object sender, RoutedEventArgs e)
    {
        if (tableView is null) return;

        tableView.AllowLiveShaping = allowLiveShaping.IsOn;
        tableView.RefreshView();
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
        if (People.Count == 0) return;

        var person = People[Random.Shared.Next(People.Count)];

        switch (Random.Shared.Next(4))
        {
            case 0:
                var added = CreatePerson();
                People.Insert(Random.Shared.Next(People.Count), added);
                Report($"Added {added.FullName}.");
                break;
            case 1:
                People.Remove(person);
                Report($"Deleted {person.FullName}.");
                break;
            case 2:
                person.Department = DataFaker.Department();
                Report($"{person.FullName} moved to {person.Department}.");
                break;
            default:
                person.IsActive = !person.IsActive;
                Report($"{person.FullName} is {(person.IsActive ? "active" : "away")}.");
                break;
        }
    }

    private void Report(string change)
    {
        lastChange.Text = change;
        ShowCounts();
    }

    private void ShowCounts()
    {
        counts.Text = $"{tableView.Items.Count} of {People.Count} people shown";
    }

    private void OnLoaded(object sender, RoutedEventArgs e)
    {
        ShowCounts();
    }

    private void OnUnloaded(object sender, RoutedEventArgs e)
    {
        _timer.Stop();
    }
}
