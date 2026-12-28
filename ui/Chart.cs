namespace Lives.Ui;

using System.Globalization;
using Godot;

/// <summary>One figure over the years, as a line. Move the pointer over it to read a single year.</summary>
public partial class Chart : Control
{
    public double[] Values = []; public int First; public Color Ink; public string Form = "N0";
    const float Top = 24, Bottom = 24; float hover = -1;
    public Chart() { CustomMinimumSize = new Vector2(100, 134); SizeFlagsHorizontal = SizeFlags.ExpandFill; MouseExited += () => { hover = -1; QueueRedraw(); }; }
    public override void _GuiInput(InputEvent e) { if (e is InputEventMouseMotion m) { hover = m.Position.X; QueueRedraw(); } }

    public override void _Draw()
    {
        int n = Values.Length; double hi = Values.Max(), lo = Math.Min(Values.Min(), hi * 0.6), span = hi - lo > 0 ? hi - lo : 1; float floor = Size.Y - Bottom;
        Vector2 At(int k) => new(5 + k / (float)(n - 1) * (Size.X - 10), floor - 4 - (float)((Values[k] - lo) / span) * (floor - Top - 8));
        string Show(double v) => v.ToString(Form, CultureInfo.InvariantCulture);
        void Write(string t, float x, float y, HorizontalAlignment a, Color c, Font f) { float w = f.GetStringSize(t, HorizontalAlignment.Left, -1, 15).X; DrawString(f, new Vector2(a == HorizontalAlignment.Left ? x : a == HorizontalAlignment.Right ? x - w : x - w / 2, y), t, HorizontalAlignment.Left, -1, 15, c); }
        var line = Enumerable.Range(0, n).Select(At).ToArray();
        for (int k = 1; k < n; k++) DrawColoredPolygon([line[k - 1], line[k], new Vector2(line[k].X, floor), new Vector2(line[k - 1].X, floor)], new Color(Ink, 0.13f));
        DrawLine(new Vector2(0, floor), new Vector2(Size.X, floor), Look.LineC, 1); DrawPolyline(line, Ink, 2.2f, true);
        Write(First.ToString(), 4, Size.Y - 6, HorizontalAlignment.Left, Look.Mute, Look.Body); Write((First + n - 1).ToString(), Size.X - 4, Size.Y - 6, HorizontalAlignment.Right, Look.Mute, Look.Body);
        if (hover >= 0)
        {
            int k = Math.Clamp((int)Math.Round((hover - 5) / (Size.X - 10) * (n - 1)), 0, n - 1); var p = line[k]; DrawLine(new Vector2(p.X, Top - 4), new Vector2(p.X, floor), Look.Mute, 1); DrawCircle(p, 5, Look.Paper, true, -1, true); DrawCircle(p, 3.6f, Ink, true, -1, true);
            Write($"{First + k}: {Show(Values[k])}", Math.Clamp(p.X, 60, Size.X - 60), 15, HorizontalAlignment.Center, Look.Ink, Look.Bold);
        }
        else { Write(T($"highest {Show(hi)}"), 4, 15, HorizontalAlignment.Left, Look.Mute, Look.Body); Write(T($"now {Show(Values[^1])}"), Size.X - 4, 15, HorizontalAlignment.Right, Look.Ink, Look.Bold); }
    }
}
