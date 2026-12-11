using System.Globalization;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Media;
using TelegramNavigator.Desktop.ViewModels;

namespace TelegramNavigator.Desktop.Views;

/// <summary>
/// UserControl для отрисовки графа связей на Canvas.
/// </summary>
public class ReplyGraphView : Control
{
    public static readonly StyledProperty<ReplyGraphViewModel?> GraphProperty =
        AvaloniaProperty.Register<ReplyGraphView, ReplyGraphViewModel?>(nameof(Graph));

    public ReplyGraphViewModel? Graph
    {
        get => GetValue(GraphProperty);
        set => SetValue(GraphProperty, value);
    }

    private double _zoom = 1.0;
    private Vector _offset;
    private Point _dragStart;
    private Vector _dragOffset;
    private bool _isDragging;
    private bool _isDraggingNode;
    private GraphNodeViewModel? _draggedNode;

    static ReplyGraphView() => AffectsRender<ReplyGraphView>(GraphProperty);

    protected override void OnPropertyChanged(AvaloniaPropertyChangedEventArgs change)
    {
        base.OnPropertyChanged(change);
        if (change.Property != GraphProperty) return;

        _zoom = 1;
        _offset = default;
        _isDragging = false;
        _isDraggingNode = false;
        _draggedNode = null;
    }

    public ReplyGraphView()
    {
        ClipToBounds = true;
        AddHandler(PointerWheelChangedEvent, OnPointerWheelChanged, handledEventsToo: true);
        AddHandler(PointerPressedEvent, OnPointerPressed, handledEventsToo: true);
        AddHandler(PointerMovedEvent, OnPointerMoved, handledEventsToo: true);
        AddHandler(PointerReleasedEvent, OnPointerReleased, handledEventsToo: true);
    }

    private Point ScreenToGraph(Point screen) =>
        new((screen.X - _offset.X) / _zoom, (screen.Y - _offset.Y) / _zoom);

    private GraphNodeViewModel? HitTestNode(Point gp)
    {
        const double r = 22;
        return Graph?.Nodes.FirstOrDefault(n =>
            (n.X - gp.X) * (n.X - gp.X) + (n.Y - gp.Y) * (n.Y - gp.Y) <= r * r);
    }

    private void OnPointerPressed(object? sender, PointerPressedEventArgs e)
    {
        if (!e.GetCurrentPoint(this).Properties.IsLeftButtonPressed) return;

        var gp = ScreenToGraph(e.GetPosition(this));
        var node = HitTestNode(gp);

        if (node is not null)
        {
            _isDraggingNode = true;
            _draggedNode = node;
        }
        else
        {
            _isDragging = true;
            _dragStart = e.GetPosition(this);
            _dragOffset = _offset;
        }
    }

    private void OnPointerMoved(object? sender, PointerEventArgs e)
    {
        if (_isDraggingNode && _draggedNode is not null)
        {
            var gp = ScreenToGraph(e.GetPosition(this));
            Graph?.MoveNode(_draggedNode.Name, gp.X, gp.Y);
            InvalidateVisual();
        }
        else if (_isDragging)
        {
            var pos = e.GetPosition(this);
            _offset = _dragOffset + new Vector(pos.X - _dragStart.X, pos.Y - _dragStart.Y);
            InvalidateVisual();
        }
    }

    private void OnPointerReleased(object? sender, PointerReleasedEventArgs e)
    {
        _isDragging = false;
        _isDraggingNode = false;
        _draggedNode = null;
    }

    private void OnPointerWheelChanged(object? sender, PointerWheelEventArgs e)
    {
        const double step = 0.15, min = 0.3, max = 5.0;
        _zoom = Math.Clamp(_zoom * (e.Delta.Y > 0 ? 1 + step : 1 - step), min, max);
        InvalidateVisual();
    }

    public override void Render(DrawingContext context)
    {
        base.Render(context);
        context.FillRectangle(Brushes.White, new Rect(0, 0, Bounds.Width, Bounds.Height));

        var graph = Graph;
        if (graph is null) return;

        using var _ = context.PushTransform(new Matrix(_zoom, 0, 0, _zoom, _offset.X, _offset.Y));

        var labels = new List<(FormattedText Text, Point Midpoint, Vector Normal, double Clearance)>();
        var occupied = new List<Rect>();
        foreach (var link in graph.Links)
        {
            var start = new Point(link.X1, link.Y1);
            var end = new Point(link.X2, link.Y2);
            var delta = new Vector(end.X - start.X, end.Y - start.Y);
            if (delta.Length == 0) continue;

            var normal = new Vector(-delta.Y, delta.X) / delta.Length;
            var pen = new Pen(Brushes.Gray, link.Thickness, lineCap: PenLineCap.Round);
            context.DrawLine(pen, start, end);

            var label = new FormattedText(link.Count.ToString(), CultureInfo.CurrentCulture,
                FlowDirection.LeftToRight, Typeface.Default, 12, Brushes.Black);
            labels.Add((label, start + delta / 2, normal, link.Thickness / 2 + 3));
        }

        foreach (var node in graph.Nodes)
        {
            var brush = new SolidColorBrush(Color.Parse(node.Color));
            const double r = 16.0;

            context.DrawEllipse(brush, new Pen(Brushes.Black, 2),
                new Point(node.X, node.Y), r, r);

            var ft = new FormattedText(node.Name, CultureInfo.CurrentCulture,
                FlowDirection.LeftToRight, Typeface.Default, 13, Brushes.Black);
            var origin = new Point(node.X + r + 5, node.Y - 8);
            context.DrawText(ft, origin);
            occupied.Add(new Rect(origin, new Size(ft.Width, ft.Height)).Inflate(2));
            occupied.Add(new Rect(node.X - r - 1, node.Y - r - 1, 2 * r + 2, 2 * r + 2));
        }

        var visibleArea = new Rect(ScreenToGraph(default), new Size(Bounds.Width / _zoom, Bounds.Height / _zoom));
        foreach (var (label, midpoint, normal, clearance) in labels)
        {
            var halfWidth = label.Width / 2 + 3;
            var halfHeight = label.Height / 2 + 2;
            var distance = clearance + Math.Abs(normal.X) * halfWidth + Math.Abs(normal.Y) * halfHeight;
            for (int attempt = 0; attempt < 8; attempt++)
            {
                var side = attempt % 2 == 0 ? 1 : -1;
                var center = midpoint + normal * (side * (distance + attempt / 2 * 18));
                var bounds = new Rect(center.X - halfWidth, center.Y - halfHeight, 2 * halfWidth, 2 * halfHeight);
                if (!visibleArea.Contains(bounds) || occupied.Any(rect => rect.Intersects(bounds))) continue;

                context.FillRectangle(Brushes.White, bounds, 3);
                context.DrawText(label, new Point(bounds.X + 3, bounds.Y + 2));
                occupied.Add(bounds.Inflate(2));
                break;
            }
        }
    }
}
