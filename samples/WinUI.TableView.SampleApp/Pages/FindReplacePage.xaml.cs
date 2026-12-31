using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using System;

namespace WinUI.TableView.SampleApp.Pages;

public sealed partial class FindReplacePage : Page
{
    public FindReplacePage()
    {
        InitializeComponent();
    }

    private void OnShowFindClicked(object sender, RoutedEventArgs e)
    {
        tableView.ShowFind();
    }

    private async void OnFindNextClicked(object sender, RoutedEventArgs e)
    {
        await tableView.FindNext();
    }

    private async void OnFindPreviousClicked(object sender, RoutedEventArgs e)
    {
        await tableView.FindPrevious();
    }

    private void OnScopeChanged(object sender, SelectionChangedEventArgs e)
    {
        if (tableView is not null && scopeBox.SelectedItem is string scope)
        {
            tableView.FindScope = Enum.Parse<TableViewFindScope>(scope);
        }
    }

    private void OnCellReplacing(object? sender, TableViewCellReplacingEventArgs e)
    {
        if (keepNames.IsChecked is true && e.Column.Header is "First Name")
        {
            e.Cancel = true;
            return;
        }

        // A Replace All over a large table raises this for every cell; the log keeps the latest lines.
        var line = $"{e.Column.Header}: {e.OldText} -> {e.NewText}";
        var log = replaceLog.Text;

        replaceLog.Text = log.Length > 2000 ? line : $"{line}{Environment.NewLine}{log}";
    }
}
