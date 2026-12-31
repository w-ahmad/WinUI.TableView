using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Controls.Primitives;
using Microsoft.UI.Xaml.Data;
using Microsoft.UI.Xaml.Media;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Runtime.CompilerServices;
using System.Threading.Tasks;
using WinUI.TableView.Extensions;
using WinUI.TableView.Helpers;
using WinUI.TableView.Selection;

namespace WinUI.TableView;

/// <summary>
/// Partial class for TableView that contains dependency properties and related methods.
/// </summary>
public partial class TableView
{
    /// <summary>
    /// Identifies the ItemsSource dependency property.
    /// </summary>
    public static readonly DependencyProperty ItemsSourceProperty = DependencyProperty.Register(nameof(ItemsSource), typeof(object), typeof(TableView), new PropertyMetadata(null, OnItemsSourceChanged));

    /// <summary>
    /// Identifies the SelectionMode dependency property.
    /// </summary>
    public static readonly DependencyProperty SelectionModeProperty = DependencyProperty.Register(nameof(SelectionMode), typeof(ListViewSelectionMode), typeof(TableView), new PropertyMetadata(ListViewSelectionMode.Extended, OnSelectionModeChanged));

    /// <summary>
    /// Identifies the HeaderRowHeight dependency property.
    /// </summary>
    public static readonly DependencyProperty HeaderRowHeightProperty = DependencyProperty.Register(nameof(HeaderRowHeight), typeof(double), typeof(TableView), new PropertyMetadata(double.NaN));

    /// <summary>
    /// Identifies the HeaderRowMaxHeight dependency property.
    /// </summary>
    public static readonly DependencyProperty HeaderRowMaxHeightProperty = DependencyProperty.Register(nameof(HeaderRowMaxHeight), typeof(double), typeof(TableView), new PropertyMetadata(double.PositiveInfinity));

    /// <summary>
    /// Identifies the HeaderRowMinHeight dependency property.
    /// </summary>
    public static readonly DependencyProperty HeaderRowMinHeightProperty = DependencyProperty.Register(nameof(HeaderRowMinHeight), typeof(double), typeof(TableView), new PropertyMetadata(32d));

    /// <summary>
    /// Identifies the RowHeight dependency property.
    /// </summary>
    public static readonly DependencyProperty RowHeightProperty = DependencyProperty.Register(nameof(RowHeight), typeof(double), typeof(TableView), new PropertyMetadata(double.NaN, OnRowHeightChanged));

    /// <summary>
    /// Identifies the RowMaxHeight dependency property.
    /// </summary>
    public static readonly DependencyProperty RowMaxHeightProperty = DependencyProperty.Register(nameof(RowMaxHeight), typeof(double), typeof(TableView), new PropertyMetadata(double.PositiveInfinity, OnRowHeightChanged));

    /// <summary>
    /// Identifies the RowMinHeight dependency property.
    /// </summary>
    public static readonly DependencyProperty RowMinHeightProperty = DependencyProperty.Register(nameof(RowMinHeight), typeof(double), typeof(TableView), new PropertyMetadata(40d, OnRowHeightChanged));

    /// <summary>
    /// Identifies the ShowExportOptions dependency property.
    /// </summary>
    public static readonly DependencyProperty ShowExportOptionsProperty = DependencyProperty.Register(nameof(ShowExportOptions), typeof(bool), typeof(TableView), new PropertyMetadata(false, OnShowExportOptionsChanged));

    /// <summary>
    /// Identifies the AutoGenerateColumns dependency property.
    /// </summary>
    public static readonly DependencyProperty AutoGenerateColumnsProperty = DependencyProperty.Register(nameof(AutoGenerateColumns), typeof(bool), typeof(TableView), new PropertyMetadata(true, OnAutoGenerateColumnsChanged));

    /// <summary>
    /// Identifies the IsReadOnly dependency property.
    /// </summary>
    public static readonly DependencyProperty IsReadOnlyProperty = DependencyProperty.Register(nameof(IsReadOnly), typeof(bool), typeof(TableView), new PropertyMetadata(false, OnIsReadOnlyChanged));

    /// <summary>
    /// Identifies the CornerButtonMode dependency property.
    /// </summary>
    public static readonly DependencyProperty CornerButtonModeProperty = DependencyProperty.Register(nameof(CornerButtonMode), typeof(TableViewCornerButtonMode), typeof(TableView), new PropertyMetadata(TableViewCornerButtonMode.Options, OnCornerButtonModeChanged));

    /// <summary>
    /// Identifies the CanGroupColumns dependency property.
    /// </summary>
    public static readonly DependencyProperty CanGroupColumnsProperty = DependencyProperty.Register(nameof(CanGroupColumns), typeof(bool), typeof(TableView), new PropertyMetadata(true));

    /// <summary>
    /// Identifies the AreStickyGroupHeadersEnabled dependency property.
    /// </summary>
    public static readonly DependencyProperty AreStickyGroupHeadersEnabledProperty = DependencyProperty.Register(nameof(AreStickyGroupHeadersEnabled), typeof(bool), typeof(TableView), new PropertyMetadata(false, OnAreStickyGroupHeadersEnabledChanged));

    /// <summary>
    /// Identifies the DefaultGroupStyle dependency property.
    /// </summary>
    public static readonly DependencyProperty DefaultGroupStyleProperty = DependencyProperty.Register(nameof(DefaultGroupStyle), typeof(GroupStyle), typeof(TableView), new PropertyMetadata(null, OnDefaultGroupStyleChanged));

    /// <summary>
    /// Identifies the DefaultGroupState dependency property.
    /// </summary>
    public static readonly DependencyProperty DefaultGroupStateProperty = DependencyProperty.Register(nameof(DefaultGroupState), typeof(TableViewGroupState), typeof(TableView), new PropertyMetadata(TableViewGroupState.Collapsed, OnDefaultGroupStateChanged));

    /// <summary>
    /// Identifies the ShowGroupExpandCollapseButton dependency property.
    /// </summary>
    public static readonly DependencyProperty ShowGroupExpandCollapseButtonProperty = DependencyProperty.Register(nameof(ShowGroupExpandCollapseButton), typeof(bool), typeof(TableView), new PropertyMetadata(true, OnShowGroupExpandCollapseButtonChanged));

    /// <summary>
    /// Identifies the CanResizeColumns dependency property.
    /// </summary>
    public static readonly DependencyProperty CanResizeColumnsProperty = DependencyProperty.Register(nameof(CanResizeColumns), typeof(bool), typeof(TableView), new PropertyMetadata(true));

    /// <summary>
    /// Identifies the CanSortColumns dependency property.
    /// </summary>
    public static readonly DependencyProperty CanSortColumnsProperty = DependencyProperty.Register(nameof(CanSortColumns), typeof(bool), typeof(TableView), new PropertyMetadata(true, OnCanSortColumnsChanged));

    /// <summary>
    /// Identifies the CanFilterColumns dependency property.
    /// </summary>
    public static readonly DependencyProperty CanFilterColumnsProperty = DependencyProperty.Register(nameof(CanFilterColumns), typeof(bool), typeof(TableView), new PropertyMetadata(true, OnCanFilterColumnsChanged));

    /// <summary>
    /// Identifies the ShowSortableColumnIcon dependency property.
    /// </summary>
    public static readonly DependencyProperty ShowSortableColumnIconProperty = DependencyProperty.Register(nameof(ShowSortableColumnIcon), typeof(bool), typeof(TableView), new PropertyMetadata(false, OnShowSortableColumnIconChanged));

    /// <summary>
    /// Identifies the MinColumnWidth dependency property.
    /// </summary>
    public static readonly DependencyProperty MinColumnWidthProperty = DependencyProperty.Register(nameof(MinColumnWidth), typeof(double), typeof(TableView), new PropertyMetadata(50d, OnMinColumnWidthChanged));

    /// <summary>
    /// Identifies the MaxColumnWidth dependency property.
    /// </summary>
    public static readonly DependencyProperty MaxColumnWidthProperty = DependencyProperty.Register(nameof(MaxColumnWidth), typeof(double), typeof(TableView), new PropertyMetadata(double.PositiveInfinity, OnMaxColumnWidthChanged));

    /// <summary>
    /// Identifies the SelectionUnit dependency property.
    /// </summary>
    public static readonly DependencyProperty SelectionUnitProperty = DependencyProperty.Register(nameof(SelectionUnit), typeof(TableViewSelectionUnit), typeof(TableView), new PropertyMetadata(TableViewSelectionUnit.CellOrRow, OnSelectionUnitChanged));

    /// <summary>
    /// Identifies the HeaderGridLinesVisibility dependency property.
    /// </summary>
    public static readonly DependencyProperty HeaderGridLinesVisibilityProperty = DependencyProperty.Register(nameof(HeaderGridLinesVisibility), typeof(TableViewGridLinesVisibility), typeof(TableView), new PropertyMetadata(TableViewGridLinesVisibility.All, OnGridLinesPropertyChanged));

    /// <summary>
    /// Identifies the GridLinesVisibility dependency property.
    /// </summary>
    public static readonly DependencyProperty GridLinesVisibilityProperty = DependencyProperty.Register(nameof(GridLinesVisibility), typeof(TableViewGridLinesVisibility), typeof(TableView), new PropertyMetadata(TableViewGridLinesVisibility.All, OnGridLinesPropertyChanged));

    /// <summary>
    /// Identifies the HorizontalGridLinesStrokeThickness dependency property.
    /// </summary>
    public static readonly DependencyProperty HorizontalGridLinesStrokeThicknessProperty = DependencyProperty.Register(nameof(HorizontalGridLinesStrokeThickness), typeof(double), typeof(TableView), new PropertyMetadata(1d, OnGridLinesPropertyChanged));

    /// <summary>
    /// Identifies the VerticalGridLinesStrokeThickness dependency property.
    /// </summary>
    public static readonly DependencyProperty VerticalGridLinesStrokeThicknessProperty = DependencyProperty.Register(nameof(VerticalGridLinesStrokeThickness), typeof(double), typeof(TableView), new PropertyMetadata(1d, OnGridLinesPropertyChanged));

    /// <summary>
    /// Identifies the HorizontalGridLinesStroke dependency property.
    /// </summary>
    public static readonly DependencyProperty HorizontalGridLinesStrokeProperty = DependencyProperty.Register(nameof(HorizontalGridLinesStroke), typeof(Brush), typeof(TableView), new PropertyMetadata(default, OnGridLinesPropertyChanged));

    /// <summary>
    /// Identifies the VerticalGridLinesStroke dependency property.
    /// </summary>
    public static readonly DependencyProperty VerticalGridLinesStrokeProperty = DependencyProperty.Register(nameof(VerticalGridLinesStroke), typeof(Brush), typeof(TableView), new PropertyMetadata(default, OnGridLinesPropertyChanged));

    /// <summary>
    /// Identifies the AlternateRowForeground dependency property.
    /// </summary>
    public static readonly DependencyProperty AlternateRowForegroundProperty = DependencyProperty.Register(nameof(AlternateRowForeground), typeof(Brush), typeof(TableView), new PropertyMetadata(null, OnAlternateRowColorChanged));

    /// <summary>
    /// Identifies the AlternateRowBackground dependency property.
    /// </summary>
    public static readonly DependencyProperty AlternateRowBackgroundProperty = DependencyProperty.Register(nameof(AlternateRowBackground), typeof(Brush), typeof(TableView), new PropertyMetadata(null, OnAlternateRowColorChanged));

    /// <summary>
    /// Identifies the RowContextFlyout dependency property.
    /// </summary>
    public static readonly DependencyProperty RowContextFlyoutProperty = DependencyProperty.Register(nameof(RowContextFlyout), typeof(FlyoutBase), typeof(TableView), new PropertyMetadata(null));

    /// <summary>
    /// Identifies the CellContextFlyout dependency property.
    /// </summary>
    public static readonly DependencyProperty CellContextFlyoutProperty = DependencyProperty.Register(nameof(CellContextFlyout), typeof(FlyoutBase), typeof(TableView), new PropertyMetadata(null));
    /// <summary>
    /// Identifies the ColumnHeaderStyle dependency property.
    /// </summary>
    public static readonly DependencyProperty ColumnHeaderStyleProperty = DependencyProperty.Register(nameof(ColumnHeaderStyle), typeof(Style), typeof(TableView), new PropertyMetadata(null, OnColumnHeaderStyleChanged));

    /// <summary>
    /// Identifies the CellStyle dependency property.
    /// </summary>
    public static readonly DependencyProperty CellStyleProperty = DependencyProperty.Register(nameof(CellStyle), typeof(Style), typeof(TableView), new PropertyMetadata(null, OnCellStyleChanged));

    /// <summary>
    /// Identifies the CurrentCellSlot dependency property.
    /// </summary>
    public static readonly DependencyProperty CurrentCellSlotProperty = DependencyProperty.Register(nameof(CurrentCellSlot), typeof(TableViewCellSlot?), typeof(TableView), new PropertyMetadata(default, OnCurrentCellSlotChanged));

    /// <summary>
    /// Identifies the UseRightClickForColumnFilter dependency property.
    /// </summary>
    public static readonly DependencyProperty UseRightClickForColumnFilterProperty = DependencyProperty.Register(nameof(UseRightClickForColumnFilter), typeof(bool), typeof(TableView), new PropertyMetadata(false));

    /// <summary>
    /// Identifies the VerticalOffset dependency property.
    /// </summary>
    public static readonly DependencyProperty VerticalOffsetProperty = DependencyProperty.Register(nameof(VerticalOffset), typeof(double), typeof(TableView), new PropertyMetadata(0d));

    /// <summary>
    /// Identifies the HorizontalOffset dependency property.
    /// </summary>
    public static readonly DependencyProperty HorizontalOffsetProperty = DependencyProperty.Register(nameof(HorizontalOffset), typeof(double), typeof(TableView), new PropertyMetadata(0.0, OnHorizontalOffsetChanged));

    /// <summary>
    /// Identifies the RowHeaderActualWidth dependency property.
    /// </summary>
    public static readonly DependencyProperty RowHeaderActualWidthProperty = DependencyProperty.Register(nameof(RowHeaderActualWidth), typeof(double), typeof(TableView), new PropertyMetadata(0d, OnRowHeaderWidthChanged));

    /// <summary>
    /// Identifies the RowHeaderWidth dependency property.
    /// </summary>
    public static readonly DependencyProperty RowHeaderWidthProperty = DependencyProperty.Register(nameof(RowHeaderWidth), typeof(double), typeof(TableView), new PropertyMetadata(double.NaN, OnRowHeaderWidthChanged));

    /// <summary>
    /// Identifies the RowHeaderMinWidth dependency property.
    /// </summary>
    public static readonly DependencyProperty RowHeaderMinWidthProperty = DependencyProperty.Register(nameof(RowHeaderMinWidth), typeof(double), typeof(TableView), new PropertyMetadata(16d, OnRowHeaderWidthChanged));

    /// <summary>
    /// Identifies the RowHeaderMaxWidth dependency property.
    /// </summary>
    public static readonly DependencyProperty RowHeaderMaxWidthProperty = DependencyProperty.Register(nameof(RowHeaderMaxWidth), typeof(double), typeof(TableView), new PropertyMetadata(double.PositiveInfinity, OnRowHeaderWidthChanged));

    /// <summary>
    /// Identifies the HeadersVisibility dependency property.
    /// </summary>
    public static readonly DependencyProperty HeadersVisibilityProperty = DependencyProperty.Register(nameof(HeadersVisibility), typeof(TableViewHeadersVisibility), typeof(TableView), new PropertyMetadata(TableViewHeadersVisibility.All, OnRowHeadersVisibilityChanged));

    /// <summary>
    /// Identifies the ShowRowNumbers dependency property.
    /// </summary>
    public static readonly DependencyProperty ShowRowNumbersProperty = DependencyProperty.Register(nameof(ShowRowNumbers), typeof(bool), typeof(TableView), new PropertyMetadata(false, OnShowRowNumbersChanged));

    /// <summary>
    /// Identifies the RowNumberColumnWidth dependency property.
    /// </summary>
    public static readonly DependencyProperty RowNumberColumnWidthProperty = DependencyProperty.Register(nameof(RowNumberColumnWidth), typeof(double), typeof(TableView), new PropertyMetadata(0d, OnRowNumberColumnWidthChanged));

    /// <summary>
    /// Identifies the RowHeaderContent dependency property.
    /// </summary>
    public static readonly DependencyProperty RowHeaderTemplateProperty = DependencyProperty.Register(nameof(RowHeaderTemplate), typeof(DataTemplate), typeof(TableView), new PropertyMetadata(null, OnRowHeaderTemplateChanged));

    /// <summary>
    /// Identifies the RowHeaderTemplateSelector dependency property.
    /// </summary>
    public static readonly DependencyProperty RowHeaderTemplateSelectorProperty = DependencyProperty.Register(nameof(RowHeaderTemplateSelector), typeof(DataTemplateSelector), typeof(TableView), new PropertyMetadata(null, OnRowHeaderTemplateChanged));

    /// <summary>
    /// Identifies the ColumnAutoWidthMode dependency property.
    /// </summary>
    public static readonly DependencyProperty ColumnAutoWidthModeProperty = DependencyProperty.Register(nameof(ColumnAutoWidthMode), typeof(TableViewColumnAutoWidthMode), typeof(TableView), new PropertyMetadata(TableViewColumnAutoWidthMode.Both, OnColumnAutoWidthModeChanged));

    /// <summary>
    /// Identifies the ColumnResizeMode dependency property.
    /// </summary>
    public static readonly DependencyProperty ColumnResizeModeProperty = DependencyProperty.Register(nameof(ColumnResizeMode), typeof(TableViewColumnResizeMode), typeof(TableView), new PropertyMetadata(TableViewColumnResizeMode.Live));

    /// <summary>
    /// Identifies the FrozenColumnCount dependency property.
    /// </summary>
    public static readonly DependencyProperty FrozenColumnCountProperty = DependencyProperty.Register(nameof(FrozenColumnCount), typeof(int), typeof(TableView), new PropertyMetadata(0, OnFrozenColumnCountChanged));

    /// <summary>
    /// Identifies the RowDetailsVisibilityMode dependency property.
    /// </summary>
    public static readonly DependencyProperty RowDetailsVisibilityModeProperty = DependencyProperty.Register(nameof(RowDetailsVisibilityMode), typeof(TableViewRowDetailsVisibilityMode), typeof(TableView), new PropertyMetadata(TableViewRowDetailsVisibilityMode.VisibleWhenExpanded, OnRowDetailsVisibilityModeChanged));

    /// <summary>
    /// Identifies the RowDetailsTemplate dependency property.
    /// </summary>
    public static readonly DependencyProperty RowDetailsTemplateProperty = DependencyProperty.Register(nameof(RowDetailsTemplate), typeof(DataTemplate), typeof(TableView), new PropertyMetadata(null, OnRowDetailsTemplateChanged));

    /// <summary>
    /// Identifies the RowDetailsTemplateSelector dependency property.
    /// </summary>
    public static readonly DependencyProperty RowDetailsTemplateSelectorProperty = DependencyProperty.Register(nameof(RowDetailsTemplateSelector), typeof(DataTemplateSelector), typeof(TableView), new PropertyMetadata(null, OnRowDetailsTemplateChanged));

    /// <summary>
    /// Identifies the AreRowDetailsFrozen dependency property.
    /// </summary>
    public static readonly DependencyProperty AreRowDetailsFrozenProperty = DependencyProperty.Register(nameof(AreRowDetailsFrozen), typeof(bool), typeof(TableView), new PropertyMetadata(false, OnAreRowDetailsFrozen));

    /// <summary>
    /// Identifies the CellsVerticalOffset dependency property.
    /// </summary>
    public static readonly DependencyProperty CellsHorizontalOffsetProperty = DependencyProperty.Register(nameof(CellsHorizontalOffset), typeof(double), typeof(TableView), new PropertyMetadata(16d));

    /// <summary>
    /// Identifies the CanReorderColumns dependency property.
    /// </summary>
    public static readonly DependencyProperty CanReorderColumnsProperty = DependencyProperty.Register(nameof(CanReorderColumns), typeof(bool), typeof(TableView), new PropertyMetadata(true));

    /// <summary>
    /// Identifies the <see cref="ConditionalCellStyles"/> dependency property.
    /// </summary>
    public static readonly DependencyProperty ConditionalCellStylesProperty = DependencyProperty.Register(nameof(ConditionalCellStyles), typeof(IList<TableViewConditionalCellStyle>), typeof(TableView), new PropertyMetadata(default, OnConditionalCellStylesChanged));

    /// <summary>
    /// Identifies the <see cref="ShowFilterItemsCount"/> dependency property.
    /// </summary>
    public static readonly DependencyProperty ShowFilterItemsCountProperty = DependencyProperty.Register(nameof(ShowFilterItemsCount), typeof(bool), typeof(TableView), new PropertyMetadata(false));


    /// <summary>
    /// Identifies the <see cref="ForceRowOrCellSelectionOnContextRequested"/> dependency property.
    /// </summary>
    public static readonly DependencyProperty ForceRowOrCellSelectionOnContextRequestedProperty = DependencyProperty.Register(nameof(ForceRowOrCellSelectionOnContextRequested), typeof(bool), typeof(TableView), new PropertyMetadata(false));

    /// <summary>
    /// Identifies the <see cref="CanCopy"/> dependency property.
    /// </summary>
    public static readonly DependencyProperty CanCopyProperty = DependencyProperty.Register(nameof(CanCopy), typeof(bool), typeof(TableView), new PropertyMetadata(true));

    /// <summary>
    /// Identifies the <see cref="CanPaste"/> dependency property.
    /// </summary>
    public static readonly DependencyProperty CanPasteProperty = DependencyProperty.Register(nameof(CanPaste), typeof(bool), typeof(TableView), new PropertyMetadata(true));

    /// <summary>
    /// Gets or sets a value that indicates whether users can copy selected cells or rows to the clipboard.
    /// </summary>
    public bool CanCopy
    {
        get => (bool)GetValue(CanCopyProperty);
        set => SetValue(CanCopyProperty, value);
    }

    /// <summary>
    /// Gets or sets a value that indicates whether users can paste clipboard data into the TableView.
    /// </summary>
    public bool CanPaste
    {
        get => (bool)GetValue(CanPasteProperty);
        set => SetValue(CanPasteProperty, value);
    }

    /// <summary>
    /// Identifies the <see cref="ShowDragRectangle"/> dependency property.
    /// </summary>
    public static readonly DependencyProperty ShowDragRectangleProperty = DependencyProperty.Register(nameof(ShowDragRectangle), typeof(bool), typeof(TableView), new PropertyMetadata(true, OnShowDragRectangleChanged));

    /// <summary>
    /// Gets or sets a value indicating whether opening the column filter over header right-click is enabled.
    /// </summary>
    public bool UseRightClickForColumnFilter
    {
        get => (bool)GetValue(UseRightClickForColumnFilterProperty);
        set => SetValue(UseRightClickForColumnFilterProperty, value);
    }

    /// <summary>
    /// Gets the collection view associated with the TableView.
    /// </summary>
    public ICollectionView CollectionView => _collectionView;

    /// <summary>
    /// Gets the collection of sort descriptions applied to the items.
    /// </summary>
    public IList<SortDescription> SortDescriptions => _collectionView.SortDescriptions;

    /// <summary>
    /// Gets the collection of filter descriptions applied to the items.
    /// </summary>
    public IList<FilterDescription> FilterDescriptions => _collectionView.FilterDescriptions;

    /// <summary>
    /// Gets or sets a value indicating whether live shaping is enabled.
    /// </summary>
    public bool AllowLiveShaping
    {
        get => _collectionView.AllowLiveShaping;
        set => _collectionView.AllowLiveShaping = value;
    }

    /// <summary>
    /// Gets or sets the last selection unit used.
    /// </summary>
    internal TableViewSelectionUnit LastSelectionUnit { get; set; }

    /// <summary>
    /// Gets or sets the current cell slot associated with the table view.
    /// </summary>
    public TableViewCellSlot? CurrentCellSlot
    {
        get => (TableViewCellSlot?)GetValue(CurrentCellSlotProperty);
        set => SetValue(CurrentCellSlotProperty, value);
    }

    /// <summary>
    /// Gets or sets the collection of conditional cell styles.
    /// </summary>
    public IList<TableViewConditionalCellStyle> ConditionalCellStyles
    {
        get => (IList<TableViewConditionalCellStyle>)GetValue(ConditionalCellStylesProperty);
        set => SetValue(ConditionalCellStylesProperty, value);
    }

    /// <summary>
    /// Gets or sets a value that indicates whether the TableView displays items count next to each filter item in filter flyout.
    /// </summary>
    public bool ShowFilterItemsCount
    {
        get => (bool)GetValue(ShowFilterItemsCountProperty);
        set => SetValue(ShowFilterItemsCountProperty, value);
    }

    /// <summary>
    /// Gets or sets a value indicating whether the drag selection rectangle is shown during cell drag selection.
    /// </summary>
    public bool ShowDragRectangle
    {
        get => (bool)GetValue(ShowDragRectangleProperty);
        set => SetValue(ShowDragRectangleProperty, value);
    }

    /// <summary>
    /// Gets or sets a value that indicates whether the TableView should force select the Row or Cell depending on the SelectionUnit
    /// </summary>
    public bool ForceRowOrCellSelectionOnContextRequested
    {
        get => (bool)GetValue(ForceRowOrCellSelectionOnContextRequestedProperty);
        set => SetValue(ForceRowOrCellSelectionOnContextRequestedProperty, value);
    }

    /// <summary>
    /// Gets or sets the selection start cell slot.
    /// </summary>
    internal TableViewCellSlot? SelectionStartCellSlot { get; set; }

    /// <summary>
    /// Gets or sets the selection start row index.
    /// </summary>
    internal int? SelectionStartRowIndex { get; set; }

    /// <summary>
    /// Gets or sets the current row index.
    /// </summary>
    internal int? CurrentRowIndex { get; set; }

    /// <summary>
    /// Gets the selected cells.
    /// </summary>
    /// <remarks>
    /// A live projection over <see cref="SelectedCellRanges"/> rather than a materialised set, so selecting a
    /// whole large grid stays a handful of rectangles instead of one entry per cell.
    /// </remarks>
    internal IList<TableViewCellSlot> SelectedCells
    {
        get => field ??= new TableViewCellSlotCollection(SelectedCellRanges);
    }

    /// <summary>
    /// Gets the selected cell ranges.
    /// </summary>
    internal HashSet<TableViewCellSlotRange> SelectedCellRanges { get; } = [];

    /// <summary>
    /// Gets or sets a value indicating whether the TableView is in editing mode.
    /// </summary>
    internal bool IsEditing { get; private set; }

    /// <summary>
    /// Gets the canvas that hosts the drag selection rectangle.
    /// </summary>
    /// <remarks>
    /// Typed as the element, not as Canvas: under Native AOT the wrapper CsWinRT creates for a template part can
    /// be a base class of its runtime class when the exact projection is not in the app's type map, and a cast to
    /// the concrete class then fails. Everything here needs only the element's size and a transform target.
    /// </remarks>
    internal FrameworkElement? DragRectangleCanvas { get; private set; }

    /// <summary>
    /// Gets a value indicating whether a drag selection is currently in progress.
    /// </summary>
    internal bool IsDragSelecting { get; private set; }

    /// <summary>
    /// Gets or sets a function that maps an item of the view to the object its row shows and passes to
    /// columns, templates and events. Set it before the items source; realized rows are not refreshed.
    /// </summary>
    /// <remarks>
    /// Lets the view hold a small stand-in per item while the real object is only fetched for rows on screen.
    /// </remarks>
    internal Func<object, object?>? RowItemResolver
    {
        get => _collectionView.ItemResolver;
        set => _collectionView.ItemResolver = value;
    }

    /// <summary>
    /// Gets or sets a function that reads the value at a column's <see cref="TableViewColumn.SortMemberPath"/> from an
    /// item of the view, for items that cannot be read by name, such as stand-ins.
    /// </summary>
    internal Func<object, string, object?>? SortMemberValueReader { get; set; }

    /// <summary>
    /// Gets the visibility states of details pane for each item.
    /// </summary>
    internal ConditionalWeakTable<object, TValue<bool>> DetailsPaneStates { get; } = [];

    /// <summary>
    /// Gets or sets the filter handler for the TableView.
    /// </summary>
    public IColumnFilterHandler FilterHandler { get; set; }

    /// <summary>
    /// Gets a value indicating whether the TableView items are filtered.
    /// </summary>
    public bool IsFiltered => FilterDescriptions.Count > 0 || Columns.Any(x => x.IsFiltered) is true;

    /// <summary>
    /// Gets a value indicating whether the TableView items are sorted.
    /// </summary>
    public bool IsSorted => SortDescriptions.Count > 0 || Columns.Any(x => x.SortDirection is not null) is true;

    /// <summary>
    /// Gets the collection of columns in the TableView.
    /// </summary>
    public ITableViewColumnsCollection Columns { get; }

    /// <summary>
    /// Gets or sets the height of the header row.
    /// </summary>
    public double HeaderRowHeight
    {
        get => (double)GetValue(HeaderRowHeightProperty);
        set => SetValue(HeaderRowHeightProperty, value);
    }

    /// <summary>
    /// Gets or sets the max height of the header row.
    /// </summary>
    public double HeaderRowMaxHeight
    {
        get => (double)GetValue(HeaderRowMaxHeightProperty);
        set => SetValue(HeaderRowMaxHeightProperty, value);
    }

    /// <summary>
    /// Gets or sets the min height of the header row.
    /// </summary>
    public double HeaderRowMinHeight
    {
        get => (double)GetValue(HeaderRowMinHeightProperty);
        set => SetValue(HeaderRowMinHeightProperty, value);
    }

    /// <summary>
    /// Gets or sets the height of the rows.
    /// </summary>
    public double RowHeight
    {
        get => (double)GetValue(RowHeightProperty);
        set => SetValue(RowHeightProperty, value);
    }

    /// <summary>
    /// Gets or sets the maximum height of the rows.
    /// </summary>
    public double RowMaxHeight
    {
        get => (double)GetValue(RowMaxHeightProperty);
        set => SetValue(RowMaxHeightProperty, value);
    }

    /// <summary>
    /// Gets or sets the minimum height of the rows.
    /// </summary>
    public double RowMinHeight
    {
        get => (double)GetValue(RowMinHeightProperty);
        set => SetValue(RowMinHeightProperty, value);
    }

    /// <summary>
    ///  Gets or sets an object source used to generate the content of the TableView.
    /// </summary>
    public object? ItemsSource
    {
        get => GetValue(ItemsSourceProperty);
        set => SetValue(ItemsSourceProperty, value);
    }

    /// <summary>
    /// Gets or sets the selection mode for the TableView.
    /// </summary>
    public ListViewSelectionMode SelectionMode
    {
        get => (ListViewSelectionMode)GetValue(SelectionModeProperty);
        set => SetValue(SelectionModeProperty, value);
    }

    /// <summary>
    /// Gets or sets a value indicating whether to show export options.
    /// </summary>
    public bool ShowExportOptions
    {
        get => (bool)GetValue(ShowExportOptionsProperty);
        set => SetValue(ShowExportOptionsProperty, value);
    }

    /// <summary>
    /// Gets or sets a value indicating whether to auto-generate columns.
    /// </summary>
    public bool AutoGenerateColumns
    {
        get => (bool)GetValue(AutoGenerateColumnsProperty);
        set => SetValue(AutoGenerateColumnsProperty, value);
    }

    /// <summary>
    /// Gets or sets a value indicating whether the TableView is read-only. This will override what is set on individual column.
    /// </summary>
    public bool IsReadOnly
    {
        get => (bool)GetValue(IsReadOnlyProperty);
        set => SetValue(IsReadOnlyProperty, value);
    }

    /// <summary>
    /// Gets or sets the mode of the corner button.
    /// </summary>
    public TableViewCornerButtonMode CornerButtonMode
    {
        get => (TableViewCornerButtonMode)GetValue(CornerButtonModeProperty);
        set => SetValue(CornerButtonModeProperty, value);
    }

    /// <summary>
    /// Gets the collection of group descriptions applied to the items.
    /// </summary>
    public IList<GroupDescription> GroupDescriptions => _collectionView.GroupDescriptions;

    /// <summary>
    /// Gets a value indicating whether the TableView items are grouped.
    /// </summary>
    public bool IsGrouped => _collectionView.GroupDescriptions.Count > 0;

    /// <summary>
    /// Gets the collection of <see cref="Microsoft.UI.Xaml.Controls.GroupStyle"/> entries used to style group
    /// headers, one per nesting level (the last entry is reused for any level beyond what's specified). When it is
    /// empty, <see cref="DefaultGroupStyle"/> is used.
    /// </summary>
    /// <remarks>
    /// This used to come from <c>ListViewBase</c>; it keeps the same get-only, populate-only shape so existing
    /// <c>&lt;tv:TableView.GroupStyle&gt;</c> XAML works unchanged. The header's content comes from
    /// <see cref="GroupStyle.HeaderTemplateSelector"/> or <see cref="GroupStyle.HeaderTemplate"/>; the container
    /// is always a <see cref="TableViewGroupHeaderRow"/>, restyled through an implicit style rather than
    /// <see cref="GroupStyle.HeaderContainerStyle"/>.
    /// </remarks>
    public IList<GroupStyle> GroupStyle => _groupStyle;

    /// <summary>
    /// Gets or sets a value indicating whether columns can be grouped. This will override what is set on individual column.
    /// </summary>
    public bool CanGroupColumns
    {
        get => (bool)GetValue(CanGroupColumnsProperty);
        set => SetValue(CanGroupColumnsProperty, value);
    }

    /// <summary>
    /// Gets or sets a value indicating whether a group header stays pinned to the top of the viewport while
    /// scrolling through its items.
    /// </summary>
    public bool AreStickyGroupHeadersEnabled
    {
        get => (bool)GetValue(AreStickyGroupHeadersEnabledProperty);
        set => SetValue(AreStickyGroupHeadersEnabledProperty, value);
    }

    /// <summary>
    /// Gets or sets the <see cref="Microsoft.UI.Xaml.Controls.GroupStyle"/> used for group headers while
    /// <see cref="GroupStyle"/> is empty. Set from the default style; there's normally no need to set this directly -
    /// add an entry to <see cref="GroupStyle"/> instead to replace it.
    /// </summary>
    public GroupStyle? DefaultGroupStyle
    {
        get => (GroupStyle?)GetValue(DefaultGroupStyleProperty);
        set => SetValue(DefaultGroupStyleProperty, value);
    }

    /// <summary>
    /// Gets or sets whether a group starts out expanded or collapsed by default, unless it's been explicitly
    /// toggled away from that.
    /// </summary>
    public TableViewGroupState DefaultGroupState
    {
        get => (TableViewGroupState)GetValue(DefaultGroupStateProperty);
        set => SetValue(DefaultGroupStateProperty, value);
    }

    /// <summary>
    /// Gets or sets a value indicating whether a group header shows its expand/collapse button. When
    /// <see langword="false"/>, groups can still be toggled programmatically (e.g. by setting
    /// <see cref="TableViewGroupInfo.IsExpanded"/> directly) or start collapsed/expanded via
    /// <see cref="DefaultGroupState"/> - only the button is hidden.
    /// </summary>
    public bool ShowGroupExpandCollapseButton
    {
        get => (bool)GetValue(ShowGroupExpandCollapseButtonProperty);
        set => SetValue(ShowGroupExpandCollapseButtonProperty, value);
    }

    /// <summary>
    /// Gets or sets a value indicating whether columns can be resized. This will override what is set on individual column.
    /// </summary>
    public bool CanResizeColumns
    {
        get => (bool)GetValue(CanResizeColumnsProperty);
        set => SetValue(CanResizeColumnsProperty, value);
    }

    /// <summary>
    /// Gets or sets a value indicating whether columns can be sorted. This will overridden by individual column.
    /// </summary>
    public bool CanSortColumns
    {
        get => (bool)GetValue(CanSortColumnsProperty);
        set => SetValue(CanSortColumnsProperty, value);
    }

    /// <summary>
    /// Gets or sets a value indicating whether columns can be filtered. This will overridden by the individual column.
    /// </summary>
    public bool CanFilterColumns
    {
        get => (bool)GetValue(CanFilterColumnsProperty);
        set => SetValue(CanFilterColumnsProperty, value);
    }

    /// <summary>
    /// Gets or sets a value indicating whether a subtle icon is shown on sortable columns that are not currently sorted.
    /// </summary>
    public bool ShowSortableColumnIcon
    {
        get => (bool)GetValue(ShowSortableColumnIconProperty);
        set => SetValue(ShowSortableColumnIconProperty, value);
    }

    /// <summary>
    /// Gets or sets the minimum width of columns. This can be overridden by the individual column.
    /// </summary>
    public double MinColumnWidth
    {
        get => (double)GetValue(MinColumnWidthProperty);
        set => SetValue(MinColumnWidthProperty, value);
    }

    /// <summary>
    /// Gets or sets the maximum width of columns. This can be override by setting MaxWidth on individual column.
    /// </summary>
    public double MaxColumnWidth
    {
        get => (double)GetValue(MaxColumnWidthProperty);
        set => SetValue(MaxColumnWidthProperty, value);
    }

    /// <summary>
    /// Gets or sets the selection unit for the TableView.
    /// </summary>
    public TableViewSelectionUnit SelectionUnit
    {
        get => (TableViewSelectionUnit)GetValue(SelectionUnitProperty);
        set => SetValue(SelectionUnitProperty, value);
    }

    /// <summary>
    /// Gets or sets the visibility of grid lines in the header row.
    /// </summary>
    public TableViewGridLinesVisibility HeaderGridLinesVisibility
    {
        get => (TableViewGridLinesVisibility)GetValue(HeaderGridLinesVisibilityProperty);
        set => SetValue(HeaderGridLinesVisibilityProperty, value);
    }

    /// <summary>
    /// Gets or sets the visibility of grid lines in the body rows.
    /// </summary>
    public TableViewGridLinesVisibility GridLinesVisibility
    {
        get => (TableViewGridLinesVisibility)GetValue(GridLinesVisibilityProperty);
        set => SetValue(GridLinesVisibilityProperty, value);
    }

    /// <summary>
    /// Gets or sets the thickness of vertical grid lines.
    /// </summary>
    public double VerticalGridLinesStrokeThickness
    {
        get => (double)GetValue(VerticalGridLinesStrokeThicknessProperty);
        set => SetValue(VerticalGridLinesStrokeThicknessProperty, value);
    }

    /// <summary>
    /// Gets or sets the thickness of horizontal grid lines.
    /// </summary>
    public double HorizontalGridLinesStrokeThickness
    {
        get => (double)GetValue(HorizontalGridLinesStrokeThicknessProperty);
        set => SetValue(HorizontalGridLinesStrokeThicknessProperty, value);
    }

    /// <summary>
    /// Gets or sets the brush used to draw vertical grid lines.
    /// </summary>
    public Brush VerticalGridLinesStroke
    {
        get => (Brush)GetValue(VerticalGridLinesStrokeProperty);
        set => SetValue(VerticalGridLinesStrokeProperty, value);
    }

    /// <summary>
    /// Gets or sets the brush used to draw horizontal grid lines.
    /// </summary>
    public Brush HorizontalGridLinesStroke
    {
        get => (Brush)GetValue(HorizontalGridLinesStrokeProperty);
        set => SetValue(HorizontalGridLinesStrokeProperty, value);
    }

    /// <summary>
    /// Gets or sets the background brush for alternate rows.
    /// </summary>
    public Brush AlternateRowBackground
    {
        get => (Brush)GetValue(AlternateRowBackgroundProperty);
        set => SetValue(AlternateRowBackgroundProperty, value);
    }

    /// <summary>
    /// Gets or sets the foreground brush for alternate rows.
    /// </summary>
    public Brush AlternateRowForeground
    {
        get => (Brush)GetValue(AlternateRowForegroundProperty);
        set => SetValue(AlternateRowForegroundProperty, value);
    }

    /// <summary>
    /// Gets or sets the context flyout for rows.
    /// </summary>
    public FlyoutBase? RowContextFlyout
    {
        get => (FlyoutBase?)GetValue(RowContextFlyoutProperty);
        set => SetValue(RowContextFlyoutProperty, value);
    }

    /// <summary>
    /// Gets or sets the context flyout for cells.
    /// </summary>
    public FlyoutBase? CellContextFlyout
    {
        get => (FlyoutBase?)GetValue(CellContextFlyoutProperty);
        set => SetValue(CellContextFlyoutProperty, value);
    }

    /// <summary>
    /// Gets or sets the style applied to all column headers.
    /// </summary>
    public Style ColumnHeaderStyle
    {
        get => (Style)GetValue(ColumnHeaderStyleProperty);
        set => SetValue(ColumnHeaderStyleProperty, value);
    }

    /// <summary>
    /// Gets or sets the style applied to all cells.
    /// </summary>
    public Style CellStyle
    {
        get => (Style)GetValue(CellStyleProperty);
        set => SetValue(CellStyleProperty, value);
    }

    /// <summary>
    /// Gets the vertical offset for the TableView.
    /// </summary>
    public double VerticalOffset => (double)GetValue(VerticalOffsetProperty);

    /// <summary>
    /// Gets the horizontal offset for the TableView.
    /// </summary>
    public double HorizontalOffset => (double)GetValue(HorizontalOffsetProperty);

    /// <summary>
    /// Gets the actual width of the row header.
    /// </summary>
    public double RowHeaderActualWidth => (double)GetValue(RowHeaderActualWidthProperty);

    /// <summary>
    /// Gets or sets the width of the row header.
    /// </summary>
    public double RowHeaderWidth
    {
        get => (double)GetValue(RowHeaderWidthProperty);
        set => SetValue(RowHeaderWidthProperty, value);
    }

    /// <summary>
    /// Gets or sets the minimum width of the row header.
    /// </summary>
    public double RowHeaderMinWidth
    {
        get => (double)GetValue(RowHeaderMinWidthProperty);
        set => SetValue(RowHeaderMinWidthProperty, value);
    }

    /// <summary>
    /// Gets or sets the maximum width of the row header.
    /// </summary>
    public double RowHeaderMaxWidth
    {
        get => (double)GetValue(RowHeaderMaxWidthProperty);
        set => SetValue(RowHeaderMaxWidthProperty, value);
    }

    /// <summary>
    /// Gets or sets the visibility of the row and column headers.
    /// </summary>
    public TableViewHeadersVisibility HeadersVisibility
    {
        get => (TableViewHeadersVisibility)GetValue(HeadersVisibilityProperty);
        set => SetValue(HeadersVisibilityProperty, value);
    }

    /// <summary>
    /// Gets or sets a value indicating whether each row shows its number in the row header area.
    /// </summary>
    public bool ShowRowNumbers
    {
        get => (bool)GetValue(ShowRowNumbersProperty);
        set => SetValue(ShowRowNumbersProperty, value);
    }

    /// <summary>
    /// Gets the synchronized width of the row number column, shared across every row so that numbers of
    /// differing digit counts don't leave each row's cells starting at a different horizontal position.
    /// </summary>
    public double RowNumberColumnWidth => (double)GetValue(RowNumberColumnWidthProperty);

    /// <summary>
    /// Gets or sets the data template for the row header.
    /// </summary>
    public DataTemplate? RowHeaderTemplate
    {
        get => (DataTemplate?)GetValue(RowHeaderTemplateProperty);
        set => SetValue(RowHeaderTemplateProperty, value);
    }

    /// <summary>
    /// Gets or sets the data template selector for the row header.
    /// </summary>
    public DataTemplateSelector? RowHeaderTemplateSelector
    {
        get => (DataTemplateSelector?)GetValue(RowHeaderTemplateSelectorProperty);
        set => SetValue(RowHeaderTemplateSelectorProperty, value);
    }

    /// <summary>
    /// Gets or sets the ColumnAutoWidthMode for all columns.
    /// </summary>
    public TableViewColumnAutoWidthMode ColumnAutoWidthMode
    {
        get => (TableViewColumnAutoWidthMode)GetValue(ColumnAutoWidthModeProperty);
        set => SetValue(ColumnAutoWidthModeProperty, value);
    }

    /// <summary>
    /// Gets or sets how a column behaves while the user drags to resize it — a real-time resize where
    /// every visible row's cell relayouts every frame (default), or a fast composition-only preview.
    /// </summary>
    public TableViewColumnResizeMode ColumnResizeMode
    {
        get => (TableViewColumnResizeMode)GetValue(ColumnResizeModeProperty);
        set => SetValue(ColumnResizeModeProperty, value);
    }

    /// <summary>
    /// Gets or sets the number of columns that stays in view on horizontal scroll.
    /// </summary>
    public int FrozenColumnCount
    {
        get => (int)GetValue(FrozenColumnCountProperty);
        set => SetValue(FrozenColumnCountProperty, value);
    }

    /// <summary>
    /// Gets or sets the visibility mode of the row details.
    /// </summary>
    public TableViewRowDetailsVisibilityMode RowDetailsVisibilityMode
    {
        get => (TableViewRowDetailsVisibilityMode)GetValue(RowDetailsVisibilityModeProperty);
        set => SetValue(RowDetailsVisibilityModeProperty, value);
    }

    /// <summary>
    /// Gets or sets the data template for the row details.
    /// </summary>
    public DataTemplate? RowDetailsTemplate
    {
        get => (DataTemplate?)GetValue(RowDetailsTemplateProperty);
        set => SetValue(RowDetailsTemplateProperty, value);
    }

    /// <summary>
    /// Gets or sets the data template selector for the row details.
    /// </summary>
    public DataTemplateSelector? RowDetailsTemplateSelector
    {
        get => (DataTemplateSelector?)GetValue(RowDetailsTemplateSelectorProperty);
        set => SetValue(RowDetailsTemplateSelectorProperty, value);
    }

    /// <summary>
    /// Gets or sets a value indicating whether the row details are frozen during horizontal scrolling.
    /// </summary>
    public bool AreRowDetailsFrozen
    {
        get => (bool)GetValue(AreRowDetailsFrozenProperty);
        set => SetValue(AreRowDetailsFrozenProperty, value);
    }

    /// <summary>
    /// Gets or sets the horizontal offset for the cells.
    /// </summary>
    public double CellsHorizontalOffset
    {
        get => (double)GetValue(CellsHorizontalOffsetProperty);
        internal set => SetValue(CellsHorizontalOffsetProperty, value);
    }

    /// <summary>
    /// Gets the value <see cref="CellsHorizontalOffset"/> last changed to, for the rows to compare with on every arrange.
    /// </summary>
    internal double LastCellsHorizontalOffset { get; private set; } = 16d;

    /// <summary>
    /// Gets or sets a value indicating whether columns can be reordered by dragging headers.
    /// </summary>
    public bool CanReorderColumns
    {
        get => (bool)GetValue(CanReorderColumnsProperty);
        set => SetValue(CanReorderColumnsProperty, value);
    }

    /// <summary>
    /// Handles changes to the ItemsSource property.
    /// </summary>
    private static void OnItemsSourceChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        if (d is TableView tableView)
        {
            tableView.ItemsSourceChanged(e);
            tableView.SelectedCellRanges.Clear();
            tableView.OnCellSelectionChanged();
        }
    }

    /// <summary>
    /// Handles changes to the SelectionMode property.
    /// </summary>
    private static void OnSelectionModeChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        if (d is TableView tableView)
        {
            // What the mode no longer allows is dropped: every row in None, every row but one in Single, where the
            // selected index wins over the first selected row. ListViewBase did the same.
            if (tableView.SelectionMode is ListViewSelectionMode.None)
            {
                tableView.ChangeSelection(static model => model.Clear(), snapshotRemovedItems: true);
            }
            else if (tableView.SelectionMode is ListViewSelectionMode.Single && tableView._rowSelection.Count > 1)
            {
                var keep = tableView.SelectedIndex >= 0 ? tableView.SelectedIndex : tableView._rowSelection.FirstIndex;
                tableView.ChangeSelection(model => model.SelectOnly(keep), snapshotRemovedItems: true);
            }

            if (tableView.SelectionMode is ListViewSelectionMode.Single or ListViewSelectionMode.None)
            {
                var currentCell = tableView.CurrentCellSlot.HasValue ? tableView.GetCellFromSlot(tableView.CurrentCellSlot.Value) : default;
                currentCell?.ApplyCurrentCellState();
                tableView.SelectedCellRanges.Clear();

                if (tableView.SelectionMode is ListViewSelectionMode.Single && tableView.CurrentCellSlot.HasValue)
                {
                    tableView.SelectedCellRanges.Add(TableViewCellSlotRange.FromSlots(tableView.CurrentCellSlot.Value));
                }

                tableView.OnCellSelectionChanged();
            }

            tableView.RefreshSelectionModeVisuals();
            tableView.UpdateCornerButtonState();
        }
    }

    /// <summary>
    /// Handles changes to the ShowExportOptions property.
    /// </summary>
    private static void OnShowExportOptionsChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        if (d is TableView tableView)
        {
            tableView._headerRow?.SetExportOptionsVisibility();
        }
    }

    /// <summary>
    /// Handles changes to the AutoGenerateColumns property.
    /// </summary>
    private static void OnAutoGenerateColumnsChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        if (d is TableView tableView)
        {
            if (tableView.AutoGenerateColumns)
            {
                tableView.EnsureAutoColumns(true);
            }
            else
            {
                tableView.RemoveAutoGeneratedColumns();
            }
        }
    }

    /// <summary>
    /// Handles changes to the CornerButtonMode property.
    /// </summary>
    private static void OnCornerButtonModeChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        if (d is TableView tableView)
        {
            tableView.UpdateCornerButtonState();
        }
    }

    /// <summary>
    /// Handles changes to the AreStickyGroupHeadersEnabled property.
    /// </summary>
    private static void OnAreStickyGroupHeadersEnabledChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        if (d is TableView tableView)
        {
            tableView.ApplyStickyGroupHeadersSetting();
        }
    }

    /// <summary>
    /// Handles changes to the DefaultGroupState property.
    /// </summary>
    private static void OnDefaultGroupStateChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        if (d is TableView tableView)
        {
            tableView._collectionView.DefaultGroupState = (TableViewGroupState)e.NewValue;
        }
    }

    /// <summary>
    /// Handles changes to the ShowGroupExpandCollapseButton property.
    /// </summary>
    private static void OnShowGroupExpandCollapseButtonChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        if (d is TableView tableView)
        {
            foreach (var groupHeaderRow in tableView._groupHeaderRows)
            {
                groupHeaderRow.UpdateExpandCollapseButtonVisibility();
            }

            tableView._stickyGroupHeader?.UpdateExpandCollapseButtonVisibility();
        }
    }

    /// <summary>
    /// Handles changes to the DefaultGroupStyle property.
    /// </summary>
    private static void OnDefaultGroupStyleChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        if (d is TableView tableView)
        {
            tableView.RefreshGroupHeaderTemplates();
        }
    }

    /// <summary>
    /// Handles changes to the RowHeight, RowMinHeight and RowMaxHeight properties.
    /// </summary>
    private static void OnRowHeightChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        if (d is TableView tableView)
        {
            tableView._rowHeights = null;
            tableView.RowHeightsChanged?.Invoke();
        }
    }

    /// <summary>
    /// Handles changes to the IsReadOnly property.
    /// </summary>
    private static void OnIsReadOnlyChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        if (d is TableView tableView)
        {
            tableView.OnIsReadOnlyChanged(e);
            tableView.UpdateFindReplacePanel();

            if (!tableView.IsReadOnly) return;

            tableView.CancelReadOnlyEdit();

            if (tableView.SelectionMode is ListViewSelectionMode.None
                || tableView.SelectionUnit is TableViewSelectionUnit.Row)
            {
                tableView.CurrentCellSlot = null;
            }
        }
    }

    /// <summary>
    /// Handles changes to the ShowDragRectangle property.
    /// </summary>
    private static void OnShowDragRectangleChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        if (d is TableView { _dragRectangle: { } dragRectangle } tableView)
        {
            // Only the visual changes; drag selection and auto-scroll keep running.
            dragRectangle.Visibility = e.NewValue is true && tableView.IsDragSelecting && tableView._dragStartPoint is not null
                ? Visibility.Visible
                : Visibility.Collapsed;
        }
    }

    /// <summary>
    /// Handles changes to the CanFilterColumns property.
    /// </summary>
    private static void OnCanFilterColumnsChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        if (d is TableView tableView && tableView._headerRow is not null)
        {
            foreach (var header in tableView._headerRow.Headers)
            {
                header.SetFilterButtonVisibility();
            }
        }
    }

    /// <summary>
    /// Handles changes to the CanSortColumns property.
    /// </summary>
    private static void OnCanSortColumnsChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        if (d is TableView tableView && tableView._headerRow is not null)
        {
            foreach (var header in tableView._headerRow.Headers)
            {
                header.OnSortDirectionChanged();
            }
        }
    }

    /// <summary>
    /// Handles changes to the ShowSortableColumnIcon property.
    /// </summary>
    private static void OnShowSortableColumnIconChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        if (d is TableView tableView && tableView._headerRow is not null)
        {
            foreach (var header in tableView._headerRow.Headers)
            {
                header.OnSortDirectionChanged();
            }
        }
    }

    /// <summary>
    /// Handles changes to the ColumnAutoWidthMode property.
    /// </summary>
    private static void OnColumnAutoWidthModeChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        if (d is TableView tableView)
        {
            tableView.RefreshColumnsAutoWidth();
        }
    }

    /// <summary>
    /// Handles changes to the MinColumnWidth property.
    /// </summary>
    private static void OnMinColumnWidthChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        if (d is TableView table && table._headerRow is not null)
        {
            table._headerRow.CalculateHeaderWidths();
        }
    }

    /// <summary>
    /// Handles changes to the MaxColumnWidth property.
    /// </summary>
    private static void OnMaxColumnWidthChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        if (d is TableView table && table._headerRow is not null)
        {
            table._headerRow.CalculateHeaderWidths();
        }
    }

    /// <summary>
    /// Handles changes to the SelectionUnit property.
    /// </summary>
    private static void OnSelectionUnitChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        if (d is TableView tableView)
        {
            if (tableView.SelectionUnit is TableViewSelectionUnit.Row or TableViewSelectionUnit.CellWithRow)
            {
                tableView.SelectedCellRanges.Clear();
                tableView.OnCellSelectionChanged();
            }

            tableView.RefreshSelectionModeVisuals();
            tableView.UpdateCornerButtonState();
        }
    }

    /// <summary>
    /// Handles changes to the grid lines properties.
    /// </summary>
    private static void OnGridLinesPropertyChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        if (d is TableView tableView)
        {
            tableView.EnsureGridLines();
        }
    }

    /// <summary>
    /// Handles changes to the alternate row color properties.
    /// </summary>
    private static void OnAlternateRowColorChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        if (d is TableView tableView)
        {
            tableView.EnsureAlternateRowColors();
        }
    }

    /// <summary>
    /// Handles changes to the ColumnHeaderStyle property.
    /// </summary>
    private static void OnColumnHeaderStyleChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        if (d is TableView tableView)
        {
            tableView.EnsureColumnHeadersStyle();
        }
    }

    /// <summary>
    /// Handles changes to the CellStyle property.
    /// </summary>
    private static void OnCellStyleChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        if (d is TableView tableView)
        {
            tableView._hasCellStyleSource = false;
            tableView.EnsureCellsStyle();
        }
    }

    private static void OnConditionalCellStylesChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        (d as TableView)?._hasCellStyleSource = false;
    }

    private bool _hasCellStyleSource;
    private Style? _cellStyle;
    private IList<TableViewConditionalCellStyle>? _conditionalCellStyles;

    /// <summary>
    /// Reads <see cref="CellStyle"/> and <see cref="ConditionalCellStyles"/> once per change: every cell asks for
    /// them each time it shows another item or column, and each read is a call into XAML.
    /// </summary>
    private void EnsureCellStyleSource()
    {
        if (!_hasCellStyleSource)
        {
            _cellStyle = CellStyle;
            _conditionalCellStyles = ConditionalCellStyles;
            _hasCellStyleSource = true;
        }
    }

    internal Style? CachedCellStyle
    {
        get
        {
            EnsureCellStyleSource();
            return _cellStyle;
        }
    }

    internal IList<TableViewConditionalCellStyle>? CachedConditionalCellStyles
    {
        get
        {
            EnsureCellStyleSource();
            return _conditionalCellStyles;
        }
    }

    private static async void OnCurrentCellSlotChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        if (d is not TableView tableView) return;

        // Read before CurrentCellChanged is raised: a handler may move focus out of the table.
        var hadFocus = tableView._hadFocusBeforeSelection ?? tableView.IsFocusWithin();

        tableView.OnCurrentCellChanged(e);

        var oldSlot = e.OldValue as TableViewCellSlot?;
        var newSlot = e.NewValue as TableViewCellSlot?;

        tableView.OnCurrentCellChangedForFind(oldSlot, newSlot);

        await tableView.OnCurrentCellChanged(oldSlot, newSlot, hadFocus);
    }

    /// <summary>
    /// Handles changes to the HorizontalOffset property.
    /// </summary>
    private static void OnHorizontalOffsetChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        // The cells and headers follow in the layout pass this starts, once for however many times the offset
        // changes before it: a mouse reports several moves of the scroll bar's thumb per frame.
        if (d is TableView { _headerRow: { } } tableView)
        {
            tableView._headerRow.InvalidateArrange();
#if !WINDOWS
            tableView.ShowHorizontalScrollIndicator();
#endif

            foreach (var row in tableView._rows)
            {
                row?.RowPresenter?.InvalidateArrange();
            }
        }
    }

    /// <summary>
    /// Handles changes to the RowHeaderActualWidth, RowHeaderWidth, RowHeaderMinWidth, RowHeaderMaxWidth properties.
    /// </summary>
    private static async void OnRowHeaderWidthChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        if (d is TableView tableView)
        {
            await Task.Yield();

            foreach (var row in tableView._rows)
            {
                row.RowPresenter?.SetRowHeaderWidth();
            }
        }
    }

    /// <summary>
    /// Handles changes to the HeadersVisibility property.
    /// </summary>
    private static void OnRowHeadersVisibilityChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        if (d is TableView tableView)
        {
            tableView.SetHeadersVisibility();
            tableView._headerRow?.SetCellsHorizontalOffset();
            tableView.UpdateHorizontalScrollBarMargin();
        }
    }

    /// <summary>
    /// Handles changes to the ShowRowNumbers property.
    /// </summary>
    private static void OnShowRowNumbersChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        if (d is TableView tableView)
        {
            // Reset rather than carry over a width computed against a previous, possibly differently-sized
            // dataset the last time the feature was on.
            tableView.SetValue(RowNumberColumnWidthProperty, 0d);

            foreach (var row in tableView._rows)
            {
                row.RowPresenter?.SetRowNumberVisibility();
                row.RowPresenter?.SetRowNumber();
                row.RowPresenter?.SetRowNumberWidth();
            }
        }
    }

    /// <summary>
    /// Handles changes to the RowNumberColumnWidth property - deferred (see <see cref="OnRowHeaderWidthChanged"/>
    /// for why) so broadcasting the new shared width back to every row's <c>RowNumberText</c> never mutates
    /// another row's layout mid-measure.
    /// </summary>
    private static async void OnRowNumberColumnWidthChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        if (d is TableView tableView)
        {
            await Task.Yield();

            foreach (var row in tableView._rows)
            {
                row.RowPresenter?.SetRowNumberWidth();
            }
        }
    }

    /// <summary>
    /// Handles changes to the RowHeaderTemplate and RowHeaderTemplateSelector properties.
    /// </summary>
    private static void OnRowHeaderTemplateChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        if (d is TableView tableView)
        {
            tableView.SetValue(RowHeaderActualWidthProperty, 0d);

            foreach (var row in tableView._rows)
            {
                row.RowPresenter?.SetRowHeaderTemplate();
            }
        }
    }

    /// <summary>
    /// Handles changes to the FrozenColumnCount property.
    /// </summary>
    private static void OnFrozenColumnCountChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        if (d is TableView tableView)
        {
            tableView.SetValue(HorizontalOffsetProperty, 0d);
            tableView.UpdateHorizontalScrollBarMargin();

            if (tableView.Columns is TableViewColumnsCollection columnsCollection)
            {
                columnsCollection.UpdateFrozenColumns();
            }
        }
    }

    /// <summary>
    /// Handles changes to the RowDetailsVisibilityMode property.
    /// </summary>
    private static void OnRowDetailsVisibilityModeChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        if (d is TableView tableView)
        {
            tableView.RefreshRowDetails();
        }
    }

    /// <summary>
    /// Handles changes to the RowDetailsTemplate and RowDetailsTemplateSelector properties.
    /// </summary>
    private static void OnRowDetailsTemplateChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        if (d is TableView tableView)
        {
            tableView.RefreshRowDetails();
        }
    }

    /// <summary>
    /// Handles changes to the AreRowDetailsFrozen property.
    /// </summary>
    private static void OnAreRowDetailsFrozen(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        if (d is TableView tableView)
        {
            foreach (var row in tableView._rows)
            {
                row.RowPresenter?.InvalidateArrange();
            }
        }
    }

    /// <summary>
    /// Identifies the <see cref="CanFindReplace"/> dependency property.
    /// </summary>
    public static readonly DependencyProperty CanFindReplaceProperty = DependencyProperty.Register(nameof(CanFindReplace), typeof(bool), typeof(TableView), new PropertyMetadata(true, OnCanFindReplaceChanged));

    /// <summary>
    /// Identifies the <see cref="FindText"/> dependency property.
    /// </summary>
    public static readonly DependencyProperty FindTextProperty = DependencyProperty.Register(nameof(FindText), typeof(string), typeof(TableView), new PropertyMetadata(null, OnFindCriteriaChanged));

    /// <summary>
    /// Identifies the <see cref="ReplaceText"/> dependency property.
    /// </summary>
    public static readonly DependencyProperty ReplaceTextProperty = DependencyProperty.Register(nameof(ReplaceText), typeof(string), typeof(TableView), new PropertyMetadata(null, OnFindPanelPropertyChanged));

    /// <summary>
    /// Identifies the <see cref="FindMatchCase"/> dependency property.
    /// </summary>
    public static readonly DependencyProperty FindMatchCaseProperty = DependencyProperty.Register(nameof(FindMatchCase), typeof(bool), typeof(TableView), new PropertyMetadata(false, OnFindCriteriaChanged));

    /// <summary>
    /// Identifies the <see cref="FindMatchWholeWord"/> dependency property.
    /// </summary>
    public static readonly DependencyProperty FindMatchWholeWordProperty = DependencyProperty.Register(nameof(FindMatchWholeWord), typeof(bool), typeof(TableView), new PropertyMetadata(false, OnFindCriteriaChanged));

    /// <summary>
    /// Identifies the <see cref="FindScope"/> dependency property.
    /// </summary>
    public static readonly DependencyProperty FindScopeProperty = DependencyProperty.Register(nameof(FindScope), typeof(TableViewFindScope), typeof(TableView), new PropertyMetadata(TableViewFindScope.AllCells, OnFindCriteriaChanged));

    /// <summary>
    /// Identifies the <see cref="IsFindFilterEnabled"/> dependency property.
    /// </summary>
    public static readonly DependencyProperty IsFindFilterEnabledProperty = DependencyProperty.Register(nameof(IsFindFilterEnabled), typeof(bool), typeof(TableView), new PropertyMetadata(false, OnFindCriteriaChanged));

    /// <summary>
    /// Identifies the <see cref="IsFindReplaceOpen"/> dependency property.
    /// </summary>
    public static readonly DependencyProperty IsFindReplaceOpenProperty = DependencyProperty.Register(nameof(IsFindReplaceOpen), typeof(bool), typeof(TableView), new PropertyMetadata(false, OnIsFindReplaceOpenChanged));

    /// <summary>
    /// Identifies the <see cref="IsReplaceExpanded"/> dependency property.
    /// </summary>
    public static readonly DependencyProperty IsReplaceExpandedProperty = DependencyProperty.Register(nameof(IsReplaceExpanded), typeof(bool), typeof(TableView), new PropertyMetadata(false, OnFindPanelPropertyChanged));

    /// <summary>
    /// Identifies the <see cref="FindMatchCount"/> dependency property.
    /// </summary>
    public static readonly DependencyProperty FindMatchCountProperty = DependencyProperty.Register(nameof(FindMatchCount), typeof(int), typeof(TableView), new PropertyMetadata(0));

    /// <summary>
    /// Identifies the <see cref="CurrentFindMatchIndex"/> dependency property.
    /// </summary>
    public static readonly DependencyProperty CurrentFindMatchIndexProperty = DependencyProperty.Register(nameof(CurrentFindMatchIndex), typeof(int), typeof(TableView), new PropertyMetadata(0));

    /// <summary>
    /// Gets or sets a value indicating whether the table offers find and replace: its panel, its shortcut keys
    /// (Ctrl+F, Ctrl+H, F3 and Shift+F3) and its entry in the options menu.
    /// </summary>
    public bool CanFindReplace
    {
        get => (bool)GetValue(CanFindReplaceProperty);
        set => SetValue(CanFindReplaceProperty, value);
    }

    /// <summary>
    /// Gets or sets the text to find.
    /// </summary>
    public string? FindText
    {
        get => (string?)GetValue(FindTextProperty);
        set => SetValue(FindTextProperty, value);
    }

    /// <summary>
    /// Gets or sets the text that replaces a match.
    /// </summary>
    public string? ReplaceText
    {
        get => (string?)GetValue(ReplaceTextProperty);
        set => SetValue(ReplaceTextProperty, value);
    }

    /// <summary>
    /// Gets or sets a value indicating whether find tells upper case from lower case.
    /// </summary>
    public bool FindMatchCase
    {
        get => (bool)GetValue(FindMatchCaseProperty);
        set => SetValue(FindMatchCaseProperty, value);
    }

    /// <summary>
    /// Gets or sets a value indicating whether find only matches whole words.
    /// </summary>
    public bool FindMatchWholeWord
    {
        get => (bool)GetValue(FindMatchWholeWordProperty);
        set => SetValue(FindMatchWholeWordProperty, value);
    }

    /// <summary>
    /// Gets or sets which cells find and replace searches.
    /// </summary>
    public TableViewFindScope FindScope
    {
        get => (TableViewFindScope)GetValue(FindScopeProperty);
        set => SetValue(FindScopeProperty, value);
    }

    /// <summary>
    /// Gets or sets a value indicating whether the table shows only the rows with a cell matching
    /// <see cref="FindText"/> while the find panel is open.
    /// </summary>
    public bool IsFindFilterEnabled
    {
        get => (bool)GetValue(IsFindFilterEnabledProperty);
        set => SetValue(IsFindFilterEnabledProperty, value);
    }

    /// <summary>
    /// Gets or sets a value indicating whether the find panel is open. Matches are highlighted and counted while it is.
    /// </summary>
    public bool IsFindReplaceOpen
    {
        get => (bool)GetValue(IsFindReplaceOpenProperty);
        set => SetValue(IsFindReplaceOpenProperty, value);
    }

    /// <summary>
    /// Gets or sets a value indicating whether the find panel shows its replace row.
    /// </summary>
    public bool IsReplaceExpanded
    {
        get => (bool)GetValue(IsReplaceExpandedProperty);
        set => SetValue(IsReplaceExpandedProperty, value);
    }

    /// <summary>
    /// Gets the number of cells matching <see cref="FindText"/> counted so far while the find panel is open.
    /// A large table is counted in the background, so the number grows until every cell has been looked at.
    /// </summary>
    public int FindMatchCount
    {
        get => (int)GetValue(FindMatchCountProperty);
        private set => SetValue(FindMatchCountProperty, value);
    }

    /// <summary>
    /// Gets the position of the current match among all matches, starting at 1, or 0 when there is no current
    /// match or its position is not counted yet.
    /// </summary>
    public int CurrentFindMatchIndex
    {
        get => (int)GetValue(CurrentFindMatchIndexProperty);
        private set => SetValue(CurrentFindMatchIndexProperty, value);
    }

    /// <summary>
    /// Handles changes to the CanFindReplace property.
    /// </summary>
    private static void OnCanFindReplaceChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        if (d is TableView tableView)
        {
            tableView._canFindReplace = (bool)e.NewValue;

            if (e.NewValue is false)
            {
                tableView.CloseFindReplace();
            }

            tableView._headerRow?.SetFindReplaceOptionVisibility();
            tableView.InvalidateFind();
            tableView.UpdateFindFilter();
        }
    }

    /// <summary>
    /// Handles changes to the properties that say what find looks for and where.
    /// </summary>
    private static void OnFindCriteriaChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        if (d is TableView tableView)
        {
            tableView._findText = tableView.FindText;
            tableView._findMatchCase = tableView.FindMatchCase;
            tableView._findMatchWholeWord = tableView.FindMatchWholeWord;
            tableView._findScope = tableView.FindScope;
            tableView._isFindFilterEnabled = tableView.IsFindFilterEnabled;
            tableView._findNavigationId++; // a search for the old criteria stops
            tableView.InvalidateFind();

            // Text being typed in the panel filters the rows when the typing pauses.
            if (!tableView._isFindTextFromPanel)
            {
                tableView.UpdateFindFilter();
            }

            tableView.UpdateFindReplacePanel();
        }
    }

    /// <summary>
    /// Handles changes to the properties the find panel shows but does not search by.
    /// </summary>
    private static void OnFindPanelPropertyChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        (d as TableView)?.UpdateFindReplacePanel();
    }

    /// <summary>
    /// Handles changes to the IsFindReplaceOpen property.
    /// </summary>
    private static void OnIsFindReplaceOpenChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        (d as TableView)?.OnIsFindReplaceOpenChanged((bool)e.NewValue);
    }

    /// <summary>
    /// Identifies the <see cref="IncrementalLoadingTrigger"/> dependency property.
    /// </summary>
    public static readonly DependencyProperty IncrementalLoadingTriggerProperty = DependencyProperty.Register(
        nameof(IncrementalLoadingTrigger), typeof(IncrementalLoadingTrigger), typeof(TableView), new PropertyMetadata(IncrementalLoadingTrigger.Edge));

    /// <summary>
    /// Identifies the <see cref="IncrementalLoadingThreshold"/> dependency property.
    /// </summary>
    public static readonly DependencyProperty IncrementalLoadingThresholdProperty = DependencyProperty.Register(
        nameof(IncrementalLoadingThreshold), typeof(double), typeof(TableView), new PropertyMetadata(0d));

    /// <summary>
    /// Identifies the <see cref="DataFetchSize"/> dependency property.
    /// </summary>
    public static readonly DependencyProperty DataFetchSizeProperty = DependencyProperty.Register(
        nameof(DataFetchSize), typeof(double), typeof(TableView), new PropertyMetadata(3d));

    /// <summary>
    /// Gets or sets the conditions for the TableView to request more items from an incrementally loading source.
    /// </summary>
    public IncrementalLoadingTrigger IncrementalLoadingTrigger
    {
        get => (IncrementalLoadingTrigger)GetValue(IncrementalLoadingTriggerProperty);
        set => SetValue(IncrementalLoadingTriggerProperty, value);
    }

    /// <summary>
    /// Gets or sets how far from the end of the loaded items, measured in viewports, the TableView starts
    /// requesting more items.
    /// </summary>
    public double IncrementalLoadingThreshold
    {
        get => (double)GetValue(IncrementalLoadingThresholdProperty);
        set => SetValue(IncrementalLoadingThresholdProperty, value);
    }

    /// <summary>
    /// Gets or sets how many items the TableView requests at a time, measured in viewports.
    /// </summary>
    public double DataFetchSize
    {
        get => (double)GetValue(DataFetchSizeProperty);
        set => SetValue(DataFetchSizeProperty, value);
    }
}
