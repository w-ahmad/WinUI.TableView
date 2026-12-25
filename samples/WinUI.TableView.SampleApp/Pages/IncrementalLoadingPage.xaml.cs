using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;

namespace WinUI.TableView.SampleApp.Pages;

public sealed partial class IncrementalLoadingPage : Page
{
    private IncrementalLoadingSource? _source;

    public IncrementalLoadingPage()
    {
        InitializeComponent();

        loadedBar.Maximum = IncrementalLoadingSource.MaxItemsCount;
    }

    private void OnDataContextChanged(FrameworkElement sender, DataContextChangedEventArgs args)
    {
        if (DataContext is not ExampleViewModel) return;

        // Once the table has the view model too: its columns are generated from it.
        DispatcherQueue.TryEnqueue(StartOver);
    }

    private void OnStartOverClicked(object sender, RoutedEventArgs e)
    {
        StartOver();
    }

    private void StartOver()
    {
        if (_source is not null)
        {
            _source.LoadingStateChanged -= OnLoadingStateChanged;
        }

        _source = [];
        _source.LoadingStateChanged += OnLoadingStateChanged;
        tableView.ItemsSource = _source;
        OnLoadingStateChanged(_source, true);
    }

    private void OnLoadingStateChanged(object? sender, bool isLoading)
    {
        if (_source is null) return;

        loadedBar.Value = _source.Count;
        loadedText.Text = $"{_source.Count:N0} of {IncrementalLoadingSource.MaxItemsCount:N0} people loaded";
        stateText.Text = isLoading ? "Loading the next page..." : _source.HasMoreItems ? "Scroll down to load more." : "Everything is loaded.";
    }
}
