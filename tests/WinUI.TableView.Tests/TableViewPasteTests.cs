using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Data;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using Microsoft.VisualStudio.TestTools.UnitTesting.AppContainer;
using System;
using System.Linq;
using System.Threading;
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
    public async Task PasteMenuItem_RefreshesWhileOpenAndRequiresAnEditableTable()
    {
        var table = new TableView { AutoGenerateColumns = false, ItemsSource = new[] { new ColumnTestItem() } };
        table.Columns.Add(new TableViewTextColumn { Binding = new Binding { Path = new PropertyPath(nameof(ColumnTestItem.Name)) } });
        await UnitTestApp.Current.MainWindow.LoadTestContentAsync(table);
        try
        {
            var button = table.FindDescendant<Button>(b => b.Name == "optionsButton")!;
            var menu = (MenuFlyout)button.Flyout;
            var paste = menu.Items.OfType<MenuFlyoutItem>().Single(item => item.Name == "PasteMenuItem");
            // Preserve images, files and rich content that a plain-text restore would discard.
            var original = Clipboard.GetContent();
            var hasText = original.Contains(StandardDataFormats.Text);
            var canReplace = original.AvailableFormats.All(format => format == StandardDataFormats.Text);
            var originalText = canReplace && hasText
                ? await OnStaThreadAsync(() => Clipboard.GetContent().GetTextAsync().AsTask().GetAwaiter().GetResult())
                : null;
            var opened = new TaskCompletionSource();
            void OnOpened(object? sender, object args) => opened.TrySetResult();
            menu.Opened += OnOpened;
            try
            {
                menu.ShowAt(button);
                await opened.Task.WaitAsync(TimeSpan.FromSeconds(5));
                Assert.AreEqual(hasText, paste.IsEnabled);
                Assert.AreEqual(hasText, paste.Command.CanExecute(null));

                if (canReplace)
                {
                    if (!hasText)
                    {
                        await ChangeClipboardAsync(true);
                    }

                    await ChangeClipboardAsync(false);
                    await ChangeClipboardAsync(true);
                }

                table.CanPaste = false;
                Assert.IsFalse(paste.Command.CanExecute(null));
                table.CanPaste = true;
                table.IsReadOnly = true;
                Assert.IsFalse(paste.Command.CanExecute(null));
            }
            finally
            {
                menu.Opened -= OnOpened;
                menu.Hide();
                if (canReplace)
                {
                    await SetClipboardAsync(originalText);
                }
            }

            async Task ChangeClipboardAsync(bool expected)
            {
                var changed = new TaskCompletionSource();
                void OnChanged(object sender, DependencyPropertyChangedEventArgs args)
                {
                    if (paste.IsEnabled == expected)
                    {
                        changed.TrySetResult();
                    }
                }

                paste.IsEnabledChanged += OnChanged;
                try
                {
                    await SetClipboardAsync(expected ? "TableView paste test" : null);
                    await changed.Task.WaitAsync(TimeSpan.FromSeconds(5));
                    Assert.IsTrue(menu.IsOpen);
                    Assert.AreEqual(expected, paste.IsEnabled);
                    Assert.AreEqual(expected, paste.Command.CanExecute(null));
                }
                finally
                {
                    paste.IsEnabledChanged -= OnChanged;
                }
            }
        }
        finally
        {
            await UnitTestApp.Current.MainWindow.UnloadTestContentAsync(table);
        }
    }

    private static Task SetClipboardAsync(string? text) => OnStaThreadAsync(() =>
    {
        if (text is null)
        {
            Clipboard.Clear();
        }
        else
        {
            var data = new DataPackage();
            data.SetText(text);
            Clipboard.SetContent(data);
            Clipboard.Flush();
        }
        return true;
    });

    // The unpackaged test host runs the UI in an MTA. Clipboard writes require an STA.
    private static Task<T> OnStaThreadAsync<T>(Func<T> action)
    {
        var result = new TaskCompletionSource<T>(TaskCreationOptions.RunContinuationsAsynchronously);
        var thread = new Thread(() =>
        {
            try
            {
                result.SetResult(action());
            }
            catch (Exception ex)
            {
                result.SetException(ex);
            }
        });
        thread.SetApartmentState(ApartmentState.STA);
        thread.Start();
        return result.Task;
    }
#endif
}
