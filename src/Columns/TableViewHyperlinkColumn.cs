using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Data;
using System;
using WinUI.TableView.Extensions;

namespace WinUI.TableView;

/// <summary>
/// Represents a column in a TableView that displays a HyperlinkButton.
/// </summary>
[StyleTypedProperty(Property = nameof(ElementStyle), StyleTargetType = typeof(HyperlinkButton))]
[StyleTypedProperty(Property = nameof(EditingElementStyle), StyleTargetType = typeof(TextBox))]
public partial class TableViewHyperlinkColumn : TableViewTextColumn
{
    /// <summary>
    /// Generates a HyperlinkButton element for the cell.
    /// </summary>
    /// <param name="cell">The cell for which the element is generated.</param>
    /// <param name="dataItem">The data item associated with the cell.</param>
    /// <returns>A HyperlinkButton element.</returns>
    public override FrameworkElement GenerateElement(TableViewCell cell, object? dataItem)
    {
        var hyperlinkButton = new HyperlinkButton();

        if (ElementStyle is null)
        {
            hyperlinkButton.Margin = new Thickness(2, 0, 2, 0);
            hyperlinkButton.HorizontalAlignment = HorizontalAlignment.Stretch;
            hyperlinkButton.HorizontalContentAlignment = HorizontalAlignment.Left;
        }

        // Bind NavigateUri to the main Binding property
        hyperlinkButton.SetBinding(HyperlinkButton.NavigateUriProperty, Binding);

        // Bind Content to ContentBinding if set, otherwise use the NavigateUri
        var contentBinding = ContentBinding ?? Binding;
        hyperlinkButton.SetBinding(ContentControl.ContentProperty, contentBinding);

        return hyperlinkButton;
    }

    /// <summary>
    /// Gets or sets the binding for the hyperlink content.
    /// If not set, the NavigateUri binding will be used for the content.
    /// </summary>
    public Binding? ContentBinding { get; set; }

    /// <inheritdoc/>
    internal override string? GetFindText(object? dataItem)
    {
        if (dataItem is null || ContentBinding is not { } contentBinding)
        {
            return base.GetFindText(dataItem);
        }

        // Reading the path makes a WinRT object each time, so it is read once per binding, not per cell.
        if (!ReferenceEquals(contentBinding, _contentGetterBinding) || (_contentGetter is null && dataItem.GetType() != _contentGetterItemType))
        {
            var path = contentBinding.Path?.Path;

            _contentGetterBinding = contentBinding;
            _contentGetterItemType = dataItem.GetType();
            _contentGetter = string.IsNullOrWhiteSpace(path) ? null : dataItem.GetCompiledValueGetter(path!);
        }

        var value = _contentGetter is null ? dataItem : _contentGetter(dataItem);

        if (contentBinding.Converter is { } converter)
        {
            value = converter.Convert(value, typeof(object), contentBinding.ConverterParameter, contentBinding.ConverterLanguage);
        }

        return value?.ToString();
    }

    /// <inheritdoc/>
    internal override bool SetFindText(object? dataItem, string text)
    {
        // The text of a link with content of its own is not the link, so it cannot be written back to it.
        return ContentBinding is null && base.SetFindText(dataItem, text);
    }

    private Func<object, object?>? _contentGetter;
    private Binding? _contentGetterBinding;
    private Type? _contentGetterItemType;
}