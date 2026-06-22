using DiscoControlCentre.Models;

namespace DiscoControlCentre.DataStructures;

public class TreeNode<T>
{
    public T              Value    { get; set; }
    public List<TreeNode<T>> Children { get; } = new();
    public TreeNode<T>?  Parent   { get; set; }

    public TreeNode(T value) => Value = value;

    public void AddChild(TreeNode<T> child)
    {
        child.Parent = this;
        Children.Add(child);
    }
}

public class PlaylistTree
{
    public TreeNode<DJTrack>? Root { get; private set; }

    public void Build(List<DJTrack> tracks)
    {
        Root = new TreeNode<DJTrack>(new DJTrack(0, "── LIBRARY ──", "", 0, Mood.Chill, 0, 0));

        foreach (var mood in Enum.GetValues<Mood>())
        {
            var group = tracks.Where(t => t.Mood == mood).OrderBy(t => t.BPM).ToList();
            if (group.Count == 0) continue;

            var moodNode = new TreeNode<DJTrack>(
                new DJTrack(-1, $"[ {mood} ]", "", 0, mood, 0, 0));
            Root.AddChild(moodNode);

            foreach (var t in group)
                moodNode.AddChild(new TreeNode<DJTrack>(t));
        }
    }

    public List<DJTrack> InOrder()
    {
        var result = new List<DJTrack>();
        if (Root != null) Traverse(Root, result);
        return result;
    }

    private void Traverse(TreeNode<DJTrack> node, List<DJTrack> result)
    {
        if (node.Value.Id > 0) result.Add(node.Value);
        foreach (var child in node.Children)
            Traverse(child, result);
    }

    public List<string> ToDisplayLines()
    {
        var lines = new List<string>();
        if (Root != null) Display(Root, "", true, lines);
        return lines;
    }

    private void Display(TreeNode<DJTrack> node, string indent, bool isRoot, List<string> lines)
    {
        string prefix = isRoot ? "" : (node.Children.Count > 0 ? "▶ " : "  ♪ ");
        lines.Add($"{indent}{prefix}{node.Value}");
        foreach (var child in node.Children)
            Display(child, indent + "    ", false, lines);
    }
}
