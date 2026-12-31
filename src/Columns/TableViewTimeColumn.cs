using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Data;
using System;
using WinUI.TableView.Controls;
using WinUI.TableView.Extensions;
using WinUI.TableView.Helpers;

namespace WinUI.TableView;

/// <summary>
/// Represents a column in a TableView that displays time.
/// </summary>
[StyleTypedProperty(Property = nameof(ElementStyle), StyleTargetType = typeof(TextBlock))]
[StyleTypedProperty(Property = nameof(EditingElementStyle), StyleTargetType = typeof(TableViewTimePicker))]
public partial class TableViewTimeColumn : TableViewBoundColumn
{
    /// <summary>
    /// Initializes a new instance of the TableViewTimeColumn class.
    /// </summary>
    public TableViewTimeColumn()
    {
#if WINDOWS
        var clocks = Windows.System.UserProfile.GlobalizationPreferences.Clocks;
        ClockIdentifier = clocks.Count > 0 ? clocks[0] : "24HourClock";
#else
        ClockIdentifier = Windows.Globalization.DateTimeFormatting.DateTimeFormatter.ShortTime.Clock;
#endif
    }

    /// <summary>
    /// Generates a TextBlock element for the cell.
    /// </summary>
    /// <param name="cell">The cell for which the element is generated.</param>
    /// <param name="dataItem">The data item associated with the cell.</param>
    /// <returns>A TextBlock element.</returns>
    public override FrameworkElement GenerateElement(TableViewCell cell, object? dataItem)
    {
        var textBlock = new TextBlock();

        if (ElementStyle is null)
        {
            textBlock.Margin = new Thickness(12, 0, 12, 0);
        }

        textBlock.SetValue(DateTimeFormatHelper.FormatProperty, ClockIdentifier);
        textBlock.SetBinding(DateTimeFormatHelper.ValueProperty, Binding);

        return textBlock;
    }

    /// <inheritdoc/>
    internal override string? GetFindText(object? dataItem)
    {
        return DateTimeFormatHelper.FormatFindText(GetDisplayValue(dataItem), ClockIdentifier);
    }

    /// <inheritdoc/>
    internal override void UpdateElementFormat(TableViewCell cell)
    {
        if (cell.Content is TextBlock textBlock)
        {
            textBlock.SetValue(DateTimeFormatHelper.FormatProperty, ClockIdentifier);
        }
    }

    /// <summary>
    /// Generates a TableViewTimePicker element for editing the cell.
    /// </summary>
    /// <param name="cell">The cell for which the editing element is generated.</param>
    /// <param name="dataItem">The data item associated with the cell.</param>
    /// <returns>A TableViewTimePicker element.</returns>
    public override FrameworkElement GenerateEditingElement(TableViewCell cell, object? dataItem)
    {
        var timePicker = new TableViewTimePicker
        {
            ClockIdentifier = ClockIdentifier,
            MinuteIncrement = MinuteIncrement,
            PlaceholderText = PlaceholderText ?? TableViewLocalizedStrings.TimePickerPlaceholder,
            SourceType = GetSourcePropertyType(dataItem),
        };

        if (EditingElementStyle is null)
        {
            timePicker.VerticalAlignment = VerticalAlignment.Stretch;
            timePicker.HorizontalAlignment = HorizontalAlignment.Stretch;
        }

        timePicker.SetBinding(TableViewTimePicker.SelectedTimeProperty, Binding);

        return timePicker;
    }

    /// <inheritdoc/>
    protected internal override object? PrepareCellForEdit(TableViewCell cell, RoutedEventArgs routedEvent)
    {
        if (cell.Content is TableViewTimePicker timePicker)
        {
            return timePicker.SelectedTime;
        }

        return base.PrepareCellForEdit(cell, routedEvent);
    }

    /// <inheritdoc/>
    protected internal override void EndCellEditing(TableViewCell cell, object? dataItem, TableViewEditAction editAction, object? uneditedValue)
    {
        if (cell.Content is TableViewTimePicker timePicker)
        {
            if (editAction == TableViewEditAction.Commit)
            {
                var bindingExpression = timePicker.GetBindingExpression(TableViewTimePicker.SelectedTimeProperty);
                bindingExpression?.UpdateSource();
            }
        }
    }

    /// <summary>
    /// Gets the type of the source property.
    /// </summary>
    /// <param name="dataItem">The data item associated with the cell.</param>
    /// <returns>The type of the source property.</returns>
    private Type? GetSourcePropertyType(object? dataItem)
    {
        if (Binding is not null && dataItem is not null)
        {
            var type = dataItem.GetType();

            if (!string.IsNullOrEmpty(PropertyPath))
            {
                var propertyInfo = type.GetProperty(PropertyPath);
                if (propertyInfo is not null)
                {
                    type = propertyInfo.PropertyType;
                }
            }

            if (type.IsTimeSpan() || type.IsTimeOnly() || type.IsDateTime() || type.IsDateTimeOffset())
            {
                return type;
            }
        }

        return typeof(TimeSpan);
    }

    /// <summary>
    /// Gets or sets the clock identifier for the time picker.
    /// </summary>
    public string ClockIdentifier
    {
        get => (string)GetValue(ClockIdentifierProperty);
        set => SetValue(ClockIdentifierProperty, value);
    }

    /// <summary>
    /// Gets or sets the minute increment for the time picker.
    /// </summary>
    public int MinuteIncrement
    {
        get => (int)GetValue(MinuteIncrementProperty);
        set => SetValue(MinuteIncrementProperty, value);
    }

    /// <summary>
    /// Gets or sets the placeholder text for the time picker.
    /// </summary>
    public string? PlaceholderText
    {
        get => (string?)GetValue(PlaceholderTextProperty);
        set => SetValue(PlaceholderTextProperty, value);
    }

    /// <summary>
    /// Identifies the MinuteIncrement dependency property.
    /// </summary>
    public static readonly DependencyProperty MinuteIncrementProperty = DependencyProperty.Register(nameof(MinuteIncrement), typeof(int), typeof(TableViewTimeColumn), new PropertyMetadata(1));

    /// <summary>
    /// Identifies the ClockIdentifier dependency property.
    /// </summary>
    public static readonly DependencyProperty ClockIdentifierProperty = DependencyProperty.Register(nameof(ClockIdentifier), typeof(string), typeof(TableViewTimeColumn), new PropertyMetadata(default, OnClockIdentifierChanged));

    /// <summary>
    /// Handles changes to the ClockIdentifier property.
    /// </summary>
    private static void OnClockIdentifierChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        if (d is TableViewTimeColumn column)
        {
            column.OwningCollection?.HandleColumnPropertyChanged(column, nameof(ClockIdentifier));
        }
    }

    /// <summary>
    /// Identifies the PlaceholderText dependency property.
    /// </summary>
    public static readonly DependencyProperty PlaceholderTextProperty = DependencyProperty.Register(nameof(PlaceholderText), typeof(string), typeof(TableViewTimeColumn), new PropertyMetadata(null));


}
