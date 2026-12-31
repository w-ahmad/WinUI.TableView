using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Automation;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Controls.Primitives;
using Microsoft.UI.Xaml.Media;
using System;
using System.Collections.Specialized;
using Windows.Foundation;

namespace WinUI.TableView;

/// <summary>
/// The tree visuals of a row: the button that expands and collapses it, and the indent of its level.
/// </summary>
/// <remarks>
/// Both belong to the row, not to a cell. The expander is laid over the left edge of the cell of the table's
/// <see cref="TableView.HierarchyColumn"/> and moves with it, and that cell only leaves room for it. A table that
/// shows no tree creates neither.
/// </remarks>
public partial class TableViewRowPresenter
{
    private const string HierarchyExpanderName = "HierarchyExpander";
    private const double DefaultHierarchyExpanderWidth = 28d;

    [ThreadStatic]
    private static ResourceDictionary? t_hierarchyResources;

    private ToggleButton? _hierarchyExpander;
    private TranslateTransform? _hierarchyExpanderShift;
    private RectangleGeometry? _hierarchyExpanderClip;
    private TableViewCell? _hierarchyCell;
    private INotifyCollectionChanged? _observedChildren;
    private NotifyCollectionChangedEventHandler? _childrenChangedHandler;
    private double _hierarchyInset;
    private bool _isHierarchyExpanded;

    /// <summary>
    /// Gets the button that expands and collapses the row, once the row has been one of a tree.
    /// </summary>
    internal ToggleButton? HierarchyExpander => _hierarchyExpander;

    /// <summary>
    /// Brings the expander and the indent in line with the item the row shows: its level, whether it has children
    /// and whether it is expanded.
    /// </summary>
    internal void UpdateHierarchy()
    {
        if (TableView is not { } tableView || TableViewRow is not { } row || _rootPanel is null)
        {
            return;
        }

        var view = tableView.ItemsView;

        if (!view.IsHierarchical || row.Index < 0 || row.ViewItem is not { } item)
        {
            ClearHierarchy();
            return;
        }

        var expander = EnsureHierarchyExpander(tableView);
        var hasChildren = view.HasChildren(item);
        var isExpanded = hasChildren && view.IsRowExpanded(row.Index);
        var visibility = hasChildren ? Visibility.Visible : Visibility.Collapsed;

        ObserveChildren(tableView.ObservesHierarchyChildren ? view.GetChildrenSource(item) as INotifyCollectionChanged : null);

        if (expander.Visibility != visibility)
        {
            expander.Visibility = visibility;
        }

        if (expander.IsChecked != isExpanded || _isHierarchyExpanded != isExpanded)
        {
            _isHierarchyExpanded = isExpanded;
            expander.IsChecked = isExpanded;
            AutomationProperties.SetName(expander, isExpanded ? TableViewLocalizedStrings.CollapseRow : TableViewLocalizedStrings.ExpandRow);
        }

        // A leaf keeps the room of the expander, so the content of the rows of a level lines up.
        var expanderWidth = double.IsNaN(expander.Width) ? DefaultHierarchyExpanderWidth : expander.Width;
        var indent = view.GetLevel(row.Index) * Math.Max(0d, tableView.HierarchyIndent);

        _hierarchyInset = indent + expanderWidth;
        ApplyHierarchyInset();
        ArrangeHierarchyExpander();
    }

    /// <summary>
    /// Gets a value indicating whether the row shows an expanded item of a tree.
    /// </summary>
    internal bool IsHierarchyExpanded => _hierarchyExpander?.Visibility is Visibility.Visible && _isHierarchyExpanded;

    /// <summary>
    /// Gets a value indicating whether the row shows an item of a tree that has children.
    /// </summary>
    internal bool HasHierarchyChildren => _hierarchyExpander?.Visibility is Visibility.Visible;

    /// <summary>
    /// Lets go of the item the row showed: stops listening to its children.
    /// </summary>
    internal void ReleaseHierarchy()
    {
        ObserveChildren(null);
    }

    // The parts of a template that has been replaced are gone with it.
    private void ResetHierarchyParts()
    {
        if (_hierarchyExpander is not null)
        {
            _hierarchyExpander.Checked -= OnHierarchyExpanderToggled;
            _hierarchyExpander.Unchecked -= OnHierarchyExpanderToggled;
            _hierarchyExpander = null;
        }

        _hierarchyExpanderShift = null;
        _hierarchyExpanderClip = null;
        _hierarchyCell = null;
    }

    private void ClearHierarchy()
    {
        ObserveChildren(null);
        _hierarchyInset = 0d;
        ApplyHierarchyInset();

        if (_hierarchyExpander is { Visibility: Visibility.Visible })
        {
            _hierarchyExpander.Visibility = Visibility.Collapsed;
        }
    }

    private ToggleButton EnsureHierarchyExpander(TableView tableView)
    {
        if (_hierarchyExpander is null)
        {
            // A custom template can have its own; the default one leaves it out, since most tables show no tree.
            _hierarchyExpander = GetTemplateChild(HierarchyExpanderName) as ToggleButton;

            if (_hierarchyExpander is null)
            {
                _hierarchyExpander = new ToggleButton { Name = HierarchyExpanderName };
                Grid.SetColumn(_hierarchyExpander, 2);
                Grid.SetColumnSpan(_hierarchyExpander, 2);
                _rootPanel!.Children.Add(_hierarchyExpander);
            }

            _hierarchyExpander.RenderTransform = _hierarchyExpanderShift = new TranslateTransform();
            _hierarchyExpander.Checked += OnHierarchyExpanderToggled;
            _hierarchyExpander.Unchecked += OnHierarchyExpanderToggled;
            AutomationProperties.SetName(_hierarchyExpander, TableViewLocalizedStrings.ExpandRow);
        }

        var style = tableView.HierarchyExpanderStyle ?? GetDefaultHierarchyExpanderStyle();

        if (!ReferenceEquals(_hierarchyExpander.Style, style))
        {
            _hierarchyExpander.Style = style;
        }

        return _hierarchyExpander;
    }

    private static Style? GetDefaultHierarchyExpanderStyle()
    {
        // Loaded once per UI thread, since a style belongs to the thread that loaded it.
        t_hierarchyResources ??= new ResourceDictionary { Source = new Uri("ms-appx:///WinUI.TableView/Themes/TableViewHierarchy.xaml") };

        return t_hierarchyResources["DefaultTableViewHierarchyExpanderStyle"] as Style;
    }

    // Toggled by the user, by a pointer or through UI Automation, and not by the row showing its item's state.
    private void OnHierarchyExpanderToggled(object sender, RoutedEventArgs e)
    {
        var isChecked = _hierarchyExpander?.IsChecked is true;

        if (isChecked == _isHierarchyExpanded)
        {
            return;
        }

        if (TableView is { } tableView && TableViewRow is { Index: >= 0, ViewItem: { } item })
        {
            tableView.SetItemExpanded(item, isChecked);
        }

        // The button toggled itself, whether or not the row followed.
        UpdateHierarchy();
    }

    private void ObserveChildren(INotifyCollectionChanged? children)
    {
        if (ReferenceEquals(_observedChildren, children))
        {
            return;
        }

        _childrenChangedHandler ??= OnObservedChildrenChanged;
        _observedChildren?.CollectionChanged -= _childrenChangedHandler;
        _observedChildren = children;
        _observedChildren?.CollectionChanged += _childrenChangedHandler;
    }

    private void OnObservedChildrenChanged(object? sender, NotifyCollectionChangedEventArgs e)
    {
        // Only the first and the last child change what the row shows.
        if (e.Action is NotifyCollectionChangedAction.Move or NotifyCollectionChangedAction.Replace)
        {
            return;
        }

        UpdateHierarchy();
    }

    /// <summary>
    /// Gives the cell of the tree's column the room the indent and the expander take, and takes it from the cell
    /// that had it.
    /// </summary>
    private void ApplyHierarchyInset()
    {
        TableViewCell? cell = null;

        if (_hierarchyInset > 0d
            && TableView is { } tableView
            && tableView.GetHierarchyColumnIndex() is >= 0 and var index)
        {
            cell = GetCell(tableView.Columns.VisibleColumns[index]);
        }

        if (!ReferenceEquals(_hierarchyCell, cell))
        {
            _hierarchyCell?.SetHierarchyInset(0d);
            _hierarchyCell = cell;
        }

        cell?.SetHierarchyInset(_hierarchyInset);
    }

    /// <summary>
    /// Puts the expander at the left edge of the cell of the tree's column, after the indent of the row's level.
    /// </summary>
    /// <remarks>
    /// Moved by a transform, since it runs for every row whenever the table scrolls sideways. In front of the
    /// frozen columns the expander is clipped the way the cell it lies over is.
    /// </remarks>
    private void ArrangeHierarchyExpander()
    {
        if (_hierarchyExpander is not { Visibility: Visibility.Visible } expander
            || _hierarchyExpanderShift is null
            || _frozenCellsPanel is null
            || TableView is not { } tableView
            || tableView.Columns is not TableViewColumnsCollection columns)
        {
            return;
        }

        var index = tableView.GetHierarchyColumnIndex();
        var frozenCount = Math.Clamp(tableView.FrozenColumnCount, 0, columns.VisibleColumns.Count);
        var expanderWidth = double.IsNaN(expander.Width) ? DefaultHierarchyExpanderWidth : expander.Width;
        var x = _hierarchyInset - expanderWidth;
        var clipLeft = 0d;

        if (index < 0)
        {
            clipLeft = expanderWidth;
        }
        else if (index < frozenCount)
        {
            x += columns.GetVisibleColumnOffset(index);
        }
        else
        {
            var frozenWidth = _frozenCellsPanel.ActualWidth;

            x += frozenWidth + columns.GetVisibleColumnOffset(index) - columns.GetVisibleColumnOffset(frozenCount) - tableView.HorizontalOffset;
            clipLeft = Math.Clamp(frozenWidth - x, 0d, expanderWidth);
        }

        if (_hierarchyExpanderShift.X != x)
        {
            _hierarchyExpanderShift.X = x;
        }

        expander.Clip = SetClip(
            ref _hierarchyExpanderClip,
            needsClip: clipLeft > 0d,
            new Rect(clipLeft, 0d, expanderWidth - clipLeft, Math.Max(0d, expander.ActualHeight)));
    }
}
