using Avalonia;
using Avalonia.Controls;
using Avalonia.Media;
using Folium.Books;
using Folium.ViewModels;

namespace Folium.Views;

/// <summary>A book spine. It shows the status by its fill and the page count by its width.</summary>
public sealed class BookSpine : Decorator
{
    /// <summary>Defines the <see cref="Book"/> property.</summary>
    public static readonly StyledProperty<BookRow?> BookProperty =
        AvaloniaProperty.Register<BookSpine, BookRow?>(nameof(Book));

    /// <summary>Defines the <see cref="Ink"/> property.</summary>
    public static readonly StyledProperty<IBrush?> InkProperty =
        AvaloniaProperty.Register<BookSpine, IBrush?>(nameof(Ink));

    /// <summary>Backing property for a surface in the book's colour without a status.</summary>
    public static readonly StyledProperty<bool> IsSolidProperty =
        AvaloniaProperty.Register<BookSpine, bool>(nameof(IsSolid));

    private static readonly StyledProperty<IBrush?> FillProperty =
        AvaloniaProperty.Register<BookSpine, IBrush?>("Fill");

    private static readonly StyledProperty<IBrush?> UnreadProperty =
        AvaloniaProperty.Register<BookSpine, IBrush?>("Unread");

    private static readonly StyledProperty<IBrush?> OutlineProperty =
        AvaloniaProperty.Register<BookSpine, IBrush?>("Outline");

    private static readonly StyledProperty<double> BodySizeProperty =
        AvaloniaProperty.Register<BookSpine, double>("BodySize", NORMAL_BODY_SIZE);

    private const double NORMAL_BODY_SIZE = 16;
    private const double CORNER = 4;
    private const double EDGE = 10;
    private const double OUTLINE_WIDTH = 1.5;
    private readonly List<IDisposable> _brushes = [];

    static BookSpine()
    {
        AffectsRender<BookSpine>(BookProperty, IsSolidProperty, FillProperty, UnreadProperty, OutlineProperty);
        AffectsMeasure<BookSpine>(BookProperty, IsSolidProperty, BodySizeProperty);
        _ = BookProperty.Changed.AddClassHandler<BookSpine>((spine, _) => spine.BindBrushes());
        _ = IsSolidProperty.Changed.AddClassHandler<BookSpine>((spine, _) => spine.BindBrushes());
    }

    /// <summary>Creates a spine that follows the text size of the app.</summary>
    public BookSpine()
    {
        _ = Bind(BodySizeProperty, this.GetResourceObservable("FoliumBodyFontSize"));
    }

    /// <summary>The book that the spine shows.</summary>
    public BookRow? Book
    {
        get => GetValue(BookProperty);
        set => SetValue(BookProperty, value);
    }

    /// <summary>True to fill the whole width with the book's colour and to leave out the status.</summary>
    public bool IsSolid
    {
        get => GetValue(IsSolidProperty);
        set => SetValue(IsSolidProperty, value);
    }

    /// <summary>The color for text and icons on the spine.</summary>
    public IBrush? Ink
    {
        get => GetValue(InkProperty);
        set => SetValue(InkProperty, value);
    }

    /// <inheritdoc />
    public override void Render(DrawingContext context)
    {
        ArgumentNullException.ThrowIfNull(context);
        if (Book is not BookRow book)
        {
            return;
        }

        Rect bounds = new(Bounds.Size);
        if (IsSolid)
        {
            context.FillRectangle(GetValue(FillProperty) ?? Brushes.Transparent, bounds);
            return;
        }

        DrawSpine(context, book, bounds);
    }

    private void DrawSpine(DrawingContext context, BookRow book, Rect bounds)
    {
        using (context.PushClip(new RoundedRect(bounds, CORNER)))
        {
            context.FillRectangle(GetValue(UnreadProperty) ?? Brushes.Transparent, bounds);
            context.FillRectangle(GetValue(FillProperty) ?? Brushes.Transparent, bounds.WithWidth(FillWidth(book, bounds.Width)));
        }

        if (book.IsToRead)
        {
            Pen pen = new(GetValue(OutlineProperty), OUTLINE_WIDTH);
            context.DrawRectangle(brush: null, pen, bounds.Deflate(OUTLINE_WIDTH / 2), CORNER, CORNER);
        }
    }

    /// <summary>The width of the colored part.</summary>
    /// <param name="book">The book on the spine.</param>
    /// <param name="width">The width of the spine.</param>
    internal static double FillWidth(BookRow book, double width)
    {
        return book.ReadingStatus switch
        {
            ReadingStatus.ToRead => Math.Min(EDGE, width),
            ReadingStatus.Reading => width * book.ProgressPercent / 100,
            ReadingStatus.Finished => width,
            _ => width,
        };
    }

    /// <inheritdoc />
    protected override Size MeasureOverride(Size availableSize)
    {
        double width = SpineWidth(availableSize.Width);
        Size content = base.MeasureOverride(availableSize.WithWidth(width));
        return double.IsInfinity(width) ? content : content.WithWidth(width);
    }

    private static string Key(string colour, string part)
    {
        return $"FoliumSpine{char.ToUpperInvariant(colour[0])}{colour[1..]}{part}Brush";
    }

    private double SpineWidth(double row)
    {
        return !IsSolid && Book is BookRow book
            ? row * Spine.WidthPercent(book.PageCount, book.ReadingStatus, GetValue(BodySizeProperty) / NORMAL_BODY_SIZE) / 100
            : row;
    }

    private void BindBrushes()
    {
        foreach (IDisposable brush in _brushes)
        {
            brush.Dispose();
        }

        _brushes.Clear();
        if (Book is not BookRow book)
        {
            return;
        }

        _brushes.Add(Bind(FillProperty, this.GetResourceObservable(Key(book.Colour, ""))));
        bool isOutline = book.IsToRead && !IsSolid;
        _brushes.Add(Bind(UnreadProperty, this.GetResourceObservable(isOutline ? "FoliumSurfaceBrush" : Key(book.Colour, "Unread"))));
        _brushes.Add(Bind(OutlineProperty, this.GetResourceObservable("FoliumDividerBrush")));
        _brushes.Add(Bind(InkProperty, this.GetResourceObservable(isOutline ? "FoliumTextBrush" : Key(book.Colour, "Ink"))));
    }
}
