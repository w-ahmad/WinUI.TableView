using Microsoft.UI.Xaml.Data;
using System.Collections.ObjectModel;
using System.Collections.Specialized;
using System.ComponentModel;
using System.Runtime.InteropServices;
using Windows.Foundation;
using Windows.Foundation.Collections;

namespace WinUI.TableView.Native;

// Stands in for one row of the app's vector in the table's lists; the row itself is fetched when it is needed.
internal sealed class RowHandle(RowHandleCollection owner, int index)
{
    // The position in the app's vector, or -1 once the row has left it.
    internal int Index { get; set; } = index;

    // A row that left the vector is still known to the table if it was selected.
    internal object? Item => Index >= 0 ? owner.Source[Index] : owner.Table?.KeptRow(this);

    internal TableView? Table => owner.Table;

    public override string ToString() => Item?.ToString() ?? string.Empty;
}

internal static class Rows
{
    // The largest selection whose rows are held, and the largest change that is copied.
    internal const int KeptRowLimit = 1024;

    internal static object? Unwrap(object? item) => item is RowHandle handle ? handle.Item : item;

    internal static bool HasLeft(object? item) => item is RowHandle { Index: < 0 };

    // For the table a row is gone once it left the vector, even while it is held for SelectionChanged.
    internal static object? Resolve(object item) => HasLeft(item) ? null : Unwrap(item);

    internal static object? Wrap(TableView table, object? row) => table.ToViewItem(row);

    // A small change is copied; a large one hands out each row as it is read.
    internal static IList<object> Unwrap(TableView table, IList<object> items)
    {
        if (items.Count > KeptRowLimit)
        {
            return new RowList(table, HasGoneRows(items) ? WithoutGoneRows(items) : items);
        }

        var rows = new List<object>(items.Count);

        foreach (var item in items)
        {
            if (Unwrap(item) is { } row)
            {
                rows.Add(row);
            }
        }

        return rows;
    }

    private static bool HasGoneRows(IList<object> items)
    {
        foreach (var item in items)
        {
            if (item is null || HasLeft(item)) return true;
        }

        return false;
    }

    private static IList<object> WithoutGoneRows(IList<object> items)
    {
        var rows = new List<object>(items.Count);

        foreach (var item in items)
        {
            if (item is not null && !HasLeft(item))
            {
                rows.Add(item);
            }
        }

        return rows.AsReadOnly();
    }
}

// One stand-in per row of the app's vector, kept in step with it.
internal sealed partial class RowHandleCollection : ObservableCollection<object>, ISupportIncrementalLoading
{
    private readonly ISupportIncrementalLoading? _incremental;
    private readonly WeakVectorListener _listener;

    internal RowHandleCollection(IObservableVector<object> source)
    {
        Source = source;
        AddHandles();
        _incremental = source as ISupportIncrementalLoading;
        _listener = new WeakVectorListener(this, source);
    }

    internal IList<object> Source { get; }

    internal TableView? Table { get; init; }

    public bool HasMoreItems => _incremental?.HasMoreItems ?? false;

    public IAsyncOperation<LoadMoreItemsResult> LoadMoreItemsAsync(uint count)
    {
        return _incremental?.LoadMoreItemsAsync(count) ?? Task.FromResult(new LoadMoreItemsResult()).AsAsyncOperation();
    }

    internal void Detach() => _listener.Detach();

    internal RowHandle? HandleOf(object row)
    {
        var index = Source.IndexOf(row);

        return index >= 0 && index < Count ? (RowHandle)this[index] : null;
    }

    internal void OnVectorChanged(IVectorChangedEventArgs e)
    {
        var index = (int)e.Index;

        switch (e.CollectionChange)
        {
            case CollectionChange.ItemInserted:
                Shift(index, 1);
                Insert(index, new RowHandle(this, index));
                break;

            case CollectionChange.ItemRemoved:
                ((RowHandle)this[index]).Index = -1;
                Shift(index + 1, -1);
                RemoveAt(index);
                break;

            case CollectionChange.ItemChanged:
                ((RowHandle)this[index]).Index = -1;
                this[index] = new RowHandle(this, index);
                break;

            default:
                foreach (var item in Items)
                {
                    ((RowHandle)item).Index = -1;
                }

                Items.Clear();
                AddHandles();
                OnPropertyChanged(new PropertyChangedEventArgs(nameof(Count)));
                OnPropertyChanged(new PropertyChangedEventArgs("Item[]"));
                OnCollectionChanged(new NotifyCollectionChangedEventArgs(NotifyCollectionChangedAction.Reset));
                break;
        }
    }

    private void AddHandles()
    {
        var count = Source.Count;

        for (var index = 0; index < count; index++)
        {
            Items.Add(new RowHandle(this, index));
        }
    }

    private void Shift(int start, int offset)
    {
        // Runs for every later row on each insertion and removal.
        if (Items is List<object> list)
        {
            var items = CollectionsMarshal.AsSpan(list);

            for (var index = start; index < items.Length; index++)
            {
                ((RowHandle)items[index]).Index += offset;
            }

            return;
        }

        for (var index = start; index < Items.Count; index++)
        {
            ((RowHandle)Items[index]).Index += offset;
        }
    }

    // The app's vector may outlive the table, so it must not keep the stand-ins alive.
    private sealed class WeakVectorListener
    {
        private readonly WeakReference<RowHandleCollection> _target;
        private readonly IObservableVector<object> _source;

        internal WeakVectorListener(RowHandleCollection target, IObservableVector<object> source)
        {
            _target = new WeakReference<RowHandleCollection>(target);
            _source = source;
            _source.VectorChanged += OnVectorChanged;
        }

        internal void Detach() => _source.VectorChanged -= OnVectorChanged;

        private void OnVectorChanged(IObservableVector<object> sender, IVectorChangedEventArgs e)
        {
            if (_target.TryGetTarget(out var target))
            {
                target.OnVectorChanged(e);
            }
            else
            {
                Detach();
            }
        }
    }
}
