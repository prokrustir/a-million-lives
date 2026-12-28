namespace Lives.Engine;

using static Defs;

// Crowns that are given by vote: who may stand, how each great lord leans, and a campaign by the player.
public static partial class Sim
{
    /// <summary>The realm whose throne waits for a vote until next month, or NONE, and who left it.</summary>
    public static int vacant = NONE; static int vacatedBy = NONE;
    public readonly record struct Count(int Realm, int Winner, int Votes, int Mine, int All, int Month);
    public readonly record struct Leaning(int Voter, int For, float By);

    public static void Campaign(int who) { Mine.back = who; Mine.sway.Clear(); }
    public static void Sway(int voter, int who, double much) => Mine.sway.Add((voter, who, (float)much));
    public static bool Elective(int r) => realms[r].alive && (realms[r].law == 2 || realms[r].gov is 2 or 3);
    static bool HoldsIn(int i, int r) => P(i).title == 2 && provs[P(i).tid].realm == r;
    /// <summary>The player takes part when they hold a province of the realm, or live there and have chosen a side.</summary>
    static bool Involved(Hand h, int r) => h.who != NONE && P(h.who).Alive && Elective(r) && (HoldsIn(h.who, r) || h.back != NONE && HomeRealm(h.who) == r);
    static int HeirOf(int r, int dead) => dead == NONE || realms[r].gov is 2 or 3 ? NONE : Heir(dead, realms[r].law);
    static bool MayRule(int i) => i != NONE && P(i).Alive && P(i).Body > 17f && P(i).title < 3;
    /// <summary>The lords who vote, one voice for each province.</summary>
    static List<int> Electors(int r) => provs.Where(v => v.realm == r && v.lord != NONE && P(v.lord).Alive && P(v.lord).title < 3).Select(v => v.lord).ToList();
    static float Merit(int i, int r) { ref var x = ref P(i); return x.attr[CHA] + x.attr[AMB] * 0.5f + x.rep * 0.6f + MathF.Log2((float)x.wealth + 1f) * 3f + (x.faith == realms[r].faith ? 20f : 0f) - (x.title < 2 ? 12f : 0f); }
    /// <summary>Those who stand when `dead` leaves the throne: the heir, the best of the lords, and the player or the one they support.</summary>
    static List<int> Candidates(int r, int dead)
    {
        int heir = HeirOf(r, dead); bool played(int i) => HandOf(i) != null;
        var c = Electors(r).Where(i => !played(i) && MayRule(i)).Distinct().OrderByDescending(i => Merit(i, r)).Take(5).ToList();
        if (MayRule(heir) && !played(heir) && !c.Contains(heir)) c.Insert(0, heir);
        foreach (var h in hands)
        {
            int me = h.who, back = h.back; if (me == NONE || !P(me).Alive) continue; bool here = HomeRealm(me) == r;
            if (MayRule(me) && (back == NONE && (heir == me || HoldsIn(me, r)) || here && back == me) && !c.Contains(me)) c.Add(me);
            if (here && back != NONE && back != me && MayRule(back) && !c.Contains(back)) c.Add(back);
        }
        return c;
    }
    static float Opinion(int v, int c, int r, int heir)
    {
        float t = Merit(c, r) * 0.45f + Affinity(v, c) * 0.6f + (v == c ? 12f + P(v).attr[AMB] * 0.2f : Kin(v, c) ? 22f : 0f) + (c == heir ? 26f : 0f);
        foreach (var h in hands) foreach (var s in h.sway) if (s.Voter == v && s.Who == c) t += s.Much;
        return t;
    }
    /// <summary>How each elector leans. `noise` is the chance of the day.</summary>
    static List<Leaning> Lean(int r, int dead, List<int> c, float noise)
    {
        int heir = HeirOf(r, dead); var l = new List<Leaning>();
        foreach (int v in Electors(r))
        {
            if (HandOf(v) is { } h && c.Contains(h.back != NONE ? h.back : v)) { l.Add(new(v, h.back != NONE ? h.back : v, 99f)); continue; }
            float top = -1e9f, next = -1e9f; int best = NONE;
            foreach (int k in c) { float o = Opinion(v, k, r, heir) + (noise > 0f ? rng.F() * noise : 0f); if (o > top) { next = top; top = o; best = k; } else if (o > next) next = o; }
            l.Add(new(v, best, MathF.Min(top - next, 99f)));
        }
        return l;
    }
    /// <summary>The race as it stands: who may be chosen, and how each elector leans.</summary>
    public static (List<int> Standing, List<Leaning> Votes) Race(int r)
    {
        int dead = vacant == r ? vacatedBy : realms[r].ruler; var c = Candidates(r, dead); return (c, c.Count == 0 ? new() : Lean(r, dead, c, 0f));
    }
    /// <summary>The count itself, NONE when nobody stands.</summary>
    static int Vote(int r, int dead)
    {
        var c = Candidates(r, dead); if (c.Count == 0) return NONE; var l = Lean(r, dead, c, 26f); int heir = HeirOf(r, dead); int votes(int k) => l.Count(x => x.For == k);
        int best = c.MaxBy(k => (votes(k), Merit(k, r) + (k == heir ? 40f : 0f)));
        foreach (var h in hands) if (Involved(h, r)) h.ballot = new(r, best, votes(best), votes(h.back != NONE ? h.back : h.who), l.Count, month);
        return best;
    }
    /// <summary>True when the vote has to wait a month so that the player can take part.</summary>
    static bool VoteWaits(int r, int dead)
    {
        if (vacant == r) { vacant = NONE; return false; }
        if (vacant != NONE || !hands.Exists(h => Involved(h, r))) return false;
        vacant = r; vacatedBy = dead; realms[r].ruler = NONE; inherit.Add(dead); return true;
    }
    static void EndCampaign() { foreach (var h in hands) { h.back = NONE; h.sway.Clear(); h.ballot = new(NONE, NONE, 0, 0, 0, -99); } vacant = vacatedBy = NONE; }
}
