using CommunityToolkit.Mvvm.ComponentModel;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Media;
using System.Collections.ObjectModel;
using WinUI.TableView.SampleApp.Showcases;

namespace WinUI.TableView.SampleApp.Pages;

public sealed partial class ProcessMonitorPage : Page
{
    private static readonly double[] _intervals = [0.5, 1, 3];
    private readonly DispatcherTimer _timer = new() { Interval = TimeSpan.FromSeconds(1) };

    public ProcessMonitorPage()
    {
        InitializeComponent();

        _timer.Tick += OnTimerTick;
        tableView.GroupDescriptions.Add(new GroupDescription(nameof(ProcessInfo.Type)));
        ShowTotals();
    }

    public ObservableCollection<ProcessInfo> Processes { get; } = [.. ProcessInfo.CreateMany()];

    public ColumnTotal CpuTotal { get; } = new("CPU");

    public ColumnTotal MemoryTotal { get; } = new("Memory");

    public ColumnTotal DiskTotal { get; } = new("Disk");

    private void OnLoaded(object sender, RoutedEventArgs e)
    {
        _timer.Start();
    }

    private void OnUnloaded(object sender, RoutedEventArgs e)
    {
        _timer.Stop();
    }

    private void OnTimerTick(object? sender, object e)
    {
        foreach (var process in Processes)
        {
            process.Update();
        }

        ShowTotals();

        // Once for all the changes: with AllowLiveShaping the table would sort after each one.
        if (tableView.SortDescriptions.Count > 0)
        {
            var selected = tableView.SelectedItems.ToList();

            // Selecting a row scrolls to it, so the order waits while a selected row is scrolled out of view.
            if (!selected.TrueForAll(IsInView)) return;

            tableView.RefreshSorting();

            // A row that is selected before it has its new place is scrolled to the top.
            tableView.UpdateLayout();

            foreach (var process in selected)
            {
                tableView.SelectedItems.Add(process);
            }
        }
    }

    private bool IsInView(object process)
    {
        if (tableView.ContainerFromItem(process) is not FrameworkElement row) return false;

        var top = row.TransformToVisual(tableView).TransformPoint(default).Y;

        return top >= tableView.HeaderRowHeight && top + row.ActualHeight <= tableView.ActualHeight;
    }

    private void ShowTotals()
    {
        CpuTotal.Total = $"{Math.Min(100, Processes.Sum(process => process.Cpu)):0}%";
        MemoryTotal.Total = $"{Processes.Sum(process => process.Memory) / 1024:0.0} GB";
        DiskTotal.Total = $"{Processes.Sum(process => process.Disk):0.0} MB/s";
        summary.Text = $"{Processes.Count} processes";
    }

    private void OnUpdateSpeedChanged(object sender, SelectionChangedEventArgs e)
    {
        if (updateSpeed.SelectedIndex >= _intervals.Length)
        {
            _timer.Stop();
        }
        else if (IsLoaded)
        {
            _timer.Interval = TimeSpan.FromSeconds(_intervals[updateSpeed.SelectedIndex]);
            _timer.Start();
        }
    }

    private void OnSelectionChanged(object sender, SelectionChangedEventArgs e)
    {
        endTaskButton.IsEnabled = tableView.SelectedItems.Count > 0;
    }

    private void OnEndTaskClicked(object sender, RoutedEventArgs e)
    {
        foreach (var process in tableView.SelectedItems.OfType<ProcessInfo>().ToList())
        {
            Processes.Remove(process);
        }

        ShowTotals();
    }
}

/// <summary>
/// The header of a column with a total. Screen readers announce a header that is not a string by its ToString.
/// </summary>
public sealed partial class ColumnTotal(string name) : ObservableObject
{
    public string Name { get; } = name;

    [ObservableProperty]
    public partial string Total { get; set; } = string.Empty;

    public override string ToString() => Name;
}

/// <summary>
/// What the cell templates draw for a value; they call these through x:Bind.
/// </summary>
public static class ProcessVisuals
{
    private static readonly byte[] _alphas = [0, 22, 40, 62, 88, 120];

    public static Brush Heat(double value, double maximum)
    {
        var level = value <= 0 ? 0 : 1 + (int)(Math.Min(1, value / maximum) * (_alphas.Length - 2));

        return Palette.Tint(Palette.Amber, _alphas[level]);
    }

    public static string Percent(double value) => value < 0.05 ? "0%" : $"{value:0.0}%";

    public static string Megabytes(double value) => $"{value:N0} MB";

    public static string PerSecond(double value) => value < 0.05 ? "0 MB/s" : $"{value:0.0} MB/s";

    public static string InParentheses(int count) => $"({count})";
}

#if WINDOWS
[WinRT.GeneratedBindableCustomProperty]
#endif
public sealed partial class ProcessInfo : ObservableObject
{
    private readonly double _usualCpu;
    private readonly double _usualMemory;
    private readonly double _usualDisk;

    private ProcessInfo(int id, string type, string name, string glyph, double cpu, double memory, double disk)
    {
        (Id, Type, Name, Glyph) = (id, type, name, glyph);
        (Cpu, Memory, Disk) = (_usualCpu, _usualMemory, _usualDisk) = (cpu, memory, disk);
    }

    public int Id { get; }

    public string Type { get; }

    public string Name { get; }

    public string Glyph { get; }

    [ObservableProperty]
    public partial double Cpu { get; set; }

    [ObservableProperty]
    public partial double Memory { get; set; }

    [ObservableProperty]
    public partial double Disk { get; set; }

    public void Update()
    {
        Cpu = Vary(_usualCpu, 0.9);
        Memory = Vary(_usualMemory, 0.05);
        Disk = Vary(_usualDisk, 1);
    }

    private static double Vary(double usual, double share)
    {
        return Math.Round(Math.Max(0, usual * (1 + (Random.Shared.NextDouble() * 2 - 1) * share)), 1);
    }

    public static IEnumerable<ProcessInfo> CreateMany()
    {
        const string Apps = "Apps";
        const string Background = "Background processes";
        (string Type, string Name, string Glyph, double Cpu, double Memory, double Disk)[] processes =
        [
            (Apps, "Web browser", "\uE774", 9.5, 1240, 1.2), (Apps, "Code editor", "\uE943", 14, 910, 2.4), (Apps, "Mail", "\uE715", 1.1, 310, 0.1),
            (Apps, "Photo editor", "\uE91B", 6.2, 760, 0.4), (Apps, "Music player", "\uE8D6", 0.8, 190, 0.1), (Apps, "Terminal", "\uE756", 2.6, 88, 0.6),
            (Apps, "Calendar", "\uE787", 0.1, 120, 0), (Apps, "Video call", "\uE714", 7.4, 540, 0.2),
            (Background, "Search indexer", "\uE721", 1.9, 96, 5.6), (Background, "Cloud sync", "\uE753", 1.4, 142, 3.1), (Background, "Antivirus", "\uE83D", 2.2, 265, 2.8),
            (Background, "Print spooler", "\uE749", 0, 12, 0), (Background, "Clipboard service", "\uE8C8", 0.1, 18, 0), (Background, "Update service", "\uE895", 0.6, 74, 1.7),
            (Background, "Audio service", "\uE767", 0.4, 26, 0), (Background, "Bluetooth support", "\uE702", 0.1, 14, 0), (Background, "Font cache", "\uE8D2", 0, 9, 0),
            (Background, "Location service", "\uE81D", 0.1, 21, 0), (Background, "Notification host", "\uE7ED", 0.2, 38, 0), (Background, "Backup agent", "\uE8F1", 3.1, 118, 7.2),
            (Background, "Database server", "\uE968", 4.7, 1080, 4.4), (Background, "Container host", "\uE7B8", 5.3, 1420, 1.1), (Background, "Wi-Fi manager", "\uE701", 0.2, 17, 0),
            (Background, "Time sync", "\uE823", 0, 8, 0)
        ];

        return processes.Select((process, index) => new ProcessInfo(index, process.Type, process.Name, process.Glyph, process.Cpu, process.Memory, process.Disk));
    }
}
