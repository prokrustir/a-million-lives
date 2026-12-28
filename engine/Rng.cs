namespace Lives.Engine;

/// <summary>Random numbers. Everything in the world follows from the seed.</summary>
public sealed class Rng(ulong seed)
{
    public ulong State = seed;

    public uint Next()
    {
        // xorshift64*
        ulong x = State;
        x ^= x >> 12; x ^= x << 25; x ^= x >> 27;
        State = x;
        return (uint)((x * 0x2545F4914F6CDD1DUL) >> 32);
    }
    /// <summary>0 up to, but not including, 1.</summary>
    public float F() => (Next() >> 8) * (1f / 16777216f);
    public int Below(int n) => (int)((Next() * (ulong)n) >> 32);
    public bool Chance(float p) => F() < p;
    public float Range(float a, float b) => a + (b - a) * F();
    /// <summary>Roughly normal, mean 0, standard deviation 1.</summary>
    public float Gauss() { float s = F(); s += F(); s += F(); s += F(); return (s - 2f) * 1.732f; }
    /// <summary>Round to an integer, up or down at random so that the average is exact.</summary>
    public int Round(float x) { float b = MathF.Max(x, 0f); int i = (int)b; return i + (F() < b - i ? 1 : 0); }
}

/// <summary>Noise and small helpers.</summary>
public static class Util
{
    public static uint Hash(uint x)
    {
        x ^= x >> 16; x *= 0x7feb352d;
        x ^= x >> 15; x *= 0x846ca68b;
        return x ^ (x >> 16);
    }
    public static uint Hash2(uint a, uint b) => Hash(a ^ Hash(b + 0x9e3779b9));

    static float Grad(uint h, float x, float y) => (h & 7) switch
    {
        0 => x + y, 1 => x - y, 2 => -x + y, 3 => -x - y,
        4 => 1.414f * x, 5 => -1.414f * x, 6 => 1.414f * y, _ => -1.414f * y,
    };
    static float Smooth(float t) => t * t * t * (t * (t * 6f - 15f) + 10f);

    public static float Noise(uint seed, float x, float y)
    {
        float xf = MathF.Floor(x), yf = MathF.Floor(y);
        int xi = (int)xf, yi = (int)yf;
        float fx = x - xf, fy = y - yf;
        float G(int i, int j) => Grad(Hash2(seed ^ ((uint)i * 0x1f1f1f1f), (uint)j), fx - (i - xi), fy - (j - yi));
        float u = Smooth(fx), v = Smooth(fy);
        float a = G(xi, yi) * (1f - u) + G(xi + 1, yi) * u;
        float b = G(xi, yi + 1) * (1f - u) + G(xi + 1, yi + 1) * u;
        return a * (1f - v) + b * v;
    }
    /// <summary>Several layers of noise, each finer and fainter.</summary>
    public static float Fbm(uint seed, float x, float y, int octaves)
    {
        float a = 0.5f, s = 0f;
        for (uint o = 0; o < octaves; o++)
        {
            s += a * Noise(seed + o * 131, x, y);
            x = x * 2.03f + 11.3f; y = y * 2.03f + 7.7f; a *= 0.5f;
        }
        return s;
    }

    // conversions that stop at the limits of the type instead of wrapping around
    public static byte U8(float v) => v <= 0f ? (byte)0 : v >= 255f ? (byte)255 : (byte)v;
    public static byte U8(int v) => (byte)Math.Clamp(v, 0, 255);
    public static sbyte I8(int v) => (sbyte)Math.Clamp(v, -128, 127);
    public static float Log2(float x) => MathF.Log2(MathF.Max(x, 1e-6f));
    public static float Clamp(float v, float lo, float hi) => v < lo ? lo : v > hi ? hi : v;
    public static float Min(float a, float b) => a < b ? a : b;
    public static float Max(float a, float b) => a > b ? a : b;
    public static float Sq(float v) => v * v;

    /// <summary>The item with the highest score, the last one if several tie; -1 when there are none.</summary>
    public static int Best(IEnumerable<int> items, Func<int, float> score)
    {
        int best = -1; float top = float.NegativeInfinity;
        foreach (int i in items) { float v = score(i); if (best < 0 || v >= top) { top = v; best = i; } }
        return best;
    }
    /// <summary>The item with the lowest score, the first one if several tie; -1 when there are none.</summary>
    public static int Least(IEnumerable<int> items, Func<int, float> score)
    {
        int best = -1; float low = float.PositiveInfinity;
        foreach (int i in items) { float v = score(i); if (best < 0 || v < low) { low = v; best = i; } }
        return best;
    }
}
