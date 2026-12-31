using CommunityToolkit.Mvvm.ComponentModel;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Media;
using System.Collections.ObjectModel;

namespace WinUI.TableView.SampleApp.Pages;

public sealed partial class HierarchyLazyLoadingPage : Page
{
    private readonly List<string> _events = [];
    private int _loadedFolders;
    private int _loadedItems;

    public HierarchyLazyLoadingPage()
    {
        Drives =
        [
            new FileNode("Local Disk (C:)", isFolder: true, depth: 0) { Kind = "Drive", Glyph = "\uEDA2" },
            new FileNode("Data (D:)", isFolder: true, depth: 0) { Kind = "Drive", Glyph = "\uEDA2" },
            new FileNode("Network", isFolder: true, depth: 0) { Kind = "Network location", Glyph = "\uE968" },
        ];

        InitializeComponent();
    }

    public ObservableCollection<FileNode> Drives { get; }

    private void OnLoaded(object sender, RoutedEventArgs e)
    {
        UpdateCounts();
    }

    private async void OnRowExpanding(object? sender, TableViewRowExpansionChangingEventArgs e)
    {
        if (e.Item is not FileNode { IsLoaded: false, IsLoading: false } folder) return;

        // The row expands right away and stays empty until its items arrive.
        folder.IsLoading = true;
        Log($"Loading {folder.Name}…");

        await Task.Delay((int)latency.Value); // a disk or a server

        var items = FileNode.CreateContent(folder);

        foreach (var item in items)
        {
            folder.Children.Add(item);
        }

        folder.IsLoaded = true;
        folder.IsLoading = false;
        folder.MayHaveChildren = items.Count > 0;

        _loadedFolders++;
        _loadedItems += items.Count;
        Log(items.Count == 0 ? $"{folder.Name} is empty." : $"{folder.Name}: {items.Count} items.");
        UpdateCounts();
    }

    private void OnRowCollapsed(object? sender, TableViewRowExpansionChangedEventArgs e)
    {
        Log($"Collapsed {((FileNode)e.Item).Name}. Its items stay loaded.");
    }

    private void OnCollapseAllClicked(object sender, RoutedEventArgs e)
    {
        tableView.CollapseAll();
    }

    private void OnResetClicked(object sender, RoutedEventArgs e)
    {
        tableView.CollapseAll();

        foreach (var drive in Drives)
        {
            drive.Children.Clear();
            drive.IsLoaded = false;
            drive.MayHaveChildren = true;
        }

        _loadedFolders = _loadedItems = 0;
        Log("Forgot everything that was loaded.");
        UpdateCounts();
    }

    private void UpdateCounts()
    {
        counts.Text = $"{_loadedFolders:N0} folders, {_loadedItems:N0} items. The table shows {tableView.Items.Count:N0} rows.";
    }

    private void Log(string message)
    {
        _events.Insert(0, message);

        if (_events.Count > 6)
        {
            _events.RemoveAt(_events.Count - 1);
        }

        log.Text = string.Join(Environment.NewLine, _events);
        UpdateCounts();
    }
}

#if WINDOWS
[WinRT.GeneratedBindableCustomProperty]
#endif
public partial class FileNode(string name, bool isFolder, int depth) : ObservableObject
{
    private static readonly string[] FolderNames = ["Documents", "Pictures", "Projects", "Archive", "Backups", "Shared", "Reports", "Invoices", "Designs", "Logs", "Music", "Videos"];
    private static readonly (string Extension, string Kind, string Glyph)[] FileKinds =
    [
        (".docx", "Word document", "\uE8A5"), (".xlsx", "Excel workbook", "\uE9F9"), (".png", "PNG image", "\uEB9F"),
        (".pdf", "PDF document", "\uEA90"), (".txt", "Text document", "\uE8A5"), (".zip", "Compressed folder", "\uF012"),
        (".mp4", "Video", "\uE714"), (".cs", "C# source file", "\uE943"),
    ];
    private static readonly string[] FileNames = ["Budget", "Notes", "Roadmap", "Summary", "Draft", "Screenshot", "Contract", "Readme", "Plan", "Export", "Photo", "Minutes"];
    private static readonly SolidColorBrush FolderBrush = new(Windows.UI.Color.FromArgb(255, 232, 171, 46));
    private static readonly SolidColorBrush FileBrush = new(Windows.UI.Color.FromArgb(255, 120, 132, 150));

    public string Name { get; } = name;

    public bool IsFolder { get; } = isFolder;

    public int Depth { get; } = depth;

    public string Kind { get; init; } = isFolder ? "File folder" : "File";

    public string Glyph { get; init; } = isFolder ? "\uE8B7" : "\uE8A5";

    public Brush IconBrush => IsFolder ? FolderBrush : FileBrush;

    public long? Size { get; init; }

    public DateTime Modified { get; init; } = DateTime.Today;

    public string SizeText => Size is { } size ? size >= 1_048_576 ? $"{size / 1_048_576d:N1} MB" : $"{Math.Max(1, size / 1024):N0} KB" : string.Empty;

    public string ModifiedText => Modified.ToString("g");

    /// <summary>
    /// The items of a folder, empty until the folder has been expanded once.
    /// </summary>
    public ObservableCollection<FileNode> Children { get; } = [];

    public bool IsLoaded { get; set; }

    /// <summary>
    /// Whether the row gets an expander: true for a folder until it has been loaded and found empty.
    /// </summary>
    [ObservableProperty]
    public partial bool MayHaveChildren { get; set; } = isFolder;

    [ObservableProperty]
    public partial bool IsLoading { get; set; }

    /// <summary>
    /// Makes up what a folder holds. The same folder always gets the same content.
    /// </summary>
    public static List<FileNode> CreateContent(FileNode folder)
    {
        var random = new Random(HashCode.Combine(folder.Name, folder.Depth));
        var items = new List<FileNode>();

        if (folder.Depth > 0 && random.Next(6) == 0)
        {
            return items; // an empty folder
        }

        var folders = folder.Depth >= 5 ? 0 : random.Next(2, 6);

        foreach (var name in FolderNames.OrderBy(_ => random.Next()).Take(folders).Order())
        {
            items.Add(new FileNode(name, isFolder: true, folder.Depth + 1) { Modified = Date(random) });
        }

        for (var i = random.Next(2, 9); i > 0; i--)
        {
            var (extension, kind, glyph) = FileKinds[random.Next(FileKinds.Length)];

            items.Add(new FileNode($"{FileNames[random.Next(FileNames.Length)]} {random.Next(1, 40)}{extension}", isFolder: false, folder.Depth + 1)
            {
                Kind = kind,
                Glyph = glyph,
                Size = random.Next(4_000, 30_000_000),
                Modified = Date(random)
            });
        }

        return items;
    }

    private static DateTime Date(Random random) => DateTime.Today.AddMinutes(-random.Next(60, 600_000));
}
