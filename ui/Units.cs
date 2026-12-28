namespace Lives.Ui;

using Godot;
using Lives.Engine;

/// <summary>Armies and beasts on the map, from the drawings in data/units.txt.</summary>
public partial class WorldMap
{
    record Art(float W, float H, string Body);
    static readonly Dictionary<string, Art> ART = ReadArt(); readonly Dictionary<(string, int, int), Texture2D> drawings = new();
    static WorldMap? one; public WorldMap() => one = this;
    /// <summary>A drawing for other pages, and how wide it is when it stands `h` high.</summary>
    public static Texture2D Figure(string name, int realm, float h, out float w) { w = h * ART[name].W / ART[name].H; return one!.Drawing(name, realm, h); }
    static Dictionary<string, Art> ReadArt()
    {
        var o = new Dictionary<string, Art>(); foreach (var part in FileAccess.GetFileAsString("res://data/units.txt").Split("\n@").Skip(1)) { var l = part.Split('\n'); var h = l[0].Split(' '); o[h[0]] = new(int.Parse(h[1]), int.Parse(h[2]), l[1]); }
        return o;
    }
    /// <summary>One drawing in the colours of a realm, or in its own for -1.</summary>
    Texture2D Drawing(string name, int realm, float size)
    {
        int big = 24; while (big < size && big < 512) big *= 2; if (drawings.TryGetValue((name, realm, big), out var t)) return t; if (drawings.Count > 300) drawings.Clear();
        var a = ART[name]; var c = realm < 0 ? new Color(0.35f, 0.35f, 0.35f) : RealmColor(realm); var ink = new Color(0.08f, 0.08f, 0.08f); string Hex(Color v) => "#" + v.ToHtml(false);
        var svg = $"<svg xmlns=\"http://www.w3.org/2000/svg\" width=\"{a.W}\" height=\"{a.H}\" viewBox=\"0 0 {a.W} {a.H}\" fill=\"none\">" + a.Body.Replace("{e}", ART["emblem" + (Math.Max(0, realm) * 5 + 3) % 8].Body).Replace("{a}", Hex(c.Lerp(ink, 0.08f))).Replace("{d}", Hex(c.Lerp(ink, 0.45f))).Replace("{l}", Hex(c.Lerp(Colors.White, 0.5f))) + "</svg>";
        var im = new Image(); im.LoadSvgFromString(svg, big / a.H); return drawings[(name, realm, big)] = ImageTexture.CreateFromImage(im);
    }
    /// <summary>Put a drawing with the middle of its foot at a point, `h` points high, turned round if `back`.</summary>
    void Stand(string name, int realm, Vector2 at, float h, bool back) { float w = h * ART[name].W / ART[name].H; DrawTextureRect(Drawing(name, realm, h), new Rect2(at.X - w / 2, at.Y - h, back ? -w : w, h), false); }
    /// <summary>Where each of a host's people stands about its banner, in heights of a soldier, from the back row to the front.</summary>
    static List<(string Name, float X, float Y)> Ranks(int men)
    {
        int n = men < 60 ? 3 : men < 150 ? 5 : men < 400 ? 8 : men < 900 ? 12 : 16, riders = men < 60 ? 0 : men < 150 ? 1 : men < 400 ? 2 : 3, wide = n > 8 ? 4 : 3, rows = (n + wide - 1) / wide; var l = new List<(string, float, float)>();
        for (int k = 0; k < n; k++) { int row = k / wide; l.Add((row > 0 ? "foot" : "archer", (k % wide - (wide - 1) / 2f) * 0.62f + (row % 2 == 1 ? 0.2f : -0.1f), row * 0.34f - 0.2f)); }
        for (int k = 0; k < riders; k++) l.Add(("rider", wide * 0.31f + 0.62f + (k == 1 ? 0.42f : 0), k * 0.4f - 0.15f + (rows > 3 ? 0.2f : 0))); return l.OrderBy(v => v.Item3).ToList();
    }
    void Armies(Snapshot s, Rect2 view)
    {
        float h = Math.Clamp(7.5f + zoom * 1.25f, 9, 34); int font = (int)Math.Clamp(10 + zoom * 0.3f, 12, 15);
        foreach (var l in s.armies.GroupBy(a => (a.X, a.Y)).OrderBy(l => l.Key.Y))
        {
            var p = ToScreen(l.Key.X + 0.5f, l.Key.Y + 0.5f); if (!view.HasPoint(p)) continue; var hosts = l.OrderBy(a => a.Realm).ToList();
            for (int k = 0; k < hosts.Count; k++)
            {
                var a = hosts[k]; bool back = k % 2 == 1; float turn = back ? -1 : 1, x = p.X + (hosts.Count < 2 ? 0 : -turn) * h * 2.25f, y = p.Y + (k >> 1) * h * 2.6f; var crowd = Ranks(zoom < 2.2f ? 1 : a.Men);
                Stand("banner", a.Realm, new(x - turn * h * 0.95f, y - h * 0.15f), h * 2.1f, false); if (zoom > 9) Stand("tent", a.Realm, new(x - turn * h * 2.2f, y - h * 0.3f), h * 1.1f, back);
                foreach (var (name, ax, ay) in crowd) Stand(name, a.Realm, new(x + ax * h * turn + turn * h * 0.15f, y + ay * h), name == "rider" ? h * 1.28f : h, back);
                if (zoom <= 2.2f) continue; var t = Lives.Play.Game.Commas(a.Men); float w = Look.Bold.GetStringSize(t, HorizontalAlignment.Left, -1, font).X, ty = y + h * (crowd.Count > 12 ? 1.05f : 0.75f) + font * 0.7f;
                DrawStyleBox(plate, new Rect2(x - w / 2 - 6, ty - font * 0.68f, w + 12, font * 1.36f)); DrawString(Look.Bold, new(x - w / 2, ty + (Look.Bold.GetAscent(font) - Look.Bold.GetDescent(font)) / 2), t, HorizontalAlignment.Left, -1, font, Look.Ink);
            }
            if (hosts.Count > 1) Stand("swords", -1, p - new Vector2(0, h * 1.5f), h * 0.95f, false);
        }
    }
    static readonly StyleBoxFlat plate = Plate(); static StyleBoxFlat Plate() { var b = new StyleBoxFlat { BgColor = Colors.White, BorderColor = Look.Ink, AntiAliasing = true }; b.SetBorderWidthAll(1); b.SetCornerRadiusAll(7); return b; }
    void Beasts(Snapshot s, Rect2 view)
    {
        foreach (var (sett, kind) in s.beasts) { var (x, y) = Spot(sett); var p = ToScreen(x, y); if (!view.HasPoint(p)) continue; bool great = kind == 1, close = zoom >= Close; Stand("beast" + kind, -1, p + new Vector2(close ? zoom * 0.9f : 0, close ? 0 : -5), great ? Math.Clamp(13 + zoom * 2.3f, 21, 74) : Math.Clamp(13 + zoom * 1.5f, 15, 52), false); }
    }
    /// <summary>Pictures for the tests: an army, mountains and a city from several heights.</summary>
    public async Task Tour(Func<string, Task> shot)
    {
        int rock = Enumerable.Range(0, W * H).Where(o => Sim.geo.biome[o] == Geo.MOUNTAIN).ElementAt(400), town = Enumerable.Range(0, now!.setts.Length).MaxBy(i => now.setts[i].Pop); var at = new List<(string, float, float)> { ("rock", rock % W, rock / W), ("city", Spot(town).X, Spot(town).Y) }; if (now.armies.Count > 0) at.Add(("army", now.armies[0].X, now.armies[0].Y));
        var (was, back) = (zoom, centre); foreach (var (n, x, y) in at) foreach (float z in new[] { 5f, 14, 45 }) { zoom = z; centre = new(x, y); QueueRedraw(); await shot($"7-{n}{z}"); } (zoom, centre) = (was, back); QueueRedraw();
    }
}
