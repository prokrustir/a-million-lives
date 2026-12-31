namespace Lives.Engine;

using static Defs;
using static Util;

/// <summary>A secret cult. Its god: 0 the Pale Mother (sickness), 1 the Red King (blood and strife), 2 the Hollow Night (the dead), 3 the Golden Worm (greed).</summary>
public sealed class Coven { public int s, god, since, lead = Defs.NONE; public float power, heat; }

// What comes in the dark: secret cults and what they call up, and the hand of a god, when the player lends one.
public static partial class Sim
{
    /// <summary>The hour that every cult works towards comes when its power reaches this.</summary>
    public const float FULL = 100f;
    public const int RISEN = 6, VAMPIRE = 7;
    public static readonly List<Coven> covens = new();

    static int LandOf(Coven c) => setts[c.s].prov;
    static List<int> Folk(int s) { var l = new List<int>(); for (int k = resStart[s]; k < resStart[s + 1]; k++) { int i = residents[k]; if (P(i).Alive && P(i).sett == s) l.Add(i); } return l; }
    public static List<int> Members(Coven c) => PlacesOf(LandOf(c)).SelectMany(Folk).Where(i => P(i).Has(CULTIST)).ToList();
    static bool OpenTo(int i) { ref var x = ref P(i); return x.Alive && !x.Has(CULTIST | PLAYER | JAILED) && x.Body >= 16f && x.Body < 70f; }
    public static Coven FoundCult(int s, int god, int lead)
    {
        if (lead == NONE)
        {
            float top = -1f;
            for (int n = 0; n < 40; n++) { int i = Neighbour(s); if (i == NONE || !OpenTo(i) || P(i).title != 0) continue; ref var x = ref P(i); float v = x.attr[AMB] + x.attr[INT] + x.attr[CHA] - x.attr[PIE] - x.attr[HON] * 0.5f + (x.Has(GIFTED) ? 40f : 0f); if (v > top) { top = v; lead = i; } }
        }
        if (lead != NONE) P(lead).Set(CULTIST);
        var c = new Coven { s = s, god = god, power = 6f, since = month, lead = lead }; covens.Add(c); return c;
    }
    public static int HuntCult(Coven c)
    {
        covens.Remove(c); int n = 0;
        foreach (int i in Members(c)) { P(i).Clear(CULTIST); if (!P(i).IsPlayer && (i == c.lead || rng.Chance(0.45f))) { Kill(i, C_WITCH); n++; } }
        Event(E_CULT, 2, c.s, c.god, 1, n); return n;
    }
    /// <summary>The hour itself. The god takes its due from the whole province and beyond.</summary>
    public static void CultHour(Coven c)
    {
        int q = LandOf(c); var v = provs[q]; Event(E_CULT, 3, c.s, c.god, 2);
        switch (c.god)
        {
            case 0: foreach (int s in PlacesOf(q)) Infect(s, GREY, 0.06f); break;
            case 1:
                v.unrest = 1f; for (int n = 0; n < 12; n++) { int i = Neighbour(SomePlace(q)); if (i != NONE && !P(i).IsPlayer) Kill(i, C_RITE); }
                if (realms[v.realm].capital != q) { int l = c.lead != NONE && P(c.lead).Alive && !P(c.lead).IsPlayer ? c.lead : v.lord; if (l != NONE && P(l).Alive && P(l).title < 3 && !P(l).IsPlayer) Revolt(q, l); }
                break;
            case 2: int left = 4; foreach (int s in PlacesOf(q)) if (left > 0 && rng.Chance(0.5f) && CallBeast(s, RISEN)) left--; break;
            default:
                realms[v.realm].treasury *= 0.6f; int w = c.lead; if (w == NONE || !P(w).Alive) break;
                P(w).wealth += 60000f; if (P(w).title < 2 && !P(w).IsPlayer && v.lord != NONE && P(v.lord).title == 2 && !P(v.lord).IsPlayer) { Kill(v.lord, C_RITE); GiveProv(q, w); }
                break;
        }
        c.power = 35f; c.heat = Min(c.heat + 55f, 100f);
    }
    /// <summary>Something with teeth comes to a place. False if it has trouble enough already.</summary>
    static bool CallBeast(int s, int kind) { var z = setts[s]; if (z.menace != 0) return false; z.menace = kind; beasts.Add((s, kind, 0)); Event(E_BEAST, kind == 1 ? 3 : 1, s, kind); return true; }
    static int Infect(int s, int d, float share)
    {
        int n = 0; foreach (int i in Folk(s)) { ref var x = ref P(i); if (x.ill == 0 && !x.IsPlayer && (d is PLAGUE or GREY || (x.immune >> d & 1) == 0) && rng.Chance(share)) { x.ill = (byte)d; x.illm = 1; n++; } }
        setts[s].inf[d] += n; return n;
    }

    static void DarkMonth()
    {
        var r = rng;
        if (covens.Count < 9 && r.Chance(0.02f * Clamp(target / 1e6f, 0.3f, 1f)))
        {
            float top = -1f; int q = NONE;
            for (int n = 0; n < 3; n++) { int t = r.Below(provs.Count); var v = provs[t]; if (covens.Exists(c => LandOf(c) == t)) continue; float m = v.unrest + (1f - v.ration) * 2f + v.dev + (setts[v.town].anyrisk ? 0.2f : 0f) + r.F() * 0.4f; if (m > top) { top = m; q = t; } }
            if (q != NONE) FoundCult(r.Chance(0.5f) ? provs[q].town : SomePlace(q), r.Below(4), NONE);
        }
        foreach (var c in covens.ToArray())
        {
            int q = LandOf(c); var land = provs[q]; bool dead = c.lead == NONE || !P(c.lead).Alive, own = !dead && P(c.lead).IsPlayer;
            if (dead)
            {
                int i = Members(c).Where(i => P(i).Body > 17f && !P(i).IsPlayer).OrderByDescending(i => P(i).attr[AMB] + P(i).attr[CHA]).FirstOrDefault(NONE);
                if (i == NONE) { covens.Remove(c); continue; } c.lead = i;
            }
            // the word is passed on, to those who hope for little from anybody else
            int got = 0;
            for (int n = 3 + (int)(c.power * 0.06f); n > 0; n--)
            {
                int i = Neighbour(r.Chance(0.5f) ? c.s : SomePlace(q)); if (i == NONE || !OpenTo(i)) continue; ref var x = ref P(i);
                if (r.Chance(((100f - x.attr[PIE]) * 0.004f + (55f - Min(x.mood, 55f)) * 0.004f + land.unrest * 0.15f + (1f - land.ration) * 0.4f) * 0.5f)) { x.Set(CULTIST); got++; }
            }
            bool blood = !own && r.Chance(0.02f + c.power * 0.0008f);
            if (blood) { int v = Neighbour(c.s); if (v != NONE && !P(v).Has(PLAYER | CULTIST) && P(v).title == 0) Kill(v, C_RITE); }
            c.power += got * 0.12f + 0.12f + (blood ? 2.5f : 0f); c.heat = Clamp(c.heat + c.power * 0.003f + (blood ? 5f : 0f) - 0.13f, 0f, 100f);
            if (r.Chance(c.power * 0.0006f)) switch (c.god)
            {
                case 0: for (int n = 0; n < 5; n++) SeedIllness(SomePlace(q), r.Chance(0.3f) ? GREY : TYPHUS); break;
                case 1: land.unrest = Min(land.unrest + 0.12f, 1f); for (int n = 0; n < 2; n++) { int v = Neighbour(SomePlace(q)); if (v != NONE && !P(v).Has(PLAYER | CULTIST)) Kill(v, C_MURDER); } break;
                case 2: CallBeast(SomePlace(q), r.Chance(0.3f) ? VAMPIRE : RISEN); break;
                default: var g = realms[land.realm]; g.treasury -= 1500f; g.stability -= 0.02f; P(c.lead).wealth += 1500f; break;
            }
            if (c.power >= FULL && !own) CultHour(c);
            if (r.Chance(c.heat * 0.0007f * (0.4f + CREED[land.faith].Witch))) { if (own) c.heat = 100f; else HuntCult(c); }
        }
    }

    // ---- the hand of a god

    /// <summary>Do something to the world that nobody in it could. Scope: 0 one place, 1 its province, 2 its realm, 3 the whole world. `force` runs from 1 to 3, `x` is what the act needs besides. Returns how many people it reached at once.</summary>
    public static int ActOfGod(int kind, int scope, int s, int force, int x)
    {
        var r = rng; int f = Math.Clamp(force, 1, 3) - 1, home = setts[s].prov, me = provs[home].realm, n = 0;
        T By<T>(T a, T b, T c) => f == 0 ? a : f == 1 ? b : c;
        var l = Enumerable.Range(0, setts.Count).Where(t => scope switch { 0 => t == s, 1 => setts[t].prov == home, 2 => provs[setts[t].prov].realm == me, _ => true }).ToList(); var lands = l.Select(t => setts[t].prov).Distinct().ToList();
        switch (kind)
        {
            case 1:
                int d = Math.Clamp(x, 1, 7); foreach (int t in l) n += Infect(t, d, By(0.02f, 0.07f, 0.2f));
                if (d == PLAGUE) { plagueUntil = Math.Max(plagueUntil, month + By(12, 30, 60)); plagueForce = By(0.36f, 0.55f, 0.85f); }
                break;
            case 2: foreach (int q in lands) { var v = provs[q]; v.stock[GRAIN] *= By(0.4f, 0.15f, 0f); v.weather = By(0.6f, 0.45f, 0.3f); n += v.pop; } break;
            case 3: foreach (int q in lands) { var v = provs[q]; v.stock[GRAIN] += v.pop * By(2f, 5f, 9f); v.weather = 1.35f; v.unrest *= 0.6f; n += v.pop; } break;
            case 4:
                foreach (int t in l)
                {
                    foreach (int i in Folk(t)) if (!P(i).IsPlayer) { if (r.Chance(By(0.01f, 0.06f, 0.3f))) { Kill(i, C_WRATH); n++; } else P(i).wealth *= By(0.9f, 0.6f, 0.3f); }
                    var z = setts[t]; z.dev = 1f; z.walls = Math.Max(z.walls - f - 1, 0); for (int b = 0; b < 13; b++) if (r.Chance(By(0.08f, 0.3f, 0.7f))) z.bld &= ~(1 << b);
                }
                break;
            case 5: int left = By(1, 3, 8); foreach (int t in l) if (left > 0 && (l.Count < 4 || r.Chance(left * 2f / l.Count)) && CallBeast(t, Math.Clamp(x, 1, 7))) { left--; n++; } break;
            case 6:
                foreach (int t in l)
                {
                    foreach (int i in Folk(t)) { ref var y = ref P(i); if (y.ill != 0) { y.ill = 0; y.illm = 0; n++; } y.health = (byte)Math.Max((int)y.health, 60); if (f == 2) unchecked { y.cond &= (byte)~(LEPER | CONSUMPTIVE | BLIND | LAME); } }
                    Array.Clear(setts[t].inf); setts[t].bld &= ~B_SHUT;
                }
                if (scope == 3) plagueUntil = month - 1; break;
            case 7:
                foreach (int q in lands)
                {
                    var v = provs[q]; v.unrest = By(0.4f, 0.7f, 1f); if (n >= By(1, 2, 4) || realms[v.realm].capital == q) continue;
                    int h = v.lord != NONE && P(v.lord).title == 2 && !P(v.lord).IsPlayer ? v.lord : Neighbour(v.town); if (h != NONE && P(h).Alive && !P(h).IsPlayer && P(h).Body > 17f && P(h).title < 3 && Revolt(q, h) != NONE) n++;
                }
                break;
            case 8:
                foreach (int q in lands) { provs[q].unrest = 0f; n += provs[q].pop; }
                foreach (int t in l) { setts[t].unrest = 0f; foreach (int i in Folk(t)) P(i).AddMood(20); }
                break;
            case 9: for (int k = 0; k < wars.Length; k++) if (wars[k].active && (scope == 3 || wars[k].att == me || wars[k].def == me)) { Weigh(wars[k], 0f, Turn.God); Peace(k, Ending.God); n++; } break;
            case 10:
                if (x < 0 || x >= realms.Count || !realms[x].alive || x == me) break; int had = wars.Count(w => w.active), goal = ProvincesOf(x).FirstOrDefault(q => adj[q].Exists(a => provs[a.To].realm == me), realms[x].capital);
                Declare(me, x, 2, goal); n = wars.Count(w => w.active) > had ? 1 : 0; break;
            case 11: cool = By(0.15f, 0.25f, 0.4f); foreach (var v in provs) v.weather = Max(v.weather - cool, 0.25f); n = live.Count; Event(E_VOLCANO, 2, (int)(cool * 100f)); break;
            case 12: foreach (int t in l) { foreach (int i in Folk(t)) if (!P(i).IsPlayer && x < 12 && r.Chance(By(0.25f, 0.6f, 1f))) { P(i).faith = (byte)x; n++; } setts[t].faith = Math.Min(x, 11); } break;
            case 13: foreach (int t in l) foreach (int i in Folk(t)) if (P(i).Body > 14f) { P(i).wealth += By(200f, 1000f, 5000f); n++; } break;
            case 14: foreach (int t in l) foreach (int i in Folk(t)) { ref var y = ref P(i); if (y.Female && y.preg == 0 && y.spouse != NONE && y.Body > 17f && y.Body < 44f && !y.Has(PLAYER | VOW) && (y.cond & BARREN) == 0 && r.Chance(By(0.25f, 0.5f, 0.9f))) { Conceive(i, y.spouse); n++; } } break;
            case 15:
                if (covens.Count >= 12 || covens.Exists(c => LandOf(c) == home)) break;
                FoundCult(s, Math.Clamp(x, 0, 3), NONE).power = By(10f, 45f, 85f); foreach (int i in Folk(s)) if (OpenTo(i) && r.Chance(By(0.02f, 0.06f, 0.15f))) { P(i).Set(CULTIST); n++; }
                break;
            case 16: foreach (var c in covens.Where(c => l.Contains(c.s)).ToArray()) { HuntCult(c); n++; } foreach (int t in l) if (setts[t].menace != 0) { setts[t].menace = 0; n++; } break;
        }
        if (kind != 11) Event(E_ACT, 2, kind, s, scope, x);
        Reindex(); return n;
    }
    /// <summary>Call somebody back from the grave, as they were, a little paler. False if they were never gone.</summary>
    public static bool Wake(int i)
    {
        ref var x = ref P(i); if (x.Alive) return false;
        x.Set(ALIVE); x.Clear(LEVY | JAILED | WANTED); x.death = short.MaxValue; x.cause = 0; x.ill = 0; x.illm = 0; x.army = 0; x.preg = 0; x.title = 0; x.tid = NOTID; x.spouse = NONE; x.health = 60; x.mood = 40; unchecked { x.cond &= (byte)~(LEPER | CONSUMPTIVE); }
        if (x.Body > 60f) x.birth = (short)(month - (int)((18f + 32f / AGEING[x.folk]) * 12f));
        if (!live.Contains(i)) live.Add(i);
        ChooseWork(i); Reindex(); Event(E_ACT, 2, 20, i, 0); return true;
    }
}
