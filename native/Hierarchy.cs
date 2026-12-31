using System.Collections;
using System.Collections.Specialized;
using System.Runtime.CompilerServices;
using Windows.Foundation.Collections;

namespace WinUI.TableView.Native;

/// <summary>Returns the children of a row of a tree, or nothing for a row that has none.</summary>
/// <param name="item">The row.</param>
public delegate IObservableVector<object>? RowChildrenSelector(object item);

public sealed partial class TableView
{
    // A probe is an element, which belongs to the thread that made it.
    [ThreadStatic]
    private static Dictionary<string, BindingProbe>? t_childRowProbes;

    private readonly ConditionalWeakTable<object, ChildRowCollection> _childRows = [];
    private RowChildrenSelector? _childrenSelector;
    private RowPredicate? _hasChildrenSelector;

    /// <summary>
    /// Gets or sets the function that returns the children of a row. Setting it makes the table show a tree: a row
    /// that has children gets an expander, and the table follows the vector of an expanded row as it changes.
    /// </summary>
    public RowChildrenSelector? ChildrenSelector
    {
        get => _childrenSelector;
        set
        {
            _childrenSelector = value;
            _childRows.Clear();
            _table.ChildrenSelector = value is null ? null : ChildrenOf;
        }
    }

    /// <summary>
    /// Gets or sets the function that tells whether a row has children without reading them, for children that
    /// are loaded when their row is first expanded.
    /// </summary>
    public RowPredicate? HasChildrenSelector
    {
        get => _hasChildrenSelector;
        set
        {
            _hasChildrenSelector = value;
            _table.HasChildrenSelector = value is null ? null : item => Rows.Unwrap(item) is { } row && value(row);
        }
    }

    // Reads a property path of a row below the first level of a tree for a description, which knows no table.
    internal static object? ReadChildRowValue(object row, string path)
    {
        var probes = t_childRowProbes ??= new Dictionary<string, BindingProbe>(StringComparer.Ordinal);

        if (!probes.TryGetValue(path, out var probe))
        {
            probes[path] = probe = new BindingProbe(path);
        }

        return probe.Read(row);
    }

    // The table asks for the children of a row many times; it must get the same collection while they are the same vector.
    private IEnumerable? ChildrenOf(object item)
    {
        if (_childrenSelector is not { } selector || Rows.Unwrap(item) is not { } row || selector(row) is not { } source)
        {
            return null;
        }

        if (!_childRows.TryGetValue(item, out var children) || !ReferenceEquals(children.Source, source))
        {
            _childRows.AddOrUpdate(item, children = new ChildRowCollection(source));
        }

        return children;
    }
}

// The children of a row as the table reads them: the app's vector, read by index, and followed only while the
// table listens, which it does while the row is expanded.
internal sealed partial class ChildRowCollection(IObservableVector<object> source) : ICollection, INotifyCollectionChanged
{
    private NotifyCollectionChangedEventHandler? _handlers;

    // The rows as last reported, which name the row a removal took. Kept only while the table listens.
    private List<object>? _rows;

    internal IObservableVector<object> Source => source;

    public int Count => _rows?.Count ?? source.Count;

    public bool IsSynchronized => false;

    public object SyncRoot => this;

    public event NotifyCollectionChangedEventHandler? CollectionChanged
    {
        add
        {
            if (_handlers is null)
            {
                _rows = Read();
                source.VectorChanged += OnVectorChanged;
            }

            _handlers += value;
        }
        remove
        {
            _handlers -= value;

            if (_handlers is null && _rows is not null)
            {
                source.VectorChanged -= OnVectorChanged;
                _rows = null;
            }
        }
    }

    public IEnumerator GetEnumerator() => (_rows ?? Read()).GetEnumerator();

    public void CopyTo(Array array, int index)
    {
        foreach (var row in _rows ?? Read())
        {
            array.SetValue(row, index++);
        }
    }

    private List<object> Read()
    {
        var count = source.Count;
        var rows = new List<object>(count);

        for (var index = 0; index < count; index++)
        {
            rows.Add(source[index]);
        }

        return rows;
    }

    private void OnVectorChanged(IObservableVector<object> sender, IVectorChangedEventArgs e)
    {
        if (_rows is not { } rows) return;

        var index = (int)e.Index;

        switch (e.CollectionChange)
        {
            case CollectionChange.ItemInserted when index <= rows.Count && index < source.Count:
                var added = source[index];
                rows.Insert(index, added);
                _handlers?.Invoke(this, new NotifyCollectionChangedEventArgs(NotifyCollectionChangedAction.Add, added, index));
                break;

            case CollectionChange.ItemRemoved when index < rows.Count:
                var removed = rows[index];
                rows.RemoveAt(index);
                _handlers?.Invoke(this, new NotifyCollectionChangedEventArgs(NotifyCollectionChangedAction.Remove, removed, index));
                break;

            default:
                _rows = Read();
                _handlers?.Invoke(this, new NotifyCollectionChangedEventArgs(NotifyCollectionChangedAction.Reset));
                break;
        }
    }
}
