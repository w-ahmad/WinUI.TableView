using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Media;
using System.Diagnostics;

namespace WinUI.TableView.SampleApp.Pages;

public sealed partial class HierarchyLargeTreePage : Page
{
    // The number of children at each level, from the roots down.
    private static readonly int[][] Shapes =
    [
        [1_000, 10, 10],
        [10_000, 10, 10],
        [100, 100, 100],
        [10, 10, 10, 10, 10, 10],
    ];

    public HierarchyLargeTreePage()
    {
        InitializeComponent();

        // Functions instead of ChildrenPath: nothing is read by reflection, which also suits a Native AOT app.
        tableView.ChildrenSelector = item => ((BigTreeNode)item).GetChildren();
        tableView.HasChildrenSelector = item => ((BigTreeNode)item).HasChildren;

        shapes.ItemsSource = Shapes.Select(shape => $"{string.Join(" × ", shape.Select(x => x.ToString("N0")))}  ({CountItems(shape):N0} items)").ToList();
        shapes.SelectedIndex = 0;
    }

    private static long CountItems(int[] shape)
    {
        long total = 0, level = 1;

        foreach (var width in shape)
        {
            level *= width;
            total += level;
        }

        return total;
    }

    private void OnShapeChanged(object sender, SelectionChangedEventArgs e)
    {
        if (shapes.SelectedIndex < 0) return;

        var shape = Shapes[shapes.SelectedIndex];
        var stopwatch = Stopwatch.StartNew();

        BigTreeNode.Created = 0;
        tableView.SortDescriptions.Clear();
        tableView.ItemsSource = BigTreeNode.CreateRoots(shape);

        stopwatch.Stop();
        itemCountRun.Text = CountItems(shape).ToString("N0");
        Report($"bound {shape[0]:N0} roots in {stopwatch.ElapsedMilliseconds} ms");
    }

    private void OnExpandAllClicked(object sender, RoutedEventArgs e)
    {
        Measure("expanded everything", tableView.ExpandAll);
    }

    private void OnCollapseAllClicked(object sender, RoutedEventArgs e)
    {
        Measure("collapsed everything", tableView.CollapseAll);
    }

    private void OnExpandFirstLevelClicked(object sender, RoutedEventArgs e)
    {
        Measure("expanded the roots", () => tableView.ExpandToLevel(1));
    }

    private void OnSortClicked(object sender, RoutedEventArgs e)
    {
        Measure("sorted every level", () =>
        {
            tableView.SortDescriptions.Clear();
            tableView.SortDescriptions.Add(new SortDescription(nameof(BigTreeNode.Value), SortDirection.Descending));
        });
    }

    private void OnRowExpansionChanged(object? sender, TableViewRowExpansionChangedEventArgs e)
    {
        UpdateCounters();
    }

    private void Measure(string what, Action action)
    {
        var stopwatch = Stopwatch.StartNew();

        action();

        stopwatch.Stop();
        Report($"{what} in {stopwatch.ElapsedMilliseconds:N0} ms");
    }

    private void Report(string message)
    {
        timingRun.Text = message;
        UpdateCounters();
    }

    private void UpdateCounters()
    {
        // Deferred so the counters reflect the state after the layout pass the operation triggered.
        DispatcherQueue.TryEnqueue(() =>
        {
            createdRun.Text = BigTreeNode.Created.ToString("N0");
            rowCountRun.Text = tableView.Items.Count.ToString("N0");
            realizedRowsRun.Text = CountRealizedRows(tableView).ToString();
        });
    }

    private static int CountRealizedRows(DependencyObject root)
    {
        var count = 0;

        for (var i = 0; i < VisualTreeHelper.GetChildrenCount(root); i++)
        {
            var child = VisualTreeHelper.GetChild(root, i);

            count += child is TableViewRow { IsLoaded: true } ? 1 : CountRealizedRows(child);
        }

        return count;
    }
}

#if WINDOWS
[WinRT.GeneratedBindableCustomProperty]
#endif
public partial class BigTreeNode
{
    private readonly int[] _shape;
    private BigTreeNode[]? _children;

    private BigTreeNode(int[] shape, int level, string path, int index)
    {
        _shape = shape;
        Level = level;
        Path = path;
        Name = $"{(HasChildren ? "Group" : "Item")} {index + 1:N0}";
        Value = (int)((uint)HashCode.Combine(path, 17) % 100_000);
        Created++;
    }

    /// <summary>
    /// How many items exist: an item is only created when the item above it is expanded.
    /// </summary>
    public static int Created { get; set; }

    public string Name { get; }

    public string Path { get; }

    public int Level { get; }

    public int Value { get; }

    public bool HasChildren => Level + 1 < _shape.Length;

    public static BigTreeNode[] CreateRoots(int[] shape)
    {
        return CreateLevel(shape, level: 0, parentPath: null);
    }

    public BigTreeNode[] GetChildren()
    {
        return _children ??= HasChildren ? CreateLevel(_shape, Level + 1, Path) : [];
    }

    private static BigTreeNode[] CreateLevel(int[] shape, int level, string? parentPath)
    {
        var nodes = new BigTreeNode[shape[level]];

        for (var i = 0; i < nodes.Length; i++)
        {
            nodes[i] = new BigTreeNode(shape, level, parentPath is null ? $"{i + 1}" : $"{parentPath}.{i + 1}", i);
        }

        return nodes;
    }
}
