using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using TelegramNavigator.Core.Analytics;
using TelegramNavigator.Core.Models;

namespace TelegramNavigator.Desktop.ViewModels;

public partial class ReplyGraphViewModel : ViewModelBase
{
    public ObservableCollection<GraphNodeViewModel> Nodes { get; } = new();
    public ObservableCollection<GraphLinkViewModel> Links { get; } = new();
    public ObservableCollection<ReplyEdgeViewModel> Edges { get; } = new();

    public double Width { get; set; } = 600;
    public double Height { get; set; } = 400;
    public int MaxCount { get; private set; } = 1;

    [ObservableProperty]
    private bool _isGraphView = true;

    [ObservableProperty]
    private bool _isListView;

    partial void OnIsGraphViewChanged(bool value)
    {
        IsListView = !value;
    }

    partial void OnIsListViewChanged(bool value)
    {
        IsGraphView = !value;
    }

    private List<ReplyEdge> _pairs = new();

    public void Update(IReadOnlyList<ChatMessage> messages, IChatAnalyzer analyzer)
    {
        _pairs = analyzer.GetReplyPairs(messages, 20).ToList();
        if (_pairs.Count == 0) return;

        var authors = _pairs.SelectMany(p => new[] { p.From, p.To }).Distinct().OrderBy(a => a).ToList();
        MaxCount = _pairs.Max(p => p.Count);

        var cx = Width / 2;
        var cy = Height / 2;
        var r = Math.Min(Width, Height) / 2 - 60;

        Nodes.Clear();
        for (int i = 0; i < authors.Count; i++)
        {
            var a = 2 * Math.PI * i / authors.Count - Math.PI / 2;
            Nodes.Add(new GraphNodeViewModel(authors[i], cx + r * Math.Cos(a), cy + r * Math.Sin(a), GetColor(i)));
        }

        Edges.Clear();
        foreach (var p in _pairs)
            Edges.Add(new ReplyEdgeViewModel(p.From, p.To, p.Count));

        RebuildLinks();
    }

    public void MoveNode(string? name, double x, double y)
    {
        var node = Nodes.FirstOrDefault(n => n.Name == name);
        if (node is null) return;
        node.MoveTo(x, y);
        RebuildLinks();
    }

    [RelayCommand]
    private void ToggleView() => IsGraphView = !IsGraphView;

    private void RebuildLinks()
    {
        Links.Clear();
        foreach (var pair in _pairs)
        {
            var fn = Nodes.FirstOrDefault(n => n.Name == pair.From);
            var tn = Nodes.FirstOrDefault(n => n.Name == pair.To);
            if (fn is null || tn is null) continue;
            var w = (double)pair.Count / MaxCount;
            Links.Add(new GraphLinkViewModel(fn.X, fn.Y, tn.X, tn.Y, 1 + w * 6, pair.Count));
        }
    }

    private static string GetColor(int i)
    {
        var c = new[] { "#FF5733","#33FF57","#3357FF","#FF33F1","#F1FF33","#33FFF5","#FF8633","#8E33FF","#FF3380","#33FF80" };
        return c[i % c.Length];
    }
}

public partial class ReplyEdgeViewModel : ViewModelBase
{
    public ReplyEdgeViewModel(string from, string to, int count)
    {
        From = from;
        To = to;
        Count = count;
    }

    public string From { get; }
    public string To { get; }
    public int Count { get; }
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

    public void MoveTo(double x, double y) { X = x; Y = y; }
}

public record GraphLinkViewModel(double X1, double Y1, double X2, double Y2, double Thickness, int Count);