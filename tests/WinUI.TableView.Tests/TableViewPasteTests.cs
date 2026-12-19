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

            var original = Clipboard.GetContent();
            var hasText = original.Contains(StandardDataFormats.Text);
            var canReplace = original.AvailableFormats.All(format => format == StandardDataFormats.Text);
            string? originalText = null;
            if (canReplace && hasText)
            {
                await OnStaThreadAsync(() => originalText = Clipboard.GetContent().GetTextAsync().AsTask().GetAwaiter().GetResult());
            }

            var clipboardChanged = false;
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
                else
                {
                    Console.WriteLine("Skipped live Paste updates to preserve non-text clipboard formats.");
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
                if (clipboardChanged)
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
                    clipboardChanged = true;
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
            var options = new ClipboardContentOptions { IsAllowedInHistory = false, IsRoamable = false };
            Assert.IsTrue(Clipboard.SetContentWithOptions(data, options), "Could not set clipboard text.");
            Clipboard.Flush();
        }
    });

    // The unpackaged host's MTA UI thread can query formats. Read and write clipboard data on an STA.
    private static Task OnStaThreadAsync(Action action)
    {
        var result = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var thread = new Thread(() =>
        {
            try
            {
                action();
                result.SetResult();
            }
            catch (Exception ex)
            {
                result.SetException(ex);
            }
        }) { IsBackground = true };
        thread.SetApartmentState(ApartmentState.STA);
        thread.Start();
        return result.Task.WaitAsync(TimeSpan.FromSeconds(5));
    }
#endif
}
