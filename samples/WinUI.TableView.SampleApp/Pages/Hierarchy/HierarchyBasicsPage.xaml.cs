using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Controls.Primitives;
using System.Collections.ObjectModel;

namespace WinUI.TableView.SampleApp.Pages;

public sealed partial class HierarchyBasicsPage : Page
{
    private readonly int _peopleCount;

    public HierarchyBasicsPage()
    {
        People = OrgChart.Create(out _peopleCount);

        InitializeComponent();
    }

    /// <summary>
    /// The people at the top of the company. Everyone else is in the <see cref="OrgMember.Reports"/> of someone.
    /// </summary>
    public ObservableCollection<OrgMember> People { get; }

    private void OnLoaded(object sender, RoutedEventArgs e)
    {
        UpdateRowCount();
    }

    private void OnExpandedLevelsChanged(object sender, SelectionChangedEventArgs e)
    {
        if (tableView is null || expandedLevels.SelectedItem is not ComboBoxItem { Tag: string levels }) return;

        // The number of levels that are expanded until a row is expanded or collapsed by hand.
        tableView.DefaultExpandedLevels = int.Parse(levels);
        UpdateRowCount();
    }

    private void OnIndentChanged(object sender, RangeBaseValueChangedEventArgs e)
    {
        if (tableView is null) return;

        tableView.HierarchyIndent = e.NewValue;
    }

    private void OnTreeColumnChanged(object sender, SelectionChangedEventArgs e)
    {
        if (tableView is null) return;

        tableView.HierarchyColumn = treeColumn.SelectedIndex switch
        {
            1 => titleColumn,
            2 => departmentColumn,
            _ => null
        };
    }

    private void OnSelectionUnitChanged(object sender, SelectionChangedEventArgs e)
    {
        if (tableView is null) return;

        tableView.SelectionUnit = selectionUnit.SelectedIndex switch
        {
            1 => TableViewSelectionUnit.Row,
            2 => TableViewSelectionUnit.Cell,
            _ => TableViewSelectionUnit.CellOrRow
        };
    }

    private void OnSelectionModeChanged(object sender, SelectionChangedEventArgs e)
    {
        if (tableView is null) return;

        tableView.SelectionMode = selectionMode.SelectedIndex switch
        {
            1 => ListViewSelectionMode.Multiple,
            2 => ListViewSelectionMode.Single,
            _ => ListViewSelectionMode.Extended
        };
    }

    private void OnExpandAllClicked(object sender, RoutedEventArgs e)
    {
        tableView.ExpandAll();
        UpdateRowCount();
    }

    private void OnCollapseAllClicked(object sender, RoutedEventArgs e)
    {
        tableView.CollapseAll();
        UpdateRowCount();
    }

    private void OnRowExpansionChanged(object? sender, TableViewRowExpansionChangedEventArgs e)
    {
        UpdateRowCount();
    }

    private void UpdateRowCount()
    {
        // Items holds the rows the table shows: the roots and everything below an expanded item.
        rowCount.Text = $"{tableView.Items.Count:N0} of {_peopleCount:N0} people have a row.";
    }
}

#if WINDOWS
[WinRT.GeneratedBindableCustomProperty]
#endif
public partial class OrgMember
{
    public string Name { get; set; } = string.Empty;

    public string Title { get; set; } = string.Empty;

    public string Department { get; set; } = string.Empty;

    public string Location { get; set; } = string.Empty;

    /// <summary>
    /// Everyone below this person, however deep.
    /// </summary>
    public int TeamSize { get; set; }

    public ObservableCollection<OrgMember> Reports { get; } = [];
}

/// <summary>
/// Makes up a company: a chief executive, the heads of the departments, and three more levels below them.
/// </summary>
public static class OrgChart
{
    private static readonly (string Department, string Head, string[] Teams)[] Departments =
    [
        ("Engineering", "Chief Technology Officer", ["Platform", "Apps", "Data", "Quality"]),
        ("Product", "Chief Product Officer", ["Design", "Research", "Product Management"]),
        ("Sales", "Chief Revenue Officer", ["Enterprise", "Mid-Market", "Partners"]),
        ("Marketing", "Chief Marketing Officer", ["Brand", "Growth", "Events"]),
        ("Operations", "Chief Operating Officer", ["Finance", "People", "Legal", "IT"]),
    ];

    private static readonly string[] Locations = ["Seattle", "London", "Berlin", "Lahore", "Toronto", "Tokyo", "Sydney"];

    public static ObservableCollection<OrgMember> Create(out int count)
    {
        var random = new Random(7);
        var chief = new OrgMember { Name = Name(random), Title = "Chief Executive Officer", Department = "Executive", Location = Locations[0] };

        foreach (var (department, head, teams) in Departments)
        {
            var executive = new OrgMember { Name = Name(random), Title = head, Department = department, Location = Pick(random, Locations) };
            chief.Reports.Add(executive);

            foreach (var team in teams)
            {
                var director = new OrgMember { Name = Name(random), Title = $"Director, {team}", Department = department, Location = Pick(random, Locations) };
                executive.Reports.Add(director);

                for (var m = random.Next(2, 4); m > 0; m--)
                {
                    var manager = new OrgMember { Name = Name(random), Title = $"{team} Manager", Department = department, Location = director.Location };
                    director.Reports.Add(manager);

                    for (var p = random.Next(3, 8); p > 0; p--)
                    {
                        manager.Reports.Add(new OrgMember { Name = Name(random), Title = $"{team} Specialist", Department = department, Location = manager.Location });
                    }
                }
            }
        }

        count = CountTeam(chief) + 1;

        return [chief];
    }

    private static int CountTeam(OrgMember member)
    {
        member.TeamSize = member.Reports.Sum(report => CountTeam(report) + 1);

        return member.TeamSize;
    }

    private static string Name(Random random) => $"{DataFaker.FirstName()} {DataFaker.LastName()}";

    private static T Pick<T>(Random random, T[] values) => values[random.Next(values.Length)];
}
