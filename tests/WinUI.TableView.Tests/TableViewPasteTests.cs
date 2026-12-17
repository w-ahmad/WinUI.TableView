using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Data;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using Microsoft.VisualStudio.TestTools.UnitTesting.AppContainer;
using System;
using System.Linq;
using System.Threading.Tasks;
using Windows.ApplicationModel.DataTransfer;
using Windows.System;
using WinUI.TableView.Extensions;

namespace WinUI.TableView.Tests;

[TestClass]
public class TableViewPasteTests
{
    [UITestMethod]
    public void CtrlV_RequestsPasteWithoutOpeningTheMenu()
    {
        var table = new TableView();
        var requests = 0;
        table.PasteFromClipboard += (_, args) =>
        {
            requests++;
            args.Handled = true;
        };

        table.HandleShortKeys(shiftKey: false, ctrlKey: true, VirtualKey.V);
        Assert.AreEqual(1, requests);
    }

#if WINDOWS
    [UITestMethod]
    public async Task PasteMenuItem_RequiresClipboardTextAndAnEditableTable()
    {
        var table = new TableView { AutoGenerateColumns = false, ItemsSource = new[] { new ColumnTestItem() } };
        table.Columns.Add(new TableViewTextColumn { Binding = new Binding { Path = new PropertyPath(nameof(ColumnTestItem.Name)) } });
        await UnitTestApp.Current.MainWindow.LoadTestContentAsync(table);
        try
        {
            var button = table.FindDescendant<Button>(b => b.Name == "optionsButton")!;
            var menu = (MenuFlyout)button.Flyout;
            var paste = menu.Items.OfType<MenuFlyoutItem>().Single(item => item.Name == "PasteMenuItem");
            var hasText = Clipboard.GetContent().Contains(StandardDataFormats.Text);
            var opened = new TaskCompletionSource();
            void OnOpened(object? sender, object args) => opened.TrySetResult();
            menu.Opened += OnOpened;
            try
            {
                menu.ShowAt(button);
                await opened.Task.WaitAsync(TimeSpan.FromSeconds(5));
                Assert.AreEqual(hasText, paste.IsEnabled);
                Assert.AreEqual(hasText, paste.Command.CanExecute(null));
            }
            finally
            {
                menu.Opened -= OnOpened;
                menu.Hide();
            }

            table.CanPaste = false;
            Assert.IsFalse(paste.Command.CanExecute(null));
            table.CanPaste = true;
            table.IsReadOnly = true;
            Assert.IsFalse(paste.Command.CanExecute(null));
        }
        finally
        {
            await UnitTestApp.Current.MainWindow.UnloadTestContentAsync(table);
        }
    }
#endif
}
