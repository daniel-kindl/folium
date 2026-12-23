using Avalonia;
using Avalonia.Controls;
using Avalonia.Media;
using Folium.Books;
using Folium.ViewModels;

namespace Folium.Views;

/// <summary>A book spine. It shows the status by its fill.</summary>
public sealed partial class BookSpine : Decorator
{
    private const double CORNER = 4;
    private const double EDGE = 10;
    private const double OUTLINE_WIDTH = 1.5;
    private readonly List<IDisposable> _brushes = [];

    static BookSpine()
    {
        AffectsRender<BookSpine>(BookProperty, IsSolidProperty, FillProperty, UnreadProperty, OutlineProperty);
        _ = BookProperty.Changed.AddClassHandler<BookSpine>((spine, _) => spine.BindBrushes());
        _ = IsSolidProperty.Changed.AddClassHandler<BookSpine>((spine, _) => spine.BindBrushes());
    }

    /// <summary>The book that the spine shows.</summary>
    [GeneratedStyledProperty]
    public partial BookRow? Book { get; set; }

    /// <summary>True to fill the whole width with the book's colour and to leave out the status.</summary>
    [GeneratedStyledProperty]
    public partial bool IsSolid { get; set; }

    /// <summary>The color for text and icons on the spine.</summary>
    [GeneratedStyledProperty]
    public partial IBrush? Ink { get; set; }

    /// <summary>The color of the book.</summary>
    [GeneratedStyledProperty]
    public partial IBrush? Fill { get; set; }

    /// <summary>The color of the part that is not read.</summary>
    [GeneratedStyledProperty]
    public partial IBrush? Unread { get; set; }

    /// <summary>The color of the line around a book to read.</summary>
    [GeneratedStyledProperty]
    private partial IBrush? Outline { get; set; }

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
            context.FillRectangle(Fill ?? Brushes.Transparent, bounds);
            return;
        }

        DrawSpine(context, book, bounds);
    }

    private void DrawSpine(DrawingContext context, BookRow book, Rect bounds)
    {
        using (context.PushClip(new RoundedRect(bounds, CORNER)))
        {
            context.FillRectangle(Unread ?? Brushes.Transparent, bounds);
            context.FillRectangle(Fill ?? Brushes.Transparent, bounds.WithWidth(FillWidth(book, bounds.Width)));
        }

        if (book.IsToRead)
        {
            Pen pen = new(Outline, OUTLINE_WIDTH);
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

    private static string Key(string colour, string part)
    {
        return $"FoliumSpine{char.ToUpperInvariant(colour[0])}{colour[1..]}{part}Brush";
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
