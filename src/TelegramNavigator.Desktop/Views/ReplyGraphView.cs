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

        foreach (var link in graph.Links)
        {
            var pen = new Pen(Brushes.Gray, link.Thickness, lineCap: PenLineCap.Round);
            context.DrawLine(pen, new Point(link.X1, link.Y1), new Point(link.X2, link.Y2));

            var mx = (link.X1 + link.X2) / 2;
            var my = (link.Y1 + link.Y2) / 2;
            var ft = new FormattedText(link.Count.ToString(), CultureInfo.CurrentCulture,
                FlowDirection.LeftToRight, Typeface.Default, 12, Brushes.Black);
            context.DrawText(ft, new Point(mx - 10, my - 10));
        }

        foreach (var node in graph.Nodes)
        {
            var brush = new SolidColorBrush(Color.Parse(node.Color));
            const double r = 16.0;

            context.DrawEllipse(brush, new Pen(Brushes.Black, 2),
                new Point(node.X, node.Y), r, r);

            var ft = new FormattedText(node.Name, CultureInfo.CurrentCulture,
                FlowDirection.LeftToRight, Typeface.Default, 13, Brushes.Black);
            context.DrawText(ft, new Point(node.X + r + 5, node.Y - 8));
        }
    }
}