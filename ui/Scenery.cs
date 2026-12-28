namespace Lives.Ui;

using Godot;
using Lives.Engine;
using static Lives.Engine.Defs;

/// <summary>What the map shows from close by: houses, churches, walls, fields, woods, hills and roads, all measured in cells of the map.</summary>
public static class Scenery
{
    /// <summary>One settlement as it is drawn.</summary>
    public record struct Site(int Id, float X, float Y, int Kind, int Pop, int Walls, int Buildings, int Land);

    /// <summary>Collects coloured triangles into one shape.</summary>
    sealed class Brush
    {
        readonly List<Vector2> at = new(); readonly List<Color> ink = new(); readonly List<int> order = new();
        /// <summary>A shape with straight sides; its edge fades over a hair's breadth, so that it never looks stepped.</summary>
        public void Shape(Color c, params Vector2[] p)
        {
            Fill(c, p); if (c.A < 0.5f) return; int n = p.Length; float area = 0; var mid = Vector2.Zero; for (int k = 0; k < n; k++) { area += p[k].Cross(p[(k + 1) % n]); mid += p[k]; } if (Math.Abs(area) < 1e-5f) return; float way = area > 0 ? 1 : -1; var clear = new Color(c, 0);
            for (int k = 0; k < n; k++) { Vector2 a = p[k], b = p[(k + 1) % n], side = (b - a).Orthogonal().Normalized() * way * 0.014f; int o = at.Count; at.Add(a); at.Add(b); at.Add(b + side); at.Add(a + side); ink.Add(c); ink.Add(c); ink.Add(clear); ink.Add(clear); order.AddRange(new[] { o, o + 1, o + 2, o, o + 2, o + 3 }); }
        }
        void Fill(Color c, Vector2[] p) { int o = at.Count; foreach (var v in p) { at.Add(v); ink.Add(c); } for (int k = 2; k < p.Length; k++) { order.Add(o); order.Add(o + k - 1); order.Add(o + k); } }
        public void Box(float x, float y, float w, float h, Color c) => Shape(c, new(x, y), new(x + w, y), new(x + w, y + h), new(x, y + h));
        public void Disc(float x, float y, float rx, float ry, Color c, int n = 9) => Shape(c, Enumerable.Range(0, n).Select(k => new Vector2(x + rx * MathF.Cos(k * MathF.Tau / n), y + ry * MathF.Sin(k * MathF.Tau / n))).ToArray());
        public void Stroke(Vector2 a, Vector2 b, float w, Color c) { var s = (b - a).Orthogonal().Normalized() * w / 2; Shape(c, a + s, b + s, b - s, a - s); }
        public ArrayMesh? Mesh()
        {
            if (order.Count == 0) return null; var all = new Godot.Collections.Array(); all.Resize((int)Godot.Mesh.ArrayType.Max);
            all[(int)Godot.Mesh.ArrayType.Vertex] = at.ToArray(); all[(int)Godot.Mesh.ArrayType.Color] = ink.ToArray(); all[(int)Godot.Mesh.ArrayType.Index] = order.ToArray();
            var m = new ArrayMesh(); m.AddSurfaceFromArrays(Godot.Mesh.PrimitiveType.Triangles, all); return m;
        }
    }
    /// <summary>The same numbers every time for the same place.</summary>
    struct Lot(uint seed)
    {
        uint s = seed * 2654435761u ^ 0x9e3779b9u;
        public float Next() { s ^= s << 13; s ^= s >> 17; s ^= s << 5; if (s == 0) s = 1; return (s >> 8) / 16777216f; }
        public float From(float a, float b) => a + (b - a) * Next();
    }

    static Color C(string hex) => new(hex);
    static readonly Color Shadow = new(0.05f, 0.05f, 0.15f, 0.22f), Earth = C("c9b184"), Path = C("d8c49a"), Wood = C("6d4a2c"), Pale = C("f4ecda"), Stone = C("cfc9bd"), StoneDark = C("a59f94"), Slate = C("4f6791"), Red = C("c4472f"), Gilt = C("efbf3b"), Door = C("4a3020");
    static readonly Color[] ROOFS = [C("c4472f"), C("b23c2a"), C("d1603c"), C("a94a35"), C("8d4a3a"), C("5d6c8a")], THATCH = [C("b58d47"), C("a37c3b"), C("c49d58"), C("957237")], WALLS = [C("f4ecda"), C("ecdfc4"), C("f8f3e6"), C("e3d2b2"), C("e9c9a4")];
    static readonly Color[] FIELDS = [C("d9bd58"), C("c8b04a"), C("9fb552"), C("83a548"), C("b98f4e"), C("e2cb74")], LEAVES = [C("3f7d44"), C("4d8b49"), C("356f41"), C("5a9450")], NEEDLES = [C("2f6350"), C("3a7058"), C("275746")];

    /// <summary>The heights the map is drawn from, set when a world is painted.</summary>
    public static float[] High = [];
    /// <summary>Whether a point of the map is dry land, by the same rule by which the land is painted.</summary>
    public static bool Dry(Geo g, float x, float y)
    {
        x -= 0.5f; y -= 0.5f; if (x < 0 || y < 0 || x >= Geo.MW - 1 || y >= Geo.MH - 1 || WorldMap.Height(High, x, y) < 0.012f) return false; float lake = 0; foreach (var (o, part) in WorldMap.Around(x, y)) if (g.biome[o] == Geo.LAKE) lake += part; return lake < 0.32f;
    }
    public static int Houses(int pop) => pop < 1 ? 0 : (int)Math.Clamp(1.2 * Math.Pow(pop, 0.52), 2, 380);
    /// <summary>How far a settlement reaches from its middle.</summary>
    public static float Reach(int pop) => 0.2f + 0.155f * MathF.Sqrt(Houses(pop));

    // ---- buildings, each standing on the point given
    static void House(Brush b, float x, float y, float w, float wall, float roof, Color side, Color top)
    {
        b.Shape(Shadow, new(x - w * 0.5f, y), new(x + w * 0.5f, y), new(x + w * 0.85f, y - wall * 0.7f), new(x + w * 0.5f, y - wall));
        b.Box(x - w / 2, y - wall, w, wall, side); b.Box(x + w * 0.12f, y - wall, w * 0.38f, wall, new Color(0, 0, 0, 0.1f)); b.Box(x - w * 0.2f, y - wall * 0.62f, w * 0.16f, wall * 0.62f, Door);
        b.Shape(top, new(x - w * 0.6f, y - wall), new(x - w * 0.42f, y - wall - roof), new(x + w * 0.42f, y - wall - roof), new(x + w * 0.6f, y - wall)); b.Shape(new Color(1, 1, 1, 0.16f), new(x - w * 0.5f, y - wall - roof * 0.55f), new(x - w * 0.42f, y - wall - roof), new(x + w * 0.42f, y - wall - roof), new(x + w * 0.5f, y - wall - roof * 0.55f));
    }
    static void Tower(Brush b, float x, float y, float w, float h, Color side, Color? cap)
    {
        b.Box(x - w / 2, y - h, w, h, side); b.Box(x + w * 0.1f, y - h, w * 0.4f, h, new Color(0, 0, 0, 0.13f));
        if (cap is { } c) b.Shape(c, new(x - w * 0.68f, y - h), new(x, y - h - w * 1.35f), new(x + w * 0.68f, y - h)); else for (int k = 0; k < 3; k++) b.Box(x - w * 0.6f + k * w * 0.46f, y - h - w * 0.22f, w * 0.28f, w * 0.26f, side);
    }
    static void Church(Brush b, float x, float y, float s, bool great)
    {
        b.Shape(Shadow, new(x - 0.2f * s, y), new(x + 0.3f * s, y), new(x + 0.42f * s, y - 0.12f * s), new(x, y - 0.12f * s));
        b.Box(x - 0.08f * s, y - 0.17f * s, 0.36f * s, 0.17f * s, Pale); b.Shape(great ? Slate : Red, new(x - 0.1f * s, y - 0.17f * s), new(x - 0.04f * s, y - 0.3f * s), new(x + 0.26f * s, y - 0.3f * s), new(x + 0.31f * s, y - 0.17f * s));
        for (int k = 0; k < 3; k++) b.Box(x + (0.02f + k * 0.09f) * s, y - 0.13f * s, 0.035f * s, 0.08f * s, Slate);
        Tower(b, x - 0.14f * s, y, 0.14f * s, 0.36f * s, Pale, Slate); if (great) Tower(b, x + 0.3f * s, y, 0.13f * s, 0.32f * s, Pale, Slate); b.Box(x - 0.15f * s, y - 0.62f * s, 0.018f * s, 0.09f * s, Gilt); b.Box(x - 0.17f * s, y - 0.595f * s, 0.06f * s, 0.018f * s, Gilt);
    }
    static void Castle(Brush b, float x, float y, float s)
    {
        b.Disc(x, y + 0.02f * s, 0.44f * s, 0.15f * s, C("8c9c62")); Tower(b, x - 0.27f * s, y - 0.06f * s, 0.13f * s, 0.34f * s, StoneDark, Slate); Tower(b, x + 0.27f * s, y - 0.06f * s, 0.13f * s, 0.34f * s, StoneDark, Slate);
        Tower(b, x, y - 0.06f * s, 0.26f * s, 0.44f * s, Stone, null); b.Box(x - 0.33f * s, y - 0.17f * s, 0.66f * s, 0.19f * s, Stone); for (int k = 0; k < 7; k++) b.Box(x + (-0.33f + k * 0.1f) * s, y - 0.21f * s, 0.055f * s, 0.05f * s, Stone);
        b.Box(x - 0.045f * s, y - 0.1f * s, 0.09f * s, 0.12f * s, Door); Tower(b, x - 0.34f * s, y + 0.04f * s, 0.13f * s, 0.29f * s, Stone, Red); Tower(b, x + 0.34f * s, y + 0.04f * s, 0.13f * s, 0.29f * s, Stone, Red);
        b.Stroke(new(x, y - 0.5f * s), new(x, y - 0.68f * s), 0.014f * s, Wood); b.Shape(Red, new(x, y - 0.68f * s), new(x + 0.13f * s, y - 0.645f * s), new(x, y - 0.6f * s));
    }
    static void Mill(Brush b, float x, float y, float turn)
    {
        b.Shape(Pale, new(x - 0.07f, y), new(x - 0.045f, y - 0.2f), new(x + 0.045f, y - 0.2f), new(x + 0.07f, y)); b.Shape(Wood, new(x - 0.06f, y - 0.2f), new(x, y - 0.28f), new(x + 0.06f, y - 0.2f));
        for (int k = 0; k < 4; k++) { float a = turn + k * MathF.PI / 2; b.Stroke(new(x, y - 0.2f), new(x + 0.19f * MathF.Cos(a), y - 0.2f + 0.19f * MathF.Sin(a)), 0.045f, new Color(Pale, 0.92f)); b.Stroke(new(x, y - 0.2f), new(x + 0.19f * MathF.Cos(a), y - 0.2f + 0.19f * MathF.Sin(a)), 0.014f, Wood); }
    }
    static void Ship(Brush b, float x, float y, float s) { b.Shape(Wood, new(x - 0.13f * s, y - 0.05f * s), new(x + 0.14f * s, y - 0.05f * s), new(x + 0.08f * s, y + 0.02f * s), new(x - 0.08f * s, y + 0.02f * s)); b.Box(x - 0.008f * s, y - 0.28f * s, 0.016f * s, 0.24f * s, Wood); b.Shape(Pale, new(x - 0.09f * s, y - 0.26f * s), new(x + 0.1f * s, y - 0.26f * s), new(x + 0.08f * s, y - 0.09f * s), new(x - 0.07f * s, y - 0.09f * s)); }
    static void Tree(Brush b, float x, float y, float s, Color c, bool needle)
    {
        b.Disc(x + 0.02f * s, y, 0.075f * s, 0.028f * s, Shadow, 7); b.Box(x - 0.012f * s, y - 0.06f * s, 0.024f * s, 0.06f * s, Wood);
        if (needle) { b.Shape(c, new(x - 0.075f * s, y - 0.04f * s), new(x, y - 0.19f * s), new(x + 0.075f * s, y - 0.04f * s)); b.Shape(c.Lightened(0.08f), new(x - 0.055f * s, y - 0.12f * s), new(x, y - 0.25f * s), new(x + 0.055f * s, y - 0.12f * s)); }
        else { b.Disc(x, y - 0.11f * s, 0.078f * s, 0.072f * s, c, 8); b.Disc(x - 0.02f * s, y - 0.13f * s, 0.042f * s, 0.036f * s, c.Lightened(0.14f), 7); }
    }

    /// <summary>A whole settlement, with as many houses as its people need.</summary>
    public static ArrayMesh? Town(Geo g, Site t)
    {
        var b = new Brush(); var r = new Lot((uint)t.Id + 11); bool has(int bit) => (t.Buildings & bit) != 0; int want = Houses(t.Pop); float reach = Reach(t.Pop); bool stone = t.Kind >= 2;
        bool dry(float x, float y) => Dry(g, x, y); float first = r.From(0, MathF.PI), second = first + r.From(1.2f, 1.9f);
        // the fields that feed them, in strips around the houses
        bool farmed = t.Land is Geo.PLAIN or Geo.STEPPE or Geo.FOREST or >= 6 && t.Land is not (Geo.DESERT or Geo.MOUNTAIN); int plots = !farmed ? 0 : t.Kind == 3 ? 16 : t.Kind == 2 ? 14 : 5 + Math.Min(9, t.Pop / 60);
        for (int k = 0; k < plots; k++)
        {
            float a = k * 2.4f + r.From(-0.3f, 0.3f), far = reach + r.From(0.2f, 0.42f) + k / 14f * 0.35f, x = t.X + far * MathF.Cos(a) * 1.15f, y = t.Y + far * MathF.Sin(a) * 0.9f, w = r.From(0.3f, 0.48f), h = r.From(0.18f, 0.28f), lean = r.From(-0.08f, 0.08f); var c = FIELDS[(int)(r.Next() * FIELDS.Length)];
            if (!dry(x - w / 2, y - h / 2) || !dry(x + w / 2, y - h / 2) || !dry(x - w / 2, y + h / 2) || !dry(x + w / 2, y + h / 2)) continue; Vector2 at(float u, float v) => new(x + (u - 0.5f) * w + (v - 0.5f) * lean, y + (v - 0.5f) * h + (u - 0.5f) * lean);
            b.Shape(new Color(c, 0.9f), at(0, 0), at(1, 0), at(1, 1), at(0, 1)); for (int n = 1; n < 5; n++) b.Stroke(at(0, n / 5f), at(1, n / 5f), 0.011f, c.Darkened(0.16f)); b.Stroke(at(0, 1), at(1, 1), 0.015f, C("6f8a45")); b.Stroke(at(0, 0), at(0, 1), 0.012f, C("6f8a45"));
        }
        // trodden earth, and the two streets that cross in the market
        var ground = new List<Vector2>(); for (int k = 0; k < 18; k++) { float a = k * MathF.Tau / 18, d = (reach + 0.06f) * r.From(0.9f, 1.08f); while (d > 0.1f && !dry(t.X + d * MathF.Cos(a), t.Y + d * MathF.Sin(a) * 0.86f)) d -= 0.08f; ground.Add(new(t.X + d * MathF.Cos(a), t.Y + d * MathF.Sin(a) * 0.86f)); } b.Shape(new Color(stone ? Earth : C("b9b06f"), stone ? 0.95f : 0.7f), ground.ToArray());
        foreach (float a in new[] { first, second }) foreach (int side in new[] { -1, 1 }) { float d = reach; var way = new Vector2(MathF.Cos(a), MathF.Sin(a) * 0.86f) * side; while (d > 0.1f && !dry(t.X + d * way.X, t.Y + d * way.Y)) d -= 0.08f; b.Stroke(new(t.X, t.Y), new Vector2(t.X, t.Y) + way * d, stone ? 0.09f : 0.06f, Path); }
        if (has(B_MARKET) || stone) b.Disc(t.X, t.Y, stone ? 0.22f : 0.13f, stone ? 0.17f : 0.1f, Path, 12);

        // everything that stands up is drawn from the back to the front
        var up = new List<(float Y, Action Draw)>(); var kept = new List<(float X, float Y, float R)>();
        void put(float x, float y, float room, Action<float, float> draw) { for (int k = 0; k < 14 && !dry(x, y); k++) { x += (t.X - x) * 0.25f; y += (t.Y - y) * 0.25f; } kept.Add((x, y, room)); float a = x, c = y; up.Add((y, () => draw(a, c))); }
        float square = stone ? 0.3f : 0.2f, grand = t.Kind == 3 ? 1.5f : t.Kind == 2 ? 1.2f : 0.85f;
        if (has(B_CASTLE)) { float a = first + 0.9f, s = grand * 1.15f; put(t.X + reach * 0.62f * MathF.Cos(a), t.Y - reach * 0.5f, 0.42f * s, (x, y) => Castle(b, x, y, s)); }
        if (has(B_CATHEDRAL)) put(t.X - square * 0.3f, t.Y - square * 0.75f, 0.36f * grand, (x, y) => Church(b, x, y, grand * 1.25f, true)); else if (has(B_CHURCH) || t.Pop > 400) put(t.X - square * 0.4f, t.Y - square * 0.7f, 0.22f * grand, (x, y) => Church(b, x, y, grand * 0.8f, false));
        if (has(B_ABBEY)) put(t.X - reach * 0.85f, t.Y + reach * 0.5f, 0.28f, (x, y) => { Church(b, x, y, 0.8f, false); House(b, x + 0.3f, y + 0.05f, 0.26f, 0.09f, 0.07f, Pale, Slate); });
        if (has(B_TOWER)) put(t.X + reach * 0.75f, t.Y + reach * 0.35f, 0.14f, (x, y) => Tower(b, x, y, 0.15f, 0.62f, StoneDark, C("5a3f9a")));
        if (has(B_ARENA)) put(t.X + reach * 0.55f, t.Y + reach * 0.62f, 0.3f, (x, y) => { b.Disc(x, y - 0.05f, 0.27f, 0.17f, StoneDark, 16); b.Disc(x, y - 0.08f, 0.27f, 0.17f, Stone, 16); b.Disc(x, y - 0.08f, 0.19f, 0.11f, Earth, 16); });
        if (has(B_GUILD) || has(B_MARKET) && stone) put(t.X + square * 0.9f, t.Y + 0.02f, 0.16f, (x, y) => House(b, x, y, 0.26f, 0.14f, 0.11f, Pale, Slate));
        if (has(B_MILL) || t.Kind < 2 && t.Pop > 150) { float turn = r.Next(); put(t.X + (reach + 0.16f) * MathF.Cos(second + 0.7f), t.Y + (reach + 0.12f) * MathF.Sin(second + 0.7f) * 0.86f, 0.12f, (x, y) => Mill(b, x, y, turn)); }
        if (has(B_MINE)) put(t.X - (reach + 0.1f), t.Y - 0.1f, 0.18f, (x, y) => { b.Disc(x, y, 0.2f, 0.13f, C("8d8577")); b.Shape(C("2a2320"), new(x - 0.06f, y + 0.05f), new(x - 0.045f, y - 0.05f), new(x + 0.045f, y - 0.05f), new(x + 0.06f, y + 0.05f)); });
        if (has(B_MARKET)) for (int k = 0; k < (stone ? 6 : 3); k++) { float a = k * 1.1f + 0.4f, x = t.X + square * 0.45f * MathF.Cos(a), y = t.Y + square * 0.34f * MathF.Sin(a); var c = k % 3 == 0 ? Red : k % 3 == 1 ? Gilt : Slate; up.Add((y, () => { b.Box(x - 0.03f, y - 0.03f, 0.06f, 0.03f, Wood); b.Shape(c, new(x - 0.045f, y - 0.03f), new(x - 0.025f, y - 0.07f), new(x + 0.025f, y - 0.07f), new(x + 0.045f, y - 0.03f)); })); }
        for (int k = 1, built = 0; built < want && k < want * 2 + 30; k++)
        {
            float a = k * 2.399963f + r.From(-0.12f, 0.12f), d = 0.155f * MathF.Sqrt(k) + r.From(-0.03f, 0.03f), dx = d * MathF.Cos(a), dy = d * MathF.Sin(a) * 0.86f, x = t.X + dx, y = t.Y + dy; float w = r.From(0.15f, 0.21f), wall = stone && d < reach * 0.6f ? r.From(0.09f, 0.14f) : r.From(0.055f, 0.08f), roof = r.From(0.075f, 0.11f), u = r.Next(), v = r.Next();
            if (d > reach + 0.1f) break; if ((dx * dx) / (square * square) + (dy * dy) / (square * square * 0.6f) < 0.42f || !dry(x, y) || !dry(x, y + 0.04f) || kept.Any(z => Math.Abs(z.X - x) < z.R && Math.Abs(z.Y - 0.08f - y) < z.R * 0.62f)) continue;
            if (d > 0.3f && new[] { first, second }.Any(z => Math.Abs(dx * MathF.Sin(z) * 0.86f - dy * MathF.Cos(z)) < 0.055f)) continue; built++;
            var top = stone ? u < 0.86f || d < reach * 0.6f ? ROOFS[(int)(v * ROOFS.Length)] : THATCH[(int)(v * THATCH.Length)] : u < 0.14f ? ROOFS[(int)(v * 4)] : THATCH[(int)(v * THATCH.Length)]; var side = WALLS[(int)(u * 97 % 1 * WALLS.Length)]; up.Add((y, () => House(b, x, y, w, wall, roof, side, top)));
        }
        if (!stone) for (int k = 0; k < 5 + want / 4; k++) { float a = r.From(0, MathF.Tau), d = reach + r.From(-0.05f, 0.3f), x = t.X + d * MathF.Cos(a), y = t.Y + d * MathF.Sin(a) * 0.86f, s = r.From(0.7f, 1.05f); var c = LEAVES[(int)(r.Next() * LEAVES.Length)]; if (dry(x, y)) up.Add((y, () => Tree(b, x, y, s, c, false))); }
        // walls run round the town, behind it and before it
        if (t.Walls > 0)
        {
            int n = 14 + (int)(reach * 5); var ring = Enumerable.Range(0, n).Select(k => { float a = k * MathF.Tau / n; return new Vector2(t.X + (reach + 0.13f) * MathF.Cos(a), t.Y + (reach + 0.13f) * MathF.Sin(a) * 0.86f + 0.05f); }).ToArray(); float high = 0.09f + t.Walls * 0.014f;
            for (int k = 0; k < n; k++)
            {
                var p = ring[k]; var q = ring[(k + 1) % n]; if (!dry(p.X, p.Y) || !dry(q.X, q.Y)) continue; bool front = p.Y > t.Y; var c = front ? Stone : StoneDark; int id = k;
                up.Add((Math.Max(p.Y, q.Y) + 0.01f, () => { b.Shape(c, p, q, q - new Vector2(0, high), p - new Vector2(0, high)); b.Shape(c.Lightened(0.25f), p - new Vector2(0, high), q - new Vector2(0, high), q - new Vector2(0, high + 0.018f), p - new Vector2(0, high + 0.018f)); if (id % 2 == 0) Tower(b, p.X, p.Y + 0.01f, 0.1f, high + 0.07f, c, id % 4 == 0 ? Red : null); }));
            }
        }
        foreach (var (_, draw) in up.OrderBy(u => u.Y)) draw();
        // a quay and ships, on the side where the water is
        if (has(B_PORT) || t.Kind == 3)
        {
            for (int k = 0; k < 24; k++)
            {
                float a = MathF.PI / 2 + (k % 2 == 0 ? 1 : -1) * (k / 2) * MathF.PI / 12, d = 0; var way = new Vector2(MathF.Cos(a), MathF.Sin(a) * 0.86f); while (d < reach + 1.2f && dry(t.X + way.X * d, t.Y + way.Y * d)) d += 0.06f; if (d >= reach + 1.2f || d < 0.05f || dry(t.X + way.X * (d + 0.4f), t.Y + way.Y * (d + 0.4f))) continue;
                var shore = new Vector2(t.X, t.Y) + way * d; var along = way.Orthogonal(); for (int n = -1; n <= (t.Kind >= 2 ? 1 : 0); n++) { var foot = shore + along * n * 0.3f; b.Stroke(foot - way * 0.1f, foot + way * 0.3f, 0.055f, Wood); b.Stroke(foot - way * 0.1f, foot + way * 0.3f, 0.02f, C("a9865a")); }
                for (int n = 0; n < 1 + t.Kind; n++) { var at = shore + way * r.From(0.3f, 0.75f) + along * r.From(-0.6f, 0.6f); if (!dry(at.X, at.Y) && !dry(at.X - 0.15f, at.Y) && !dry(at.X + 0.15f, at.Y)) Ship(b, at.X, at.Y, 0.8f + 0.2f * t.Kind); } break;
            }
        }
        return b.Mesh();
    }

    public const int Patch = 24;
    /// <summary>Woods, hills and reeds of one square of the map. `kept` says which cells belong to settlements.</summary>
    public static ArrayMesh? Wild(Geo g, int px, int py, Func<float, float, bool> kept)
    {
        var b = new Brush(); int W = Geo.MW, H = Geo.MH;
        for (int y = py * Patch; y < Math.Min(H, (py + 1) * Patch); y++) for (int x = px * Patch; x < Math.Min(W, (px + 1) * Patch); x++)
        {
            int o = y * W + x, land = g.biome[o]; if (land <= Geo.SHALLOW && g.elev[o] <= 0) { if ((x * 31 + y * 17) % 9 == 0) { var w = new Lot((uint)o); float a = x + w.Next(), c = y + w.Next(); b.Stroke(new(a - 0.14f, c), new(a, c - 0.03f), 0.018f, new Color(1, 1, 1, 0.16f)); b.Stroke(new(a, c - 0.03f), new(a + 0.14f, c), 0.018f, new Color(1, 1, 1, 0.16f)); } continue; }
            var r = new Lot((uint)o + 5); bool woods = land is Geo.FOREST or Geo.TAIGA or Geo.ELDER; int trees = woods ? 5 : land is Geo.PLAIN or Geo.STEPPE ? r.Next() < 0.16f ? 1 : 0 : land == Geo.MARSH ? 1 : 0; bool needle = land == Geo.TAIGA || land == Geo.MOUNTAIN;
            if (land == Geo.MOUNTAIN && r.Next() < 0.1f + g.elev[o] * 0.12f) { float a = x + r.From(0.3f, 0.7f), c = y + r.From(0.3f, 1), s = r.From(0.7f, 1.15f) + Math.Clamp(g.elev[o], 0, 1) * 0.9f; if (!kept(a, c)) Mountain(b, a, c, s, ref r); continue; }
            if (land == Geo.HILL && r.Next() < 0.3f) { float a = x + r.Next(), c = y + r.Next(), w = r.From(0.4f, 0.75f); if (!kept(a, c)) Hill(b, a, c, w); }
            for (int k = 0; k < trees; k++) { float a = x + r.Next(), c = y + (k + r.Next()) / Math.Max(1, trees), s = r.From(1.15f, 1.7f); var leaf = needle ? NEEDLES[(int)(r.Next() * 3)] : land == Geo.ELDER ? LEAVES[(int)(r.Next() * 4)].Lerp(C("2f8f8a"), 0.35f) : LEAVES[(int)(r.Next() * 4)]; if (!kept(a, c) && Dry(g, a, c)) Tree(b, a, c, s, leaf, needle); }
            if (!woods && land is Geo.PLAIN or Geo.STEPPE or Geo.SCRUB) for (int k = 0; k < 2; k++) { float a = x + r.Next(), c = y + r.Next(); if (Dry(g, a, c)) b.Stroke(new(a - 0.05f, c), new(a + 0.05f, c - 0.012f), 0.02f, new Color(0.25f, 0.4f, 0.12f, 0.35f)); }
        }
        return b.Mesh();
    }

    /// <summary>A mountain with a ragged ridge: a lit side, a side in shade, snow above, and sometimes a lower peak at its shoulder.</summary>
    static void Mountain(Brush b, float x, float y, float s, ref Lot r)
    {
        const int n = 7; static Color Tone(Color c, float k) => k > 0 ? c.Lightened(k) : c.Darkened(-k);
        void One(float x, float y, float w, float h, Color rock, ref Lot r)
        {
            float top = r.From(-0.18f, 0.1f) * w; Vector2[] Side(float foot, float low, float wild, ref Lot r) { var l = new Vector2[n + 1]; for (int k = 0; k <= n; k++) { float t = k / (float)n, e = k is 0 or n ? 0 : 1; l[k] = new(x + top + (foot - top) * (t * 0.75f + t * t * 0.25f) + e * r.From(-wild, wild) * w, y - h + (h + low) * t + e * r.From(-wild, wild) * h * 0.4f); } return l; }
            var left = Side(-w, 0, 0.06f, ref r); var mid = Side(w * r.From(-0.05f, 0.25f), h * 0.09f, 0.1f, ref r); var right = Side(w, 0, 0.06f, ref r);
            void Part(Vector2[] p, Vector2[] q, Color c) { for (int k = 0; k < n; k++) if (k == 0) b.Shape(c, p[0], p[1], q[1]); else b.Shape(c, p[k], p[k + 1], q[k + 1], q[k]); }
            Part(left, mid, Tone(rock, 0.1f)); Part(mid, right, Tone(rock, -0.24f));
            void Fold(Vector2[] p, Vector2[] q, float tone, ref Lot r) { int k = 2 + (int)(r.Next() * 3); float t = r.From(0.35f, 0.6f), u = r.From(0.3f, 0.7f); b.Shape(Tone(rock, tone), p[k].Lerp(q[k], t), p[k + 2].Lerp(q[k + 2], t) - new Vector2(u * w * 0.12f, 0), p[k + 2].Lerp(q[k + 2], t) + new Vector2(w * 0.07f, h * 0.05f)); }
            Fold(left, mid, 0.24f, ref r); Fold(mid, right, -0.36f, ref r);
            void Cap(Vector2[] p, Vector2[] q, Color c, ref Lot r) { b.Shape(c, p[0], p[1], q[1]); b.Shape(c, p[1], p[2], q[2], q[1]); for (int k = 0; k < 3; k++) b.Shape(c, p[2].Lerp(q[2], k / 3f), p[2].Lerp(q[2], (k + 1) / 3f), p[2].Lerp(q[2], (k + 0.5f) / 3f) + new Vector2(0, r.From(0.06f, 0.18f) * h)); }
            Cap(left, mid, C("fbfcfe"), ref r); Cap(mid, right, C("c9d3e4"), ref r);
        }
        float w = 0.66f * s, h = 0.86f * s; var rock = C("8d857d").Lightened(r.Next() * 0.14f); b.Disc(x + w * 0.2f, y, w * 1.12f, h * 0.13f, new Color(0.05f, 0.05f, 0.15f, 0.16f));
        if (r.Next() < 0.55f) { float d = r.Next() < 0.5f ? -1 : 1; One(x + d * w * r.From(0.5f, 0.75f), y - h * 0.02f, w * r.From(0.5f, 0.65f), h * r.From(0.5f, 0.68f), rock, ref r); } One(x, y, w, h, rock, ref r);
    }
    /// <summary>A soft swelling of the ground: shade on one side and light on the other.</summary>
    static void Hill(Brush b, float x, float y, float w) { for (int k = 0; k < 4; k++) { float v = w * (1 - k * 0.2f); b.Disc(x + 0.16f * w, y - 0.1f * v, v, 0.42f * v, new Color(48 / 255f, 52 / 255f, 28 / 255f, 0.055f)); b.Disc(x - 0.14f * w, y - 0.08f * w - 0.14f * v, 0.72f * v, 0.32f * v, new Color(1, 250 / 255f, 205 / 255f, 0.06f)); } }
    /// <summary>Roads as pairs of points: from every village to its town, and from town to town where no water lies between.</summary>
    public static (Vector2[] Great, Vector2[] Small) Roads(Geo g, (float X, float Y)[] spot, int[] province, int[] towns, IEnumerable<(int A, int B)> joined)
    {
        List<Vector2> great = new(), small = new();
        void road(int a, int b, List<Vector2> into)
        {
            var (p, q) = (new Vector2(spot[a].X, spot[a].Y), new Vector2(spot[b].X, spot[b].Y)); float far = p.DistanceTo(q); if (far < 0.5f) return; var r = new Lot((uint)(a * 7919 + b)); var side = (q - p).Orthogonal().Normalized(); float bend = r.From(-0.11f, 0.11f) * far, sway = r.From(-0.05f, 0.05f) * far; int n = Math.Max(4, (int)(far / 0.6f)); var l = new List<Vector2>();
            for (int k = 0; k <= n; k++) { float u = (float)k / n; var at = p.Lerp(q, u) + side * (bend * MathF.Sin(u * MathF.PI) + sway * MathF.Sin(u * MathF.Tau * 1.5f)); if (!Dry(g, at.X, at.Y)) { if (k > 0 && k < n) return; at = k == 0 ? p : q; } l.Add(at); }
            for (int k = 1; k < l.Count; k++) { into.Add(l[k - 1]); into.Add(l[k]); }
        }
        for (int s = 0; s < spot.Length; s++) if (towns[province[s]] != s) road(s, towns[province[s]], small); foreach (var (a, b) in joined) road(towns[a], towns[b], great);
        return (great.ToArray(), small.ToArray());
    }
}
