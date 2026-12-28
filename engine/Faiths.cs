namespace Lives.Engine;

using static Defs;

// Those who lead the faiths, and what they change.
public static partial class Sim
{
    /// <summary>What a faith can be brought to change.</summary>
    public enum Reform { ClergyMayWed, ClergyVow, WomenServe, WomenBarred, Tolerance, Strictness, Alms, EndTrials, Witchfinders, HolyWar, Peace }

    /// <summary>The realm ruled by the head of a faith, or NONE.</summary>
    public static int HolyRealm(int f) => realms.FindIndex(r => r.alive && r.gov == 3 && r.faith == f);
    public static bool MayLead(int i, int f) => P(i).Alive && P(i).faith == f && P(i).Body >= 25f && P(i).occ is PRIEST or BISHOP or MONK && (!P(i).Female || CREED[f].Women);
    /// <summary>How much weight somebody has when a new head is chosen.</summary>
    public static float Weight(int i)
    {
        ref var x = ref P(i);
        return (x.occ == BISHOP ? 60f : x.occ == PRIEST ? 25f : 10f) + x.rep * 0.4f + x.learn * 0.35f + x.attr[PIE] * 0.3f + x.attr[CHA] * 0.2f + MathF.Min(x.Body, 65f) * 0.3f;
    }
    /// <summary>The likeliest to be chosen, the player left out: the best of the clergy, or in a young faith the most devout of all.</summary>
    public static int Favourite(int f)
    {
        int best = NONE, lay = NONE; float top = -1e9f, topLay = -1e9f;
        for (int k = 0; k < live.Count; k++)
        {
            int i = live[k]; ref var x = ref P(i); if (x.faith != f || !x.Alive || x.IsPlayer || x.title > 0 || x.Has(JAILED | EXILE)) continue;
            if (MayLead(i, f)) { float v = Weight(i) + (Util.Hash((uint)(i + month)) & 15); if (v > top) { top = v; best = i; } }
            else if (best == NONE && x.Body >= 25f && x.cls > SERF) { float v = x.attr[PIE] + x.attr[CHA] * 0.4f; if (v > topLay) { topLay = v; lay = i; } }
        }
        return best != NONE ? best : lay;
    }
    /// <summary>Set somebody over a faith. Where the head of the faith also rules a land, that crown goes with it.</summary>
    public static void Raise(int f, int i)
    {
        heads[f] = i; if (i == NONE) return;
        ref var x = ref P(i); x.Set(PINNED | LITERATE); if (x.cls < CLERGY) x.cls = CLERGY; if (x.title == 0) x.occ = BISHOP;
        int r = HolyRealm(f); if (r >= 0 && realms[r].ruler != i) { Crown(r, i); Event(E_RULER, 2, i, r, NONE, 1); }
        Event(E_HEAD, 1, i, f);
    }
    static void FaithsMonth()
    {
        for (int f = 0; f < NFAITH; f++)
        {
            int h = heads[f], r = HolyRealm(f);
            if (h != NONE && (!P(h).Alive || P(h).faith != f)) h = heads[f] = NONE;
            if (r >= 0 && realms[r].ruler != NONE && realms[r].ruler != h) { h = heads[f] = realms[r].ruler; if (P(h).faith != f) P(h).faith = (byte)f; Event(E_HEAD, 1, h, f); }
            if (h != NONE) { if (Season == 5 && !P(h).IsPlayer && rng.Chance(0.02f)) Change(f, (Reform)rng.Below(11), h); continue; }
            // the clergy sit until they agree, which leaves the player a month to put themselves forward
            if (month > 0 && !rng.Chance(0.5f)) continue;
            if (setts.TrueForAll(z => z.faithn[f] == 0)) continue;
            h = Favourite(f); if (h != NONE) Raise(f, h);
        }
        if (Season == 7) SonsOutOfWedlock();
    }

    /// <summary>Whether a change would change anything.</summary>
    public static bool Open(int f, Reform k)
    {
        var c = CREED[f];
        return k switch
        {
            Reform.ClergyMayWed => c.Celib, Reform.ClergyVow => !c.Celib, Reform.WomenServe => !c.Women, Reform.WomenBarred => c.Women, Reform.Tolerance => c.Tol < 0.9f, Reform.Strictness => c.Tol > 0.25f,
            Reform.Alms => c.Charity < 0.95f, Reform.EndTrials => c.Witch > 0.05f, Reform.Witchfinders => c.Witch < 0.5f, Reform.HolyWar => c.Zeal < 0.85f, _ => c.Zeal > 0.15f,
        };
    }
    /// <summary>Change what a faith asks of its people. Its clergy follow at once.</summary>
    public static bool Change(int f, Reform k, int by)
    {
        if (!Open(f, k)) return false; var c = CREED[f];
        CREED[f] = k switch
        {
            Reform.ClergyMayWed => c with { Celib = false }, Reform.ClergyVow => c with { Celib = true }, Reform.WomenServe => c with { Women = true }, Reform.WomenBarred => c with { Women = false },
            Reform.Tolerance => c with { Tol = MathF.Min(c.Tol + 0.25f, 0.95f) }, Reform.Strictness => c with { Tol = MathF.Max(c.Tol - 0.25f, 0.1f) }, Reform.Alms => c with { Charity = MathF.Min(c.Charity + 0.3f, 1f) },
            Reform.EndTrials => c with { Witch = 0f }, Reform.Witchfinders => c with { Witch = 0.8f }, Reform.HolyWar => c with { Zeal = MathF.Min(c.Zeal + 0.3f, 0.95f) }, _ => c with { Zeal = MathF.Max(c.Zeal - 0.3f, 0.05f) },
        };
        if (k is Reform.ClergyMayWed or Reform.ClergyVow)
            for (int n = 0; n < live.Count; n++) { ref var x = ref P(live[n]); if (x.faith != f || x.occ is not (PRIEST or BISHOP)) continue; if (k == Reform.ClergyMayWed) x.Clear(VOW); else if (x.spouse == NONE) x.Set(VOW); }
        if (k is Reform.Tolerance or Reform.Strictness) foreach (var r in realms) if (r.alive && r.faith == f && !r.player) r.tol = (int)(CREED[f].Tol * 100f);
        Event(E_REFORM, 2, f, (int)k, by); return true;
    }
    /// <summary>A ruler breaks with the old faith and stands at the head of a new one. Returns its number, or NONE when there is no room for another.</summary>
    public static int BreakAway(int r, int i)
    {
        int par = P(i).faith, f = FoundFaith(i); if (f == NONE) return NONE;
        realms[r].faith = f; CREED[f] = CREED[par] with { Tol = CREED[f].Tol };
        for (int k = 0; k < live.Count; k++) { ref var x = ref P(live[k]); if (x.faith == par && provs[setts[x.sett].prov].realm == r && rng.Chance(0.6f)) x.faith = (byte)f; }
        foreach (int q in ProvincesOf(r)) provs[q].unrest = MathF.Min(provs[q].unrest + 0.15f, 1f);
        return f;
    }

    // ---- children born out of wedlock
    /// <summary>Give a child another father. The chains of brothers and sisters are mended on both sides.</summary>
    public static void SetFather(int c, int to)
    {
        ref var x = ref P(c); int old = x.father; if (old == to) return;
        if (old != NONE)
        {
            ref var o = ref P(old); if (o.kids > 0) o.kids--;
            if (o.child == c) o.child = x.sibf; else for (int k = o.child; k != NONE; k = P(k).sibf) if (P(k).sibf == c) { P(k).sibf = x.sibf; break; }
        }
        x.father = to; x.sibf = NONE; if (to == NONE) return;
        // the youngest stands first
        ref var f = ref P(to); if (f.kids < 255) f.kids++;
        if (f.child == NONE || P(f.child).birth <= x.birth) { x.sibf = f.child; f.child = c; return; }
        int at = f.child; while (P(at).sibf != NONE && P(P(at).sibf).birth > x.birth) at = P(at).sibf;
        x.sibf = P(at).sibf; P(at).sibf = c;
    }
    /// <summary>A lord with no lawful child left may make a natural one his heir.</summary>
    static void SonsOutOfWedlock()
    {
        foreach (int i in realms.Where(r => r.alive).Select(r => r.ruler).Concat(provs.Select(v => v.lord)).Distinct().ToList())
        {
            if (i == NONE || !P(i).Alive || P(i).IsPlayer || P(i).Body < 40f || P(i).kids == 0) continue;
            var l = LivingChildren(i); if (l.Count == 0 || l.Exists(c => !P(c).Has(BASTARD)) || !rng.Chance(0.2f)) continue;
            ref var x = ref P(l[0]); x.Clear(BASTARD); x.surname = P(i).surname; if (x.cls < GENTRY) x.cls = GENTRY;
        }
    }
}
