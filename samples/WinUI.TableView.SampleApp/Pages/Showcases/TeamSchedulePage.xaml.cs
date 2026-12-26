using CommunityToolkit.Mvvm.ComponentModel;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Automation;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Data;
using Microsoft.UI.Xaml.Input;
using Windows.System;
using WinUI.TableView.SampleApp.Showcases;

namespace WinUI.TableView.SampleApp.Pages;

public sealed partial class TeamSchedulePage : Page
{
    private readonly HashSet<TableViewCellSlot> _selectedCells = [];
    private readonly List<TextBlock> _coverage = [];

    public TeamSchedulePage()
    {
        InitializeComponent();

        var monday = DateTime.Today.AddDays(-(((int)DateTime.Today.DayOfWeek + 6) % 7));
        week.Text = $"Week of {monday:MMMM d}";

        for (var i = 0; i < TeamMember.Days.Length; i++)
        {
            var day = monday.AddDays(i);

            tableView.Columns.Add(new ShiftColumn
            {
                Header = CreateHeader(day),
                HeaderStyle = new Style(typeof(TableViewColumnHeader))
                {
                    Setters = { new Setter(AutomationProperties.NameProperty, $"{day:dddd, MMMM d}") }
                },
                Width = new GridLength(1, GridUnitType.Star),
                MinWidth = 104,
                Binding = new Binding { Path = new PropertyPath(TeamMember.Days[i]) }
            });
        }

        ShowCoverage();
        ShowSelection();
    }

    public List<TeamMember> Team { get; } = TeamMember.CreateTeam();

    private StackPanel CreateHeader(DateTime day)
    {
        var isToday = day == DateTime.Today;
        var coverage = new TextBlock { FontSize = 12, Opacity = 0.7 };
        var header = new StackPanel
        {
            Spacing = 2,
            Children =
            {
                new TextBlock { Text = isToday ? $"Today {day.Day}" : $"{day:ddd} {day.Day}" },
                coverage
            }
        };

        _coverage.Add(coverage);

        return header;
    }

    private void OnCellSelectionChanged(object? sender, TableViewCellSelectionChangedEventArgs e)
    {
        _selectedCells.ExceptWith(e.RemovedCells);
        _selectedCells.UnionWith(e.AddedCells);
        ShowSelection();
    }

    private void OnShiftClicked(object sender, RoutedEventArgs e)
    {
        SetShift(((Button)sender).Tag as string ?? string.Empty);
    }

    private void OnTableKeyDown(object sender, KeyRoutedEventArgs e)
    {
        var shift = e.Key switch
        {
            VirtualKey.E => "Early",
            VirtualKey.L => "Late",
            VirtualKey.N => "Night",
            VirtualKey.O => string.Empty,
            _ => null
        };

        if (shift is not null)
        {
            SetShift(shift);
            e.Handled = true;
        }
    }

    private void SetShift(string shift)
    {
        foreach (var slot in _selectedCells)
        {
            ((TeamMember)tableView.Items[slot.Row]).SetShift(slot.Column, shift);
        }

        ShowCoverage();
    }

    private void ShowCoverage()
    {
        for (var day = 0; day < _coverage.Count; day++)
        {
            _coverage[day].Text = $"{Team.Count(member => member.GetShift(day).Length > 0)} of {Team.Count} working";
        }
    }

    private void ShowSelection()
    {
        selection.Text = _selectedCells.Count switch
        {
            0 => "Select cells to plan their shift",
            1 => "1 cell selected",
            var count => $"{count} cells selected"
        };
    }
}

/// <summary>
/// Shows the shift of a day as a colored block.
/// </summary>
public sealed partial class ShiftColumn : TableViewBoundColumn
{
    public override FrameworkElement GenerateElement(TableViewCell cell, object? dataItem)
    {
        var block = new ShiftBlock();
        block.SetBinding(ShiftBlock.ShiftProperty, Binding);

        return block;
    }

    public override FrameworkElement GenerateEditingElement(TableViewCell cell, object? dataItem)
    {
        return GenerateElement(cell, dataItem);
    }
}

public sealed partial class ShiftBlock : UserControl
{
    private readonly Border _border = new() { Margin = new Thickness(4), Padding = new Thickness(10, 0, 10, 0), CornerRadius = new CornerRadius(6) };
    private readonly TextBlock _name = new() { FontWeight = Microsoft.UI.Text.FontWeights.SemiBold };
    private readonly TextBlock _time = new() { FontSize = 12, Opacity = 0.8 };

    public ShiftBlock()
    {
        _border.Child = new StackPanel { VerticalAlignment = VerticalAlignment.Center, Children = { _name, _time } };
        Content = _border;
        IsTabStop = false;
        Update();
    }

    public string Shift
    {
        get => (string)GetValue(ShiftProperty);
        set => SetValue(ShiftProperty, value);
    }

    public static DependencyProperty ShiftProperty { get; } = DependencyProperty.Register(
        nameof(Shift), typeof(string), typeof(ShiftBlock), new PropertyMetadata(string.Empty, static (d, _) => ((ShiftBlock)d).Update()));

    private void Update()
    {
        (_name.Text, _time.Text, _border.Background) = Shift switch
        {
            "Early" => ("Early", "06 - 14", Palette.Tint(Palette.Amber, 80)),
            "Late" => ("Late", "14 - 22", Palette.Tint(Palette.Teal, 80)),
            "Night" => ("Night", "22 - 06", Palette.Tint(Palette.Indigo, 90)),
            _ => (string.Empty, string.Empty, null)
        };
        AutomationProperties.SetName(this, string.IsNullOrEmpty(Shift) ? "Off" : $"{_name.Text}, {_time.Text}");
    }
}

#if WINDOWS
[WinRT.GeneratedBindableCustomProperty]
#endif
public sealed partial class TeamMember : ObservableObject
{
    private const int ShiftHours = 8;

    public static string[] Days { get; } = [nameof(Mon), nameof(Tue), nameof(Wed), nameof(Thu), nameof(Fri), nameof(Sat), nameof(Sun)];

    public int Id { get; set; }

    public string Name { get; set; } = string.Empty;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(Hours))]
    public partial string Mon { get; set; } = string.Empty;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(Hours))]
    public partial string Tue { get; set; } = string.Empty;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(Hours))]
    public partial string Wed { get; set; } = string.Empty;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(Hours))]
    public partial string Thu { get; set; } = string.Empty;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(Hours))]
    public partial string Fri { get; set; } = string.Empty;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(Hours))]
    public partial string Sat { get; set; } = string.Empty;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(Hours))]
    public partial string Sun { get; set; } = string.Empty;

    public string Hours => $"{Enumerable.Range(0, Days.Length).Count(day => GetShift(day).Length > 0) * ShiftHours} hours";

    public string GetShift(int day) => day switch
    {
        0 => Mon,
        1 => Tue,
        2 => Wed,
        3 => Thu,
        4 => Fri,
        5 => Sat,
        _ => Sun
    };

    public void SetShift(int day, string shift)
    {
        _ = day switch
        {
            0 => Mon = shift,
            1 => Tue = shift,
            2 => Wed = shift,
            3 => Thu = shift,
            4 => Fri = shift,
            5 => Sat = shift,
            _ => Sun = shift
        };
    }

    public static List<TeamMember> CreateTeam()
    {
        string[] names =
        [
            "Aisha Khan", "Diego Morales", "Elena Petrova", "Emma Walsh", "Hannah Schulz", "Jun Bae", "Kai Müller",
            "Kwame Mensah", "Priya Raman", "Ravi Iyer", "Sofia Rossi", "Tomás Silva", "Yuki Tanaka", "Zoe Martin"
        ];
        string[] shifts = ["Early", "Late", "Night"];

        return [.. names.Select((name, index) =>
        {
            var member = new TeamMember { Id = index, Name = name };

            for (var day = 0; day < Days.Length; day++)
            {
                // Five days on and two off, starting on another day for each person.
                if ((day + index) % 7 < 5)
                {
                    member.SetShift(day, shifts[index % shifts.Length]);
                }
            }

            return member;
        })];
    }
}
