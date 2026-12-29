namespace Lives.Engine;

using static Defs;

// The great offices of every realm, who fills them, and armies led by the player.
public static partial class Sim
{
    public const int SEATS = 6, MARSHAL = 0, CHANCELLOR = 1, TREASURER = 2, SPYMASTER = 3, JUDGE = 4, CHAPLAIN = 5;
    /// <summary>Who holds each great office of each realm.</summary>
    public static readonly int[][] council = Enumerable.Range(0, MAXR).Select(_ => NoCouncil()).ToArray();
    static int[] NoCouncil() { var l = new int[SEATS]; Array.Fill(l, NONE); return l; }
    /// <summary>How well somebody would fill an office, from 0 to 100.</summary>
    public static float Fitness(int i, int k)
    {
        ref var x = ref P(i); var a = x.attr;
        return k switch
        {
            MARSHAL => x.arms * 0.45f + a[BRA] * 0.25f + a[INT] * 0.3f, CHANCELLOR => a[CHA] * 0.5f + a[INT] * 0.3f + x.learn * 0.2f, TREASURER => a[INT] * 0.35f + a[HON] * 0.25f + x.learn * 0.2f + a[DIL] * 0.2f,
            SPYMASTER => a[INT] * 0.5f + (100 - a[HON]) * 0.25f + a[CHA] * 0.25f, JUDGE => a[HON] * 0.35f + a[INT] * 0.3f + x.learn * 0.35f, _ => a[PIE] * 0.45f + x.learn * 0.25f + a[CHA] * 0.3f,
        };
    }
    /// <summary>What an office is worth to its realm just now, from -0.5 to 1. An empty seat does harm.</summary>
    public static float Worth(int r, int k) { int i = council[r][k]; return i == NONE ? -0.35f : Math.Clamp((Fitness(i, k) - 45f) / 38f, -0.5f, 1f); }
    /// <summary>Who leads the army of a realm: its marshal, or else its ruler.</summary>
    public static int Captain(int r) { int m = council[r][MARSHAL]; return m != NONE && P(m).Alive ? m : realms[r].ruler; }

    static int HomeRealm(int i) => provs[setts[P(i).sett].prov].realm;
    static bool FitFor(int i, int k)
    {
        ref var x = ref P(i); float b = x.Body; if (!x.Alive || b < 20f || b > 68f || x.title > 2 || x.IsPlayer || x.Has(JAILED | EXILE) || (x.cond & BLIND) != 0) return false;
        return k == CHAPLAIN ? x.occ is PRIEST or BISHOP or MONK : x.cls >= GENTRY || x.cls == PATRICIAN || k == MARSHAL && x.occ == KNIGHT || k != MARSHAL && x.occ is SCHOLAR or COURTIER or BANKER && x.cls > SERF;
    }
    static float Standing(int i, int r, int k)
    {
        ref var x = ref P(i); float v = Fitness(i, k) + (x.cls >= GENTRY ? 9f : 0f) + x.title * 3f + (x.occ == BISHOP ? 8f : 0f) + (x.faith == realms[r].faith ? 6f : 0f) + x.rep * 0.08f;
        return v - (x.Female ? 26f * Math.Clamp(1f - CULT[realms[r].culture].Women, 0f, 1f) : 0f);
    }
    /// <summary>Those best suited to an office, best first.</summary>
    public static List<int> Nominees(int r, int k, int n) => live.Where(i => FitFor(i, k) && HomeRealm(i) == r && !council[r].Contains(i)).OrderByDescending(i => Standing(i, r, k)).Take(n).ToList();
    public static void Seat(int r, int k, int i)
    {
        if (i != NONE) for (int z = 0; z < SEATS; z++) if (council[r][z] == i) council[r][z] = NONE;
        council[r][k] = i; if (i == NONE) return;
        ref var x = ref P(i); x.Set(PINNED); x.rep = (sbyte)Math.Min(x.rep + 8, 100); if (x.cls < PATRICIAN && x.cls > SERF) x.cls = GENTRY; Event(E_SEAT, 0, i, r, k);
    }
    /// <summary>Once a month: the dead and the departed leave their seats, wages are paid, and rulers other than the player fill what is empty.</summary>
    static void CouncilMonth()
    {
        var open = new List<(int Realm, int Office, float Top, int Who)>();
        for (int r = 0; r < realms.Count; r++)
        {
            var g = realms[r]; var c = council[r]; if (!g.alive) { Array.Fill(c, NONE); continue; }
            for (int k = 0; k < SEATS; k++)
            {
                int i = c[k]; if (i != NONE && (!P(i).Alive || HomeRealm(i) != r || P(i).title > 2 || P(i).Has(JAILED | EXILE) || g.ruler == i)) i = c[k] = NONE;
                if (i != NONE) { P(i).wealth += 45f; g.treasury -= 45f * MathF.Min(target / 1e6f, 1f); }
                else if (!g.player && g.ruler != NONE && (month <= 1 || rng.Chance(0.3f))) open.Add((r, k, -1e9f, NONE));
            }
        }
        if (open.Count == 0) return; var wanting = open.Select(o => o.Realm).ToHashSet();
        foreach (int i in live)
        {
            ref var x = ref P(i); if (x.cls < PATRICIAN && x.occ is not (KNIGHT or SCHOLAR or COURTIER or BANKER) || x.Body < 20f) continue; int r = HomeRealm(i); if (!wanting.Contains(r) || council[r].Contains(i)) continue;
            for (int o = 0; o < open.Count; o++) { var v = open[o]; if (v.Realm != r || !FitFor(i, v.Office)) continue; float s = Standing(i, r, v.Office) + (Util.Hash((uint)(i + month * 7 + v.Office)) & 15); if (s > v.Top) open[o] = (r, v.Office, s, i); }
        }
        foreach (var (r, k, _, i) in open) if (i != NONE && !council[r].Contains(i)) Seat(r, k, i);
    }

    /// <summary>The battle the player has fought is over. The shares say how many of each side fell; returns the dead of the player's side and of the other.</summary>
    public static (int Mine, int Theirs) Settle(bool win, float mine, float theirs, float weight)
    {
        var h = Mine; if (!FightWaits) { h.war = NONE; return (0, 0); }
        var x = wars[h.war]; h.war = NONE; int me = h.realm; bool att = x.att == me; int foe = att ? x.def : x.att, a, b; if (win) (a, b) = Clash(me, foe, h.place, mine, theirs); else (b, a) = Clash(foe, me, h.place, theirs, mine);
        if (att) { x.lossa += a; x.lossd += b; } else { x.lossa += b; x.lossd += a; }
        x.battles++; Weigh(x, x.score + (win == att ? weight : -weight), Turn.Battle, h.place); realms[win ? foe : me].exhaust += 0.05f; var v = provs[h.place]; if (win) v.siege = v.realm == foe ? v.siege + 0.25f : MathF.Max(v.siege - 0.3f, 0f);
        return (a, b);
    }
}
