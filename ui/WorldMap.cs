namespace Lives.Ui;

using Godot;
using Lives.Engine;
using Lives.Play;

public enum MapMode { Realms, Land, Faiths, Peoples, Crowding, Bread, Unrest, Pestilence }

/// <summary>What the map shows of one moment. It is taken while the world stands still, so the map can be drawn while the world moves on.</summary>
public sealed class Snapshot
{
    public int month, people;
    public int[] realm = [], occup = [], faith = [], culture = [], pop = []; public float[] bread = [], unrest = [], plague = [];
    public List<(int Realm, int Town, string Name)> capitals = new();
    public List<(float X, float Y, int Realm, int Men)> armies = new();
    public List<(int Sett, int Kind)> beasts = new();
    /// <summary>Each settlement: 0 hamlet to 3 city, its people, its buildings and its walls.</summary>
    public (int Kind, int Pop, int Buildings, int Walls)[] setts = [];

    public static Snapshot Take()
    {
        var v = Sim.provs; var s = new Snapshot
        {
            month = Sim.month, people = Sim.live.Count,
            realm = v.Select(p => p.realm).ToArray(), occup = v.Select(p => p.occup).ToArray(), faith = v.Select(p => p.faith).ToArray(), culture = v.Select(p => p.culture).ToArray(),
            pop = v.Select(p => p.pop).ToArray(), bread = v.Select(p => p.price[0]).ToArray(), unrest = v.Select(p => p.unrest).ToArray(), plague = new float[v.Count],
            setts = Sim.setts.Select(z => (z.kind, z.pop, (int)z.bld, (int)z.walls)).ToArray(),
        };
        foreach (var z in Sim.setts)
        {
            s.plague[z.prov] += z.inf[Defs.PLAGUE] + z.inf[Defs.GREY];
            if (z.menace != 0) s.beasts.Add((z.id, z.menace));
        }
        for (int p = 0; p < v.Count; p++) s.plague[p] /= Math.Max(1, v[p].pop);
        foreach (var r in Sim.realms)
        {
            if (!r.alive) continue;
            s.capitals.Add((r.id, v[r.capital].town, Game.RealmShort(r.id)));
            if (r.war != 0 && Game.MenOf(r.id) > 9) s.armies.Add((v[r.armyprov].x, v[r.armyprov].y, r.id, Game.MenOf(r.id)));
        }
        return s;
    }
}

/// <summary>The map: painted land, tinted by realm, faith or anything else, with towns and names that appear as you come closer.</summary>
public partial class WorldMap : Control
{
    static int W => Geo.MW; static int H => Geo.MH; 
    const float Close = 8.5f, Closest = 64;
    public event System.Action<int>? SettlementPicked, ProvincePicked;
    /// <summary>Settlement to mark with a ring, and where the player lives; -1 for none.</summary>
    public int Marked = -1, Home = -1;

    MapMode mode; Snapshot? now;
    ImageTexture? cells, hues; string tintKey = "", ownInks = ""; float[] elev = []; ColorRect? floor; ShaderMaterial? paint;
    List<(int Broad, Vector2[] Line)> rivers = new();
    Vector2 centre; float zoom = 1.5f;
    bool dragging; float moved; readonly Dictionary<int, Vector2> fingers = new();

    public MapMode Mode { get => mode; set { mode = value; Tint(); QueueRedraw(); } }
    public void Show(Snapshot s) { if (now != null && now.setts.Length != s.setts.Length) { roads = null; wild.Clear(); } now = s; Tint(); QueueRedraw(); }

    // ---- colours
    static Color Rgb(int r, int g, int b) => Color.Color8((byte)r, (byte)g, (byte)b);
    public static Color RealmColor(int i) { if (Lives.Play.Game.InkOf(i) is { } own) return Color.Color8((byte)(own >> 16), (byte)(own >> 8), (byte)own); float l = (50 + i % 3 * 5) / 100f, s = 0.58f, a = s * Math.Min(l, 1 - l), v = l + a; return Color.FromHsv((i * 137.508f + 20) % 360 / 360f, 2 * (1 - l / v), v); }
    static readonly Color[] FAITHS = [Rgb(90, 130, 190), Rgb(240, 190, 60), Rgb(70, 160, 90), Rgb(150, 60, 140), Rgb(30, 150, 150), Rgb(110, 170, 230), Rgb(225, 110, 60), Rgb(110, 110, 125), Rgb(190, 40, 40), Rgb(245, 235, 210), Rgb(255, 120, 30), Rgb(190, 170, 220)];
    static readonly Color[] PEOPLES = Portrait.PEOPLES.Select(h => new Color(h)).ToArray();
    static Color Ramp(float t, Color a, Color b, Color c) { t = Math.Clamp(t, 0, 1); return t < 0.5f ? a.Lerp(b, t * 2) : b.Lerp(c, t * 2 - 1); }
    Color ColorOf(int p)
    {
        var s = now!;
        return mode switch
        {
            MapMode.Realms => RealmColor(s.realm[p]), MapMode.Faiths => FAITHS[s.faith[p]], MapMode.Peoples => PEOPLES[s.culture[p]],
            MapMode.Crowding => Ramp(s.pop[p] / 14000f, Rgb(245, 236, 200), Rgb(226, 130, 70), Rgb(130, 20, 60)),
            MapMode.Bread => Ramp((s.bread[p] - 4) / 26, Rgb(70, 150, 110), Rgb(240, 220, 120), Rgb(190, 40, 40)),
            MapMode.Unrest => Ramp(s.unrest[p] * 2, Rgb(90, 150, 190), Rgb(240, 220, 130), Rgb(200, 40, 40)),
            MapMode.Pestilence => Ramp(MathF.Sqrt(s.plague[p]) * 2.2f, Rgb(225, 225, 215), Rgb(140, 110, 150), Rgb(30, 10, 40)),
            _ => Colors.Transparent,
        };
    }

    // ---- painting the land
    static float Speck(int x, int y) { unchecked { int h = x * 374761393 + y * 668265263; h = (h ^ (int)((uint)h >> 13)) * 1274126177; return (uint)(h ^ (int)((uint)h >> 16)) / 4294967296f; } }
    /// <summary>Ready the land of a new world for the graphics card, which works out the ground for each point of the screen (data/land.txt). May be done away from the screen; call Painted afterwards from the main thread.</summary>
    public byte[] Paint()
    {
        var g = Sim.geo; var high = (float[])g.elev.Clone(); tintKey = "";
        // no town may lie under the smoothed sea
        foreach (var z in Sim.setts) { float h = Height(high, z.cell % W, z.cell / W); if (h < 0.03f) high[z.cell] += (0.03f - h) / 0.75f; }
        elev = high; Scenery.High = high; var px = new float[W * H * 4]; for (int o = 0; o < W * H; o++) { px[o * 4] = high[o]; px[o * 4 + 1] = g.biome[o]; px[o * 4 + 2] = g.prov[o]; }
        Rivers(g); return System.Runtime.InteropServices.MemoryMarshal.AsBytes(px.AsSpan()).ToArray();
    }
    public void Painted(byte[] px)
    {
        if (ByHand) { bare = System.Runtime.InteropServices.MemoryMarshal.Cast<byte, float>(px).ToArray(); ask++; busy = false; foreach (var l in new[] { whole, part }) if (l != null) l.Key = ""; }
        cells = ImageTexture.CreateFromImage(Image.CreateFromData(W, H, false, Image.Format.Rgbaf, px)); hues = null; inks = [];
        if (floor == null && !ByHand)
        {
            var code = "shader_type canvas_item;\nuniform sampler2D cells : filter_nearest; uniform sampler2D hues : filter_nearest; uniform vec2 world; uniform vec2 corner; uniform vec2 span; uniform float grain; uniform float wash;\n" + FileAccess.GetFileAsString("res://data/land.txt") + "\nvoid fragment() { COLOR = vec4(land(corner + UV * span, grain), 1.0); }";
            paint = new() { Shader = new() { Code = code } }; floor = new() { Material = paint, ShowBehindParent = true, MouseFilter = MouseFilterEnum.Ignore }; AddChild(floor); floor.SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);
        }
        if (paint != null) { paint.SetShaderParameter("cells", cells); paint.SetShaderParameter("world", new Vector2(W, H)); } zoom = Cover; centre = new(W / 2f, H / 2f); towns.Clear(); wild.Clear(); roads = null; QueueRedraw();
    }
    /// <summary>The height at a place in cells, smooth from cell to cell, by the same weights as in land.txt.</summary>
    public static float Height(float[] elev, float x, float y)
    {
        static float Far(float x) => (((-7 / 3f * x + 12) * x - 20) * x + 32 / 3f) / 6; static float Near(float x) => ((7 * x - 12) * x * x + 16 / 3f) / 6; static float Weight(int k, float f) => k switch { 0 => Far(1 + f), 1 => Near(f), 2 => Near(1 - f), _ => Far(2 - f) };
        int i = (int)MathF.Floor(x), j = (int)MathF.Floor(y); float sum = 0; for (int n = 0; n < 4; n++) for (int k = 0; k < 4; k++) sum += elev[Math.Clamp(j + n - 1, 0, H - 1) * W + Math.Clamp(i + k - 1, 0, W - 1)] * Weight(k, x - i) * Weight(n, y - j); return sum;
    }
    /// <summary>The nine cells about a place in cells, and how much each of them counts there.</summary>
    public static IEnumerable<(int Cell, float Part)> Around(float x, float y)
    {
        static float Third(int k, float f) => k switch { 0 => 0.5f * (0.5f - f) * (0.5f - f), 1 => 0.75f - f * f, _ => 0.5f * (0.5f + f) * (0.5f + f) };
        int i = (int)MathF.Floor(x + 0.5f), j = (int)MathF.Floor(y + 0.5f); for (int n = 0; n < 3; n++) for (int k = 0; k < 3; k++) yield return (Math.Clamp(j + n - 1, 0, H - 1) * W + Math.Clamp(i + k - 1, 0, W - 1), Third(k, x - i) * Third(n, y - j));
    }
    /// <summary>The province at a place of the map, or -1 at sea.</summary>
    int ProvinceAt(float x, float y)
    {
        x -= 0.5f; y -= 0.5f; if (elev.Length == 0 || x < 0 || y < 0 || x > W - 1 || y > H - 1 || Height(elev, x, y) < 0) return -1;
        var most = Around(x, y).Where(c => Sim.geo.prov[c.Cell] < Sim.provs.Count).GroupBy(c => (int)Sim.geo.prov[c.Cell]).Select(l => (Id: l.Key, Sum: l.Sum(c => c.Part))).OrderByDescending(l => l.Sum).FirstOrDefault((Id: -1, Sum: 0)); return most.Id;
    }
    /// <summary>Each river cell is joined to the lowest river or water beside it, a little out of line so that nothing looks ruled.</summary>
    void Rivers(Geo g)
    {
        var lines = new List<(int, Vector2[])>(); var flow = new Dictionary<int, int>();
        Vector2 Wobble(int q) => new(q % W + 0.5f + (Speck(q % W, q / W + 9) - 0.5f) * 0.7f, q / W + 0.5f + (Speck(q % W + 5, q / W) - 0.5f) * 0.7f);
        // from the waters upstream, the lowest reach first, as the land itself was drained: so every river comes out somewhere
        int[] round = { 1, -1, W, -W, W + 1, W - 1, 1 - W, -1 - W }; var front = new PriorityQueue<int, float>();
        for (int y = 1; y < H - 1; y++) for (int x = 1; x < W - 1; x++)
            { int o = y * W + x; if (g.river[o] > 0 && g.biome[o] > Geo.LAKE) foreach (int d in round) if (g.biome[o + d] <= Geo.LAKE) { flow[o] = o + d; front.Enqueue(o, g.elev[o]); break; } }
        while (front.TryDequeue(out int o, out _)) foreach (int d in round) { int q = o + d; if (g.river[q] > 0 && g.biome[q] > Geo.LAKE && flow.TryAdd(q, o)) front.Enqueue(q, g.elev[q]); }
        var fed = flow.Values.ToHashSet();
        foreach (var (o, to) in flow)
        {
            int k = Math.Min((int)g.river[o], 3); var (a, b) = (Wobble(o), Wobble(to)); var mid = (a + b) / 2; var l = new List<Vector2>(); if (!fed.Contains(o)) l.Add(a); l.Add(mid);
            if (!flow.TryGetValue(to, out int on)) l.Add(b); else { var end = (b + Wobble(on)) / 2; for (int n = 1; n <= 6; n++) { float t = n / 6f; l.Add(mid.Lerp(b, t).Lerp(b.Lerp(end, t), t)); } }
            lines.Add((k, l.ToArray()));
        }
        rivers = lines;
    }

    /// <summary>Colour the provinces over the land, with borders between realms and stripes where an enemy stands.</summary>
    void Tint()
    {
        var s = now; if (s == null || cells == null) return;
        var own = string.Join(',', Lives.Play.Game.inks); if (own != ownInks) { ownInks = own; drawings.Clear(); }
        var key = mode + own + (mode == MapMode.Realms ? string.Join(',', s.realm) + string.Join(',', s.occup) : mode == MapMode.Land ? string.Join(',', s.realm) : s.month.ToString()); if (key == tintKey && hues != null) return; tintKey = key;
        int np = s.realm.Length, alpha = mode == MapMode.Land ? 0 : mode == MapMode.Realms ? 118 : 178;
        var px = new byte[np * 16]; void Put(int at, Color c, int a) { px[at] = (byte)c.R8; px[at + 1] = (byte)c.G8; px[at + 2] = (byte)c.B8; px[at + 3] = (byte)a; }
        for (int p = 0; p < np; p++) { if (alpha > 0) Put(p * 4, ColorOf(p), alpha); Put((np + p) * 4, RealmColor(s.realm[p]).Darkened(0.58f), 235); if (s.occup[p] < 255 && mode == MapMode.Realms) Put((np * 2 + p) * 4, RealmColor(s.occup[p]), 210); px[(np * 3 + p) * 4] = (byte)s.realm[p]; px[(np * 3 + p) * 4 + 3] = 255; }
        inks = px; hues = ImageTexture.CreateFromImage(Image.CreateFromData(np, 4, false, Image.Format.Rgba8, px)); paint?.SetShaderParameter("hues", hues);
    }

    // ---- moving about
    float Least => Math.Min(Size.X / W, Size.Y / H) * 0.98f; float Cover => Math.Max(Size.X / W, Size.Y / H);
    Vector2 ToScreen(float x, float y) => (new Vector2(x, y) - centre) * zoom + Size / 2;
    Vector2 ToWorld(Vector2 p) => (p - Size / 2) / zoom + centre;
    void Keep()
    {
        zoom = Math.Clamp(zoom, Least, Closest); var half = Size / 2 / zoom;
        static float Hold(float v, float half, float all) => all < 2 * half ? all / 2 : Math.Clamp(v, half - 4, all - half + 4); // a world smaller than the window stays in the middle
        centre = new(Hold(centre.X, half.X, W), Hold(centre.Y, half.Y, H));
    }
    public void ZoomAt(Vector2 p, float f) { var at = ToWorld(p); zoom = Math.Clamp(zoom * f, Least, Closest); centre = at - (p - Size / 2) / zoom; QueueRedraw(); }
    public void ZoomMiddle(float f) => ZoomAt(Size / 2, f);
    public void FlyTo(int sett, float closer = 0) { var (x, y) = Spot(sett); centre = new(x, y); zoom = Math.Max(zoom, closer); QueueRedraw(); }
    /// <summary>Cells with a number on them, for choosing where to build; and a look at one of them.</summary>
    public List<int> Spots = [];
    public void LookAt(int cell, float closer) { centre = new(cell % W + 0.5f, cell / W + 0.5f); zoom = Math.Max(zoom, closer); QueueRedraw(); }
    static (float X, float Y) Spot(int sett) { int c = Sim.setts[sett].cell; return (c % W + 0.5f, c / W + 0.5f); }

    public override void _GuiInput(InputEvent e)
    {
        if (cells == null) return;
        switch (e)
        {
            // two fingers move the map and bring it closer; one finger comes as a mouse
            case InputEventScreenTouch t: if (t.Pressed) fingers[t.Index] = t.Position; else fingers.Remove(t.Index); if (fingers.Count > 1) dragging = false; break;
            case InputEventScreenDrag d when fingers.ContainsKey(d.Index):
                if (fingers.Count != 2) { fingers[d.Index] = d.Position; break; }
                var (a0, b0) = (fingers.Values.First(), fingers.Values.Last()); fingers[d.Index] = d.Position; var (a1, b1) = (fingers.Values.First(), fingers.Values.Last());
                centre -= ((a1 + b1) - (a0 + b0)) / 2 / zoom; ZoomAt((a1 + b1) / 2, Math.Clamp(a1.DistanceTo(b1) / Math.Max(1, a0.DistanceTo(b0)), 0.5f, 2)); break;
            case InputEventMouseButton { ButtonIndex: MouseButton.Left } b: if (b.Pressed) { dragging = fingers.Count < 2; moved = dragging ? 0 : 999; } else { dragging = false; if (moved < (Look.Phone ? 12 : 6)) Click(b.Position); } break;
            case InputEventMouseButton { Pressed: true, ButtonIndex: MouseButton.WheelUp } b: ZoomAt(b.Position, 1 + 0.15f * Math.Max(0.2f, b.Factor)); break;
            case InputEventMouseButton { Pressed: true, ButtonIndex: MouseButton.WheelDown } b: ZoomAt(b.Position, 1 / (1 + 0.15f * Math.Max(0.2f, b.Factor))); break;
            case InputEventMouseMotion m when dragging: centre -= m.Relative / zoom; moved += m.Relative.Length(); QueueRedraw(); break;
            case InputEventMagnifyGesture g: ZoomAt(g.Position, g.Factor); break;
            case InputEventPanGesture g: centre += g.Delta * 12 / zoom; QueueRedraw(); break;
        }
    }
    void Click(Vector2 at)
    {
        int best = -1; float near = Look.Phone ? 26 : 16;
        if (now != null) for (int i = 0; i < now.setts.Length; i++) { if (!Shown(i)) continue; var (x, y) = Spot(i); float d = (ToScreen(x, y) - new Vector2(0, 4)).DistanceTo(at); if (d < near) { near = d; best = i; } }
        if (best >= 0) { SettlementPicked?.Invoke(best); return; }
        var w = ToWorld(at); int v = ProvinceAt(w.X, w.Y); if (v >= 0) ProvincePicked?.Invoke(v);
    }
    HashSet<int> capitalTowns = new();
    bool Shown(int i) { int k = now!.setts[i].Kind; return k == 3 || capitalTowns.Contains(i) || k == 2 && zoom >= 1.9f || k == 1 && zoom >= 3.4f || zoom >= 5; }

    // ---- drawing
    readonly List<Rect2> taken = new();
    bool Place(Vector2 at, Vector2 size) { var r = new Rect2(at - size / 2, size); foreach (var t in taken) if (t.Intersects(r)) return false; taken.Add(r); return true; }
    void Write(Font f, string t, Vector2 at, int size, Color ink, float alpha = 0.9f, int halo = 6)
    {
        var w = f.GetStringSize(t, HorizontalAlignment.Left, -1, size); if (!Place(at, new Vector2(w.X + 6, size))) return;
        var p = new Vector2(at.X - w.X / 2, at.Y + (f.GetAscent(size) - f.GetDescent(size)) / 2);
        if (halo > 0) DrawStringOutline(f, p, t, HorizontalAlignment.Left, -1, size, halo, new Color(1, 1, 1, alpha)); DrawString(f, p, t, HorizontalAlignment.Left, -1, size, ink);
    }
    static readonly Color Wall = new("f4efe4"), Roof = new("c8402c"), Blue = new("2347a6"), Thatch = new("a9823f"), Stone = new("d9d5cc"), Dark = new("1b1830"), Crimson = new("d5341f");
    /// <summary>A small drawn town: roofs, a wall, towers.</summary>
    void Town(Vector2 at, float s, int kind, bool castle)
    {
        float line = Math.Max(0.8f, s * 0.09f);
        void Box(float a, float b, float w, float h, Color c) { var r = new Rect2(at + new Vector2(a, b) * s, new Vector2(w, h) * s); DrawRect(r, c); DrawRect(r, Dark, false, line, true); }
        void Peak(float a, float b, float w, float h, Color c) { var p = new[] { at + new Vector2(a, b) * s, at + new Vector2(a + w / 2, b - h) * s, at + new Vector2(a + w, b) * s, at + new Vector2(a, b) * s }; DrawColoredPolygon(p[..3], c); DrawPolyline(p, Dark, line, true); }
        if (kind == 3) { Box(-1.5f, -0.7f, 3, 0.9f, Wall); Box(-1.8f, -1.5f, 0.75f, 1.7f, Wall); Peak(-1.9f, -1.5f, 0.95f, 0.8f, Blue); Box(1.05f, -1.5f, 0.75f, 1.7f, Wall); Peak(0.95f, -1.5f, 0.95f, 0.8f, Blue); Box(-0.45f, -2, 0.9f, 2.2f, Wall); Peak(-0.6f, -2, 1.2f, 1.1f, Roof); }
        else if (kind == 2) { Box(-1.1f, -0.65f, 1, 0.8f, Wall); Peak(-1.25f, -0.65f, 1.3f, 0.7f, Roof); Box(0.1f, -1.1f, 0.7f, 1.25f, Wall); Peak(0, -1.1f, 0.9f, 0.8f, castle ? Blue : Roof); }
        else if (castle) { Box(-0.55f, -1.1f, 1.1f, 1.2f, Stone); Box(-0.8f, -1.4f, 0.45f, 1.5f, Stone); Box(0.35f, -1.4f, 0.45f, 1.5f, Stone); }
        else { Box(-0.5f, -0.5f, 1, 0.6f, Wall); Peak(-0.7f, -0.5f, 1.4f, 0.65f, kind == 1 ? Roof : Thatch); }
    }

    public override void _Draw()
    {
        if (floor != null) floor.Visible = cells != null && now != null; if (cells == null || now == null) { DrawRect(new Rect2(Vector2.Zero, Size), new Color("1a428a")); foreach (var l in new[] { whole, part }) if (l != null) l.Box.Visible = false; return; }
        Keep(); if (ByHand) Lay(); var s = now; taken.Clear(); capitalTowns = s.capitals.Select(c => c.Town).ToHashSet(); var view = new Rect2(-40, -40, Size.X + 80, Size.Y + 80);
        if (paint != null) { paint.SetShaderParameter("corner", ToWorld(Vector2.Zero)); paint.SetShaderParameter("span", Size / zoom); paint.SetShaderParameter("grain", 1 / zoom); paint.SetShaderParameter("wash", mode == MapMode.Realms ? 0.42f : mode == MapMode.Land ? 1f : 0.75f); }
        foreach (var (k, l) in rivers) { if (k < 2 && zoom <= 1.6f) continue; var a = ToScreen(l[0].X, l[0].Y); if (!view.Grow(zoom * 2).HasPoint(a)) continue; DrawPolyline(l.Select(p => ToScreen(p.X, p.Y)).ToArray(), new Color("3f7fc0"), Math.Clamp(zoom * 0.1f * k + 0.25f, 0.6f, 16), true); }
        DrawSetTransform(ToScreen(0, 0), 0, new Vector2(zoom, zoom));
        bool close = zoom >= Close; if (zoom > 4.5f) { roads ??= MakeRoads(s); if (roads.Value.Small.Length > 0 && zoom > 7) DrawMultiline(roads.Value.Small, new Color(0.83f, 0.74f, 0.55f, 0.75f), 0.045f); if (roads.Value.Great.Length > 0) DrawMultiline(roads.Value.Great, new Color(0.86f, 0.78f, 0.6f, 0.9f), Math.Max(0.075f, 0.8f / zoom)); }
        if (close) Near(s); DrawSetTransform(Vector2.Zero, 0, Vector2.One);

        if (!close) for (int i = 0; i < s.setts.Length; i++)
        {
            if (!Shown(i)) continue; var (x, y) = Spot(i); var p = ToScreen(x, y); if (!view.HasPoint(p)) continue;
            int kind = s.setts[i].Kind; Town(p, Math.Clamp(2.2f + MathF.Sqrt(s.setts[i].Pop) / 55, kind == 3 ? 3.6f : 2.5f, 6.4f) * Math.Min(3.2f, 0.9f + zoom * 0.24f), kind, (s.setts[i].Buildings & Defs.B_CASTLE) != 0);
        }
        if (Home >= 0) { var (x, y) = Spot(Home); var p = ToScreen(x, y) - new Vector2(0, 8); DrawColoredPolygon([p, p + new Vector2(-8.5f, -13), p + new Vector2(8.5f, -13)], Crimson); DrawCircle(p - new Vector2(0, 16), 11.5f, Colors.White, true, -1, true); DrawCircle(p - new Vector2(0, 16), 9.8f, Crimson, true, -1, true); DrawCircle(p - new Vector2(0, 16), 3.6f, Colors.White, true, -1, true); taken.Add(new Rect2(p.X - 12, p.Y - 28, 24, 30)); }
        if (Marked >= 0) { var (x, y) = Spot(Marked); var p = ToScreen(x, y) - new Vector2(0, 3); DrawArc(p, 15, 0, MathF.Tau, 40, Colors.White, 5, true); DrawArc(p, 15, 0, MathF.Tau, 40, Crimson, 2.5f, true); }
        Beasts(s, view);

        if (zoom < 7) RealmNames(s, view);
        else for (int v = 0; v < Sim.provs.Count && v < s.realm.Length; v++) { var p = ToScreen(Sim.provs[v].x, Sim.provs[v].y); if (view.HasPoint(p)) Write(Look.Gothic, Game.VNAME[v], p, (int)Math.Min(28, 13 + zoom), new Color(Look.Ink, 0.72f), halo: 0); }
        foreach (int i in Enumerable.Range(0, s.setts.Length).Where(i => s.setts[i].Kind switch { 3 => zoom > 1.7f, 2 => zoom > 3.2f, 1 => zoom > 6, _ => zoom > 10 } || capitalTowns.Contains(i) && zoom > 1.3f).OrderByDescending(i => s.setts[i].Pop))
        {
            var (x, y) = Spot(i); var p = ToScreen(x, y); if (view.HasPoint(p)) Write(s.setts[i].Kind == 3 ? Look.Heavy : Look.Medium, Game.SNAME[i], p + new Vector2(0, close ? 14 + Scenery.Reach(s.setts[i].Pop) * 0.9f * zoom : 12), s.setts[i].Kind == 3 ? 16 : 15, Look.Ink);
        }
        Armies(s, view);
        for (int n = 0; n < Spots.Count; n++) { var p = ToScreen(Spots[n] % W + 0.5f, Spots[n] / W + 0.5f); if (!view.HasPoint(p)) continue; DrawCircle(p, 15, Crimson, true, -1, true); DrawCircle(p, 12, Colors.White, true, -1, true); var t = (n + 1).ToString(); DrawString(Look.Heavy, p + new Vector2(-Look.Heavy.GetStringSize(t, HorizontalAlignment.Left, -1, 17).X / 2, 6), t, HorizontalAlignment.Left, -1, 17, Look.Ink); }
    }
    // ---- from close by
    void Later() => Callable.From(QueueRedraw).CallDeferred();
    readonly Dictionary<int, (Scenery.Site Site, ArrayMesh? Mesh)> towns = new(); readonly Dictionary<int, ArrayMesh?> wild = new(); (Vector2[] Great, Vector2[] Small)? roads; HashSet<int> settled = new();
    static (Vector2[], Vector2[]) MakeRoads(Snapshot s)
    {
        var spots = Enumerable.Range(0, s.setts.Length).Select(Spot).ToArray(); var joined = Enumerable.Range(0, Sim.provs.Count).SelectMany(a => Sim.adj[a].Where(e => !e.Sea && e.To > a).Select(e => (a, e.To)));
        return Scenery.Roads(Sim.geo, spots, Sim.setts.Take(spots.Length).Select(z => (int)z.prov).ToArray(), Sim.provs.Select(v => (int)v.town).ToArray(), joined);
    }
    /// <summary>Draw the country in view: woods and hills square by square, then the settlements from north to south.</summary>
    void Near(Snapshot s)
    {
        var from = ToWorld(Vector2.Zero); var to = ToWorld(Size); int made = 0;
        if (wild.Count == 0) { settled.Clear(); for (int i = 0; i < s.setts.Length; i++) { var (x, y) = Spot(i); float r = Scenery.Reach(s.setts[i].Pop) + 0.55f; for (int b = (int)(y - r); b <= y + r; b++) for (int a = (int)(x - r); a <= x + r; a++) if ((a + 0.5f - x) * (a + 0.5f - x) + (b + 0.5f - y) * (b + 0.5f - y) < r * r) settled.Add(b * W + a); } }
        if (zoom >= 22) for (int py = Math.Max(0, (int)(from.Y / Scenery.Patch)); py <= (int)(to.Y / Scenery.Patch) && py * Scenery.Patch < H; py++) for (int px = Math.Max(0, (int)(from.X / Scenery.Patch)); px <= (int)(to.X / Scenery.Patch) && px * Scenery.Patch < W; px++)
        {
            int k = py * 1000 + px; if (!wild.TryGetValue(k, out var m)) { if (made > 3) { Later(); continue; } made++; m = wild[k] = Scenery.Wild(Sim.geo, px, py, (x, y) => settled.Contains((int)y * W + (int)x)); } if (m != null) DrawMesh(m, null);
        }
        foreach (int i in Enumerable.Range(0, s.setts.Length).Where(i => { var (x, y) = Spot(i); return x > from.X - 4 && x < to.X + 4 && y > from.Y - 4 && y < to.Y + 5; }).OrderBy(i => Spot(i).Y))
        {
            var z = s.setts[i]; var (x, y) = Spot(i); var site = new Scenery.Site(i, x, y, z.Kind, z.Pop, z.Walls, z.Buildings, Sim.geo.biome[Sim.setts[i].cell]);
            // a town is drawn again only when it has grown or shrunk by some houses, or built something
            if (!towns.TryGetValue(i, out var t) || t.Site with { Pop = z.Pop } != site || Math.Abs(Scenery.Houses(t.Site.Pop) - Scenery.Houses(z.Pop)) > Scenery.Houses(z.Pop) / 20) towns[i] = t = (site, Scenery.Town(Sim.geo, site)); if (t.Mesh != null) DrawMesh(t.Mesh, null);
        }
    }
    void RealmNames(Snapshot s, Rect2 view)
    {
        var sum = new Dictionary<int, (float X, float Y, float N)>();
        for (int v = 0; v < s.realm.Length; v++) { var (x, y, n) = sum.GetValueOrDefault(s.realm[v]); float w = s.pop[v]; sum[s.realm[v]] = (x + Sim.provs[v].x * w, y + Sim.provs[v].y * w, n + w); }
        foreach (var (realm, _, name) in s.capitals.Where(c => sum.ContainsKey(c.Realm)).OrderByDescending(c => sum[c.Realm].N))
        {
            var (x, y, n) = sum[realm]; if (n < 1) continue; var p = ToScreen(x / n, y / n); if (view.HasPoint(p)) Write(Look.Gothic, name, p, (int)Math.Clamp(12 + MathF.Sqrt(n) / 24 * Math.Min(2, zoom * 0.6f), 15, 33), Look.Ink, 0.85f, 7);
        }
    }
}
