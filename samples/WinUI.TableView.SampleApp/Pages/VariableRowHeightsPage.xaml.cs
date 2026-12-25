using CommunityToolkit.Mvvm.ComponentModel;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Documents;
using Microsoft.UI.Xaml.Media;
using WinUI.TableView.SampleApp.Showcases;

namespace WinUI.TableView.SampleApp.Pages;

public sealed partial class VariableRowHeightsPage : Page
{
    private const double LimitedRowHeight = 152;
    private const double SingleLineRowHeight = 52;
    private static readonly int[] Counts = [1_000, 10_000, 100_000];
    private readonly DispatcherTimer _countersTimer = new() { Interval = TimeSpan.FromMilliseconds(250) };
    private int _needsReplyCount;

    public VariableRowHeightsPage()
    {
        InitializeComponent();

        tableView.FilterDescriptions.Add(new FilterDescription(null, IsInView));
        _countersTimer.Tick += OnCountersTimerTick;

        itemCounts.ItemsSource = Counts.Select(x => x.ToString("N0")).ToArray();
        itemCounts.SelectedIndex = 1;
    }

    private void OnLoaded(object sender, RoutedEventArgs e)
    {
        _countersTimer.Start();
    }

    private void OnUnloaded(object sender, RoutedEventArgs e)
    {
        _countersTimer.Stop();
    }

    private void OnItemCountChanged(object sender, SelectionChangedEventArgs e)
    {
        if (itemCounts.SelectedIndex < 0) return;

        var reviews = ReviewData.Create(Counts[itemCounts.SelectedIndex]);
        var average = reviews.Average(review => review.Rating);

        tableView.ItemsSource = reviews;

        averageRating.Text = average.ToString("0.0");
        averageFilledStars.Text = ReviewVisuals.FilledStars((int)Math.Round(average));
        averageEmptyStars.Text = ReviewVisuals.EmptyStars((int)Math.Round(average));
        reviewCount.Text = $"{reviews.Count:N0} reviews";

        _needsReplyCount = reviews.Count(review => review.NeedsReply);
        UpdateNeedsReplyFilter();
    }

    private void OnRowSizingChanged(object sender, SelectionChangedEventArgs e)
    {
        if (tableView is null) return;

        // NaN and infinity are the defaults: no fixed height and no limit, so the content decides.
        tableView.RowMaxHeight = rowSizing.SelectedIndex is 1 ? LimitedRowHeight : double.PositiveInfinity;
        tableView.RowHeight = rowSizing.SelectedIndex is 2 ? SingleLineRowHeight : double.NaN;
    }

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
    /// Adds a reply to the review of the row the button is in. The row grows to show it: nothing else is needed.
    /// </summary>
    private void OnReplyClicked(object sender, RoutedEventArgs e)
    {
        if ((sender as FrameworkElement)?.DataContext is not ProductReview review) return;

        review.Reply = $"Sorry about that, {review.Reviewer.Split(' ')[0]}. We have sent you a message to put it right.";
        review.Status = ReviewData.Published;

        _needsReplyCount--;
        UpdateNeedsReplyFilter();
    }

    private void UpdateNeedsReplyFilter()
    {
        needsReplyFilter.Text = _needsReplyCount == 0 ? "Needs reply" : $"Needs reply ({_needsReplyCount:N0})";
    }

    /// <summary>
    /// Rows are realized, measured and recycled by layout passes that no event reports, so the counters are polled.
    /// </summary>
    private void OnCountersTimerTick(object? sender, object e)
    {
        var rows = 0;
        var shortest = double.PositiveInfinity;
        var tallest = 0d;

        MeasureRealizedRows(tableView, ref rows, ref shortest, ref tallest);

        SetText(realizedRowsRun, rows.ToString());
        SetText(shortestRowRun, rows > 0 ? $"{shortest:0} px" : "-");
        SetText(tallestRowRun, rows > 0 ? $"{tallest:0} px" : "-");
    }

    private static void SetText(Run run, string text)
    {
        if (run.Text != text)
        {
            run.Text = text;
        }
    }

    /// <summary>
    /// Walks the visual tree down to the rows. A recycled row waiting in the pool has no index.
    /// </summary>
    private static void MeasureRealizedRows(DependencyObject parent, ref int rows, ref double shortest, ref double tallest)
    {
        for (var i = 0; i < VisualTreeHelper.GetChildrenCount(parent); i++)
        {
            var child = VisualTreeHelper.GetChild(parent, i);

            if (child is TableViewRow row)
            {
                if (row.Index >= 0)
                {
                    rows++;
                    shortest = Math.Min(shortest, row.ActualHeight);
                    tallest = Math.Max(tallest, row.ActualHeight);
                }
            }
            else
            {
                MeasureRealizedRows(child, ref rows, ref shortest, ref tallest);
            }
        }
    }
}

#if WINDOWS
[WinRT.GeneratedBindableCustomProperty]
#endif
public sealed partial class ProductReview : ObservableObject
{
    public int Id { get; set; }

    public string Reviewer { get; set; } = string.Empty;

    public DateOnly Date { get; set; }

    public string Product { get; set; } = string.Empty;

    public string Variant { get; set; } = string.Empty;

    public int Rating { get; set; }

    public string Title { get; set; } = string.Empty;

    public string Body { get; set; } = string.Empty;

    public int Helpful { get; set; }

    public int PhotoCount { get; set; }

    public bool HasPhotos => PhotoCount > 0;

    public bool HasSecondPhoto => PhotoCount > 1;

    public bool HasThirdPhoto => PhotoCount > 2;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(HasReply), nameof(NeedsReply))]
    public partial string? Reply { get; set; }

    public bool HasReply => Reply is not null;

    /// <summary>
    /// A low rating that nobody has answered yet.
    /// </summary>
    public bool NeedsReply => Rating <= 2 && Reply is null && Status != ReviewData.Flagged;

    [ObservableProperty]
    public partial string Status { get; set; } = ReviewData.Published;
}

/// <summary>
/// Stars and colors for the cell templates, called through x:Bind so a review only carries data.
/// </summary>
public static class ReviewVisuals
{
    private const string FilledStar = "\uE735";
    private const string EmptyStar = "\uE734";
    private static readonly Windows.UI.Color[] _photoColors = [Palette.Teal, Palette.Indigo, Palette.Orange, Palette.Purple, Palette.Green, Palette.Pink];
    private static readonly string[] _filledStars = [.. Enumerable.Range(0, 6).Select(count => string.Concat(Enumerable.Repeat(FilledStar, count)))];
    private static readonly string[] _emptyStars = [.. Enumerable.Range(0, 6).Select(count => string.Concat(Enumerable.Repeat(EmptyStar, 5 - count)))];

    public static string FilledStars(int rating) => _filledStars[Math.Clamp(rating, 0, 5)];

    public static string EmptyStars(int rating) => _emptyStars[Math.Clamp(rating, 0, 5)];

    public static SolidColorBrush PhotoTint(int id, int photo) => Palette.Tint(PhotoColor(id, photo), 36);

    public static SolidColorBrush PhotoBrush(int id, int photo) => Palette.Solid(PhotoColor(id, photo));

    public static SolidColorBrush StatusTint(string status) => Palette.Tint(StatusColor(status));

    public static SolidColorBrush StatusBrush(string status) => Palette.Solid(StatusColor(status));

    private static Windows.UI.Color PhotoColor(int id, int photo) => _photoColors[(id + photo) % _photoColors.Length];

    private static Windows.UI.Color StatusColor(string status) => status switch
    {
        ReviewData.NeedsReply => Palette.Amber,
        ReviewData.Flagged => Palette.Red,
        _ => Palette.Green
    };
}

public static class ReviewData
{
    public const string Published = "Published";
    public const string NeedsReply = "Needs reply";
    public const string Flagged = "Flagged";

    private enum Kind { Any, Electric, Apparel }

    private sealed record Template(int Weight, Kind Kind, int Rating, string Title, string Body, int Photos = 0, string? Reply = null);

    private static readonly (Kind Kind, string Name, string[] Variants)[] _products =
    [
        (Kind.Apparel, "Trail Runner 2", ["Size 42 · Slate", "Size 38 · Coral", "Size 44 · Black"]),
        (Kind.Apparel, "Merino Crew Sweater", ["Medium · Navy", "Large · Heather grey"]),
        (Kind.Apparel, "Rain Shell Jacket", ["Small · Moss", "Large · Black"]),
        (Kind.Electric, "Aero Kettle", ["1.7 L · Steel", "1.0 L · Matte white"]),
        (Kind.Electric, "Studio Headphones", ["Wireless · Midnight", "Wired · Sand"]),
        (Kind.Electric, "Desk Lamp Pro", ["Warm white · Brass", "Tunable · Black"]),
        (Kind.Any, "Everyday Backpack", ["20 L · Olive", "26 L · Charcoal"]),
        (Kind.Any, "Linen Duvet Cover", ["King · Oat", "Queen · Sage"])
    ];

    // Reviews as they come: mostly short and happy, some long, some with photos, some already answered.
    private static readonly Template[] _templates =
    [
        new(6, Kind.Any, 5, "Exactly what I needed", "Does the job and looks good doing it."),
        new(6, Kind.Any, 5, "Would buy again", "Arrived two days early and was packed well."),
        new(6, Kind.Any, 5, "Love it", "Third one I have bought, this time as a gift."),
        new(5, Kind.Any, 4, "Good value", "Solid for the price. The color is slightly darker than in the pictures."),
        new(5, Kind.Any, 4, "Happy so far", "A month in and nothing has worn out yet."),
        new(5, Kind.Any, 5, "Great quality", "You can tell some thought went into this. Recommended."),
        new(4, Kind.Any, 5, "Perfect gift", "Bought it for my sister and she has not stopped talking about it."),
        new(3, Kind.Any, 3, "It is fine", "Works as described, nothing more and nothing less."),
        new(3, Kind.Any, 4, "Nicely made", "Feels more expensive than it is. One star off because the box arrived dented, although the product was fine."),
        new(4, Kind.Any, 5, "Better than the one it replaced",
            "I was hesitant because my old one lasted eight years, but this is a clear step up. It is a little heavier, which I ended up liking because it feels sturdy in the hand. After a month of daily use there is not a mark on it."),
        new(3, Kind.Any, 5, "Photos do not do it justice",
            "The color is richer in person and the finish is very neat. Sharing a few pictures since I could not find any real ones before ordering.", 3),
        new(3, Kind.Any, 4, "Looks great on my desk",
            "It took a while to decide between the two colors and I am glad I went with this one.", 2),
        new(3, Kind.Any, 5, "Fantastic support",
            "I had a question about care instructions and got an answer within the hour, which I did not expect. The product itself is great too.",
            Reply: "Thank you! We have passed this on to the team."),
        new(3, Kind.Electric, 4, "Great, with one small catch",
            "Everything about this is well thought out, from the packaging to the finish. My only complaint is that the quick start guide skips the first step, so I had to look it up online.", 1),
        new(3, Kind.Electric, 5, "Quiet and quick",
            "Much quieter than I expected. Setup took less than five minutes and the instructions were actually readable."),
        new(3, Kind.Apparel, 4, "Nice, but check the size chart",
            "Fits well once you pick the right size. I went one up from my usual after reading other reviews and that was the right call. The material is soft without being flimsy, and it has kept its shape after several washes.",
            Reply: "Glad it worked out. We have added a note about sizing to the listing."),
        new(3, Kind.Apparel, 5, "Comfortable from day one",
            "No breaking in needed. I wore it on a full-day hike the weekend it arrived and forgot I had it on."),
        new(2, Kind.Electric, 2, "Stopped working after two weeks",
            "It worked well at first, then one morning it would not turn on at all. I tried a different outlet and left it unplugged overnight, as the manual suggests, with no luck. I expected more at this price."),
        new(2, Kind.Any, 1, "Arrived damaged",
            "The box was crushed on one corner and the item inside has a deep scratch across the front.", 1),
        new(2, Kind.Apparel, 2, "Runs small", "Ordered my usual size and could not get it to fit. Returning it."),
        new(1, Kind.Any, 2, "Still waiting for a refund", "I sent it back three weeks ago and have heard nothing since."),
        new(2, Kind.Any, 1, "Not what was pictured",
            "The listing shows a matte finish and what I received is glossy.", 2,
            "We are sorry about the mix-up. The listing photo was wrong and has been corrected, and a matte replacement is on its way to you."),
        new(2, Kind.Any, 2, "Slow delivery",
            "The product is okay, but it took three weeks to arrive and the tracking page never updated.",
            Reply: "Thank you for your patience. That delay was on us, so we have refunded the shipping cost."),
        new(1, Kind.Any, 1, "Best prices here, visit my store",
            "Why pay more? Find the same thing cheaper through the link in my profile.")
    ];

    public static List<ProductReview> Create(int count)
    {
        // Seeded, so the same rows have the same heights on every visit.
        var random = new Random(11);
        var totalWeight = _templates.Sum(template => template.Weight);
        var newest = new DateOnly(2026, 12, 20);
        var reviews = new List<ProductReview>(count);
        Template? previous = null;

        for (var i = 0; i < count; i++)
        {
            var template = PickTemplate(random, totalWeight, previous);
            var product = _products[random.Next(_products.Length)];

            while (template.Kind is not Kind.Any && product.Kind != template.Kind)
            {
                product = _products[random.Next(_products.Length)];
            }

            var isSpam = template.Title.Contains("my store");

            reviews.Add(new ProductReview
            {
                Id = i,
                Reviewer = $"{DataFaker.FirstName()} {DataFaker.LastName()}",
                Date = newest.AddDays(-random.Next(400)),
                Product = product.Name,
                Variant = product.Variants[random.Next(product.Variants.Length)],
                Rating = template.Rating,
                Title = template.Title,
                Body = template.Body,
                Helpful = isSpam ? 0 : random.Next(60),
                PhotoCount = template.Photos,
                Reply = template.Reply,
                Status = isSpam ? Flagged : template.Rating <= 2 && template.Reply is null ? NeedsReply : Published
            });

            previous = template;
        }

        return reviews;
    }

    private static Template PickTemplate(Random random, int totalWeight, Template? previous)
    {
        while (true)
        {
            var pick = random.Next(totalWeight);

            foreach (var template in _templates)
            {
                pick -= template.Weight;

                if (pick < 0)
                {
                    if (template != previous) return template;

                    break;
                }
            }
        }
    }
}
