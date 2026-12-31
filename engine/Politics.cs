namespace Lives.Engine;

using static Defs;
using static Util;

// Lords, rulers and succession; rebellion and diplomacy; the yearly record. War is in War.cs, monsters and marvels in Wonders.cs.
public static partial class Sim
{
    static bool IsRealm(int province, int r) => provs[province].realm == r;
    static IEnumerable<int> ProvincesOf(int r) { for (int q = 0; q < provs.Count; q++) if (provs[q].realm == r) yield return q; }

    static void SetTitle(int i, int title, int id)
    {
        ref var x = ref P(i);
        if (title > x.title) Note(i, M_TITLE, title);
        if (title >= x.title) { x.title = (byte)title; x.tid = (ushort)id; }
        x.occ = (byte)(x.title == 3 ? RULER : LORD);
        x.Clear(VOW | WANTED | EXILE | JAILED); if (title >= 2) x.Set(PINNED);
        if (x.cls < GENTRY) x.cls = GENTRY;
        if (title >= 2) x.cls = NOBLE;
    }
    /// <summary>After losing or gaining land, work out the highest title somebody still holds.</summary>
    public static void RefreshTitle(int i)
    {
        if (i == NONE || !P(i).Alive) return;
        ref var x = ref P(i); x.title = 0; x.tid = NOTID;
        for (int k = 0; k < realms.Count; k++) if (realms[k].alive && realms[k].ruler == i) { x.title = 3; x.tid = (ushort)k; }
        if (x.title == 0) for (int k = 0; k < provs.Count; k++) if (provs[k].lord == i) { x.title = 2; x.tid = (ushort)k; break; }
        if (x.title == 0) for (int k = 0; k < setts.Count; k++) if (setts[k].lord == i) { x.title = 1; x.tid = (ushort)k; break; }
        if (x.title == 3) x.occ = RULER; else if (x.title > 0) x.occ = LORD;
        else if (x.occ is LORD or RULER) x.occ = (byte)(x.Female ? COURTIER : KNIGHT);
    }
    public static void GiveSett(int s, int i) { int o = setts[s].lord; setts[s].lord = i; RefreshTitle(o); if (i != NONE) SetTitle(i, 1, s); }
    /// <summary>A county comes with its chief town, and that is where its lord lives.</summary>
    public static void GiveProv(int q, int i)
    {
        var v = provs[q]; int o = v.lord; v.lord = i; var z = setts[v.town]; int k = z.lord; if (i != NONE || k == o) z.lord = i;
        if (o != i) RefreshTitle(o);
        if (k != i && k != o) RefreshTitle(k);
        if (i == NONE) return;
        SetTitle(i, 2, q); if (P(i).title == 2 && P(i).tid == q) TakeSeat(i, v.town);
    }
    /// <summary>Move somebody whose title would otherwise tie them to their land.</summary>
    static void MoveTitled(int i, int s) { ref var x = ref P(i); byte t = x.title; x.title = 0; MoveHouse(i, s); x.title = t; }
    public static void Crown(int r, int i)
    {
        var g = realms[r]; int o = g.ruler; g.ruler = i; if (o != i) RefreshTitle(o);
        if (i == NONE) return;
        SetTitle(i, 3, r); ref var x = ref P(i);
        int c = provs[g.capital].town; if (x.sett != c && !x.IsPlayer) MoveTitled(i, c);
        if (x.wealth < 20000f) x.wealth += 20000f;
        g.player = x.IsPlayer;
    }

    /// <summary>Somebody of standing to raise to a title: the best of the locals, or NONE if there is nobody.</summary>
    static int Candidate(int s, int minClass, int not)
    {
        int top = 0, best = NONE;
        for (int k = resStart[s]; k < resStart[s + 1]; k++)
        {
            int i = residents[k]; ref var x = ref P(i);
            if (!x.Alive || x.sett != s || i == not || x.title > 0 || x.Has(PLAYER | JAILED) || x.cls == THRALL) continue;
            float body = x.Body; if (body < 19f || body > 60f) continue;
            int sc = x.cls switch { NOBLE => 120, GENTRY => 90, PATRICIAN => 45, CLERGY => 5, TOWN or FREE => 15, _ => 0 }
                + x.attr[CHA] / 4 + x.attr[AMB] / 3 + x.arms / 4 + (x.Female ? -45 : 0) + (x.Has(VOW) ? -80 : 0) + (int)(rng.F() * 30f);
            if (x.cls >= minClass && sc > top) { top = sc; best = i; }
        }
        if (best == NONE) return NONE;
        ref var b = ref P(best);
        if (b.cls < GENTRY) { b.cls = GENTRY; Event(E_ENNOBLE, 0, best); }
        if (b.surname < 50000 && minClass > 0) b.surname = NobleSurname(b.culture);
        b.wealth = Max(b.wealth, 2500f); b.land = Max(b.land, 9000f);
        return best;
    }
    static int AnyCandidate(int s) { int i = Candidate(s, GENTRY, NONE); return i != NONE ? i : Candidate(s, 0, NONE); }

    static void InitialTitles()
    {
        Reindex();
        for (int r = 0; r < realms.Count; r++)
        {
            int i = AnyCandidate(provs[realms[r].capital].town); if (i == NONE) continue;
            Crown(r, i); ref var x = ref P(i); x.wealth = Max(x.wealth, 80000f); x.land = Max(x.land, 150000f);
            if (realms[r].gov == 3) x.Set(VOW);
        }
        for (int q = 0; q < provs.Count; q++)
        {
            var r = realms[provs[q].realm]; if (r.capital == q) { provs[q].lord = r.ruler; continue; }
            int i = AnyCandidate(provs[q].town); if (i == NONE) continue;
            GiveProv(q, i); ref var x = ref P(i); x.wealth = Max(x.wealth, 25000f); x.land = Max(x.land, 60000f);
        }
        for (int s = 0; s < setts.Count; s++)
        {
            var q = provs[setts[s].prov]; if (q.town == s) { setts[s].lord = q.lord; continue; }
            int i = AnyCandidate(s); if (i != NONE) GiveSett(s, i);
        }
    }

    static bool CanInherit(int i) => P(i).Alive && !P(i).Has(VOW | EXILE);
    /// <summary>Children in order of the law, each standing before their own line.</summary>
    static void Line(int i, int law, int depth, List<int> to)
    {
        if (depth > 3) return;
        IEnumerable<int> c = Children(i).OrderBy(k => P(k).birth);
        if (law is 0 or 2 or 3) c = c.OrderBy(k => P(k).Female); else if (law == 4) c = c.OrderBy(k => !P(k).Female);
        foreach (int k in c)
        {
            if (!Lawful(k)) continue;
            if (CanInherit(k)) to.Add(k);
            Line(k, law, depth + 1, to); if (to.Count > 12) return;
        }
    }
    /// <summary>Who inherits a title: the line of the dead, then brothers and sisters, then aunts and uncles, each with their line. Whoever was born out of wedlock is passed over everywhere, with all who come after them.</summary>
    public static int Heir(int i, int law)
    {
        var v = new List<int>(); Line(i, law, 0, v);
        if (law == 3) foreach (int k in Siblings(i).Where(Lawful).Concat(v).Where(k => CanInherit(k) && !P(k).Female).OrderBy(k => P(k).birth)) return k;
        foreach (int k in v) if (k != i) return k;
        var s = Siblings(i).Where(Lawful).OrderBy(k => P(k).Female).ThenBy(k => P(k).birth).ToList();
        foreach (int k in s) if (CanInherit(k)) return k;
        foreach (int k in s) { v.Clear(); Line(k, law, 1, v); if (v.Count > 0) return v[0]; }
        for (int t = 0; t < 2; t++)
        {
            int m = t == 0 ? P(i).father : P(i).mother; if (m == NONE) continue;
            foreach (int k in Siblings(m).Where(Lawful)) { if (CanInherit(k) && P(k).Body < 60f) return k; v.Clear(); Line(k, law, 2, v); if (v.Count > 0) return v[0]; }
        }
        return NONE;
    }

    /// <summary>Hand on everything held by lords and rulers who died this month.</summary>
    static void Succession()
    {
        if (vacant != NONE && !realms[vacant].alive) vacant = NONE;
        if (inherit.Count == 0) return;
        var list = inherit.ToArray(); inherit.Clear();
        foreach (int i in list)
        {
            for (int r = 0; r < realms.Count; r++) if (realms[r].alive && (realms[r].ruler == i || vacant == r && vacatedBy == i)) SucceedRuler(r, i);
            for (int q = 0; q < provs.Count; q++) if (provs[q].lord == i) SucceedProvince(q, i);
            for (int s = 0; s < setts.Count; s++) if (setts[s].lord == i) SucceedVillage(s, i);
        }
    }
    static void SucceedRuler(int r, int i)
    {
        if (VoteWaits(r, i)) return;
        var g = realms[r]; int h = g.gov is 2 or 3 ? NONE : Heir(i, g.law);
        if (g.law == 2 || h == NONE) { int v = Vote(r, i); if (v != NONE) h = v; else if (h == NONE) h = Candidate(provs[g.capital].town, 0, i); }
        bool smooth = h != NONE && (P(h).father == i || P(h).mother == i) && P(h).Body > 16f;
        if (h != NONE && P(h).title == 3 && P(h).tid != r && realms[P(h).tid].alive)
        {
            // the heir already wears a crown: a union
            int into = P(h).tid; Event(E_UNION, 3, into, r, h);
            foreach (var v in provs) if (v.realm == r) { v.realm = into; v.unrest += 0.15f; }
            Fall(r); return;
        }
        g.ruler = NONE; if (h != NONE) Crown(r, h);
        g.legit = smooth ? 0.85f : 0.5f; g.stability -= smooth ? 0.05f : 0.25f;
        for (int o = 0; o < MAXR; o++) g.opin[o] = (int)(g.opin[o] * 0.6f);
        Event(E_RULER, 2, h, r, i, smooth ? 1 : 0);
    }
    static void SucceedProvince(int q, int i)
    {
        var v = provs[q]; var g = realms[v.realm];
        if (g.capital == q && vacant == v.realm) { v.lord = NONE; return; }
        if (g.capital == q && g.ruler != NONE) { v.lord = g.ruler; return; }
        int h = Heir(i, g.law == 2 ? 0 : g.law); if (h != NONE && P(h).title >= 2 && !P(h).IsPlayer) h = NONE;
        if (h == NONE) h = Candidate(v.town, GENTRY, i);
        if (h == NONE) h = Candidate(v.town, 0, i);
        v.lord = NONE; if (h != NONE) { GiveProv(q, h); Event(E_LORD, 0, h, q, i); }
    }
    static void SucceedVillage(int s, int i)
    {
        var v = provs[setts[s].prov];
        if (v.town == s && v.lord != NONE && P(v.lord).Alive) { setts[s].lord = v.lord; return; }
        int h = Heir(i, 0); if (h != NONE && P(h).title >= 1 && !P(h).IsPlayer) h = NONE;
        if (h == NONE) h = AnyCandidate(s);
        setts[s].lord = NONE; if (h == NONE) return;
        GiveSett(s, h); if (!P(h).IsPlayer && P(h).title == 1 && P(h).sett != s) MoveTitled(h, s);
    }

    /// <summary>The end of a realm.</summary>
    static void Fall(int r)
    {
        var g = realms[r]; g.alive = false; int o = g.ruler; g.ruler = NONE; g.player = false; RefreshTitle(o); Disband(r);
        foreach (var x in realms) { x.war &= ~(1UL << r); x.ally &= ~(1UL << r); }
        g.war = 0;
        foreach (var k in wars) if (k.active && (k.att == r || k.def == r)) Close(k, Ending.Fell, 2, 0, new(), realms[k.att].name, realms[k.def].name);
        foreach (var v in provs) if (v.occup == r) v.occup = 255;
    }
    static void Transfer(int q, int to)
    {
        var v = provs[q]; v.realm = to; v.occup = 255; v.monthsheld = 0; v.unrest = v.core == to ? 0.05f : 0.4f; int l = v.lord;
        if (l == NONE || !(P(l).title == 3 || rng.Chance(0.35f) && !P(l).IsPlayer)) return;
        v.lord = NONE; RefreshTitle(l); int h = Candidate(v.town, 0, l); if (h != NONE) GiveProv(q, h);
        if (setts[v.town].lord == l) setts[v.town].lord = h;
    }
    static void FixCapital(int r)
    {
        var g = realms[r]; if (!g.alive || provs[g.capital].realm == r) return;
        int q = Best(ProvincesOf(r), k => provs[k].pop); if (q >= 0) { g.capital = q; Event(E_CAPITAL, 1, r, q); }
    }
    /// <summary>A new teaching begins with one preacher. Returns the faith's number, or NONE when the world has no room for another.</summary>
    public static int FoundFaith(int i)
    {
        int s = P(i).sett, par = P(i).faith, f = NONE;
        for (int k = 9; k < 12 && f == NONE; k++) if (setts.TrueForAll(z => z.faithn[k] == 0)) f = k;
        if (f == NONE) return NONE;
        faithParent[f] = par;
        for (int k = resStart[s]; k < resStart[s + 1]; k++) { ref var y = ref P(residents[k]); if (residents[k] != i && y.Alive && y.faith == par && rng.Chance(0.22f)) y.faith = (byte)f; }
        CREED[f] = FirstCreeds[f]; heads[f] = i; P(i).faith = (byte)f; Event(E_HERESY, 2, f, par, s); return f;
    }
    /// <summary>Once a year the smallest realms may bend the knee to a strong neighbour of their own people or faith.</summary>
    static void Fealty()
    {
        for (int r = 0; r < realms.Count; r++)
        {
            var x = realms[r]; if (!x.alive || x.player || x.war != 0 || x.provs > 2 || month - x.founded < 72) continue;
            int top = 0, to = 0;
            foreach (int q in ProvincesOf(r)) foreach (var (b, _, _) in adj[q])
            {
                int o = provs[b].realm; var y = realms[o];
                if (o != r && y.alive && y.provs >= 4 && y.provs < 26 && (y.culture == x.culture || y.faith == x.faith) && y.opin[r] > -40 && y.pop > top) { top = y.pop; to = o; }
            }
            if (top > 0 && rng.Chance(x.provs == 1 ? 0.07f : 0.03f)) foreach (int q in ProvincesOf(r).ToList()) { Transfer(q, to); provs[q].unrest = 0.12f; }
        }
    }
    /// <summary>A province breaks away, alone or with its neighbours. Returns the new realm, or NONE.</summary>
    public static int Revolt(int q, int leader)
    {
        int old = provs[q].realm; if (realms[old].provs < 3) return NONE;
        int k = realms.FindIndex(r => !r.alive && month - r.founded > 60);
        if (k < 0) { if (realms.Count >= MAXR) return NONE; k = realms.Count; realms.Add(new Realm()); }
        var v = provs[q]; var c = CULT[v.culture];
        realms[k] = new Realm
        {
            id = k,
            capital = q, name = q, culture = v.culture, faith = v.faith, gov = c.Gov, law = c.Gov == 1 ? 2 : c.Law, alive = true, tax = 0.08f, stability = 0.55f, legit = 0.5f,
            founded = month, serf = (int)(c.Serf * 100f), tol = (int)(CREED[v.faith].Tol * 100f), treasury = 20000f, color = rng.Next(), armyprov = q,
        };
        foreach (var o in realms) { o.opin[k] = 0; o.truce[k] = 0; }
        var join = new List<int> { q };
        foreach (var (b, _, sea) in adj[q])
        {
            var n = provs[b];
            if (!sea && n.realm == old && realms[old].capital != b && (n.unrest > 0.38f || n.culture == v.culture && realms[old].culture != v.culture) && join.Count < 5) join.Add(b);
        }
        foreach (int z in join) { var n = provs[z]; n.realm = n.core = k; n.unrest = 0.05f; n.occup = 255; }
        if (leader != NONE) Crown(k, leader);
        realms[old].stability -= 0.1f; realms[old].legit -= 0.05f;
        Event(E_REVOLT, 3, k, old, leader, join.Count); Declare(old, k, 3, q); FixCapital(old);
        return k;
    }

    static void Diplomacy()
    {
        int n = realms.Count; var touch = new ulong[MAXR]; var border = new List<(int From, int To, int Prov)>();
        for (int q = 0; q < adj.Length; q++)
        {
            int a = provs[q].realm;
            foreach (var (b, d, sea) in adj[q]) { int o = provs[b].realm; if (a != o && (!sea || d < 70f)) { touch[a] |= 1UL << o; border.Add((a, o, b)); } }
        }
        for (int r = 0; r < n; r++)
        {
            var x = realms[r]; if (!x.alive) continue;
            Purse(x); BandsMonth(r); if (x.player || x.ruler == NONE) continue;
            var u = P(x.ruler); var rg = rng;
            if (Season == 5)
            {
                x.tax += (x.treasury < 5000f ? 0.01f : x.treasury > x.pop * 9f ? -0.008f : 0f) + ((float)u.attr[AMB] - u.attr[KIN]) * 0.00006f;
                x.tax = Clamp(x.tax, 0.04f, 0.22f); foreach (var v in provs) if (v.realm == r) v.tax = x.tax;
            }
            for (int o = 0; o < n; o++)
            {
                var y = realms[o]; if (o == r || !y.alive) continue;
                float b = ((touch[r] >> o & 1) == 1 ? -8f : 0f) + (y.faith == x.faith ? 16f : -26f * CREED[x.faith].Zeal) + (y.culture == x.culture ? 6f : 0f) + ((x.ally >> o & 1) == 1 ? 30f : 0f) + 10f * Worth(o, CHANCELLOR);
                float nv = x.opin[o] + (b - x.opin[o]) * 0.012f + rg.Gauss() * 0.7f;
                x.opin[o] = rg.Round(Clamp(nv, -100f, 100f) + 128f) - 128;
            }
            if (x.war != 0 || x.exhaust > 0.3f) continue;
            float eager = 0.0045f * (0.35f + u.attr[AMB] / 60f) * (0.4f + u.attr[BRA] / 80f) * (u.Body < 17f ? 0.1f : 1f);
            if (x.treasury > 8000f && rg.Chance(eager)) SeekWar(r, border);
            else if (rg.Chance(0.006f))
            {
                int o = rg.Below(n); var y = realms[o];
                if (o != r && y.alive && !y.player && x.opin[o] > 10 && y.opin[r] > 6 && System.Numerics.BitOperations.PopCount(x.ally) < 3 && (x.war >> o & 1) == 0)
                { x.ally |= 1UL << o; y.ally |= 1UL << r; Event(E_ALLY, 1, r, o); }
            }
            else if (x.ally != 0 && rg.Chance(0.004f)) { int o = System.Numerics.BitOperations.TrailingZeroCount(x.ally); x.ally &= ~(1UL << o); realms[o].ally &= ~(1UL << r); }
        }
        Unrest();
    }
    static void Purse(Realm x)
    {
        float inc = x.income; x.income = 0f; inc *= 1f + 0.12f * Worth(x.id, TREASURER); float army = x.armymen * 28f;
        float court = (500f + x.provs * 300f) * target / 1e6f + x.pop * 0.11f + Max(x.treasury, 0f) * 0.03f;
        x.upkeep = army + court; x.treasury += inc - x.upkeep; if (x.treasury < 0f) { x.stability -= 0.006f; x.treasury *= 0.97f; }
        x.exhaust = Max(x.exhaust - (x.war == 0 ? 0.02f : 0f), 0f);
        x.stability = Clamp(x.stability + (0.62f + 0.06f * Worth(x.id, JUDGE) + x.legit * 0.15f - (x.tax - 0.1f) * 1.4f - x.stability) * 0.02f, 0f, 1f);
        x.legit = Min(x.legit + 0.002f + 0.0015f * Worth(x.id, CHAPLAIN), 1f); x.prestige *= 0.997f; x.moved = (int)Min(inc, 255f); x.manpower = (int)(x.pop * 0.021f);
    }
    /// <summary>Pick the most tempting neighbour, if any is tempting enough, and a reason to attack.</summary>
    static void SeekWar(int r, List<(int From, int To, int Prov)> border)
    {
        var x = realms[r]; float top = 18f; int foe = NONE, goal = NONE; float zeal = CREED[x.faith].Zeal;
        foreach (var (from, o, q) in border)
        {
            var y = realms[o]; if (from != r || !y.alive || month < x.truce[o] || (x.ally >> o & 1) == 1) continue;
            var v = provs[q]; float pw = Min((float)x.pop / Math.Max(y.pop, 1), 3f);
            float s = -(float)x.opin[o] * 0.4f + pw * 16f + (v.culture == x.culture ? 14f : 0f) + (v.core == r ? 25f : 0f) + (v.faith != x.faith ? 14f * zeal : 0f) + (y.war != 0 ? 8f : 0f) + rng.F() * 22f;
            if (s > top) { top = s; foe = o; goal = q; }
        }
        if (foe == NONE) return;
        var w = provs[goal]; Declare(r, foe, w.core == r ? 1 : w.faith != x.faith && zeal > 0.45f && rng.Chance(0.7f) ? 2 : w.culture == x.culture ? 4 : 0, goal);
    }
    static void Unrest()
    {
        for (int q = 0; q < provs.Count; q++)
        {
            var v = provs[q]; int r = v.realm; var x = realms[r]; if (v.monthsheld < 255) v.monthsheld++;
            if (v.monthsheld == 255 && v.core != r && rng.Chance(0.004f)) v.core = r;
            float t = (v.core != r ? 0.20f : 0f) + (v.culture != x.culture ? 0.10f : 0f) + (v.faith != x.faith ? 0.16f * (1.1f - x.tol / 100f) : 0f) + Max(x.tax - 0.09f, 0f) * 2f + (1f - v.ration) * 1f
                + Max(0.55f - x.stability, 0f) * 0.55f + v.dev * 0.12f + (x.ruler == NONE ? 0.3f : 0f) + Max(x.provs - 12f, 0f) * 0.007f - 0.04f * Worth(r, SPYMASTER);
            v.unrest += (t - v.unrest) * 0.05f; float u = v.unrest;
            if (!(u > 0.33f) || x.capital == q || v.occup != 255) continue;
            float alive = realms.Count(k => k.alive);
            if (!rng.Chance((u - 0.33f) * 0.055f * Clamp((38f - alive) / 12f, 0.06f, 1f))) continue;
            int l = v.lord; if (!(l != NONE && P(l).title == 2 && !P(l).IsPlayer && (P(l).attr[AMB] > 45 || rng.Chance(0.3f)))) l = Candidate(v.town, 0, l);
            if (l != NONE) Revolt(q, l);
        }
    }
    static void RealmFaiths()
    {
        foreach (var v in provs) { var n = new int[NFAITH]; foreach (int s in PlacesOf(v.id)) for (int f = 0; f < NFAITH; f++) n[f] += setts[s].faithn[f]; v.faith = Best(Enumerable.Range(0, NFAITH), f => n[f]); }
        for (int k = 0; k < realms.Count; k++)
        {
            var x = realms[k]; if (!x.alive || x.ruler == NONE || x.player) continue;
            var n = new int[NFAITH]; foreach (int q in ProvincesOf(k)) n[provs[q].faith] += provs[q].pop;
            int b = Best(Enumerable.Range(0, NFAITH), f => n[f]);
            if (b == x.faith || n[b] * 10L <= x.pop * 6L || !rng.Chance(0.12f)) continue;
            x.faith = b; x.tol = (int)(CREED[b].Tol * 100f); P(x.ruler).faith = (byte)b; Event(E_CONVERT, 2, k, b);
        }
    }

    static void PoliticsMonth()
    {
        Wonders(); WarsMonth(); Diplomacy(); Succession(); FaithsMonth(); CouncilMonth();
        foreach (var z in setts) { if (z.dev > 0f) z.dev = Max(z.dev - 0.03f, 0f); if (z.lord != NONE && !P(z.lord).Alive) z.lord = NONE; }
        for (int r = 0; r < realms.Count; r++)
        {
            var x = realms[r]; if (!x.alive) continue;
            FixCapital(r);
            if (vacant != r && (x.ruler == NONE || !P(x.ruler).Alive)) { x.ruler = NONE; int h = Candidate(provs[x.capital].town, 0, NONE); if (h != NONE) { Crown(r, h); Event(E_RULER, 2, h, r, NONE); } }
            if (armies[r].Count > 0) { armies[r].RemoveAll(i => !P(i).Alive || P(i).army != r + 1); x.armymen = armies[r].Count; }
        }
        // empty lordships find a new holder in time
        int s0 = rng.Below(setts.Count);
        for (int s = s0; s < Math.Min(s0 + 40, setts.Count); s++)
        {
            if (setts[s].lord != NONE || setts[s].pop <= 25) continue;
            var q = provs[setts[s].prov]; if (q.town == s) setts[s].lord = q.lord; else { int i = AnyCandidate(s); if (i != NONE) GiveSett(s, i); }
        }
        for (int q = 0; q < provs.Count; q++) if ((vacant == NONE || realms[vacant].capital != q) && (provs[q].lord == NONE || !P(provs[q].lord).Alive)) { provs[q].lord = NONE; int i = AnyCandidate(provs[q].town); if (i != NONE) GiveProv(q, i); }
    }

    static void YearEnd()
    {
        Fealty();
        for (int r = 0; r < realms.Count; r++) if (realms[r].alive && !ProvincesOf(r).Any()) { Event(E_FALL, 3, r, provs[realms[r].capital].realm); Fall(r); }
        RealmFaiths();
        var y = cur; cur = new Year();
        y.year = month / 12; y.pop = live.Count; y.realms = realms.Count(x => x.alive); y.wars = wars.Count(x => x.active); y.plague = setts.Count(x => x.inf[1] > 0);
        var ws = new List<float>(); int lit = 0, adults = 0, urban = 0;
        for (int k = 0; k < live.Count; k++)
        {
            ref var x = ref P(live[k]); y.faiths[x.faith]++; y.classes[x.cls]++; y.folks[x.folk]++; if (setts[x.sett].kind >= 2) urban++;
            if (x.Body < 16f) continue;
            adults++; if (x.Has(LITERATE)) lit++;
            if (k % 11 == 0 && (!x.Female || x.spouse == NONE)) ws.Add(x.wealth + x.land);
        }
        ws.Sort(); double c = 0, t = 0, m = Math.Max(ws.Count, 1);
        for (int i = 0; i < ws.Count; i++) { c += (i + 1.0) * ws[i]; t += ws[i]; }
        y.gini = (float)(2 * c / (m * Math.Max(t, 1)) - (m + 1) / m); y.wealth = (float)(t / m); y.urban = (float)urban / y.pop; y.lit = (float)lit / Math.Max(adults, 1);
        float grain = 0f, wage = 0f; foreach (var v in provs) { grain += v.price[GRAIN]; wage += v.wage; }
        y.grain = grain / provs.Count; y.wage = wage / provs.Count; y.temp = -cool; years.Add(y);
    }
}
