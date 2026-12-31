using CommunityToolkit.Mvvm.ComponentModel;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using System.Collections.ObjectModel;

namespace WinUI.TableView.SampleApp.Pages;

public sealed partial class HierarchyExpansionPage : Page
{
    private readonly List<string> _events = [];

    public HierarchyExpansionPage()
    {
        Regions = Region.CreateWorld();
        Regions[1].IsExpanded = true; // the table shows what the items say

        InitializeComponent();

        cities.ItemsSource = Regions.SelectMany(continent => continent.Children).SelectMany(country => country.Children).OrderBy(city => city.Name).ToList();
        cities.SelectedIndex = 0;
    }

    public ObservableCollection<Region> Regions { get; }

    private void OnExpandToLevelClicked(object sender, RoutedEventArgs e)
    {
        // Expands the first levels and collapses what is below them. No events are raised for it.
        tableView.ExpandToLevel((int)level.Value);
        Log($"ExpandToLevel({(int)level.Value})");
    }

    private void OnRevealClicked(object sender, RoutedEventArgs e)
    {
        if (cities.SelectedItem is not Region city) return;

        // Expands the country and the continent the city is in, so the city has a row to select.
        if (tableView.ExpandToItem(city))
        {
            tableView.SelectedItem = city;
            tableView.ScrollIntoView(city);
            Log($"ExpandToItem({city.Name})");
        }
    }

    private void OnRowExpanding(object? sender, TableViewRowExpansionChangingEventArgs e)
    {
        Log($"RowExpanding: {((Region)e.Item).Name}, level {e.Level}");
    }

    private void OnRowExpanded(object? sender, TableViewRowExpansionChangedEventArgs e)
    {
        Log($"RowExpanded: {((Region)e.Item).Name}");
    }

    private void OnRowCollapsing(object? sender, TableViewRowExpansionChangingEventArgs e)
    {
        if (e.Level == 0 && lockContinents.IsChecked is true)
        {
            e.Cancel = true;
            Log($"RowCollapsing: {((Region)e.Item).Name}, canceled");
            return;
        }

        Log($"RowCollapsing: {((Region)e.Item).Name}, level {e.Level}");
    }

    private void OnRowCollapsed(object? sender, TableViewRowExpansionChangedEventArgs e)
    {
        Log($"RowCollapsed: {((Region)e.Item).Name}");
    }

    private void Log(string message)
    {
        _events.Insert(0, message);

        if (_events.Count > 8)
        {
            _events.RemoveAt(_events.Count - 1);
        }

        log.Text = string.Join(Environment.NewLine, _events);
    }
}

#if WINDOWS
[WinRT.GeneratedBindableCustomProperty]
#endif
public partial class Region : ObservableObject
{
    private static readonly (string Continent, (string Country, (string City, double Population)[] Cities)[] Countries)[] Data =
    [
        ("Africa",
        [
            ("Egypt", [("Cairo", 21.3), ("Alexandria", 5.4), ("Giza", 4.4)]),
            ("Nigeria", [("Lagos", 15.4), ("Kano", 4.1), ("Ibadan", 3.6)]),
            ("South Africa", [("Johannesburg", 6.1), ("Cape Town", 4.8), ("Durban", 3.2)]),
        ]),
        ("Asia",
        [
            ("Japan", [("Tokyo", 37.2), ("Osaka", 19.0), ("Nagoya", 9.6)]),
            ("Pakistan", [("Karachi", 17.2), ("Lahore", 13.5), ("Faisalabad", 3.6)]),
            ("India", [("Delhi", 32.9), ("Mumbai", 21.3), ("Bengaluru", 13.6)]),
            ("Indonesia", [("Jakarta", 11.2), ("Surabaya", 3.0), ("Bandung", 2.7)]),
        ]),
        ("Europe",
        [
            ("Germany", [("Berlin", 3.6), ("Hamburg", 1.8), ("Munich", 1.5)]),
            ("France", [("Paris", 11.2), ("Lyon", 1.7), ("Marseille", 1.6)]),
            ("Spain", [("Madrid", 6.7), ("Barcelona", 5.7), ("Valencia", 0.8)]),
        ]),
        ("North America",
        [
            ("United States", [("New York", 18.9), ("Los Angeles", 12.5), ("Chicago", 8.9)]),
            ("Canada", [("Toronto", 6.4), ("Montreal", 4.3), ("Vancouver", 2.7)]),
            ("Mexico", [("Mexico City", 22.3), ("Guadalajara", 5.4), ("Monterrey", 5.1)]),
        ]),
        ("South America",
        [
            ("Brazil", [("São Paulo", 22.6), ("Rio de Janeiro", 13.7), ("Belo Horizonte", 6.2)]),
            ("Argentina", [("Buenos Aires", 15.5), ("Córdoba", 1.6), ("Rosario", 1.6)]),
        ]),
    ];

    public string Name { get; init; } = string.Empty;

    public string Kind { get; init; } = string.Empty;

    public double Population { get; set; }

    /// <summary>
    /// Whether the row of the region is expanded. The table sets it and listens to it.
    /// </summary>
    [ObservableProperty]
    public partial bool IsExpanded { get; set; }

    public ObservableCollection<Region> Children { get; } = [];

    public static ObservableCollection<Region> CreateWorld()
    {
        var world = new ObservableCollection<Region>();

        foreach (var (continentName, countries) in Data)
        {
            var continent = new Region { Name = continentName, Kind = "Continent" };
            world.Add(continent);

            foreach (var (countryName, cityList) in countries)
            {
                var country = new Region { Name = countryName, Kind = "Country" };
                continent.Children.Add(country);

                foreach (var (city, population) in cityList)
                {
                    country.Children.Add(new Region { Name = city, Kind = "City", Population = population });
                }

                country.Population = Math.Round(country.Children.Sum(x => x.Population), 1);
            }

            continent.Population = Math.Round(continent.Children.Sum(x => x.Population), 1);
        }

        return world;
    }
}
