namespace Lives.Play;

using static Lives.Engine.Defs;
using Lives.Engine;

/// <summary>What to look for among the living. A list that is empty, or a number left alone, asks for nothing.</summary>
public sealed class Query
{
    public string name = "";
    public int ageMin, ageMax = 999, sett = NONE, prov = NONE, realm = NONE;
    public bool? female, married; public bool ill, livingChildren;
    public HashSet<int> folk = new(), culture = new(), cls = new(), faith = new(), occ = new();
    /// <summary>Bits of the traits, flags and conditions wanted. All the traits and flags must be there, but only one of the conditions.</summary>
    public uint traits; public int flags, cond;
    public int title, kids; public double wealthMin, wealthMax = double.MaxValue;
    public int[] attr = new int[12];
    public Order sort; public int max = 60;
}
public enum Order { Chance, Oldest, Youngest, Richest, Highest, Ablest, MostRenowned, MostChildren }

public static partial class Game
{
    static readonly HashSet<string> particles = ["of", "von", "de", "di"];
    static string[]? familyNames;
    static string[] FamilyNames => familyNames ??= Enumerable.Range(0, 53000).Select(i => { var s = Surname(i); int k = s.IndexOf(' '); return (k > 0 && particles.Contains(s[..k]) ? s[(k + 1)..] : s).ToLowerInvariant(); }).ToArray();

    /// <summary>Everyone alive who fits, up to q.max of them in the order asked for, and how many there are in all.</summary>
    public static (int Total, List<int> Ids) Search(Query q)
    {
        var words = q.name.ToLowerInvariant().Split(' ', StringSplitOptions.RemoveEmptyEntries).Where(w => !particles.Contains(w)).Take(2).ToArray();
        // which given names (by culture and sex) and family names begin with each word
        var given = words.Select(w => Words.CULTURES.Select(c => new[] { c.Men, c.Women }.Select(l => l.Select(n => n.ToLowerInvariant().StartsWith(w)).ToArray()).ToArray()).ToArray()).ToArray();
        var family = words.Select(w => FamilyNames.Select(n => n.StartsWith(w, StringComparison.Ordinal)).ToArray()).ToArray();
        var best = new PriorityQueue<int, double>(); int total = 0;
        foreach (int i in Sim.live)
        {
            ref var x = ref Sim.people[i];
            if (!x.Alive || !Fits(q, i, ref x)) continue;
            bool named = true;
            for (int w = 0; w < words.Length && named; w++) { var l = given[w][x.culture][x.Female ? 1 : 0]; named = l[x.name % l.Length] || x.surname < family[w].Length && family[w][x.surname]; }
            if (!named) continue;
            total++;
            double key = q.sort switch
            {
                Order.Oldest => x.Age, Order.Youngest => -x.Age, Order.Richest => x.wealth + x.land, Order.Highest => x.title * 1000 + x.cls * 100 + x.attr[CHA],
                Order.Ablest => x.attr[0] + x.attr[1] + x.attr[2] + x.attr[3] + x.attr[4] + x.attr[5], Order.MostRenowned => x.rep, Order.MostChildren => x.kids, _ => 0,
            } + dice.NextDouble();
            if (best.Count < q.max) best.Enqueue(i, key); else best.EnqueueDequeue(i, key);
        }
        var ids = new List<int>(); while (best.Count > 0) ids.Add(best.Dequeue());
        ids.Reverse(); return (total, ids);
    }

    static bool Fits(Query q, int i, ref Person x)
    {
        if (q.female != null && q.female != x.Female) return false;
        if (q.folk.Count > 0 && !q.folk.Contains(x.folk) || q.culture.Count > 0 && !q.culture.Contains(x.culture)) return false;
        if (q.cls.Count > 0 && !q.cls.Contains(x.cls) || q.faith.Count > 0 && !q.faith.Contains(x.faith) || q.occ.Count > 0 && !q.occ.Contains(x.occ)) return false;
        int age = x.Age; if (age < q.ageMin || age > q.ageMax) return false;
        if (q.sett != NONE && x.sett != q.sett) return false;
        int v = Sim.setts[x.sett].prov; if (q.prov != NONE && v != q.prov || q.realm != NONE && Sim.provs[v].realm != q.realm) return false;
        double worth = x.wealth + x.land; if (worth < q.wealthMin || worth > q.wealthMax) return false;
        if ((x.flags & q.flags) != q.flags || (x.traits & q.traits) != q.traits || q.cond != 0 && (x.cond & q.cond) == 0) return false;
        if (q.ill && x.ill == 0 || x.title < q.title || x.kids < q.kids) return false;
        if (q.married != null && q.married != (x.spouse != NONE)) return false;
        for (int k = 0; k < 12; k++) if (x.attr[k] < q.attr[k]) return false;
        return !q.livingChildren || x.child != NONE && Children(i).Any(Alive);
    }
}
