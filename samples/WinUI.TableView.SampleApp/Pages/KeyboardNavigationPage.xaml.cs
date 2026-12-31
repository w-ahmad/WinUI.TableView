using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Input;
using Microsoft.UI.Xaml.Media;

namespace WinUI.TableView.SampleApp.Pages;

public sealed class KeyboardShortcut(string keys, string action)
{
    public string Keys { get; } = keys;

    public string Action { get; } = action;
}

public sealed class KeyboardShortcutGroup(string title, params KeyboardShortcut[] shortcuts)
{
    public string Title { get; } = title;

    public List<KeyboardShortcut> Shortcuts { get; } = [.. shortcuts];
}

public sealed partial class KeyboardNavigationPage : Page
{
    private const int RowCount = 8;

    public KeyboardNavigationPage()
    {
        InitializeComponent();

        // A few rows, so the first and the last cell are always in view.
        tableView.ItemsSource = ExampleViewModel.ItemsList.Take(RowCount).ToList();

        selectionModes.ItemsSource = Enum.GetNames<ListViewSelectionMode>();
        selectionModes.SelectedItem = tableView.SelectionMode.ToString();
        // Local behaves like Once here, so it is not offered.
        tabNavigationModes.ItemsSource = new List<string> { nameof(KeyboardNavigationMode.Once), nameof(KeyboardNavigationMode.Cycle) };
        tabNavigationModes.SelectedItem = tableView.TabNavigation.ToString();

        shortcutGroups.ItemsSource = new List<KeyboardShortcutGroup>
        {
            new("Move",
                new("Arrow keys", "Move the current cell or row"),
                new("Ctrl + Arrow", "Jump to the first or last row or column"),
                new("Home / End", "First or last cell in the row"),
                new("Ctrl + Home / End", "First or last row"),
                new("Page Up / Down", "Move by one page"),
                new("Tab / Shift + Tab", "Next or previous cell"),
                new("Enter / Shift + Enter", "Cell below or above")),
            new("Select",
                new("Shift + Arrow", "Extend the selection"),
                new("Space", "Select or deselect the current cell or row"),
                new("Ctrl + A", "Select all"),
                new("Ctrl + Shift + A", "Deselect all")),
            new("Group headers",
                new("Up / Down", "Stop on the group header between two rows"),
                new("Space / Enter", "Close or open the group"),
                new("Left / Right", "Close / open the group")),
            new("Edit",
                new("F2", "Edit the current cell"),
                new("Enter", "Commit and edit the cell below"),
                new("Tab", "Commit and edit the next editable cell"),
                new("Esc", "Cancel the edit")),
            new("Clipboard",
                new("Ctrl + C", "Copy the selection"),
                new("Ctrl + Shift + C", "Copy with headers"),
                new("Ctrl + V", "Paste")),
            new("Leave the table",
                new("Tab", "From the last cell, or at once when there are no cells to step through"),
                new("Shift + Tab", "The same, backwards from the first cell"),
                new("Ctrl + Tab", "Always moves to the next control"),
                new("Ctrl + Shift + Tab", "Always moves to the previous control"))
        };

        UpdateTabTip();
    }

    private void OnLoaded(object sender, RoutedEventArgs e)
    {
        FocusManager.GotFocus += OnFocusChanged;
    }

    private void OnUnloaded(object sender, RoutedEventArgs e)
    {
        FocusManager.GotFocus -= OnFocusChanged;
    }

    private void OnFocusChanged(object? sender, FocusManagerGotFocusEventArgs e)
    {
        focusText.Text = DescribeFocus(e.NewFocusedElement);
    }

    private string DescribeFocus(DependencyObject? element)
    {
        if (ReferenceEquals(element, beforeButton) || ReferenceEquals(element, afterButton))
        {
            return $"\"{((Button)element!).Content}\" button";
        }

        if (element is TableViewGroupHeaderRow header)
        {
            return $"group header \"{header.GroupInfo?.Key}\"";
        }

        var isEditor = element is not (null or TableViewCell or TableViewRow);

        while (element is not null)
        {
            if (element is TableViewCell cell)
            {
                var place = $"row {cell.Slot.Row + 1}, column {cell.Slot.Column + 1}";
                return isEditor ? $"control inside the cell at {place}" : $"cell at {place}";
            }

            if (ReferenceEquals(element, tableView))
            {
                return "inside the table";
            }

            element = VisualTreeHelper.GetParent(element);
        }

        return "outside the table";
    }

    private void OnCurrentCellChanged(object? sender, DependencyPropertyChangedEventArgs e)
    {
        currentCellText.Text = tableView.CurrentCellSlot is { } slot ? $"row {slot.Row + 1}, column {slot.Column + 1}" : "none";
    }

    private void OnPreparingCellForEdit(object? sender, TableViewPreparingCellForEditEventArgs e)
    {
        editingText.Text = "yes";
    }

    private void OnCellEditEnded(object? sender, TableViewCellEditEndedEventArgs e)
    {
        editingText.Text = "no";
    }

    private void OnSelectionModeChanged(object sender, SelectionChangedEventArgs e)
    {
        if (Enum.TryParse<ListViewSelectionMode>(selectionModes.SelectedItem as string, out var selectionMode))
        {
            tableView.SelectionMode = selectionMode;
        }
    }

    private void OnTabNavigationChanged(object sender, SelectionChangedEventArgs e)
    {
        if (Enum.TryParse<KeyboardNavigationMode>(tabNavigationModes.SelectedItem as string, out var mode))
        {
            tableView.TabNavigation = mode;
            UpdateTabTip();
        }
    }

    private void OnGroupToggled(object sender, RoutedEventArgs e)
    {
        tableView.UngroupAll();

        if (groupToggle.IsOn)
        {
            tableView.GroupDescriptions.Add(new GroupDescription(nameof(ExampleModel.Department)));
        }
    }

    private void OnOptionChanged(object sender, RoutedEventArgs e)
    {
        UpdateTabTip();
    }

    private void UpdateTabTip()
    {
        if (tabTip is null || tableView is null) return;

        if (tableView.TabNavigation is KeyboardNavigationMode.Cycle)
        {
            tabTip.Severity = InfoBarSeverity.Warning;
            tabTip.Message = "Cycle keeps focus inside the table: Tab on the last cell goes back to the first cell, and Shift+Tab on the first cell goes to the last. Ctrl+Tab and Ctrl+Shift+Tab still leave the table.";
        }
        else if (tableView.IsReadOnly)
        {
            tabTip.Severity = InfoBarSeverity.Informational;
            tabTip.Message = "The table is read-only, so Tab and Shift+Tab leave it on the first press. Use the arrow keys to move inside it.";
        }
        else if (tableView.SelectionUnit is TableViewSelectionUnit.Row)
        {
            tabTip.Severity = InfoBarSeverity.Informational;
            tabTip.Message = "Whole rows are selected, so Tab leaves the table on the first press. While a cell is being edited (F2), Tab moves the edit to the next editable cell.";
        }
        else
        {
            tabTip.Severity = InfoBarSeverity.Informational;
            tabTip.Message = "Tab moves cell to cell and leaves the table after the last cell; Shift+Tab does the same backwards. Ctrl+Tab leaves from anywhere.";
        }
    }
}
