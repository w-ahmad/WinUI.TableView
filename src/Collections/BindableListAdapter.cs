#if WINDOWS
using System.Collections;
using System.Collections.Specialized;
using System.Runtime.InteropServices;
using WinRT;

namespace WinUI.TableView.Collections;

/// <summary>
/// Presents a .NET collection to a WinUI items control when CsWinRT has no marshaling code for the collection's type.
/// </summary>
/// <remarks>
/// With <c>PublishAot</c>, a collection type the app never passes to WinRT itself gets no WinRT interfaces, and WinUI
/// rejects it as an items source with E_INVALIDARG.
/// </remarks>
internal sealed partial class BindableListAdapter : IList, INotifyCollectionChanged
{
    private static readonly Guid IID_IBindableIterable = new("036D2C08-DF29-41AF-8AA2-D774BE62BA6F");

    private readonly IList _items;
    private NotifyCollectionChangedEventHandler? _collectionChanged;

    private BindableListAdapter(object source, IList items, bool isCopy)
    {
        Source = source;
        _items = items;
        IsCopy = isCopy;
    }

    /// <summary>
    /// Gets the collection this adapter presents.
    /// </summary>
    public object Source { get; }

    /// <summary>
    /// Gets whether the adapter holds a copy of a source that is not a list, made when the adapter was created.
    /// </summary>
    public bool IsCopy { get; }

    /// <summary>
    /// Returns <paramref name="source"/> when WinUI can use it as an items source, otherwise an adapter over it.
    /// </summary>
    public static object? AdaptIfNeeded(object? source)
    {
        if (source is not IEnumerable enumerable || source is string || source is IWinRTObject || IsBindable(source))
        {
            return source;
        }

        return Create(enumerable);
    }

    /// <summary>
    /// Creates an adapter over <paramref name="source"/>, copying it when it is not a list.
    /// </summary>
    internal static BindableListAdapter Create(IEnumerable source)
    {
        if (source is IList list)
        {
            return new BindableListAdapter(source, list, isCopy: false);
        }

        var items = source is ICollection collection ? new List<object?>(collection.Count) : new List<object?>();

        foreach (var item in source)
        {
            items.Add(item);
        }

        return new BindableListAdapter(source, items, isCopy: true);
    }

    private static bool IsBindable(object source)
    {
        try
        {
            using var reference = ComWrappersSupport.CreateCCWForObject(source);

            if (reference.TryAs(IID_IBindableIterable, out var pointer) >= 0)
            {
                Marshal.Release(pointer);
                return true;
            }
        }
        catch (Exception)
        {
            // No wrapper could be made at all: the adapter is needed all the more.
        }

        return false;
    }

    /// <inheritdoc/>
    public event NotifyCollectionChangedEventHandler? CollectionChanged
    {
        add
        {
            // The source holds the adapter only while something listens to the adapter.
            if (_collectionChanged is null && _items is INotifyCollectionChanged notifying)
            {
                notifying.CollectionChanged += OnSourceCollectionChanged;
            }

            _collectionChanged += value;
        }
        remove
        {
            _collectionChanged -= value;

            if (_collectionChanged is null && _items is INotifyCollectionChanged notifying)
            {
                notifying.CollectionChanged -= OnSourceCollectionChanged;
            }
        }
    }

    private void OnSourceCollectionChanged(object? sender, NotifyCollectionChangedEventArgs e)
    {
        _collectionChanged?.Invoke(this, e);
    }

    /// <inheritdoc/>
    public object? this[int index]
    {
        get => _items[index];
        set => throw new NotSupportedException();
    }

    /// <inheritdoc/>
    public int Count => _items.Count;

    /// <inheritdoc/>
    public bool IsFixedSize => false;

    /// <inheritdoc/>
    public bool IsReadOnly => true;

    /// <inheritdoc/>
    public bool IsSynchronized => false;

    /// <inheritdoc/>
    public object SyncRoot => this;

    /// <inheritdoc/>
    public IEnumerator GetEnumerator() => _items.GetEnumerator();

    /// <inheritdoc/>
    public bool Contains(object? value) => _items.Contains(value);

    /// <inheritdoc/>
    public int IndexOf(object? value) => _items.IndexOf(value);

    /// <inheritdoc/>
    public void CopyTo(Array array, int index) => _items.CopyTo(array, index);

    /// <inheritdoc/>
    public int Add(object? value) => throw new NotSupportedException();

    /// <inheritdoc/>
    public void Clear() => throw new NotSupportedException();

    /// <inheritdoc/>
    public void Insert(int index, object? value) => throw new NotSupportedException();

    /// <inheritdoc/>
    public void Remove(object? value) => throw new NotSupportedException();

    /// <inheritdoc/>
    public void RemoveAt(int index) => throw new NotSupportedException();
}
#endif
