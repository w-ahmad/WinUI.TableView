using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Automation;
using Microsoft.UI.Xaml.Automation.Peers;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Input;
#if WINDOWS
using Microsoft.UI.Xaml.Controls.Primitives;
using Microsoft.UI.Xaml.Documents;
using Microsoft.UI.Xaml.Media;
#endif
using Microsoft.UI.Xaml.Shapes;
using System;
using Windows.Foundation;
using WinUI.TableView.AutomationPeers;
using WinUI.TableView.Helpers;

namespace WinUI.TableView;

/// <summary>
/// Represents a group header row in a TableView control, used to display group information and provide expand/collapse functionality.
/// </summary>
/// <remarks>
/// Realized and recycled by the table's row host alongside its data rows, so an instance shows many different
/// groups over its lifetime. Its <see cref="ContentControl.Content"/> is the <see cref="TableViewGroupInfo"/> of the
/// group it currently shows, and its <see cref="ContentControl.ContentTemplate"/> comes from the table's
/// <see cref="TableView.GroupStyle"/> for the group's nesting level.
/// </remarks>
[TemplateVisualState(Name = VisualStates.StateExpanded, GroupName = VisualStates.GroupExpandCollapse)]
[TemplateVisualState(Name = VisualStates.StateCollapsed, GroupName = VisualStates.GroupExpandCollapse)]
[TemplateVisualState(Name = VisualStates.StateUnpinned, GroupName = VisualStates.GroupPin)]
[TemplateVisualState(Name = VisualStates.StatePinned, GroupName = VisualStates.GroupPin)]
[TemplateVisualState(Name = VisualStates.StateUnfocused, GroupName = VisualStates.GroupFocus)]
[TemplateVisualState(Name = VisualStates.StateFocused, GroupName = VisualStates.GroupFocus)]
public partial class TableViewGroupHeaderRow : ContentControl
{
    /// <summary>
    /// The per-level indent step (in pixels). Shared with <see cref="TableViewRow"/> so rows line up with the
    /// deepest group header they belong to.
    /// </summary>
    internal const double GroupIndentSize = 24d;

    private Button? _expandCollapseButton;
    private Border? _indentPlaceholder;
    private Border? _h_gridLine;
    private FrameworkElement? _h_gridLineSpace;
    private bool _isPinned;
    private bool _isTakingFocus;

    /// <summary>
    /// Initializes a new instance of the TableViewGroupHeaderRow class.
    /// </summary>
    public TableViewGroupHeaderRow()
    {
        DefaultStyleKey = typeof(TableViewGroupHeaderRow);
        GettingFocus += OnGettingFocus;
    }

    /// <summary>
    /// Gets or sets the owning <see cref="TableView"/>, used to keep this row's grid line and other
    /// TableView-driven appearance in sync.
    /// </summary>
    internal TableView? TableView { get; set; }

    /// <summary>
    /// Gets or sets the header's index in the flattened visual row sequence, or -1 when it is not realized.
    /// </summary>
    internal int VisualIndex { get; set; } = -1;

    /// <summary>
    /// Gets or sets a hash of the group the header showed before it was pooled.
    /// </summary>
    internal int LastGroupHash { get; set; }

    /// <summary>
    /// Gets the group this header currently shows.
    /// </summary>
    public TableViewGroupInfo? GroupInfo => Content as TableViewGroupInfo;

    /// <summary>
    /// Gets or sets a value indicating whether this header is pinned to the top of the viewport by
    /// <see cref="TableView.AreStickyGroupHeadersEnabled"/>, drawing over the rows scrolling beneath it.
    /// </summary>
    internal bool IsPinned
    {
        get => _isPinned;
        set
        {
            if (_isPinned != value)
            {
                _isPinned = value;
                IsTabStop = !value; // keyboard users reach the header in the rows
                VisualStates.GoToState(this, false, value ? VisualStates.StatePinned : VisualStates.StateUnpinned);
            }
        }
    }

    /// <inheritdoc/>
    /// <remarks>
    /// Rows are measured at an unbounded width, and the rows' width is the table's horizontal extent. A header spans
    /// the viewport, so it is measured no wider than that: a long group key must not make the table scroll sideways.
    /// </remarks>
    protected override Size MeasureOverride(Size availableSize)
    {
        if (double.IsInfinity(availableSize.Width) && TableView?.RowsViewportWidth is > 0d and var viewportWidth)
        {
            availableSize.Width = viewportWidth;
        }

        var size = base.MeasureOverride(availableSize);

        return double.IsInfinity(availableSize.Width) ? size : new Size(Math.Min(size.Width, availableSize.Width), size.Height);
    }

    /// <inheritdoc/>
    /// <remarks>
    /// The rows' host is as wide as the columns, and a header does not scroll sideways, so its content is laid out
    /// in the viewport's width.
    /// </remarks>
    protected override Size ArrangeOverride(Size finalSize)
    {
        if (TableView?.RowsViewportWidth is > 0d and var viewportWidth && viewportWidth < finalSize.Width)
        {
            base.ArrangeOverride(new Size(viewportWidth, finalSize.Height));

            return finalSize;
        }

        return base.ArrangeOverride(finalSize);
    }

    /// <inheritdoc/>
    protected override void OnApplyTemplate()
    {
        base.OnApplyTemplate();

        _expandCollapseButton?.Click -= OnExpandCollapseButtonClick;
        _expandCollapseButton = GetTemplateChild("ExpandCollapseButton") as Button;
        _expandCollapseButton?.Click += OnExpandCollapseButtonClick;
        _indentPlaceholder = GetTemplateChild("IndentPlaceholder") as Border;
        _h_gridLine = GetTemplateChild("HorizontalGridLine") as Border;
        _h_gridLineSpace = GetTemplateChild("HorizontalGridLineSpace") as FrameworkElement;

        EnsureGridLines();
        UpdateExpandCollapseButtonVisibility();
        UpdateGroupVisuals(useTransitions: false);
        VisualStates.GoToState(this, false, _isPinned ? VisualStates.StatePinned : VisualStates.StateUnpinned);
        UpdateFocusVisual();
    }

    private void UpdateFocusVisual()
    {
        var isFocused = !IsPinned && FocusState is FocusState.Keyboard;
        VisualStates.GoToState(this, false, isFocused ? VisualStates.StateFocused : VisualStates.StateUnfocused);
    }

    /// <inheritdoc/>
    protected override AutomationPeer OnCreateAutomationPeer()
    {
        return new TableViewGroupHeaderRowAutomationPeer(this);
    }

    /// <inheritdoc/>
    protected override void OnPointerPressed(PointerRoutedEventArgs e)
    {
        base.OnPointerPressed(e);

        FocusFromPress();

        // A header is not a data row: pressing it must not start a row selection or a drag rectangle, which is
        // what the table does with a press that reaches it unhandled.
        e.Handled = true;
    }

    /// <summary>
    /// Takes focus for a press on the header, unless a cell edit refuses to end.
    /// </summary>
    internal void FocusFromPress()
    {
        if (!IsPinned && TableView?.TryLeaveEditor(this) is not false)
        {
            TakeFocus(FocusState.Pointer);
        }
    }

    /// <summary>
    /// Gives focus to the header, or changes how it is focused when it has focus already.
    /// </summary>
    internal void TakeFocus(FocusState focusState)
    {
        _isTakingFocus = true;

        try
        {
            Focus(focusState);
        }
        finally
        {
            _isTakingFocus = false;
        }

        UpdateFocusVisual();
    }

    // The scroll viewer takes focus on a press in its empty area and passes it to the first header.
    private static void OnGettingFocus(UIElement sender, GettingFocusEventArgs e)
    {
        if (sender is TableViewGroupHeaderRow { _isTakingFocus: false }
            && ReferenceEquals(e.NewFocusedElement, sender)
            && e.FocusState is FocusState.Pointer)
        {
            e.TryCancel();
        }
    }

    /// <inheritdoc/>
    protected override void OnGotFocus(RoutedEventArgs e)
    {
        base.OnGotFocus(e);

        if (ReferenceEquals(e.OriginalSource, this) && !IsPinned)
        {
            TableView?.OnGroupHeaderGotFocus();
        }

        UpdateFocusVisual();
    }

    /// <inheritdoc/>
    protected override void OnLostFocus(RoutedEventArgs e)
    {
        base.OnLostFocus(e);

        UpdateFocusVisual();
    }

#if WINDOWS
    /// <inheritdoc/>
    /// <remarks>
    /// In the zoomed-in view of a <see cref="SemanticZoom"/>, tapping a header zooms out to its group.
    /// </remarks>
    protected override void OnTapped(TappedRoutedEventArgs e)
    {
        base.OnTapped(e);

        if (!e.Handled
            && TableView?.SemanticZoomOwner is not null
            && GroupInfo is { } group
            && !IsInInteractiveElement(e.OriginalSource as DependencyObject))
        {
            e.Handled = TableView.ZoomOutToGroup(group);
        }
    }

    /// <summary>
    /// Returns whether an element is, or is inside, a control of the header that takes input itself.
    /// </summary>
    internal bool IsInInteractiveElement(DependencyObject? element)
    {
        while (element is not null && !ReferenceEquals(element, this))
        {
            if (element is ButtonBase or Control { IsTabStop: true }
                || (element is TextBlock textBlock && HasHyperlink(textBlock.Inlines))
                || (element is RichTextBlock richTextBlock && HasHyperlink(richTextBlock.Blocks)))
            {
                return true;
            }

            element = VisualTreeHelper.GetParent(element);
        }

        return false;
    }

    // A tap on a hyperlink reports the text block holding it as its source.
    private static bool HasHyperlink(BlockCollection blocks)
    {
        foreach (var block in blocks)
        {
            if (block is Paragraph paragraph && HasHyperlink(paragraph.Inlines))
            {
                return true;
            }
        }

        return false;
    }

    private static bool HasHyperlink(InlineCollection inlines)
    {
        foreach (var inline in inlines)
        {
            if (inline is Hyperlink || (inline is Span span && HasHyperlink(span.Inlines)))
            {
                return true;
            }
        }

        return false;
    }
#endif

    /// <summary>
    /// Applies <see cref="TableView.HorizontalGridLinesStroke"/> and
    /// <see cref="TableView.HorizontalGridLinesStrokeThickness"/> to the divider below this row,
    /// matching every other horizontal grid line in the control.
    /// </summary>
    internal void EnsureGridLines()
    {
        if (_h_gridLine is null || TableView is null) return;

        GridLineSprite.SetBottomEdge(_h_gridLine, TableView.HorizontalGridLinesStroke, TableView.HorizontalGridLinesStrokeThickness);
        _h_gridLineSpace?.Height = TableView.HorizontalGridLinesStrokeThickness;
    }

    /// <summary>
    /// Shows or hides the expand/collapse button per <see cref="TableView.ShowGroupExpandCollapseButton"/>.
    /// The button's layout slot - and with it, this row's level-based indent, applied via the button's own
    /// Margin - is kept either way; only its visual/interactivity is toggled, so hiding it doesn't flatten
    /// every level's indentation back to zero.
    /// </summary>
    internal void UpdateExpandCollapseButtonVisibility()
    {
        if (_expandCollapseButton is null) return;

        var showButton = TableView?.ShowGroupExpandCollapseButton != false;
        _expandCollapseButton.Opacity = showButton ? 1 : 0;
        _expandCollapseButton.IsHitTestVisible = showButton;
    }

    /// <summary>
    /// Toggles the group this header shows.
    /// </summary>
    internal void ToggleExpanded()
    {
        if (GroupInfo is { } groupInfo)
        {
            // The owning CollectionView rebuilds the view in response, which replaces this header's content
            // and can hand the group to another header; focus follows the group.
            var wasExpanded = groupInfo.IsExpanded;
            var focusState = IsPinned ? FocusState.Unfocused : FocusState;

            if (TableView is { } tableView)
            {
                tableView.ToggleGroup(groupInfo, focusState);
            }
            else
            {
                groupInfo.IsExpanded = !wasExpanded;
            }
#if WINDOWS
            if (AutomationPeer.ListenerExists(AutomationEvents.PropertyChanged) && FrameworkElementAutomationPeer.FromElement(this) is { } peer)
            {
                peer.RaisePropertyChangedEvent(
                    ExpandCollapsePatternIdentifiers.ExpandCollapseStateProperty,
                    wasExpanded ? ExpandCollapseState.Expanded : ExpandCollapseState.Collapsed,
                    wasExpanded ? ExpandCollapseState.Collapsed : ExpandCollapseState.Expanded);
            }
#endif
        }
    }

    /// <summary>
    /// Handles the Click event of the expand/collapse button, toggling the IsExpanded property of the associated TableViewGroupInfo.
    /// </summary>
    private void OnExpandCollapseButtonClick(object sender, RoutedEventArgs e)
    {
        if (!IsPinned)
        {
            TakeFocus(FocusState.Pointer);
        }

        ToggleExpanded();
    }

    /// <inheritdoc/>
    protected override void OnContentChanged(object oldContent, object newContent)
    {
        base.OnContentChanged(oldContent, newContent);

        UpdateGroupVisuals(useTransitions: false);
        UpdateExpandCollapseButtonVisibility();
        UpdateFocusVisual();
    }

    /// <summary>
    /// Brings the indent and the expanded or collapsed state up to date with the group shown, without transitions.
    /// </summary>
    internal void RefreshGroupVisuals()
    {
        UpdateGroupVisuals(useTransitions: false);
    }

    /// <summary>
    /// Brings the indent and the expanded/collapsed visual state in line with the group being shown.
    /// </summary>
    private void UpdateGroupVisuals(bool useTransitions)
    {
        if (GroupInfo is not { } groupInfo)
        {
            return;
        }

        _indentPlaceholder?.Width = groupInfo.Level * GroupIndentSize;
        VisualStates.GoToState(this, useTransitions, groupInfo.IsExpanded ? VisualStates.StateExpanded : VisualStates.StateCollapsed);
    }
}
