namespace Lives.Engine;

using System.Runtime.CompilerServices;
using static Defs;

/// <summary>
/// The state of the world and its clock. There is one world at a time, so everything is static;
/// the other files of this class hold its creation, economy, people and politics.
/// </summary>
public static partial class Sim
{
    public static uint seed;
    /// <summary>Months since the world began. Month 0 is a January.</summary>
    public static int month;
    public static int target;
    public static Rng rng = new(1);
    public static Geo geo = null!;
    public static List<Edge> edges = new();
    public static List<(int To, float Dist, bool Sea)>[] adj = [];
    /// <summary>The six nearest settlements of each, used for courtship, gossip, migration and contagion.</summary>
    public static int[][] near = [];

    public static Person[] people = [];
    public static int peopleCount;
    public static readonly List<int> live = new();
    public static readonly List<Sett> setts = new();
    public static readonly List<Prov> provs = new();
    public static readonly List<Realm> realms = new();
    public static War[] wars = [];
    /// <summary>The last 8192 events in a ring, and how many there have ever been.</summary>
    public static readonly List<Ev> events = new();
    public static int eventCount;
    public static readonly List<Year> years = new();
    public static Year cur = new();

    /// <summary>Everybody ordered by home: the people of settlement s are residents[resStart[s] .. resStart[s + 1]].</summary>
    public static int[] residents = [], resStart = [];
    public static List<int>[] singleMen = [], singleWomen = [], armies = [];
    public static readonly List<int> nobleMen = new();
    static readonly float[] mortality = new float[130];
    static float cool; static int rains;
    static float[] calib = [];
    public static readonly int[] faithParent = new int[NFAITH];
    /// <summary>The person who leads each faith, or NONE.</summary>
    public static readonly int[] heads = new int[NFAITH];
    const float KidChance = 0.059f;
    static readonly List<(int Sett, int Kind, int Age)> beasts = new();
    static int plagueUntil; static float plagueForce = 1f;
    static readonly List<int> inherit = new();
    /// <summary>After a tick that dropped the long dead: old index to new index. Null when nobody moved.</summary>
    public static int[]? remap;
    /// <summary>Called when people have been given new numbers, with `remap` set. It may come from any thread.</summary>
    public static Action? Renumbered;

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static ref Person P(int i) => ref people[i];
    public static Prov ProvOf(int sett) => provs[setts[sett].prov];
    public static Realm RealmOf(int sett) => realms[provs[setts[sett].prov].realm];
    /// <summary>Month of the year, 0 to 11.</summary>
    public static int Season => Mod(month, 12);
    static int Mod(int a, int n) { int m = a % n; return m < 0 ? m + n : m; }

    public static void Event(int kind, int imp, int a, int b = 0, int c = 0, int d = 0)
    {
        var e = new Ev { month = month, kind = kind, imp = imp, a = a, b = b, c = c, d = d };
        if (events.Count < 8192) events.Add(e); else events[eventCount % 8192] = e;
        eventCount++;
    }

    /// <summary>Advance the whole world by one month.</summary>
    public static void Tick()
    {
        month++; remap = null;
        // people are handed around by reference, so the array may only grow between months
        if (people.Length - peopleCount < target / 8 + 1000) Array.Resize(ref people, people.Length + target / 4 + 2000);
        EconomyMonth();
        PeopleMonth();
        PoliticsMonth(); EstateMonth(); DarkMonth();
        Reindex();
        if (Season == 11) YearEnd();
        if (vacant == NONE && peopleCount > (int)(target * 2.45f))
        {
            int keep = 40 * 12;
            while (true)
            {
                Compact(keep);
                if (peopleCount < (int)(target * 2.1f) || keep == 0) break;
                keep = keep * 2 / 3; if (keep < 24) keep = 0;
            }
            Renumbered?.Invoke();
        }
    }
}
