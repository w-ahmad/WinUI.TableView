using CommunityToolkit.Mvvm.ComponentModel;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Data;

namespace WinUI.TableView.SampleApp.Pages;

/// <summary>
/// Shows and edits a number of stars with a RatingControl.
/// </summary>
public sealed partial class RatingColumn : TableViewBoundColumn
{
    public RatingColumn()
    {
        UseSingleElement = true;
    }

    public int MaxRating { get; set; } = 5;

    public override FrameworkElement GenerateElement(TableViewCell cell, object? dataItem)
    {
        var rating = new RatingControl
        {
            MaxRating = MaxRating,
            IsReadOnly = cell.IsReadOnly,
            Margin = new Thickness(12, 0, 12, 0),
            VerticalAlignment = VerticalAlignment.Center
        };

        rating.SetBinding(RatingControl.ValueProperty, Binding);

        // The table's bindings write to the item only when they are told to.
        rating.ValueChanged += static (sender, _) => sender.GetBindingExpression(RatingControl.ValueProperty)?.UpdateSource();

        return rating;
    }

    public override FrameworkElement GenerateEditingElement(TableViewCell cell, object? dataItem)
    {
        return GenerateElement(cell, dataItem);
    }

    public override void UpdateElementState(TableViewCell cell, object? dataItem)
    {
        if (cell.Content is RatingControl rating)
        {
            rating.IsReadOnly = cell.IsReadOnly;
        }
    }
}

/// <summary>
/// Shows a percentage as a bar with its value, and edits it with a slider.
/// </summary>
public sealed partial class ProgressColumn : TableViewBoundColumn
{
    private static readonly PercentConverter _percentConverter = new();

    private Binding? _textBinding;

    public double Step { get; set; } = 1;

    public override Binding Binding
    {
        get => base.Binding;
        set
        {
            base.Binding = value;
            _textBinding = null;
        }
    }

    public override FrameworkElement GenerateElement(TableViewCell cell, object? dataItem)
    {
        var bar = new ProgressBar { VerticalAlignment = VerticalAlignment.Center };
        var text = new TextBlock { VerticalAlignment = VerticalAlignment.Center, TextAlignment = TextAlignment.Right };
        var grid = new Grid
        {
            ColumnSpacing = 10,
            Margin = new Thickness(12, 0, 12, 0),
            ColumnDefinitions =
            {
                new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) },
                new ColumnDefinition { Width = new GridLength(40) }
            },
            Children = { bar, text }
        };

        Grid.SetColumn(text, 1);

        // Every cell of the column shares these bindings.
        bar.SetBinding(ProgressBar.ValueProperty, Binding);
        text.SetBinding(TextBlock.TextProperty, _textBinding ??= new Binding { Path = Binding.Path, Converter = _percentConverter });

        return grid;
    }

    public override FrameworkElement GenerateEditingElement(TableViewCell cell, object? dataItem)
    {
        var slider = new Slider
        {
            StepFrequency = Step,
            SmallChange = Step,
            Margin = new Thickness(12, 0, 12, 0),
            VerticalAlignment = VerticalAlignment.Center,
            DataContext = dataItem
        };

        slider.SetBinding(Slider.ValueProperty, Binding);

        return slider;
    }

    protected override object? PrepareCellForEdit(TableViewCell cell, RoutedEventArgs routedEvent)
    {
        return (cell.Content as Slider)?.Value;
    }

    protected override void EndCellEditing(TableViewCell cell, object? dataItem, TableViewEditAction editAction, object? uneditedValue)
    {
        // Nothing was written to the item yet, so a cancel has nothing to undo.
        if (editAction == TableViewEditAction.Commit && cell.Content is Slider slider)
        {
            slider.GetBindingExpression(Slider.ValueProperty)?.UpdateSource();
        }
    }

    private sealed partial class PercentConverter : IValueConverter
    {
        public object Convert(object value, Type targetType, object parameter, string language) => $"{value:0}%";

        public object ConvertBack(object value, Type targetType, object parameter, string language) => throw new NotSupportedException();
    }
}

public sealed partial class CustomColumnsPage : Page
{
    public CustomColumnsPage()
    {
        InitializeComponent();
    }

    public List<Book> Books { get; } = Book.CreateMany();

    private void OnIsReadOnlyToggled(object sender, RoutedEventArgs e)
    {
        tableView.IsReadOnly = isReadOnly.IsOn;
    }
}

#if WINDOWS
[WinRT.GeneratedBindableCustomProperty]
#endif
public sealed partial class Book : ObservableObject
{
    [ObservableProperty]
    public partial string Title { get; set; } = string.Empty;

    [ObservableProperty]
    public partial string Author { get; set; } = string.Empty;

    [ObservableProperty]
    public partial double Rating { get; set; }

    [ObservableProperty]
    public partial double Progress { get; set; }

    public static List<Book> CreateMany()
    {
        string[] titles =
        [
            "The Quiet Harbor", "Maps of Rain", "A Year of Small Rooms", "The Glass Orchard", "Letters to the North",
            "The Last Ferry", "Counting Lanterns", "Under a Paper Sky", "The Clockmaker's Garden", "Salt and Cedar",
            "Tomorrow's Atlas", "The Long Corridor", "Winter Arithmetic", "The Borrowed Tide", "Seven Closed Doors",
            "The Cartographer's Son", "Blue Hour", "The Fifth Season Ends", "An Island of Clocks", "Notes from the Attic"
        ];
        var random = new Random(3);

        return [.. titles.Select(title => new Book
        {
            Title = title,
            Author = DataFaker.FullName(),
            Rating = random.Next(1, 6),
            Progress = random.Next(0, 21) * 5
        })];
    }
}
