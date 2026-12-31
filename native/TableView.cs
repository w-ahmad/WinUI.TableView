using Microsoft.UI.Dispatching;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Data;
using System.Collections.ObjectModel;
using System.Runtime.CompilerServices;
using Windows.Foundation;
using Windows.Foundation.Collections;
using Core = global::WinUI.TableView;

namespace WinUI.TableView.Native;

/// <summary>
/// The table view for apps that are not written in .NET. It hosts a <see cref="Core.TableView"/> and forwards its members.
/// </summary>
public sealed partial class TableView : UserControl
{
    private static readonly DependencyProperty[] _controlProperties =
    [
        BackgroundProperty, BorderBrushProperty, BorderThicknessProperty, CornerRadiusProperty, PaddingProperty,
    ];

    private static readonly ConditionalWeakTable<Core.TableView, TableView> _tables = [];
    private static readonly Type[] _nullableTypes = [typeof(int), typeof(long), typeof(double), typeof(bool), typeof(DateTimeOffset), typeof(TimeSpan)];

    private readonly Core.TableView _table = new() { AutoGenerateColumns = false };
    private readonly Dictionary<string, RowIndexValueProvider> _valueProviders = new(StringComparer.Ordinal);
    private const string NoPath = "WinUI.TableView.Native: no such path";
    private readonly Dictionary<string, BindingProbe> _probes = new(StringComparer.Ordinal);
    private readonly Dictionary<string, BindingProbe> _pathProbes = new(StringComparer.Ordinal);
    private BindingWriter? _writer;
    private RowHandleCollection? _rows;
    private Dictionary<RowHandle, object> _kept = [];
    private Dictionary<RowHandle, object> _keptBefore = [];
    private IObservableVector<object>? _itemsSource;
    private IObservableVector<object>? _typedItemsSource;
    private DependencyProperty? _syncing;
    private object? _syncingValue;

    /// <summary>Initializes a new instance of the <see cref="TableView"/> class.</summary>
    public TableView()
    {
        // A .NET app sets this up at startup; without it code after an await would run off the UI thread.
        if (SynchronizationContext.Current is null && DispatcherQueue.GetForCurrentThread() is { } queue)
        {
            SynchronizationContext.SetSynchronizationContext(new DispatcherQueueSynchronizationContext(queue));
        }

        _tables.Add(_table, this);
        _table.RowItemResolver = Rows.Resolve;
        _table.SortMemberValueReader = ReadValue;

        Columns = new Collection<ITableViewColumn>(new ColumnList(_table));
        SortDescriptions = new Collection<SortDescription>(new SortDescriptionList(this));
        GroupDescriptions = new Collection<GroupDescription>(new GroupDescriptionList(this));
        FilterDescriptions = new Collection<FilterDescription>(new FilterDescriptionList(this));
        ConditionalCellStyles = ConditionalCellStyleList.Create(() => _table.ConditionalCellStyles);
        Items = new RowList(this, () => _table.Items);
        SelectedItems = new RowList(this, () => _table.SelectedItems);

        _table.SelectionChanged += (_, e) => OnSelectionChanged(e);
        _table.IsReadOnlyChanged += (_, _) => IsReadOnlyChanged?.Invoke(this, null);
        _table.CurrentCellChanged += (_, _) => CurrentCellChanged?.Invoke(this, null);
        InitializeForwarding();

        foreach (var property in _controlProperties)
        {
            RegisterPropertyChangedCallback(property, (_, changed) => _table.SetValue(changed, GetValue(changed)));
        }

        Content = _table;
    }

    /// <summary>Identifies the <see cref="ItemsSource"/> dependency property.</summary>
    public static DependencyProperty ItemsSourceProperty { get; } = DependencyProperty.Register(
        nameof(ItemsSource), typeof(IObservableVector<object>), typeof(TableView), new PropertyMetadata(null, (d, e) => ((TableView)d).OnItemsSourceChanged(e.NewValue)));

    /// <summary>
    /// Gets or sets the rows. The table follows the vector as rows are added, removed and replaced.
    /// </summary>
    public IObservableVector<object>? ItemsSource
    {
        get => _itemsSource;
        set
        {
            // Under Native AOT only this typed value can be read as a vector; the boxed one in the property store cannot.
            _typedItemsSource = value;
            SetValue(ItemsSourceProperty, value);
            _typedItemsSource = null;
        }
    }

    /// <inheritdoc cref="Core.TableView.Columns"/>
    public IList<ITableViewColumn> Columns { get; }

    /// <inheritdoc cref="Core.TableView.SortDescriptions"/>
    public IList<SortDescription> SortDescriptions { get; }

    /// <inheritdoc cref="Core.TableView.GroupDescriptions"/>
    public IList<GroupDescription> GroupDescriptions { get; }

    /// <inheritdoc cref="Core.TableView.FilterDescriptions"/>
    public IList<FilterDescription> FilterDescriptions { get; }

    /// <inheritdoc cref="Core.TableView.ConditionalCellStyles"/>
    public IList<TableViewConditionalCellStyle> ConditionalCellStyles { get; }

    /// <inheritdoc cref="Core.TableView.Items"/>
    public IList<object> Items { get; }

    /// <inheritdoc cref="Core.TableView.SelectedItems"/>
    public IList<object> SelectedItems { get; }

    /// <inheritdoc cref="Core.TableView.SelectionChanged"/>
    public event SelectionChangedEventHandler? SelectionChanged;

    /// <inheritdoc cref="Core.TableView.IsReadOnlyChanged"/>
    public event TypedEventHandler<TableView, object?>? IsReadOnlyChanged;

    /// <inheritdoc cref="Core.TableView.CurrentCellChanged"/>
    public event TypedEventHandler<TableView, object?>? CurrentCellChanged;

    internal Core.TableView Inner => _table;

    /// <summary>
    /// Sets the function that returns the value of a property path for a row index. Sorting, filtering, grouping and
    /// copying then read that path through it, which is much faster than reading it through a binding.
    /// </summary>
    /// <param name="propertyPath">The property path, as columns and descriptions name it.</param>
    /// <param name="provider">The function, or <see langword="null"/> to go back to reading through a binding.</param>
    public void SetValueProvider(string propertyPath, RowIndexValueProvider? provider)
    {
        if (provider is null)
        {
            _valueProviders.Remove(propertyPath);
        }
        else
        {
            _valueProviders[propertyPath] = provider;
        }
    }

    internal static TableView? From(Core.TableView? inner) => inner is not null && _tables.TryGetValue(inner, out var table) ? table : null;

    // Below the first level of a tree the table holds the rows themselves, which no stand-in names.
    internal object? ToViewItem(object? row) => row is null or RowHandle ? row : _rows?.HandleOf(row) ?? (_table.IsHierarchical ? row : null);

    internal object? ReadValue(object item, string path)
    {
        if (item is RowHandle handle)
        {
            if (handle.Index >= 0 && _valueProviders.TryGetValue(path, out var provider))
            {
                return provider(handle.Index);
            }

            if (handle.Item is not { } row)
            {
                return null;
            }

            item = row;
        }

        return Probe(path).Read(item);
    }

    internal bool WriteValue(object item, string path, object? value)
    {
        if (Rows.Unwrap(item) is not { } row) return false;

        var probe = Probe(path);
        var before = probe.Read(row);

        // Text that does not fit is not written; empty text may clear a nullable.
        if (value is string { Length: > 0 } text && before is not null and not string && IsParsedHere(before.GetType())
            && !Core.Extensions.ObjectExtensions.TryConvertValue(text, before.GetType(), out value, out _))
        {
            return false;
        }

        (_writer ??= new BindingWriter()).Write(row, path, value);

        return WasWritten(probe.Read(row), value, before, row, path)
            || (before is null && value is string { Length: > 0 } unparsed && WriteParsed(probe, row, path, unparsed));
    }

    // An empty nullable does not say its type, so the types the text can stand for are tried in turn.
    private bool WriteParsed(BindingProbe probe, object row, string path, string text)
    {
        foreach (var type in _nullableTypes)
        {
            if (Core.Extensions.ObjectExtensions.TryConvertValue(text, type, out var parsed, out _))
            {
                _writer!.Write(row, path, parsed);

                if (Equals(probe.Read(row), parsed)) return true;
            }
        }

        return false;
    }

    private BindingProbe Probe(string path)
    {
        if (!_probes.TryGetValue(path, out var probe))
        {
            _probes[path] = probe = new BindingProbe(path);
        }

        return probe;
    }

    // A binding hands out its fallback only when it cannot follow the path.
    private bool HasPath(object row, string path)
    {
        if (!_pathProbes.TryGetValue(path, out var probe))
        {
            _pathProbes[path] = probe = new BindingProbe(path, NoPath);
        }

        return probe.Read(row) as string != NoPath;
    }

    private static bool IsParsedHere(Type type)
    {
        return type.IsPrimitive || type.IsEnum || type == typeof(decimal) || type == typeof(DateTimeOffset)
            || type == typeof(DateTime) || type == typeof(TimeSpan) || type == typeof(Guid);
    }

    // A binding does not say whether it wrote, so the property is read back.
    private bool WasWritten(object? now, object? value, object? before, object row, string path)
    {
        // Nothing there: an empty value was taken only if the path leads to a property at all.
        if (now is null) return value is null or string { Length: 0 } && HasPath(row, path);

        if (Equals(now, value)) return true;

        // A setter may adjust the value, so a change counts as written too.
        return !Equals(now, before)
            || (Core.Extensions.ObjectExtensions.TryConvertValue(value, now.GetType(), out var converted, out _) && Equals(now, converted));
    }

    private void OnSelectionChanged(SelectionChangedEventArgs e)
    {
        // Read before the rows that were deselected are let go.
        var removed = Rows.Unwrap(this, e.RemovedItems);
        var added = Rows.Unwrap(this, e.AddedItems);

        KeepSelectedRows();
        SelectionChanged?.Invoke(this, new SelectionChangedEventArgs(removed, added));
    }

    // Holds the rows of a small selection, to name one that leaves the vector.
    private void KeepSelectedRows()
    {
        var selected = _table.SelectedItems;
        (_kept, _keptBefore) = (_keptBefore, _kept);

        if (selected.Count <= Rows.KeptRowLimit)
        {
            foreach (var item in selected)
            {
                if (item is RowHandle { Index: >= 0 } handle && (_keptBefore.TryGetValue(handle, out var row) || (row = handle.Item) is not null))
                {
                    _kept[handle] = row;
                }
            }
        }

        _keptBefore.Clear();
    }

    internal object? KeptRow(RowHandle handle) => _kept.GetValueOrDefault(handle);

    internal int KeptRowCount => _kept.Count;

    private void OnItemsSourceChanged(object? newValue)
    {
        var source = _typedItemsSource ?? newValue as IObservableVector<object>;

        _rows?.Detach();
        _itemsSource = source;
        _rows = source is null ? null : new RowHandleCollection(source) { Table = this };
        _table.ItemsSource = _rows;
    }

    // Brings a dependency property of the component in line with the table's value.
    private void Sync(DependencyProperty property, object? value)
    {
        if (Equals(GetValue(property), value)) return;

        var (outer, outerValue) = (_syncing, _syncingValue);
        (_syncing, _syncingValue) = (property, value);

        try
        {
            SetValue(property, value);
        }
        finally
        {
            (_syncing, _syncingValue) = (outer, outerValue);
        }
    }

    // The change a sync made itself; another value set meanwhile still goes to the table.
    private bool IsSyncing(DependencyProperty property, object? value) => _syncing == property && Equals(value, _syncingValue);

    // Cleared, not set by a style: no local value, and the default again.
    private bool IsCleared(DependencyProperty property, object? value)
    {
        return ReadLocalValue(property) == DependencyProperty.UnsetValue && Equals(value, property.GetMetadata(typeof(TableView)).DefaultValue);
    }

    private static T? DefaultOf<T>(DependencyProperty property) => property.GetMetadata(typeof(Core.TableView)).DefaultValue is T value ? value : default;

    // Reads a property path of a row the way a cell does, for rows that have no .NET properties.
    private sealed class BindingProbe
    {
        private readonly ContentControl _probe = new();

        internal BindingProbe(string path, object? fallback = null)
        {
            _probe.SetBinding(ContentControl.ContentProperty, new Binding { Path = new PropertyPath(path), Mode = BindingMode.OneTime, FallbackValue = fallback });
        }

        internal object? Read(object item)
        {
            _probe.DataContext = item;
            var value = _probe.Content;
            _probe.DataContext = null;

            return value;
        }
    }

    // Writes a property path of a row through a two-way binding.
    private sealed class BindingWriter
    {
        private readonly TextBox _text = new();
        private readonly ContentControl _value = new();
        private string? _textPath;
        private string? _valuePath;

        internal void Write(object row, string path, object? value)
        {
            if (value is string or null)
            {
                Bind(_text, TextBox.TextProperty, ref _textPath, path);
                _text.DataContext = row;
                _text.Text = value as string ?? string.Empty;
                _text.DataContext = null;
            }
            else
            {
                Bind(_value, ContentControl.ContentProperty, ref _valuePath, path);
                _value.DataContext = row;
                _value.Content = value;
                _value.DataContext = null;
            }
        }

        private static void Bind(FrameworkElement target, DependencyProperty property, ref string? bound, string path)
        {
            if (bound == path) return;

            bound = path;
            target.SetBinding(property, new Binding
            {
                Path = new PropertyPath(path),
                Mode = BindingMode.TwoWay,
                UpdateSourceTrigger = UpdateSourceTrigger.PropertyChanged,
            });
        }
    }
}
