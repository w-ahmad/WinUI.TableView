using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using WinUI.TableView.SampleApp.Showcases;

namespace WinUI.TableView.SampleApp.Pages;

public sealed partial class ProductReviewsPage : Page
{
    private const double PreviewRowHeight = 92; // the title line and two lines of the review
    private const double TitleRowHeight = 52;
    private int _needsReplyCount;

    public ProductReviewsPage()
    {
        InitializeComponent();

        var average = Reviews.Average(review => review.Rating);

        averageRating.Text = average.ToString("0.0");
        averageFilledStars.Text = ReviewVisuals.FilledStars((int)Math.Round(average));
        averageEmptyStars.Text = ReviewVisuals.EmptyStars((int)Math.Round(average));
        reviewCount.Text = $"{Reviews.Count:N0} reviews";

        _needsReplyCount = Reviews.Count(review => review.NeedsReply);
        UpdateNeedsReplyFilter();

        tableView.FilterDescriptions.Add(new FilterDescription(null, IsInView));
    }

    public List<ProductReview> Reviews { get; } = ReviewData.Create(10_000);

    private bool IsInView(object? item)
    {
        return item is ProductReview review && viewFilter.Items.IndexOf(viewFilter.SelectedItem) switch
        {
            1 => review.NeedsReply,
            2 => review.HasPhotos,
            3 => review.Status == ReviewData.Flagged,
            _ => true
        };
    }

    private void OnViewFilterChanged(SelectorBar sender, SelectorBarSelectionChangedEventArgs args)
    {
        tableView?.RefreshFilter();
    }

    /// <summary>
    /// No row height is set for full reviews: NaN and infinity are the defaults, and they leave the height to the content.
    /// The shorter views limit or fix the height and swap in the column whose review text gives way to it.
    /// </summary>
    private void OnRowSizingChanged(object sender, SelectionChangedEventArgs e)
    {
        if (tableView is null) return;

        var isFull = rowSizing.SelectedIndex is 0;

        reviewColumn.Visibility = isFull ? Visibility.Visible : Visibility.Collapsed;
        previewColumn.Visibility = isFull ? Visibility.Collapsed : Visibility.Visible;
        tableView.RowMaxHeight = rowSizing.SelectedIndex is 1 ? PreviewRowHeight : double.PositiveInfinity;
        tableView.RowHeight = rowSizing.SelectedIndex is 2 ? TitleRowHeight : double.NaN;
    }

    /// <summary>
    /// Adds a reply to the review of the row the button is in. The row grows to show it: nothing else is needed.
    /// </summary>
    private void OnReplyClicked(object sender, RoutedEventArgs e)
    {
        if ((sender as FrameworkElement)?.DataContext is not ProductReview review) return;

        review.Reply = $"Sorry about that, {review.Reviewer.Split(' ')[0]}. We have sent you a message to put it right.";
        review.Status = ReviewData.Published;

        _needsReplyCount--;
        UpdateNeedsReplyFilter();

        // An answered review leaves the queue of those that need a reply.
        if (viewFilter.SelectedItem == needsReplyFilter)
        {
            tableView.RefreshFilter();
        }
    }

    private void UpdateNeedsReplyFilter()
    {
        needsReplyFilter.Text = _needsReplyCount == 0 ? "Needs reply" : $"Needs reply ({_needsReplyCount:N0})";
    }
}
