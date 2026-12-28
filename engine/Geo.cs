namespace Lives.Engine;

using static Util;

public readonly record struct Edge(int A, int B, float Dist, bool Sea);

/// <summary>Lands and seas: elevation, climate, rivers, biomes, provinces and the routes between them.</summary>
public sealed class Geo
{
    /// <summary>Width and height of the map in cells. They are set before a world is made or read, and always stand three to two.</summary>
    public static int MW { get; private set; } = 768; public static int MH { get; private set; } = 512; public static int N => MW * MH;
    public static void Measure(int width) { MW = width; MH = width * 2 / 3; }
    public const int NOPROV = 0xFFFF;
    public const byte DEEP = 0, SHALLOW = 1, LAKE = 2, ICE = 3, TAIGA = 4, FOREST = 5, PLAIN = 6, STEPPE = 7,
        SCRUB = 8, DESERT = 9, MARSH = 10, HILL = 11, MOUNTAIN = 12, ELDER = 13, ASH = 14;

    public readonly float[] elev = new float[N], fert = new float[N], temp = new float[N], wet = new float[N];
    public readonly byte[] biome = new byte[N], river = new byte[N];
    public readonly ushort[] prov = new ushort[N];

    public static bool IsSea(byte b) => b <= SHALLOW;
    public static bool IsLand(byte b) => b > LAKE;

    /// <summary>The four cells beside a cell, written to a small buffer. Returns how many there are.</summary>
    static int Nb4(int i, Span<int> to)
    {
        int x = i % MW, y = i / MW, n = 0;
        if (x > 0) to[n++] = i - 1;
        if (x + 1 < MW) to[n++] = i + 1;
        if (y > 0) to[n++] = i - MW;
        if (y + 1 < MH) to[n++] = i + MW;
        return n;
    }
    static int Nb8(int i, Span<int> to)
    {
        int x = i % MW, y = i / MW, n = 0;
        for (int k = 0; k < 9; k++)
        {
            if (k == 4) continue;
            int nx = x + k % 3 - 1, ny = y + k / 3 - 1;
            if (nx >= 0 && ny >= 0 && nx < MW && ny < MH) to[n++] = ny * MW + nx;
        }
        return n;
    }
    public bool SeaBeside(int i, bool diagonal)
    {
        Span<int> nb = stackalloc int[8];
        int n = diagonal ? Nb8(i, nb) : Nb4(i, nb);
        for (int k = 0; k < n; k++) if (IsSea(biome[nb[k]])) return true;
        return false;
    }
    static uint Key(float v) => (uint)MathF.Max((v + 1000f) * 100000f, 0f);

    /// <summary>For reading a saved world: an empty map to fill.</summary>
    public Geo() { }
    public Geo(uint seed, float landShare)
    {
        var r = new Rng(seed * 0x9E3779B97F4A7C15UL + 77);
        for (int k = 0; k < 5; k++) r.Next();
        Span<int> nb = stackalloc int[8];

        // several continental cores so that there is always more than one landmass
        var cores = new (float X, float Y, float W, float H)[6];
        for (int k = 0; k < 6; k++)
        {
            float ang = k * 1.047f + r.Range(-0.3f, 0.3f);
            float cx = 0.5f + 0.30f * MathF.Cos(ang) + r.Range(-0.07f, 0.07f);
            float cy = 0.5f + 0.27f * MathF.Sin(ang) + r.Range(-0.07f, 0.07f);
            float cw = r.Range(0.10f, 0.24f);
            cores[k] = (cx, cy, cw, r.Range(0.10f, 0.22f));
        }
        var ridge = new float[N];
        Parallel.For(0, MH, y =>
        {
            for (int x = 0; x < MW; x++)
            {
                float u = (float)x / MW, v = (float)y / MH;
                float px = x / 128f, py = y / 128f;
                float wx = Fbm(seed ^ 1, px, py, 4) * 1.1f, wy = Fbm(seed ^ 2, px + 5f, py, 4) * 1.1f;
                float land = Fbm(seed ^ 3, px + wx, py + wy, 7);
                float c = -0.25f;
                foreach (var k in cores)
                {
                    float d = Sq((u - k.X) / k.W) + Sq((v - k.Y) / k.H);
                    c = Max(c, 0.42f - 0.40f * MathF.Sqrt(d));
                }
                float edge = Min(Min(Min(u, 1f - u) * 9f, Min(v, 1f - v) * 7f), 1f);
                int i = y * MW + x;
                float rd = 1f - MathF.Abs(Fbm(seed ^ 9, px * 1.3f + wx * 0.6f, py * 1.3f + wy * 0.6f, 5) * 3.2f);
                float band = Clamp(Fbm(seed ^ 10, px * 0.6f, py * 0.6f, 2) * 3f + 0.45f, 0f, 1f);
                float m = Max(rd, 0f);
                ridge[i] = Min(m * m * m * band, 1f);
                elev[i] = land * 1.15f + c + (edge - 1f) * 0.9f;
            }
        });
        var sorted = (float[])elev.Clone();
        Array.Sort(sorted);
        float sea = sorted[(int)((1f - landShare) * N)];
        for (int i = 0; i < N; i++)
        {
            float e = elev[i] - sea;
            elev[i] = e > 0f ? e + ridge[i] * Min(e * 5f, 1f) * 0.9f : e;
        }

        // open sea is water in a large basin; small basins are lakes
        var comp = new byte[N];
        var stack = new Stack<int>();
        for (int s = 0; s < N; s++)
        {
            if (elev[s] > 0f || comp[s] != 0) continue;
            var cells = new List<int>();
            stack.Push(s); comp[s] = 1;
            while (stack.TryPop(out int i))
            {
                cells.Add(i);
                int n = Nb4(i, nb);
                for (int k = 0; k < n; k++) { int j = nb[k]; if (elev[j] <= 0f && comp[j] == 0) { comp[j] = 1; stack.Push(j); } }
            }
            if (cells.Count < 220) foreach (int c in cells) comp[c] = 2;
        }

        // priority flood: every land cell drains to the sea
        var down = new int[N]; Array.Fill(down, -1);
        var seen = new bool[N];
        var order = new List<int>(N);
        var heap = new PriorityQueue<int, ulong>();
        for (int i = 0; i < N; i++)
        {
            if (comp[i] != 1) continue;
            seen[i] = true;
            int n = Nb4(i, nb); bool shore = false;
            for (int k = 0; k < n; k++) shore |= comp[nb[k]] != 1;
            if (shore) heap.Enqueue(i, (ulong)Key(0f) << 32 | (uint)i);
        }
        while (heap.TryDequeue(out int i, out ulong pk))
        {
            uint key = (uint)(pk >> 32);
            order.Add(i);
            int n = Nb8(i, nb);
            for (int k = 0; k < n; k++)
            {
                int j = nb[k]; if (seen[j]) continue;
                seen[j] = true; down[j] = i;
                uint nk = Math.Max(key, Key(elev[j] + 0.02f * Noise(seed ^ 20, j % MW / 3f, j / MW / 3f))) + 1;
                heap.Enqueue(j, (ulong)nk << 32 | (uint)j);
            }
        }

        // climate: warm south, cold north; a westerly wind carries rain until mountains take it
        for (int y = 0; y < MH; y++)
        {
            float m = 0.8f;
            for (int x = 0; x < MW; x++)
            {
                int i = y * MW + x; float v = (float)y / MH;
                float nx = x / 90f, ny = y / 90f;
                temp[i] = -4f + 27f * v + Fbm(seed ^ 30, nx, ny, 3) * 7f - Max(elev[i], 0f) * 13f;
                if (comp[i] == 1) m += (1f - m) * 0.09f;
                else
                {
                    float up = x > 0 ? Max(elev[i] - elev[i - 1], 0f) : 0f;
                    m -= m * Min(0.0065f + up * 0.35f, 0.3f); m = Max(m, 0.12f);
                }
                wet[i] = Clamp(m + Fbm(seed ^ 31, nx, ny, 4) * 0.65f - Max(v - 0.72f, 0f) * 1.25f, 0f, 1f);
            }
        }
        for (int pass = 0; pass < 3; pass++)
        {
            var w2 = (float[])wet.Clone();
            for (int i = 0; i < N; i++)
            {
                float s = w2[i] * 2f, t = 2f;
                int n = Nb8(i, nb);
                for (int k = 0; k < n; k++) { s += w2[nb[k]]; t += 1f; }
                wet[i] = s / t;
            }
        }
        var flow = new float[N];
        for (int i = 0; i < N; i++) if (comp[i] != 1) flow[i] = 0.15f + wet[i];
        for (int o = order.Count - 1; o >= 0; o--) { int i = order[o]; if (down[i] >= 0) flow[down[i]] += flow[i]; }

        for (int i = 0; i < N; i++)
        {
            float e = elev[i];
            if (comp[i] == 1) { biome[i] = e > -0.10f ? SHALLOW : DEEP; continue; }
            if (comp[i] == 2) { biome[i] = LAKE; continue; }
            river[i] = (byte)(flow[i] > 900f ? 3 : flow[i] > 300f ? 2 : flow[i] > 90f ? 1 : 0);
            float mg = Fbm(seed ^ 40, i % MW / 40f, i / MW / 40f, 3);
            byte b = BiomeOf(e, temp[i], wet[i], river[i], mg);
            if (b == FOREST && mg > 0.30f) b = ELDER;
            if ((b == STEPPE || b == HILL || b == DESERT) && mg < -0.33f) b = ASH;
            biome[i] = b;
            fert[i] = Fertility(b) + (river[i] > 0 && b != MOUNTAIN ? 0.18f * river[i] + (b == DESERT ? 0.5f : 0f) : 0f);
        }
        for (int i = 0; i < N; i++) if (IsLand(biome[i]) && biome[i] != MOUNTAIN && SeaBeside(i, true)) fert[i] += 0.16f;
        Array.Fill(prov, (ushort)NOPROV);
    }

    static byte BiomeOf(float height, float t, float w, int river, float mg)
    {
        if (height > 0.78f) return MOUNTAIN;
        if (t < 0.5f) return ICE;
        if (height > 0.5f) return HILL;
        if (t < 5f) return TAIGA;
        if (w > 0.70f && height < 0.09f && river > 0) return MARSH;
        if (w < 0.20f) return t > 15f ? DESERT : STEPPE;
        if (w < 0.36f) return t > 15f ? SCRUB : STEPPE;
        if (t > 16f) return w > 0.55f ? PLAIN : SCRUB;
        return w > 0.56f || mg > 0.1f ? FOREST : PLAIN;
    }
    static float Fertility(byte b) => b switch
    {
        ICE => 0.03f, TAIGA => 0.22f, FOREST => 0.72f, PLAIN => 1.25f, STEPPE => 0.35f, SCRUB => 0.75f, DESERT => 0.06f,
        MARSH => 0.45f, HILL => 0.42f, MOUNTAIN => 0.07f, ELDER => 0.5f, ASH => 0.1f, _ => 0f,
    };

    /// <summary>Divide the land into provinces and find the land and sea routes between them.</summary>
    public (List<int> Seeds, List<Edge> Edges) Provinces(int want, Rng r)
    {
        Span<int> nb = stackalloc int[8];
        var land = new List<int>();
        for (int i = 0; i < N; i++) if (IsLand(biome[i])) land.Add(i);
        var seeds = new List<int>();
        float spacing = MathF.Sqrt((float)land.Count / want);
        for (int tries = 1; seeds.Count < want && tries <= want * 400; tries++)
        {
            int c = land[r.Below(land.Count)];
            float relax = 1f - tries / (want * 400f) * 0.6f;
            float md = spacing * (1.45f - 0.62f * Min(fert[c], 1.2f)) * relax;
            float x = c % MW, y = c / MW; bool free = true;
            foreach (int s in seeds)
            {
                float a = s % MW, b = s / MW;
                if (!((a - x) * (a - x) + (b - y) * (b - y) > md * md)) { free = false; break; }
            }
            if (free) seeds.Add(c);
        }
        // order provinces roughly from the north-west so that ids are close together on the map
        seeds = seeds.OrderBy(c => c / MW / 48 * 10000 + c % MW).ToList();

        var dist = new float[N]; Array.Fill(dist, float.MaxValue);
        var heap = new PriorityQueue<int, ulong>();
        for (int p = 0; p < seeds.Count; p++) { int c = seeds[p]; dist[c] = 0f; prov[c] = (ushort)p; heap.Enqueue(c, (uint)c); }
        while (heap.TryDequeue(out int i, out ulong pk))
        {
            if ((uint)(pk >> 32) > (uint)(dist[i] * 1000f)) continue;
            int n = Nb4(i, nb);
            for (int k = 0; k < n; k++)
            {
                int j = nb[k]; if (!IsLand(biome[j]) && biome[j] != LAKE) continue;
                float c = (biome[j] switch { MOUNTAIN => 4f, HILL => 1.7f, LAKE => 5f, MARSH => 1.6f, _ => 1f })
                    + (river[j] > 1 != river[i] > 1 ? 1.5f : 0f) + (Hash((uint)j) & 255) / 400f;
                if (dist[i] + c < dist[j])
                {
                    dist[j] = dist[i] + c; prov[j] = prov[i];
                    heap.Enqueue(j, (ulong)(uint)(dist[j] * 1000f) << 32 | (uint)j);
                }
            }
        }
        // islands without a seed join the nearest province
        for (int i = 0; i < N; i++)
        {
            if (!IsLand(biome[i]) || prov[i] != NOPROV) continue;
            float x = i % MW, y = i / MW, bd = float.MaxValue; int b = 0;
            for (int p = 0; p < seeds.Count; p++) { float d = Sq(seeds[p] % MW - x) + Sq(seeds[p] / MW - y); if (d < bd) { bd = d; b = p; } }
            prov[i] = (ushort)b;
        }

        // borders by land
        var m = new SortedDictionary<(int, int, bool), (float D, int N)>();
        float Between(int a, int b) => MathF.Sqrt(Sq((float)(seeds[a] % MW) - seeds[b] % MW) + Sq((float)(seeds[a] / MW) - seeds[b] / MW));
        for (int i = 0; i < N; i++)
        {
            int a = prov[i]; if (a == NOPROV) continue;
            int n = Nb4(i, nb);
            for (int k = 0; k < n; k++)
            {
                int j = nb[k], b = prov[j]; if (b == NOPROV || a >= b) continue;
                if (!m.TryGetValue((a, b, false), out var e)) e = (Between(a, b), 0);
                e.N++;
                if (biome[i] == MOUNTAIN || biome[j] == MOUNTAIN) e.D += 0.8f;
                m[(a, b, false)] = e;
            }
        }
        // sea routes: spread every coast over the water, link the coasts that meet
        var lab = new int[N]; Array.Fill(lab, NOPROV);
        var sd = new int[N];
        var q = new Queue<int>();
        for (int i = 0; i < N; i++)
        {
            if (!IsSea(biome[i])) continue;
            int n = Nb4(i, nb);
            for (int k = 0; k < n; k++) if (IsLand(biome[nb[k]])) { lab[i] = prov[nb[k]]; sd[i] = 1; q.Enqueue(i); break; }
        }
        while (q.TryDequeue(out int i))
        {
            int n = Nb4(i, nb);
            for (int k = 0; k < n; k++) { int j = nb[k]; if (IsSea(biome[j]) && lab[j] == NOPROV) { lab[j] = lab[i]; sd[j] = sd[i] + 1; q.Enqueue(j); } }
        }
        for (int i = 0; i < N; i++)
        {
            int a = lab[i]; if (a == NOPROV) continue;
            int n = Nb4(i, nb);
            for (int k = 0; k < n; k++)
            {
                int j = nb[k], b = lab[j]; if (b == NOPROV || a >= b) continue;
                float d = sd[i] + sd[j]; if (d >= 170f) continue;
                if (!m.TryGetValue((a, b, true), out var e)) e = (d, 0);
                m[(a, b, true)] = (Min(e.D, d), e.N + 1);
            }
        }
        var edges = m.Where(t => t.Key.Item3 || t.Value.N > 1).Select(t => new Edge(t.Key.Item1, t.Key.Item2, t.Value.D, t.Key.Item3)).ToList();
        return (seeds, edges);
    }
}
