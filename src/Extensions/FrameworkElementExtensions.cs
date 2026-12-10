using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Input;
using Microsoft.UI.Xaml.Media;

namespace WinUI.TableView.Extensions;

/// <summary>
/// Provides extension methods for FrameworkElements.
/// </summary>
internal static class FrameworkElementExtensions
{
#if !WINDOWS
    /// <summary>
    /// Returns the root element a content presenter realized, or <see langword="null"/> when it holds nothing yet.
    /// </summary>
    /// <remarks>
    /// The root is the presenter's single visual child. It is read from the tree because Uno 7 dropped the
    /// <c>ContentTemplateRoot</c> property that Uno 6 had on <see cref="ContentPresenter"/>.
    /// </remarks>
    internal static FrameworkElement? GetContentTemplateRoot(this ContentPresenter presenter)
    {
        return VisualTreeHelper.GetChildrenCount(presenter) > 0
            ? VisualTreeHelper.GetChild(presenter, 0) as FrameworkElement
            : null;
    }
#endif

    /// <summary>
    /// NumberBox does not update its Text property automatically until it loses focus in some cases.
    /// This method forces the NumberBox to update its Text property.
    /// </summary>
    /// <param name="numberBox">The NumberBox to update its value.</param>
    internal static void UpdateValue(this NumberBox numberBox)
    {
        var inputTextBox = numberBox.FindDescendant<TextBox>(x => x.Name is "InputBox");

        if (inputTextBox is not null && inputTextBox.Text != numberBox.Text)
        {
            numberBox.Text = inputTextBox.Text;
        }
    }

    /// <summary>
    /// Gets whether keyboard focus is on the element or an element inside it.
    /// </summary>
    internal static bool IsFocusWithin(this UIElement element)
    {
        var focused = element.XamlRoot is { } xamlRoot ? FocusManager.GetFocusedElement(xamlRoot) as DependencyObject : null;

        while (focused is not null)
        {
            if (ReferenceEquals(focused, element))
            {
                return true;
            }

            focused = VisualTreeHelper.GetParent(focused);
        }

        return false;
    }

    /// <summary>
    /// Moves keyboard focus to the control after or before the element, out of the element and everything in it.
    /// Returns <see langword="true"/> when focus moved.
    /// </summary>
    internal static bool TryMoveFocusOutOfElement(this FrameworkElement element, bool backwards)
    {
#if WINDOWS
        if (element.XamlRoot?.Content is not { } root)
        {
            return false;
        }

        // A Cycle scope would keep the move inside the element.
        var property = element is Control ? Control.TabNavigationProperty : UIElement.TabFocusNavigationProperty;
        var localValue = element.ReadLocalValue(property);
        var isCycle = element.GetValue(property) is KeyboardNavigationMode.Cycle;

        if (isCycle)
        {
            element.SetValue(property, KeyboardNavigationMode.Once);
        }

        try
        {
            return FocusManager.TryMoveFocus(
                backwards ? FocusNavigationDirection.Previous : FocusNavigationDirection.Next,
                new FindNextElementOptions { SearchRoot = root });
        }
        finally
        {
            if (isCycle)
            {
                if (localValue == DependencyProperty.UnsetValue)
                {
                    element.ClearValue(property);
                }
                else
                {
                    element.SetValue(property, localValue);
                }
            }
        }
#else
        // Uno's own move can stay inside the element's tab scopes, so the next control is found here.
        DependencyObject child = element;

        while (VisualTreeHelper.GetParent(child) is { } parent)
        {
            var count = VisualTreeHelper.GetChildrenCount(parent);
            var index = 0;

            while (index < count && !ReferenceEquals(VisualTreeHelper.GetChild(parent, index), child))
            {
                index++;
            }

            // Siblings follow one another by TabIndex, then by their place in the tree.
            var lastKey = child.GetTabIndex();
            var lastIndex = index;

            while (true)
            {
                DependencyObject? next = null;
                var nextKey = 0;
                var nextIndex = -1;

                for (var i = 0; i < count; i++)
                {
                    var sibling = VisualTreeHelper.GetChild(parent, i);
                    var key = sibling.GetTabIndex();
                    var follows = backwards
                        ? key < lastKey || (key == lastKey && i < lastIndex)
                        : key > lastKey || (key == lastKey && i > lastIndex);
                    var isNearer = next is null || (backwards
                        ? key > nextKey || (key == nextKey && i > nextIndex)
                        : key < nextKey || (key == nextKey && i < nextIndex));

                    if (follows && isNearer)
                    {
                        (next, nextKey, nextIndex) = (sibling, key, i);
                    }
                }

                if (next is null)
                {
                    break;
                }

                var isTabStop = next is Control { IsTabStop: true, IsEnabled: true, Visibility: Visibility.Visible };
                var target = backwards
                    ? FocusManager.FindLastFocusableElement(next) ?? (isTabStop ? next : null)
                    : isTabStop ? next : FocusManager.FindFirstFocusableElement(next);

                if (target is UIElement candidate && candidate.Focus(FocusState.Keyboard))
                {
                    return true;
                }

                (lastKey, lastIndex) = (nextKey, nextIndex);
            }

            child = parent;
        }

        // Nothing follows the element: carry on from the other end of the window, as XAML does.
        var edge = element.XamlRoot?.Content is not { } root ? null
            : backwards ? FocusManager.FindLastFocusableElement(root) : FocusManager.FindFirstFocusableElement(root);

        for (var ancestor = edge; ancestor is not null; ancestor = VisualTreeHelper.GetParent(ancestor))
        {
            if (ReferenceEquals(ancestor, element))
            {
                return false;
            }
        }

        return (edge as UIElement)?.Focus(FocusState.Keyboard) is true;
#endif
    }
}
