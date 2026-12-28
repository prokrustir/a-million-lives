namespace Lives.Ui;

using Godot;

// The land painted by the processor: one picture of the whole world, and over it a sharp one of the part in view, made anew away from the screen whenever the view has moved.
public partial class WorldMap
{
    /// <summary>The Mac paints the land this way always; elsewhere LIVES_SLATE=1 asks for it, to try it out.</summary>
    static readonly bool ByHand = OS.GetName() == "macOS" || OS.GetEnvironment("LIVES_SLATE") != "";
    sealed class Picture { public TextureRect Box = null!; public string Key = ""; public Rect2 Cells; public float Zoom; }
    /// <summary>Is a picture still being painted?</summary>
    public bool Painting => ByHand && cells != null && now != null && (busy || whole?.Key != tintKey);
    ColorRect? deep; Picture? whole, part; float[] bare = []; byte[] inks = []; volatile int ask; bool busy; Task work = Task.CompletedTask; string painting = "";

    Picture NewPicture() { var t = new TextureRect { ShowBehindParent = true, MouseFilter = MouseFilterEnum.Ignore, ExpandMode = TextureRect.ExpandModeEnum.IgnoreSize, StretchMode = TextureRect.StretchModeEnum.Scale, TextureFilter = TextureFilterEnum.Linear, Visible = false }; AddChild(t); return new() { Box = t }; }
    /// <summary>Put both pictures where the view is now, and ask for what is missing.</summary>
    void Lay()
    {
        if (deep == null) { deep = new() { Color = new("1a428a"), ShowBehindParent = true, MouseFilter = MouseFilterEnum.Ignore }; AddChild(deep); deep.SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect); } whole ??= NewPicture(); part ??= NewPicture(); var seen = new Rect2(ToWorld(Vector2.Zero), Size / zoom);
        foreach (var l in new[] { whole, part }) { l.Box.Visible = l.Key != ""; l.Box.Position = ToScreen(l.Cells.Position.X, l.Cells.Position.Y); l.Box.Size = l.Cells.Size * zoom; }
        if (inks.Length == 0 || Size.X < 2 || Size.Y < 2) return;
        // points of the screen are finer than the units the page is laid out in
        float dense = Math.Max(1, GetViewportTransform().Scale.X), points = Size.X * Size.Y * dense * dense; if (points > 2.6e6f) dense *= MathF.Sqrt(2.6e6f / points);
        bool sharp = part.Key == tintKey && part.Zoom == zoom * dense && part.Cells.Grow(0.01f).Encloses(seen); if (sharp && whole.Key == tintKey) return; bool all = sharp; // what is in view comes first
        if (busy && painting == tintKey) return; painting = tintKey; int turn = ++ask; // a picture under way is finished first, even if the view has moved on: it is still nearer the mark than the last
        var area = all ? new Rect2(0, 0, W, H) : seen.Grow(Math.Min(seen.Size.X, seen.Size.Y) * 0.12f); float fine = all ? 2 : zoom * dense; int wide = Math.Max(1, (int)MathF.Ceiling(area.Size.X * fine)), tall = Math.Max(1, (int)MathF.Ceiling(area.Size.Y * fine)); area.Size = new Vector2(wide, tall) / fine;
        var g = new Ground { Cells = bare, W = W, H = H, Hues = inks, Provinces = inks.Length / 16, Wash = mode == MapMode.Realms ? 0.42f : mode == MapMode.Land ? 1f : 0.75f }; string key = tintKey; var into = all ? whole : part; busy = true;
        work = Task.Run(() =>
        {
            var px = g.Paint(new(area.Position.X, area.Position.Y), 1 / fine, wide, tall, () => turn != ask); if (px == null) return;
            Callable.From(() => { if (!IsInstanceValid(this) || turn != ask) return; busy = false; into.Box.Texture = ImageTexture.CreateFromImage(Image.CreateFromData(wide, tall, false, Image.Format.Rgb8, px)); into.Key = key; into.Cells = area; into.Zoom = fine; QueueRedraw(); }).CallDeferred();
        });
    }
    /// <summary>Nobody may paint once the game is closing.</summary>
    public override void _ExitTree() { ask++; work.Wait(2000); }
}
