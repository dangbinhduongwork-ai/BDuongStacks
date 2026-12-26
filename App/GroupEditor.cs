using BDuong;
using System.IO;
using System.Windows;
using System.Windows.Input;
using Node = BDuong.Binding;

namespace BDuongStacks;

internal sealed partial class Surface
{
    readonly HashSet<int> selection = [];
    Node[] copied = [];

    internal void SelectGroup(int index, bool extend)
    {
        if (!extend || index < 0) selection.Clear();
        if (index >= 0)
        {
            if (extend && Selected != null) selection.Add(selected);
            if (!selection.Add(index) && extend) selection.Remove(index);
        }
        selected = selection.Contains(index) ? index : selection.DefaultIfEmpty(-1).Last();
        if (extend) Note?.Invoke($"Đã chọn {selection.Count} nút. Kéo cả nhóm hoặc dùng Ctrl+C, Ctrl+V.");
    }

    int[] Chosen() => selection.Contains(selected) ? selection.Order().ToArray() : Selected == null ? [] : [selected];

    internal void PreviewInspectorHover()
    {
        if(Selected is { } n) UpdateHover(Center(n));
    }
    internal int SelectionCount => Chosen().Length;
    bool Nudge(Key key,bool large)
    {
        if (!Editing || listening || padIndex>=0 || picking || addingTouch || choosingZone || dragging ||
            Selected is not { } anchor || ActualWidth<1 || ActualHeight<1) return false;
        double step=large?10:1;
        double x=key==Key.Left?-step:key==Key.Right?step:0;
        double y=key==Key.Up?-step:key==Key.Down?step:0;
        if (x==0 && y==0) return false;
        // One editor unit, independent of the optional mouse snap grid.
        DragSelection(anchor.X+x/ActualWidth,anchor.Y+y/ActualHeight,false);
        Change(); SelectionChanged?.Invoke();
        return true;
    }

    internal void AlignSelection(bool sameX)
    {
        if (!Editing || Selected is not { } anchor || SelectionCount<2) return;
        foreach(int index in Chosen())
        {
            var n=Map.Nodes[index];
            Map.Nodes[index]=sameX ? n with { X=anchor.X } : n with { Y=anchor.Y };
        }
        Change(); SelectionChanged?.Invoke(); FocusBoard();
    }

    internal void CopySelection()
    {
        if (!Editing) return;
        var items = Chosen().Select(i => Map.Nodes[i]).ToArray();
        if (items.Length == 0 || items.Any(n => n.Disabled || n.Tool is "WASD" or "Look"))
        {
            Note?.Invoke("Chọn các nút đang bật, trừ F1 và D-pad.");
            return;
        }
        copied = items;
        Note?.Invoke($"Đã sao chép {items.Length} nút. Bấm vị trí trống rồi Ctrl+V.");
    }

    internal void PasteSelection()
    {
        if (!Editing || copied.Length == 0 || ActualWidth <= 0 || ActualHeight <= 0) return;
        try
        {
            var pasted = Map.Paste(copied, pending?.X / ActualWidth, pending?.Y / ActualHeight);
            selection.Clear(); selection.UnionWith(pasted);
            selected = pasted[0]; pending = null; padIndex = -1;
            Change(); SelectionChanged?.Invoke(); FocusBoard();
            Note?.Invoke($"Đã dán {pasted.Length} nút với phím trống. Ctrl+Z để hoàn tác.");
        }
        catch (InvalidDataException e) { Note?.Invoke(e.Message); }
    }

    internal void ExerciseGroup()
    {
        var original = Map;
        var demo = new Layout { Fps = new(Snap: true) };
        Load(demo, true);
        SelectGroup(2, false); SelectGroup(3, true);
        var vector = Map.Nodes[3].X - Map.Nodes[2].X;
        DragSelection(.56, .42); Change();
        if (Math.Abs(Map.Nodes[3].X - .55) > .0001 || Math.Abs(Map.Nodes[3].X - Map.Nodes[2].X - vector) > .0001)
            throw new InvalidOperationException("Grid group displacement");
        var oldY=Map.Nodes[3].Y;
        if (!Nudge(Key.Up,false) || Math.Abs((oldY-Map.Nodes[3].Y)*ActualHeight-1)>.00001 ||
            Math.Abs(Map.Nodes[3].X-Map.Nodes[2].X-vector)>.00001)
            throw new InvalidOperationException("Editor nudge should bypass snap");
        AlignSelection(false);
        if (Map.Nodes[2].Y!=Map.Nodes[3].Y) throw new InvalidOperationException("Align group on last selected");
        int before = Map.Nodes.Count;
        CopySelection(); PasteSelection();
        if (Map.Nodes.Count != before + 2) throw new InvalidOperationException("Group paste");
        Remove();
        if (Map.Nodes.Count != before) throw new InvalidOperationException("Group delete");
        History(false);
        if (Map.Nodes.Count != before + 2) throw new InvalidOperationException("Group undo");
        var targetNode = Map.Nodes[2];
        SelectGroup(2, false); SelectGroup(3, true);
        string beforeHoverDelete = Map.Export();
        UpdateHover(Center(targetNode));
        if (!ReferenceEquals(hovered, targetNode)) throw new InvalidOperationException("Hover target");
        UpdateHover(SettingsPoint(targetNode));
        EditAt(SettingsPoint(targetNode),MouseButton.Left);
        if(!ReferenceEquals(Selected,targetNode) || Map.Export()!=beforeHoverDelete)
            throw new InvalidOperationException("Hover settings must only select the pointed node");
        SelectGroup(3,true);
        UpdateHover(Center(targetNode));
        UpdateHover(DeletePoint(targetNode));
        EditAt(DeletePoint(targetNode), MouseButton.Left);
        if (Map.Nodes.Count != before + 1 || Map.Nodes.Exists(n => ReferenceEquals(n, targetNode)))
            throw new InvalidOperationException("Hover delete must remove only the pointed node");
        History(false);
        if (Map.Export() != beforeHoverDelete) throw new InvalidOperationException("Undo hover deletion");
        copied = [];
        SelectGroup(1, false); ShowInspector(); UpdateLayout();
        SelectGroup(2, false); ShowInspector(); UpdateLayout();
        Load(original, true);
    }

    internal void DragSelection(double x, double y, bool snap=true)
    {
        if (Selected is not { } anchor) return;
        var indices = Chosen();
        if (snap && Map.Fps.Snap) { x = Math.Round(x * 40) / 40; y = Math.Round(y * 40) / 40; }
        var dx = Math.Clamp(x - anchor.X, -indices.Min(i => Map.Nodes[i].X), 1 - indices.Max(i => Map.Nodes[i].X));
        var dy = Math.Clamp(y - anchor.Y, -indices.Min(i => Map.Nodes[i].Y), 1 - indices.Max(i => Map.Nodes[i].Y));
        foreach (int index in indices)
        {
            var node = Map.Nodes[index];
            Map.Nodes[index] = node with { X = Math.Clamp(node.X + dx, 0, 1), Y = Math.Clamp(node.Y + dy, 0, 1) };
        }
    }
}
