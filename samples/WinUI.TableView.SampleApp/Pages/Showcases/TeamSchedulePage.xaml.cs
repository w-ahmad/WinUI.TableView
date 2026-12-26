using CommunityToolkit.Mvvm.ComponentModel;
using Microsoft.UI.Input;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Automation;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Data;
using Microsoft.UI.Xaml.Input;
using Microsoft.UI.Xaml.Media;
using Windows.System;
using Windows.UI.Core;
using WinUI.TableView.SampleApp.Showcases;

namespace WinUI.TableView.SampleApp.Pages;

public sealed partial class TeamSchedulePage : Page
{
    private readonly HashSet<TableViewCellSlot> _selectedCells = [];
    private readonly List<DayHeader> _days = [];

    public TeamSchedulePage()
    {
        InitializeComponent();

        var monday = DateTime.Today.AddDays(-(((int)DateTime.Today.DayOfWeek + 6) % 7));
        week.Text = $"Week of {monday:MMMM d}";

        for (var i = 0; i < TeamMember.Days.Length; i++)
        {
            var day = new DayHeader(monday.AddDays(i));

            _days.Add(day);
            tableView.Columns.Add(new ShiftColumn
            {
                Header = day,
                HeaderStyle = (Style)Resources["DayHeaderStyle"],
                Width = new GridLength(1, GridUnitType.Star),
                MinWidth = 104,
                Binding = new Binding { Path = new PropertyPath(TeamMember.Days[i]) }
            });
        }

        ShowCoverage();
        ShowSelection();
    }

    public List<TeamMember> Team { get; } = TeamMember.CreateTeam();

    private void OnCellSelectionChanged(object? sender, TableViewCellSelectionChangedEventArgs e)
    {
        _selectedCells.ExceptWith(e.RemovedCells);
        _selectedCells.UnionWith(e.AddedCells);
        ShowSelection();
    }

    private void OnShiftClicked(object sender, RoutedEventArgs e)
    {
        SetShift((Shift)((Button)sender).Tag);
    }

    private void OnTableKeyDown(object sender, KeyRoutedEventArgs e)
    {
        var isCtrlDown = InputKeyboardSource.GetKeyStateForCurrentThread(VirtualKey.Control).HasFlag(CoreVirtualKeyStates.Down);

        if (!isCtrlDown && Shift.FromKey(e.Key) is { } shift)
        {
            SetShift(shift);
            e.Handled = true;
        }
    }

    private void SetShift(Shift shift)
    {
        foreach (var slot in _selectedCells)
        {
            ((TeamMember)tableView.Items[slot.Row]).SetShift(slot.Column, shift);
        }

        ShowCoverage();
    }

    private void ShowCoverage()
    {
        for (var day = 0; day < _days.Count; day++)
        {
            _days[day].Coverage = $"{Team.Count(member => member.GetShift(day) != Shift.Off)} of {Team.Count} working";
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
/// The header of a day. Screen readers announce a header that is not a string by its ToString.
/// </summary>
public sealed partial class DayHeader(DateTime day) : ObservableObject
{
    public string Title { get; } = day == DateTime.Today ? $"Today {day.Day}" : $"{day:ddd} {day.Day}";

    [ObservableProperty]
    public partial string Coverage { get; set; } = string.Empty;

    public override string ToString() => $"{day:dddd, MMMM d}";
}

/// <summary>
/// The shifts a day can have, with the key that sets them.
/// </summary>
public sealed class Shift
{
    private static readonly Shift[] _all =
    [
        new("Early", "06 - 14", VirtualKey.E, Palette.Tint(Palette.Amber, 80)),
        new("Late", "14 - 22", VirtualKey.L, Palette.Tint(Palette.Teal, 80)),
        new("Night", "22 - 06", VirtualKey.N, Palette.Tint(Palette.Indigo, 90)),
        new("Off", string.Empty, VirtualKey.O, null)
    ];
    private readonly VirtualKey _key;

    private Shift(string name, string time, VirtualKey key, Brush? fill)
    {
        (Name, Time, _key, Fill) = (name, time, key, fill);
    }

    public static Shift Early => _all[0];

    public static Shift Late => _all[1];

    public static Shift Night => _all[2];

    public static Shift Off => _all[3];

    public string Name { get; }

    public string Time { get; }

    public Brush? Fill { get; }

    public static Shift? FromKey(VirtualKey key) => Array.Find(_all, shift => shift._key == key);

    public override string ToString() => Name;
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

    public Shift? Shift
    {
        get => (Shift?)GetValue(ShiftProperty);
        set => SetValue(ShiftProperty, value);
    }

    public static readonly DependencyProperty ShiftProperty = DependencyProperty.Register(
        nameof(Shift), typeof(Shift), typeof(ShiftBlock), new PropertyMetadata(null, static (d, _) => ((ShiftBlock)d).Update()));

    private void Update()
    {
        var shift = Shift ?? Shift.Off;
        var isOff = shift == Shift.Off;

        _name.Text = isOff ? string.Empty : shift.Name;
        _time.Text = shift.Time;
        _border.Background = shift.Fill;
        AutomationProperties.SetName(this, isOff ? shift.Name : $"{shift.Name}, {shift.Time}");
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
    public partial Shift Mon { get; set; } = Shift.Off;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(Hours))]
    public partial Shift Tue { get; set; } = Shift.Off;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(Hours))]
    public partial Shift Wed { get; set; } = Shift.Off;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(Hours))]
    public partial Shift Thu { get; set; } = Shift.Off;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(Hours))]
    public partial Shift Fri { get; set; } = Shift.Off;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(Hours))]
    public partial Shift Sat { get; set; } = Shift.Off;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(Hours))]
    public partial Shift Sun { get; set; } = Shift.Off;

    public string Hours
    {
        get
        {
            var workDays = 0;

            for (var day = 0; day < Days.Length; day++)
            {
                if (GetShift(day) != Shift.Off) workDays++;
            }

            return $"{workDays * ShiftHours} hours";
        }
    }

    public Shift GetShift(int day) => day switch
    {
        0 => Mon,
        1 => Tue,
        2 => Wed,
        3 => Thu,
        4 => Fri,
        5 => Sat,
        _ => Sun
    };

    public void SetShift(int day, Shift shift)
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

    public override string ToString() => Name;

    public static List<TeamMember> CreateTeam()
    {
        string[] names =
        [
            "Aisha Khan", "Diego Morales", "Elena Petrova", "Emma Walsh", "Hannah Schulz", "Jun Bae", "Kai Müller",
            "Kwame Mensah", "Priya Raman", "Ravi Iyer", "Sofia Rossi", "Tomás Silva", "Yuki Tanaka", "Zoe Martin"
        ];
        Shift[] shifts = [Shift.Early, Shift.Late, Shift.Night];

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
