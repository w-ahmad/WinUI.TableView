using Microsoft.UI.Xaml.Data;
using System.Diagnostics;
using Core = global::WinUI.TableView;

namespace WinUI.TableView.Native;

// Reads and writes a column's values through the native table, because its rows have no .NET properties.
internal sealed class ColumnValues
{
    private Core.TableView? _inner;
    private TableView? _table;
    private Binding? _contentBinding;
    private string? _contentPath;
    private Binding? _clipboardBinding;
    private string? _clipboardPath;

    internal bool TryGetCellContent(Core.TableView? inner, Binding? binding, object? item, out object? value)
    {
        return TryRead(inner, binding, ref _contentBinding, ref _contentPath, item, out value);
    }

    internal bool TryGetClipboardContent(Core.TableView? inner, Binding? binding, object? item, out object? value)
    {
        return TryRead(inner, binding, ref _clipboardBinding, ref _clipboardPath, item, out value);
    }

    internal bool TrySetClipboardContent(Core.TableView? inner, Binding? binding, object? item, object? value, out bool written)
    {
        written = false;

        if (item is null || binding is null || Table(inner) is not { } table) return false;

        try
        {
            if (binding.Path?.Path is not { Length: > 0 } path) return false;

            if (binding.Converter is { } converter)
            {
                value = converter.ConvertBack(value, typeof(object), binding.ConverterParameter, binding.ConverterLanguage);
            }

            written = table.WriteValue(item, path, value);
        }
        catch (Exception ex)
        {
            Debug.WriteLine($"TableViewColumn: SetClipboardContent failed: {ex}");
        }

        return true;
    }

    private bool TryRead(Core.TableView? inner, Binding? binding, ref Binding? cachedBinding, ref string? cachedPath, object? item, out object? value)
    {
        value = null;

        if (item is null || binding is null || Table(inner) is not { } table) return false;

        // The path of a binding is two interop calls away, so it is kept per binding.
        if (!ReferenceEquals(binding, cachedBinding))
        {
            cachedBinding = binding;
            cachedPath = binding.Path?.Path;
        }

        if (string.IsNullOrWhiteSpace(cachedPath)) return false;

        value = table.ReadValue(item, cachedPath);

        if (binding.Converter is { } converter)
        {
            value = converter.Convert(value, typeof(object), binding.ConverterParameter, binding.ConverterLanguage);
        }

        return true;
    }

    private TableView? Table(Core.TableView? inner)
    {
        if (!ReferenceEquals(inner, _inner))
        {
            _inner = inner;
            _table = TableView.From(inner);
        }

        return _table;
    }
}
