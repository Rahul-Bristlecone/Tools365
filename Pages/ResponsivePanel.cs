using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Windows.Foundation;

namespace Tools365.Pages;

// Measure each row independently so large tools never inherit the first card's height.
public sealed class ResponsivePanel : Panel
{
    private readonly List<UIElement> _visible = [];
    public double MinimumItemWidth { get; set; } = 320;

    protected override Size MeasureOverride(Size availableSize)
    {
        _visible.Clear();
        foreach (var child in Children)
        {
            if (child.Visibility == Visibility.Visible)
                _visible.Add(child);
        }
        return Layout(availableSize.Width, false);
    }

    protected override Size ArrangeOverride(Size finalSize)
    {
        Layout(finalSize.Width, true);
        return finalSize;
    }

    private Size Layout(double width, bool arrange)
    {
        if (_visible.Count == 0)
            return new Size(0, 0);

        if (double.IsInfinity(width))
            width = MinimumItemWidth * _visible.Count;

        // An incomplete row keeps the same column widths as a full category.
        int columns = Math.Max(1, (int)(width / MinimumItemWidth));
        double itemWidth = width / columns;
        // Round shared edges, not individual widths, so a leftover physical pixel
        // is distributed across columns identically in measure and arrange.
        double scale = XamlRoot?.RasterizationScale ?? 1;
        double Snap(double value) => Math.Round(value * scale) / scale;
        double top = 0;
        for (int start = 0; start < _visible.Count; start += columns)
        {
            int count = Math.Min(columns, _visible.Count - start);
            double origin = (width - count * itemWidth) / 2;
            double Edge(int column) => Snap(origin + column * itemWidth);
            double height = 0;
            for (int i = 0; i < count; i++)
            {
                var child = _visible[start + i];
                if (!arrange)
                    child.Measure(new Size(Edge(i + 1) - Edge(i), double.PositiveInfinity));
                height = Math.Max(height, child.DesiredSize.Height);
            }

            double bottom = Snap(top + height);
            if (arrange)
            {
                for (int i = 0; i < count; i++)
                    _visible[start + i].Arrange(new Rect(Edge(i), top, Edge(i + 1) - Edge(i), bottom - top));
            }
            top = bottom;
        }
        return new Size(width, top);
    }
}
