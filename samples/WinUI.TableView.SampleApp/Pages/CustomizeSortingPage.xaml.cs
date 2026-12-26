using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;

namespace WinUI.TableView.SampleApp.Pages;

public sealed partial class CustomizeSortingPage : Page
{
    private const int PageSize = 50;
    private CancellationTokenSource? _request;

    public CustomizeSortingPage()
    {
        InitializeComponent();
        Reset();
    }

    private bool SortsOnServer => sortMode.SelectedIndex == 0;

    private void OnSortModeChanged(object sender, SelectionChangedEventArgs e)
    {
        if (lastSort is not null)
        {
            Reset();
        }
    }

    private void Reset()
    {
        _request?.Cancel();
        loading.Visibility = Visibility.Collapsed;
        tableView.ClearAllSorting();
        tableView.ItemsSource = PeopleServer.GetPeople(null, false, PageSize);
        lastSort.Text = "Not sorted yet.";
    }

    private async void OnSorting(object? sender, TableViewSortingEventArgs e)
    {
        if (!SortsOnServer && e.Column.Header is not "Email") return;

        e.Handled = true;

        SortDirection? direction = e.Column.SortDirection switch
        {
            null => SortDirection.Ascending,
            SortDirection.Ascending => SortDirection.Descending,
            _ => null
        };

        tableView.ClearAllSorting();
        e.Column.SortDirection = direction;

        if (SortsOnServer)
        {
            await LoadAsync(direction is null ? null : (string)e.Column.Header, direction is SortDirection.Descending);
        }
        else if (direction is { } emailDirection)
        {
            tableView.SortDescriptions.Add(new SortDescription(nameof(ExampleModel.Email), emailDirection, valueDelegate: GetDomain));
            lastSort.Text = $"Email domain, {emailDirection}";
        }
    }

    private async void OnClearSorting(object? sender, TableViewClearSortingEventArgs e)
    {
        if (!SortsOnServer) return;

        e.Handled = true;
        tableView.ClearAllSorting();
        await LoadAsync(null, false);
    }

    private async Task LoadAsync(string? sortBy, bool descending)
    {
        _request?.Cancel();
        var request = _request = new CancellationTokenSource();

        lastSort.Text = sortBy is null
            ? $"GET people?top={PageSize}"
            : $"GET people?top={PageSize}&sort={sortBy}{(descending ? "&desc" : "")}";
        loading.Visibility = Visibility.Visible;

        try
        {
            tableView.ItemsSource = await PeopleServer.GetPeopleAsync(sortBy, descending, PageSize, request.Token);
            loading.Visibility = Visibility.Collapsed;
        }
        catch (OperationCanceledException)
        {
        }
    }

    private static object? GetDomain(object? item)
    {
        var email = (item as ExampleModel)?.Email;

        return email?[(email.IndexOf('@') + 1)..];
    }

    private void OnUnloaded(object sender, RoutedEventArgs e)
    {
        _request?.Cancel();
    }
}

/// <summary>
/// Stands in for a web service that sorts 1,000 people and returns the first ones.
/// </summary>
public static class PeopleServer
{
    public static async Task<List<ExampleModel>> GetPeopleAsync(string? sortBy, bool descending, int count, CancellationToken token)
    {
        await Task.Delay(500, token);
        token.ThrowIfCancellationRequested();

        return GetPeople(sortBy, descending, count);
    }

    public static List<ExampleModel> GetPeople(string? sortBy, bool descending, int count)
    {
        Func<ExampleModel, object?> key = sortBy switch
        {
            "First Name" => person => person.FirstName,
            "Last Name" => person => person.LastName,
            "Email" => person => person.Email,
            "Dob" => person => person.Dob,
            _ => person => person.Id
        };

        var people = ExampleViewModel.ItemsList;

        return [.. (descending ? people.OrderByDescending(key) : people.OrderBy(key)).Take(count)];
    }
}
