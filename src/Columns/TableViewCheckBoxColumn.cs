using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Controls.Primitives;
using System;

namespace WinUI.TableView;

/// <summary>
/// Represents a column in a TableView that displays a CheckBox.
/// </summary>
/// <remarks>Click the control or press Space to toggle it. Press F2 to begin editing without toggling.</remarks>
[StyleTypedProperty(Property = nameof(ElementStyle), StyleTargetType = typeof(CheckBox))]
public partial class TableViewCheckBoxColumn : TableViewBoundColumn
{
    /// <summary>
    /// Initializes a new instance of the TableViewCheckBoxColumn class.
    /// </summary>
    public TableViewCheckBoxColumn()
    {
        UseSingleElement = true;
    }

    /// <summary>
    /// Generates a CheckBox element for the cell.
    /// </summary>
    /// <param name="cell">The cell for which the element is generated.</param>
    /// <param name="dataItem">The data item associated with the cell.</param>
    /// <returns>A CheckBox element.</returns>
    public override FrameworkElement GenerateElement(TableViewCell cell, object? dataItem)
    {
        var checkBox = new CheckBox();

        checkBox.SetBinding(ToggleButton.IsCheckedProperty, Binding);
        cell.UpdateElementInteractionState(this, checkBox);

        return checkBox;
    }

    /// <inheritdoc/>
    internal override Style? GetDefaultElementStyle(FrameworkElement element) => element is CheckBox ? TableViewColumnStyles.CheckBox : null;

    /// <inheritdoc/>
    public override FrameworkElement GenerateEditingElement(TableViewCell cell, object? dataItem)
    {
        throw new NotImplementedException();
    }

    /// <inheritdoc/>
    public override void UpdateElementState(TableViewCell cell, object? dataItem)
    {
        if (cell?.Content is CheckBox checkBox)
        {
            cell.UpdateElementInteractionState(this, checkBox);
        }
    }

    /// <inheritdoc/>
    protected internal override object? PrepareCellForEdit(TableViewCell cell, RoutedEventArgs routedEvent)
    {
        if (cell.Content is CheckBox checkBox)
        {
            return checkBox.IsChecked;
        }

        return base.PrepareCellForEdit(cell, routedEvent);
    }

    /// <inheritdoc/>
    protected internal override void EndCellEditing(TableViewCell cell, object? dataItem, TableViewEditAction editAction, object? uneditedValue)
    {
        if (cell.Content is CheckBox checkBox)
        {
            if (editAction == TableViewEditAction.Commit)
            {
                var bindingExpression = checkBox.GetBindingExpression(CheckBox.IsCheckedProperty);
                bindingExpression?.UpdateSource();
            }
        }
    }

    /// <inheritdoc/>
    internal override string? GetFindText(object? dataItem) => null; // shows no text

    /// <inheritdoc/>
    internal override bool SetFindText(object? dataItem, string text) => false;
}
