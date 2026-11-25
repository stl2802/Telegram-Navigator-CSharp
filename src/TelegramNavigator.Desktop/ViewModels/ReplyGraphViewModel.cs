using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.ComponentModel;
using TelegramNavigator.Core.Analytics;
using TelegramNavigator.Core.Models;

namespace TelegramNavigator.Desktop.ViewModels;

/// <summary>
/// ViewModel для графа связей (кто кому отвечает).
/// </summary>
public partial class ReplyGraphViewModel : ViewModelBase
{
    public ObservableCollection<GraphNodeViewModel> Nodes { get; } = new();
    public ObservableCollection<GraphLinkViewModel> Links { get; } = new();

    public double Width { get; set; } = 600;
    public double Height { get; set; } = 400;
    public int MaxCount { get; private set; } = 1;

    private List<ReplyEdge> _pairs = new();

    public void Update(IReadOnlyList<ChatMessage> messages, IChatAnalyzer analyzer)
    {
        _pairs = analyzer.GetReplyPairs(messages, 20).ToList();
        if (_pairs.Count == 0) return;

        var authors = _pairs
            .SelectMany(p => new[] { p.From, p.To })
            .Distinct()
            .OrderBy(a => a)
            .ToList();

        MaxCount = _pairs.Max(p => p.Count);

        var centerX = Width / 2;
        var centerY = Height / 2;
        var radius = Math.Min(Width, Height) / 2 - 60;

        Nodes.Clear();
        for (int i = 0; i < authors.Count; i++)
        {
            var angle = 2 * Math.PI * i / authors.Count - Math.PI / 2;
            Nodes.Add(new GraphNodeViewModel(
                authors[i],
                centerX + radius * Math.Cos(angle),
                centerY + radius * Math.Sin(angle),
                GetColor(i)));
        }

        RebuildLinks();
    }

    public void MoveNode(string? name, double x, double y)
    {
        var node = Nodes.FirstOrDefault(n => n.Name == name);
        if (node is null) return;
        node.MoveTo(x, y);
        RebuildLinks();
    }

    private void RebuildLinks()
    {
        Links.Clear();
        foreach (var pair in _pairs)
        {
            var fromNode = Nodes.FirstOrDefault(n => n.Name == pair.From);
            var toNode = Nodes.FirstOrDefault(n => n.Name == pair.To);
            if (fromNode is null || toNode is null) continue;

            var weight = (double)pair.Count / MaxCount;
            Links.Add(new GraphLinkViewModel(
                X1: fromNode.X, Y1: fromNode.Y,
                X2: toNode.X, Y2: toNode.Y,
                Thickness: 1 + weight * 6,
                Count: pair.Count));
        }
    }

    private static string GetColor(int index)
    {
        var colors = new[] {
            "#FF5733", "#33FF57", "#3357FF", "#FF33F1",
            "#F1FF33", "#33FFF5", "#FF8633", "#8E33FF",
            "#FF3380", "#33FF80"
        };
        return colors[index % colors.Length];
    }
}

public partial class GraphNodeViewModel : ViewModelBase
{
    public GraphNodeViewModel(string name, double x, double y, string color)
    {
        Name = name;
        _x = x;
        _y = y;
        Color = color;
    }

    public string Name { get; }
    public string Color { get; }

    [ObservableProperty]
    private double _x;

    [ObservableProperty]
    private double _y;

    public void MoveTo(double x, double y)
    {
        X = x;
        Y = y;
    }
}

public record GraphLinkViewModel(
    double X1, double Y1, double X2, double Y2,
    double Thickness, int Count);