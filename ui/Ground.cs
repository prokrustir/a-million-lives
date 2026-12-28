namespace Lives.Ui;

using System.Numerics;
using System.Runtime.CompilerServices;

/// <summary>The same picture of the land as data/land.txt, line for line, worked out by the processor. The Mac uses it, because its graphics driver leaves the land blank with that shader.</summary>
public sealed class Ground
{
    /// <summary>Four numbers for each cell, as the shader gets them: height, kind of land, province.</summary>
    public required float[] Cells; public required int W, H;
    /// <summary>Four rows of colours, one for each province: fill, border, the colour of whoever holds it, and its realm.</summary>
    public required byte[] Hues; public required int Provinces; public required float Wash;

    static float Speck(int x, int y) { unchecked { uint h = (uint)x * 374761393u + (uint)y * 668265263u; h = (h ^ (h >> 13)) * 1274126177u; return ((h ^ (h >> 16)) >> 8) / 16777216f; } }
    [MethodImpl(MethodImplOptions.AggressiveInlining)] static float Mix(float a, float b, float t) => a + (b - a) * t;
    static float Swell(float x, float y)
    {
        float fx = MathF.Floor(x), fy = MathF.Floor(y); int i = (int)fx, j = (int)fy; float a = x - fx, b = y - fy; a = a * a * (3 - 2 * a); b = b * b * (3 - 2 * b);
        return Mix(Mix(Speck(i, j), Speck(i + 1, j), a), Mix(Speck(i, j + 1), Speck(i + 1, j + 1), a), b) - 0.5f;
    }
    static float Swell(Vector2 q) => Swell(q.X, q.Y);
    static float Clamp(float v, float a, float b) => v < a ? a : v > b ? b : v;
    static float Seen(float times, float unit) => Clamp(1.6f - unit * times * 1.6f, 0, 1);
    static float Step(float a, float b, float v) { float t = Clamp((v - a) / (b - a), 0, 1); return t * t * (3 - 2 * t); }
    static float Far(float x) => (((-7 / 3f * x + 12) * x - 20) * x + 32 / 3f) / 6;
    static float Near(float x) => ((7 * x - 12) * x * x + 16 / 3f) / 6;
    static float FarLean(float x) => ((-7 * x + 24) * x - 20) / 6;
    static float NearLean(float x) => (21 * x - 24) * x / 6;

    int Cell(int x, int y) => ((y < 0 ? 0 : y >= H ? H - 1 : y) * W + (x < 0 ? 0 : x >= W ? W - 1 : x)) * 4;
    Vector3 Height(Vector2 q)
    {
        float fx = MathF.Floor(q.X), fy = MathF.Floor(q.Y); int i = (int)fx, j = (int)fy; float f = q.X - fx, g = q.Y - fy;
        var a = new Vector4(Far(1 + f), Near(f), Near(1 - f), Far(2 - f)); var da = new Vector4(FarLean(1 + f), NearLean(f), -NearLean(1 - f), -FarLean(2 - f)); var sum = Vector3.Zero;
        for (int n = 0; n < 4; n++)
        {
            var row = new Vector4(Cells[Cell(i - 1, j + n - 1)], Cells[Cell(i, j + n - 1)], Cells[Cell(i + 1, j + n - 1)], Cells[Cell(i + 2, j + n - 1)]); float r = Vector4.Dot(row, a);
            float b = n switch { 0 => Far(1 + g), 1 => Near(g), 2 => Near(1 - g), _ => Far(2 - g) }, db = n switch { 0 => FarLean(1 + g), 1 => NearLean(g), 2 => -NearLean(1 - g), _ => -FarLean(2 - g) };
            sum += new Vector3(r * b, Vector4.Dot(row, da) * b, r * db);
        }
        return sum;
    }
    static float Crag(Vector2 q, float unit)
    {
        float sum = 0, size = 0.58f, times = 0.34f, keep = 1;
        for (int k = 0; k < 4; k++) { float w = Seen(times, unit); if (w <= 0) break; q = new(q.X * 0.8f + q.Y * 0.6f, q.Y * 0.8f - q.X * 0.6f); float n = 1 - MathF.Abs(Swell(q * times + new Vector2(k * 17.3f))) * 2; n *= n; sum += n * size * w * keep; keep = MathF.Min(1, n * 1.7f); size *= 0.36f; times *= 2.13f; }
        return sum;
    }
    static readonly Vector3[] SOIL =
    [
        new(164, 188, 108), new(164, 188, 108), new(164, 188, 108), new(228, 233, 236), new(98, 134, 104), new(116, 154, 90), new(164, 188, 108), new(192, 194, 124),
        new(198, 186, 122), new(230, 208, 156), new(122, 152, 118), new(162, 166, 112), new(158, 150, 138), new(70, 124, 90), new(124, 112, 110),
    ];
    static Vector3 Soil(int b) => SOIL[b < 0 || b >= SOIL.Length ? 6 : b];
    static float Third(int k, float f) => k switch { 0 => 0.5f * (0.5f - f) * (0.5f - f), 1 => 0.75f - f * f, _ => 0.5f * (0.5f + f) * (0.5f + f) };
    static Vector3 Lerp(Vector3 a, Vector3 b, float t) => a + (b - a) * t;
    (Vector3 Ink, float Much) Hue(int province, int row) { int o = (row * Provinces + province) * 4; return (new(Hues[o], Hues[o + 1], Hues[o + 2]), Hues[o + 3] / 255f); }

    /// <summary>The colour of a place, in cells of the map; `unit` is how many cells one point of the picture is wide.</summary>
    Vector3 Land(Vector2 at, float unit)
    {
        var q = at - new Vector2(0.5f); var high = Height(q); float fall = MathF.Sqrt(high.Y * high.Y + high.Z * high.Z), h = high.X;
        float far = Seen(1.9f, unit), mid = Seen(5.3f, unit), fine = Seen(14, unit), bend = MathF.Min(fall, 0.09f);
        h += ((far > 0 ? Swell(q * 1.9f + new Vector2(5)) * 0.55f * far : 0) + (mid > 0 ? Swell(q * 5.3f) * 0.24f * mid : 0) + (fine > 0 ? Swell(q * 14) * 0.08f * fine : 0)) * bend;
        float shore = h / MathF.Max(fall, 0.022f), dry1 = Clamp(shore / unit + 0.5f, 0, 1); var sea = Vector3.Zero;
        if (dry1 < 1)
        {
            float deep = Clamp(1 + h * 3.4f, 0, 1), s7 = Seen(7, unit); sea = new Vector3(26, 66, 138) + deep * deep * new Vector3(58, 82, 62);
            sea += new Vector3((Swell(q.X * 0.5f, q.Y * 1.6f) * 5 + (s7 > 0 ? Swell(q.X * 2.2f, q.Y * 7) * 5 * s7 : 0)) * (0.4f + deep));
            float surf = MathF.Max(0.16f, 1.5f * unit); sea = Lerp(sea, new(122, 178, 208), Step(-surf * 4.5f, 0, shore) * 0.45f); sea = Lerp(sea, new(226, 236, 236), Step(-surf * 1.25f, -surf * 0.35f, shore) * 0.85f);
            if (dry1 <= 0) return sea;
        }
        float s27 = Seen(2.7f, unit), s9 = Seen(9, unit); var stray = new Vector2(Swell(q * 0.83f), Swell(q * 0.83f + new Vector2(91))) * 0.75f;
        if (s27 > 0) stray += new Vector2(Swell(q * 2.7f + new Vector2(31)), Swell(q * 2.7f + new Vector2(57))) * 0.3f * s27; if (s9 > 0) stray += new Vector2(Swell(q * 9 + new Vector2(13)), Swell(q * 9 + new Vector2(77))) * 0.07f * s9;

        var w = q + stray; int mx = (int)MathF.Floor(w.X + 0.5f), my = (int)MathF.Floor(w.Y + 0.5f); float fx = w.X - mx, fy = w.Y - my;
        var soil = Vector3.Zero; float dry = 0, lake = 0, rock = 0, wood = 0; Span<int> who = stackalloc int[9], lord = stackalloc int[9]; Span<float> part = stackalloc float[9];
        for (int k = 0; k < 9; k++)
        {
            int x = k % 3, y = k / 3, o = Cell(mx + x - 1, my + y - 1), b = (int)(Cells[o + 1] + 0.5f); float a = Third(x, fx) * Third(y, fy); part[k] = a; who[k] = (int)(Cells[o + 2] + 0.5f); lord[k] = -1;
            if (b == 2) lake += a; if (b > 2) { soil += Soil(b) * a; dry += a; if (b == 12) rock += a; if (b == 11) rock += a * 0.35f; if (b is 4 or 5 or 13) wood += a; }
            if (who[k] < Provinces) lord[k] = Hues[(3 * Provinces + who[k]) * 4]; else part[k] = 0;
        }
        soil = dry > 0.02f ? soil / dry : Soil(6); if (dry > 0.02f) { rock /= dry; wood /= dry; }

        var c = soil; c = Lerp(c, new(230, 214, 164), (1 - Step(0, 0.3f + 0.2f * Swell(q * 3.1f), shore)) * 0.75f * (shore >= 0 ? 1 : 0) * (1 - rock));
        float sx = high.Y, sy = high.Z, up = h;
        if (rock > 0.02f)
        {
            float e = MathF.Max(0.05f, unit * 0.9f), r0 = Crag(w, unit), m = 1 - rock * 0.4f; sx = sx * m + (Crag(w + new Vector2(e, 0), unit) - r0) / e * 0.24f * rock; sy = sy * m + (Crag(w + new Vector2(0, e), unit) - r0) / e * 0.24f * rock;
            c = Lerp(c, Lerp(new(128, 126, 104), new(176, 168, 158), Step(0.1f, 0.6f, r0)), rock * 0.8f); up = h - 0.47f + (r0 - 0.3f) * 1.5f * rock;
        }
        float light = (sx + sy) * -1.5f; light /= 1 + MathF.Abs(light) * 1.9f;
        float snow = Step(0.55f, 1.15f, up + light * 0.35f) * 0.85f * rock, s6 = Seen(6, unit), s17 = Seen(17, unit); c = Lerp(c, new(243, 245, 249), snow);
        c *= 1 + light * (light < 0 ? 1.15f : 0.62f); c += new Vector3(Swell(q * 0.21f + new Vector2(40)) * 15 + (s6 > 0 ? Swell(q * 6) * 5 * s6 : 0) + (s17 > 0 ? Swell(q * 17) * 4 * s17 : 0));
        if (wood > 0.02f) { float s23 = Seen(2.3f, unit), s61 = Seen(6.1f, unit); c *= 1 + ((s23 > 0 ? Swell(q * 2.3f + new Vector2(9)) * 0.6f * s23 : 0) + (s61 > 0 ? Swell(q * 6.1f + new Vector2(23)) * 0.6f * s61 : 0)) * 0.26f * wood; }

        int crown = -1, mine = -1; float most = 0, next = 0;
        for (int k = 0; k < 9; k++) { if (lord[k] < 0 || lord[k] == crown) continue; float sum = 0; for (int n = 0; n < 9; n++) if (lord[n] == lord[k]) sum += part[n]; if (sum > most) { next = most; most = sum; crown = lord[k]; } else if (sum > next) next = sum; }
        float border = most > 0 && next > 0 ? (most - next) / (most + next) / 1.7f : 9; most = next = 0;
        for (int k = 0; k < 9; k++) { if (lord[k] < 0 || lord[k] != crown || who[k] == mine) continue; float sum = 0; for (int n = 0; n < 9; n++) if (who[n] == who[k]) sum += part[n]; if (sum > most) { next = most; most = sum; mine = who[k]; } else if (sum > next) next = sum; }
        float parish = next > 0 ? (most - next) / (most + next) / 1.7f : 9;
        if (mine >= 0)
        {
            var fill = Hue(mine, 0); var held = Hue(mine, 2); var edge = Hue(mine, 1); float calm = Mix(MathF.Max(0.76f, Wash), Wash, Step(7, 34, 1 / unit)); calm += (1 - calm) * 0.8f * (1 - Step(0, 0.42f, border));
            c = Lerp(c, fill.Ink, fill.Much * calm * (1 - 0.72f * snow)); if (held.Much > 0) { float v = (at.X + at.Y) / unit / 15, s = MathF.Abs(v - MathF.Floor(v) - 0.5f) * 15; c = Lerp(c, held.Ink, held.Much * Step(3.6f, 4.6f, s) * 0.9f); }
            float thin = MathF.Max(0.55f * unit, 0.012f); c = Lerp(c, new(24, 20, 34), (1 - Step(thin, thin + unit, parish)) * 0.36f);
            float wide = MathF.Max(1.25f * unit, 0.03f); c = Lerp(c, edge.Ink, (1 - Step(wide, wide + unit, border)) * 0.92f);
        }
        if (lake > 0.02f)
        {
            float bank = (lake - 0.4f) / 1.5f; c = Lerp(c, new(214, 222, 208), (1 - Step(0, MathF.Max(0.07f, 1.3f * unit), -bank)) * 0.6f);
            c = Lerp(c, Lerp(new(120, 172, 204), new(66, 118, 180), Step(0, 0.16f, bank)), Clamp(bank / unit + 0.5f, 0, 1));
        }
        return Lerp(sea, c, dry1);
    }

    /// <summary>Paint a part of the map, `wide` by `tall` points, from a corner given in cells. Gives up with null when `stale` says that nobody wants it any more.</summary>
    public byte[]? Paint(Vector2 corner, float unit, int wide, int tall, Func<bool> stale)
    {
        var px = new byte[wide * tall * 3];
        Parallel.For(0, tall, new ParallelOptions { MaxDegreeOfParallelism = Math.Max(1, Environment.ProcessorCount - 1) }, (y, loop) =>
        {
            if (stale()) { loop.Stop(); return; } int o = y * wide * 3;
            for (int x = 0; x < wide; x++) { var c = Vector3.Clamp(Land(corner + new Vector2(x + 0.5f, y + 0.5f) * unit, unit), Vector3.Zero, new(255)); px[o++] = (byte)(c.X + 0.5f); px[o++] = (byte)(c.Y + 0.5f); px[o++] = (byte)(c.Z + 0.5f); }
        });
        return stale() ? null : px;
    }
}
