using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;

namespace WinUI.TableView.SampleApp.Pages;

public sealed partial class ExternalFilteringPage : Page
{
    private const string AllDepartments = "All departments";
    private readonly DispatcherTimer _searchDelay = new() { Interval = TimeSpan.FromMilliseconds(200) };

    public ExternalFilteringPage()
    {
        InitializeComponent();

        departmentFilter.ItemsSource = new List<string>
        ([
            AllDepartments,
            .. ExampleViewModel.ItemsList.Select(person => person.Department).OfType<string>().Distinct().Order()
        ]);
        departmentFilter.SelectedIndex = 0;

        _searchDelay.Tick += OnSearchDelayTick;
        tableView.FilterDescriptions.Add(new FilterDescription(string.Empty, Matches));
    }

    private bool Matches(object? item)
    {
        return item is ExampleModel person
            && (activeFilter.IsChecked is not true || person.IsActive)
            && (departmentFilter.SelectedIndex <= 0 || person.Department == (string)departmentFilter.SelectedItem)
            && (Contains(person.FullName) || Contains(person.Email) || Contains(person.Address));

        bool Contains(string? value) => value?.Contains(searchBox.Text, StringComparison.OrdinalIgnoreCase) is true;
    }

    private void ApplyFilter()
    {
        tableView.RefreshFilter();
        ShowCount();
    }

    private void ShowCount()
    {
        resultCount.Text = $"{tableView.Items.Count:N0} of {ExampleViewModel.ItemsList.Count:N0} people";
    }

    private void OnDataContextChanged(FrameworkElement sender, DataContextChangedEventArgs args)
    {
        // Once the table has the new items.
        DispatcherQueue.TryEnqueue(ShowCount);
    }

    private void OnSearchTextChanged(AutoSuggestBox sender, AutoSuggestBoxTextChangedEventArgs args)
    {
        // Filter once the typing pauses, not on every key.
        _searchDelay.Stop();
        _searchDelay.Start();
    }

    private void OnSearchDelayTick(object? sender, object e)
    {
        _searchDelay.Stop();
        ApplyFilter();
    }

    private void OnFilterChanged(object sender, SelectionChangedEventArgs e)
    {
        if (tableView is not null)
        {
            ApplyFilter();
        }
    }

    private void OnFilterClicked(object sender, RoutedEventArgs e)
    {
        ApplyFilter();
    }

    private void OnClearClicked(object sender, RoutedEventArgs e)
    {
        searchBox.Text = string.Empty;
        activeFilter.IsChecked = false;
        departmentFilter.SelectedIndex = 0;
        ApplyFilter();
    }

    private void OnUnloaded(object sender, RoutedEventArgs e)
    {
        _searchDelay.Stop();
    }
}
