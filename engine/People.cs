namespace Lives.Engine;

using static Defs;
using static Util;

// Lives: illness, friendship, love, marriage, birth, crime, moving house and death, person by person, month by month.
public static partial class Sim
{
    /// <summary>Rebuild the lists that depend on where people live.</summary>
    public static void Reindex()
    {
        int ns = setts.Count;
        foreach (var z in setts) { z.pop = 0; Array.Clear(z.occn); Array.Clear(z.faithn); }
        for (int i = 0; i < ns; i++) { singleMen[i].Clear(); singleWomen[i].Clear(); }
        nobleMen.Clear();
        int kept = 0;
        for (int j = 0; j < live.Count; j++)
        {
            int i = live[j]; ref var x = ref P(i); if (!x.Alive) continue;
            live[kept++] = i;
            var st = setts[x.sett]; st.pop++; st.occn[x.occ]++; st.faithn[x.faith]++;
            if (x.spouse != NONE || x.Has(VOW | JAILED | PLAYER)) continue;
            float b = x.Body; if (b < 15.5f) continue;
            if (x.Female) { if (b < 46f) singleWomen[x.sett].Add(i); }
            else if (b < 66f && b >= 17f) { singleMen[x.sett].Add(i); if (x.cls >= GENTRY) nobleMen.Add(i); }
        }
        live.RemoveRange(kept, live.Count - kept);
        int t = 0; var pos = new int[ns];
        for (int i = 0; i < ns; i++) { resStart[i] = pos[i] = t; t += setts[i].pop; }
        resStart[ns] = t;
        if (residents.Length < t) residents = new int[t + t / 8 + 64];
        foreach (int i in live) residents[pos[P(i).sett]++] = i;

        foreach (var q in provs) q.pop = 0;
        foreach (var r in realms) { r.pop = 0; r.provs = 0; }
        foreach (var z in setts)
        {
            provs[z.prov].pop += z.pop; if (z.pop <= 20) continue;
            int b = z.faith; for (int f = 0; f < NFAITH; f++) if (z.faithn[f] > z.faithn[b]) b = f;
            z.faith = b;
        }
        foreach (var q in provs) { var r = realms[q.realm]; r.pop += q.pop; r.provs++; }
    }
    /// <summary>A random inhabitant, or NONE.</summary>
    public static int Neighbour(int s)
    {
        int a = resStart[s], b = resStart[s + 1]; if (a == b) return NONE;
        int i = residents[a + rng.Below(b - a)]; return P(i).Alive ? i : NONE;
    }

    static bool SameParent(int a, int b) => a != NONE && a == b;
    /// <summary>Parent and child, siblings, uncles, aunts and first cousins.</summary>
    public static bool Kin(int a, int b)
    {
        ref var x = ref P(a); ref var y = ref P(b);
        if (SameParent(x.mother, y.mother) || SameParent(x.father, y.father) || x.mother == b || x.father == b || y.mother == a || y.father == a) return true;
        return KinParents(x.mother, y.mother) || KinParents(x.mother, y.father) || KinParents(x.father, y.mother) || KinParents(x.father, y.father);
    }
    static bool KinParents(int m, int n)
    {
        if (m == NONE || n == NONE) return false;
        ref var x = ref P(m); ref var y = ref P(n);
        return SameParent(x.mother, y.mother) || SameParent(x.father, y.father) || x.mother == n || x.father == n || y.mother == m || y.father == m;
    }

    static readonly int[] temperament = { PIE, HON, KIN, AMB, INT };
    /// <summary>How well two people get on by nature, about -60 to 60.</summary>
    public static int Affinity(int a, int b)
    {
        ref var x = ref P(a); ref var y = ref P(b); int v = 6;
        foreach (int k in temperament) v += 5 - Math.Min(Math.Abs(x.attr[k] - y.attr[k]) / 5, 12);
        v += (y.attr[CHA] - 50) / 4 + (y.attr[KIN] - 50) / 5 - (y.attr[TEM] - 50) / 6 + y.rep / 6;
        v += x.faith == y.faith ? 3 : -(int)((1f - CREED[x.faith].Tol) * 24f);
        if (x.folk != y.folk) v -= 8; else if (x.culture != y.culture) v -= 3;
        uint opposite = y.traits >> 1 & 0x55555555 | y.traits << 1 & 0xAAAAAAAA;
        return v - Math.Abs(x.cls - y.cls) * 3 + System.Numerics.BitOperations.PopCount(x.traits & y.traits) * 5
            - System.Numerics.BitOperations.PopCount(x.traits & opposite) * 7;
    }

    /// <summary>Something a person will remember. The faintest old memory makes room when all six are taken.</summary>
    public static void Note(int i, int kind, int detail)
    {
        if (month < 1) return; // a world that is being made has nothing to remember yet
        ref var x = ref P(i);
        uint e = (uint)kind << 27 | ((uint)Math.Max(month, 0) & 8191) << 14 | (uint)detail & 16383;
        for (int k = 0; k < 6; k++) if (x.mem[k] == 0) { x.mem[k] = e; return; }
        int at = 0; for (int k = 1; k < 6; k++) if (MemoryWeight[x.mem[k] >> 27] < MemoryWeight[x.mem[at] >> 27]) at = k;
        if (MemoryWeight[kind] < MemoryWeight[x.mem[at] >> 27]) return;
        for (int k = at; k < 5; k++) x.mem[k] = x.mem[k + 1];
        x.mem[5] = e;
    }

    public static void Wed(int a, int b)
    {
        int h = a, f = b; if (P(a).Female) (h, f) = (b, a);
        ref var m = ref P(h); ref var w = ref P(f);
        m.spouse = f; w.spouse = h; m.Clear(WIDOWED); w.Clear(WIDOWED); cur.weds++;
        Note(h, M_WED, Math.Clamp(w.Age, 0, 999)); Note(f, M_WED, Math.Clamp(m.Age, 0, 999));
        for (int t = 0; t < 2; t++)
        {
            int i = t == 0 ? h : f; ref var x = ref P(i); x.AddMood(15);
            int l = x.lover; if (l == NONE || l == h || l == f) continue;
            x.lover = NONE; ref var y = ref P(l);
            if (y.lover != i) continue;
            y.lover = NONE; Note(l, M_HEART, 1); y.AddMood(-25);
            if (rng.Chance(0.3f)) y.rival = i == h ? f : h;
        }
        m.lover = NONE; w.lover = NONE;
        // the wife takes the household's standing, higher or lower; the dowry goes to the household
        int hc = m.cls, fc = w.cls;
        if (hc != CLERGY && fc != CLERGY && fc != hc) w.cls = (byte)(hc > fc || hc < FREE && fc > FREE ? hc : Math.Max(hc, fc >= GENTRY ? TOWN : hc));
        int dad = w.father; if (dad != NONE && P(dad).Alive) { float d = P(dad).wealth * 0.08f; P(dad).wealth -= d; m.wealth += d; }
        m.wealth += w.wealth; w.wealth = 0f;
        if (m.sett != w.sett) { if (w.title > m.title || w.IsPlayer && m.title == 0) MoveHouse(h, w.sett); else MoveHouse(f, m.sett); }
        if (m.cls >= NOBLE && w.cls >= NOBLE && m.title >= 2) Event(E_WED, 1, h, f);
    }

    /// <summary>Move a person and the household that depends on them.</summary>
    public static void MoveHouse(int i, int s)
    {
        ref var x = ref P(i); if (x.title is 1 or 2 && !x.IsPlayer && x.sett != s) return;
        int from = x.sett; if (from == s) return;
        x.sett = (ushort)s; cur.moves++; Note(i, M_MOVE, s);
        if (x.occ is FARMER or FISHER or MINER or HERDER && setts[s].kind >= 2) x.occ = LABOURER;
        if (x.spouse != NONE)
        {
            ref var y = ref P(x.spouse);
            if (y.sett == from && (y.title == 0 || y.title >= 3) && !y.IsPlayer) { y.sett = (ushort)s; cur.moves++; Note(x.spouse, M_MOVE, s); }
        }
        for (int c = x.child; c != NONE;)
        {
            ref var y = ref P(c);
            if (y.Alive && y.sett == from && y.Body < 15f && !y.IsPlayer) { y.sett = (ushort)s; if (y.Age > 3) Note(c, M_MOVE, s); }
            c = x.Female ? y.sibm : y.sibf;
        }
    }

    /// <summary>Who fathered the children that are still to be born, by their mother, and whether he was her husband: he may die or leave before the birth.</summary>
    static readonly Dictionary<int, (int Father, bool Wed)> unborn = new();
    public static void Conceive(int mo, int fa) { P(mo).preg = 1; unborn[mo] = (fa, fa != NONE && P(mo).spouse == fa); }
    static void RenumberUnborn(Func<int, int> to)
    {
        var all = unborn.Select(u => (Mother: to(u.Key), Father: to(u.Value.Father), u.Value.Wed)).Where(u => u.Mother != NONE).ToList();
        unborn.Clear(); foreach (var u in all) unborn[u.Mother] = (u.Father, u.Wed);
    }
    /// <summary>The father of the child a woman carries, and whether it is lawful. Whoever marries a woman with child takes it for his own, unless it is her late husband's.</summary>
    public static (int Father, bool Wed) FatherOfUnborn(int mo)
    {
        int now = P(mo).spouse; if (!unborn.Remove(mo, out var u)) return now != NONE ? (now, true) : (P(mo).lover, false);
        return u.Wed || now == NONE ? u : (now, true);
    }

    /// <summary>A child is born. `wed` says that its parents were married when it was conceived, even if he is dead by now.</summary>
    public static int Birth(int mo, int fa, bool wed = false)
    {
        var r = rng; ref var m = ref P(mo); bool wedlock = fa != NONE && (wed || m.spouse == fa);
        var x = Blank(); if (r.Chance(0.488f)) x.Set(FEMALE);
        ref var src = ref (fa != NONE && wedlock ? ref P(fa) : ref m);
        x.culture = r.Chance(0.5f) ? src.culture : m.culture; if (CULT[x.culture].Folk != m.folk) x.culture = m.culture;
        x.folk = CULT[x.culture].Folk;
        x.faith = r.Chance(0.7f) ? m.faith : src.faith; x.cls = src.cls == CLERGY ? (byte)TOWN : src.cls; x.surname = src.surname;
        if (!wedlock) { x.Set(BASTARD); if (x.cls >= GENTRY) x.cls = FREE; }
        x.sett = x.home = m.sett; x.birth = (short)month; x.name = (ushort)r.Next();
        Endow(ref x, mo, fa); x.health = U8(45f + m.health * 0.25f + r.F() * 22f);
        int i = Add(x); LinkChild(i, mo, fa);
        ref var mm = ref P(mo); mm.lastb = (short)month; mm.preg = 0; cur.births++;
        return i;
    }

    /// <summary>All children, living and dead, eldest first.</summary>
    public static List<int> Children(int i)
    {
        bool f = P(i).Female; var v = new List<int>();
        for (int c = P(i).child; c != NONE; c = f ? P(c).sibm : P(c).sibf) v.Add(c);
        v.Reverse(); return v;
    }
    static bool Lawful(int i) => !P(i).Has(BASTARD);
    static List<int> LivingChildren(int i) { var v = Children(i); v.RemoveAll(c => !P(c).Alive); return v; }
    public static List<int> Siblings(int i)
    {
        var v = new List<int>();
        for (int t = 0; t < 2; t++)
        {
            int m = t == 0 ? P(i).father : P(i).mother;
            if (m != NONE) foreach (int c in Children(m)) if (c != i && !v.Contains(c)) v.Add(c);
        }
        return v;
    }

    /// <summary>A death: grief, orphans, inheritance and, for the great, a succession.</summary>
    public static void Kill(int i, int cause)
    {
        ref var x = ref P(i); if (!x.Alive) return;
        unborn.Remove(i); x.Clear(ALIVE); x.death = (short)month; x.cause = (byte)cause; cur.deaths++; cur.cause[cause]++;
        int age = x.Age; if (age < 14) cur.kids++;
        int sp = x.spouse; bool widow = sp != NONE && P(sp).Alive; var hs = LivingChildren(i);
        if (widow) { ref var y = ref P(sp); y.spouse = NONE; y.Set(WIDOWED); y.AddMood(-30); Note(sp, M_WIDOW, cause); }
        for (int t = 0; t < 2; t++)
        {
            int m = t == 0 ? x.mother : x.father; if (m == NONE || !P(m).Alive) continue;
            P(m).AddMood(age < 2 ? -8 : -18); Note(m, M_CHILD, cause | Math.Clamp(age, 0, 99) << 6 | (x.Female ? 1 : 0) << 13);
        }
        for (int t = 0; t < 2; t++)
        {
            int o = t == 0 ? x.friend : x.lover; if (o == NONE || !P(o).Alive) continue;
            ref var y = ref P(o); y.AddMood(-12); Note(o, M_GRIEF, cause | (o == x.lover ? 1 : 0) << 6);
            if (y.friend == i) y.friend = NONE;
            if (y.lover == i) y.lover = NONE;
        }
        if (x.rival != NONE && P(x.rival).rival == i) P(x.rival).rival = NONE;
        foreach (int c in hs)
        {
            ref var y = ref P(c); y.AddMood(-15);
            if (y.Age > 3) Note(c, M_PARENT, cause | (x.Female ? 1 : 0) << 6);
            if (y.Body >= 14f) continue;
            int o = x.Female ? y.father : y.mother; if (o != NONE && P(o).Alive) continue;
            y.Set(ORPHAN); Adopt(c); if (y.Age > 2) Note(c, M_ORPHAN, y.sett);
        }
        Bequeath(i, widow ? sp : NONE, hs);
        if (x.title > 0) inherit.Add(i);
        if (x.army > 0) { x.army = 0; x.Clear(LEVY); }
        if (x.title >= 2) Event(E_DEATH, x.title == 3 ? 2 : 0, i, cause, x.title, x.tid);
    }

    /// <summary>A third to the widow, the rest to the lawful children; landed families keep the estate together, others divide it. Those born out of wedlock get nothing until they are made lawful.</summary>
    static void Bequeath(int i, int widow, List<int> hs)
    {
        ref var x = ref P(i); float money = x.wealth, land = x.land; x.wealth = 0f; x.land = 0f; hs = hs.Where(Lawful).ToList();
        if (!(money > 0f) && !(land > 0f)) return;
        if (widow != NONE)
        {
            float part = hs.Count == 0 ? 1f : 0.34f; P(widow).wealth += money * part; money *= 1f - part;
            if (hs.Count == 0) { P(widow).land += land; land = 0f; }
        }
        if (hs.Count > 0)
        {
            var boys = hs.Where(c => !P(c).Female && !P(c).Has(VOW)).ToList(); var all = boys.Count == 0 ? hs : boys;
            int first = all[0];
            if (x.cls >= GENTRY) P(first).land += land; else foreach (int c in all) P(c).land += land / all.Count;
            float main = x.cls >= GENTRY ? 0.6f : 0f; P(first).wealth += money * main;
            foreach (int c in hs) P(c).wealth += money * (1f - main) / hs.Count;
        }
        else if (widow == NONE)
        {
            foreach (int s in Siblings(i).Where(Lawful)) if (P(s).Alive) { P(s).wealth += money; P(s).land += land; return; }
            RealmOf(x.sett).treasury += money * 0.5f;
        }
    }
    /// <summary>An orphan goes to an adult sibling, aunt or uncle, or else to the parish.</summary>
    static void Adopt(int c)
    {
        var k = Siblings(c); int mo = P(c).mother, fa = P(c).father;
        if (mo != NONE) k.AddRange(Siblings(mo));
        if (fa != NONE) k.AddRange(Siblings(fa));
        foreach (int h in k) if (P(h).Alive && P(h).Body > 19f) { P(c).sett = P(h).sett; return; }
    }

    /// <summary>How fast each illness spreads, and what share of the sick it kills: plague, smallpox, measles, flux, typhus, influenza, greywither.</summary>
    static readonly float[] spread = { 0f, 2.7f, 4.4f, 8.5f, 1.55f, 1.7f, 2.6f, 1.7f };
    static readonly float[] deadly = { 0f, 0.46f, 0.15f, 0.03f, 0.07f, 0.15f, 0.007f, 0.38f };

    static bool TryKill(int i, int cause) { if (P(i).IsPlayer) return false; Kill(i, cause); return true; }

    /// <summary>One month for everyone. The player's own person is only counted here; their choices are made in the game.</summary>
    static void PeopleMonth()
    {
        int n = live.Count;
        foreach (var st in setts) { Array.Clear(st.work); Array.Clear(st.inf); }
        // empty farms after a plague mean earlier marriages and more bread;
        // a people that has grown rare has valleys of its own to fill, so more of its children are raised
        var rare = new float[5]; Array.Fill(rare, Clamp(MathF.Pow((float)target / Math.Max(n, 1), 0.3f), 1f, 1.15f));
        if (years.Count > 0) for (int k = 0; k < 5; k++)
        {
            Year a = years[0], b = years[^1];
            float s0 = (float)a.folks[k] / Math.Max(a.pop, 1), s1 = (float)Math.Max(b.folks[k], 1) / Math.Max(b.pop, 1);
            if (s0 > 0f) rare[k] = Clamp(MathF.Pow(s0 / s1, 0.6f), 0.85f, 1.9f) * rare[k];
        }
        for (int q = 0; q < n; q++)
        {
            int i = live[q]; ref var x = ref P(i); if (!x.Alive) continue;
            var st = setts[x.sett]; var pv = provs[st.prov]; float body = x.Body;
            if (x.IsPlayer) { if (x.ill is > 0 and <= 7) st.inf[x.ill]++; if (body >= 7f) st.work[x.occ] += Effort(in x); continue; }
            bool hungry = Hungry(in x, pv);
            int dead = HealthMonth(i, ref x, st, pv, body, hungry); if (dead > 0) { Kill(i, dead); continue; }
            if (body < 7f) continue;
            WorkMonth(ref x, st, pv, body);
            if (x.Female && !MotherMonth(i, ref x, pv, body, hungry, rare)) continue;
            if (body >= 14f) Social(i, body);
            if (!x.Alive) continue;
            if ((month - x.birth) % 12 == 0) Yearly(i, body);
        }
        for (int i = 0; i < setts.Count; i++) Contagion(i);
    }

    static bool Hungry(in Person x, Prov pv) => pv.ration < 0.98f
        && rng.F() > pv.ration + x.cls switch { NOBLE => 0.6f, GENTRY or PATRICIAN or CLERGY => 0.4f, TOWN => 0.12f, _ => 0.05f };

    /// <summary>Health, illness and ordinary mortality. Returns a cause of death, or 0.</summary>
    static int HealthMonth(int i, ref Person x, Sett st, Prov pv, float body, bool hungry)
    {
        var r = rng; float h = x.health; int dead = 0;
        float goal = 62f + (x.attr[CON] - 50f) * 0.45f - Max(body - 45f, 0f) * 0.75f - System.Numerics.BitOperations.PopCount(x.cond) * 6
            + (x.cls >= PATRICIAN ? 7f : x.cls == THRALL || x.occ == BEGGAR ? -9f : 0f) + Clamp(pv.wage / Max(pv.foodcost, 1f) / 2.5f - 1f, -0.8f, 1f) * 5f;
        if (hungry) h -= 5f + 9f * (1f - pv.ration); else h += (goal - h) * 0.14f;
        if (x.ill is > 0 and <= 7) st.inf[x.ill]++;
        // resistance to some illnesses wears off
        if ((x.immune & 0b1110010) != 0)
        {
            float q = r.F(); int lost = q < 0.035f ? FLU : q < 0.085f ? FLUX : q < 0.105f ? TYPHUS : q < 0.107f ? PLAGUE : 0;
            if (lost > 0) x.immune &= (byte)~(1 << lost);
        }
        if (x.ill > 0)
        {
            int d = x.ill;
            if (d <= 7)
            {
                float vuln = d == SMALLPOX && body < 6f ? 1.35f : d is MEASLES or FLUX ? (body < 5f ? 2.4f : 0.5f) : 1f;
                vuln *= body > 50f ? 1.35f : 1f;
                float care = (st.bld & B_HOSPITAL) != 0 ? 0.92f : 1f;
                if (r.Chance(Min(deadly[d] * vuln * care * (1.35f - h / 140f), 0.93f))) dead = d;
                else
                {
                    if ((x.immune >> d & 1) == 0 && d is (PLAGUE or SMALLPOX or TYPHUS or GREY)) Note(i, M_ILL, d);
                    x.immune |= (byte)(1 << d);
                    if (d == SMALLPOX && r.Chance(0.5f)) { x.cond |= SCARRED; if (r.Chance(0.04f)) x.cond |= BLIND; }
                }
                h -= 12f;
            }
            else if (r.Chance(d switch { AGUE => 0.02f, WOUND => 0.13f, _ => 0.06f })) dead = d;
            if (x.illm > 0) x.illm--;
            if (x.illm == 0) x.ill = 0;
        }
        else if (st.anyrisk)
        {
            for (int d = 1; d < 8; d++)
            {
                float k = st.risk[d]; if (!(k > 0f) || (x.immune >> d & 1) != 0) continue;
                if (r.Chance(d == GREY && x.Has(GIFTED) ? k * 2.5f : x.cls >= PATRICIAN ? k * 0.75f : k)) { x.ill = (byte)d; x.illm = 1; break; }
            }
        }
        if ((x.cond & CONSUMPTIVE) != 0 && r.Chance(0.018f)) dead = C_CONSUMP;
        if ((x.cond & LEPER) != 0 && r.Chance(0.008f)) dead = C_LEPER;
        float chance = mortality[Math.Min((int)body, 129)], frail = 2.45f - h * 0.022f;
        frail = h < 25f ? frail + (25f - h) * 0.32f : Max(frail, 0.45f);
        if (dead == 0 && r.F() < chance * frail)
            dead = hungry || h < 12f && pv.ration < 0.95f ? C_HUNGER : body < 1f ? C_INFANT : body > 62f ? C_AGE
                : r.Chance(0.17f) && body > 5f ? (x.occ is SAILOR or FISHER && r.Chance(0.6f) ? C_DROWN : C_ACCIDENT) : C_ILL;
        x.health = (byte)Clamp(h, 1f, 100f);
        return dead;
    }

    /// <summary>How much work a person gets done in a month, about 1 for a healthy and practised adult.</summary>
    static float Effort(in Person x) => x.ill > 0 || x.Has(LEVY | JAILED) ? 0f
        : (0.55f + x.skill * 0.006f + x.attr[DIL] * 0.003f) * (0.5f + Min(x.health, 60f) / 120f) * (x.preg > 6 ? 0.5f : 1f) * ((x.cond & (MAIMED | BLIND)) != 0 ? 0.6f : 1f);

    static void WorkMonth(ref Person x, Sett st, Prov pv, float body)
    {
        float eff = Effort(in x); st.work[x.occ] += eff;
        if (body < 14f || x.spouse != NONE && x.Female && x.occ == HOMEMAKER) return;
        float inc = pv.inc[x.occ] * eff * x.cls switch { THRALL => 0.25f, SERF => 0.72f, _ => 1f } + x.land * 0.0035f * Min(pv.weather, 1.2f);
        if (x.title == 0) inc += x.wealth * (x.cls == PATRICIAN ? 0.0025f : 0.0008f);
        bool head = !x.Female || x.spouse == NONE;
        float mouths = 0.4f;
        if (head) mouths = 1f + (x.spouse != NONE ? 0.5f : 0f) + (x.lastb > month - 120 || x.kids > 0 && body < 48f ? Math.Min(x.kids, (byte)5) * 0.18f : 0f);
        float keep = pv.foodcost * 0.74f * mouths * x.occ switch { MONK => 0.4f, SERVANT or SOLDIER or SQUIRE => 0.65f, _ => 1f };
        float tax = inc * (pv.tax + 0.05f);
        float style = Max(x.wealth - 400f, 0f) * 0.006f + Max(inc - tax - keep, 0f) * 0.72f;
        ref float purse = ref (head ? ref x.wealth : ref P(x.spouse).wealth);
        purse += inc - tax - keep - style;
        if (purse < 0f)
        {
            purse = 0f;
            if (rng.Chance(0.06f) && x.health > 22) x.health--;
            if (x.occ == LABOURER && rng.Chance(0.006f)) x.occ = BEGGAR;
        }
        realms[pv.realm].income += tax * 0.2f;
    }

    /// <summary>Pregnancy and birth. Returns false when the mother died.</summary>
    static bool MotherMonth(int i, ref Person x, Prov pv, float body, bool hungry, float[] rare)
    {
        var r = rng;
        if (x.preg > 0)
        {
            if (++x.preg <= 9) return true;
            var (fa, wed) = FatherOfUnborn(i);
            if (fa != NONE && (P(fa).folk != x.folk || P(fa).Female)) fa = NONE;
            float danger = 0.012f * (x.health < 40 ? 2f : 1f);
            if (r.Chance(0.035f)) { x.preg = 0; x.lastb = (short)month; Note(i, M_STILL, 0); }
            else
            {
                int c = Birth(i, fa, wed); bool mine = fa != NONE && P(fa).IsPlayer;
                if (r.Chance(0.012f) && !mine) Birth(i, fa, wed); // twins
                if (mine) P(c).Set(PINNED);
            }
            if (r.Chance(danger)) { Kill(i, C_BIRTH); return false; }
            if (r.Chance(0.012f)) { x.ill = FEVER; x.illm = 2; }
            return true;
        }
        if (!(body > 15.5f && body < 47f) || (x.cond & BARREN) != 0) return true;
        int sp = x.spouse, gap = month - x.lastb;
        bool ok = sp != NONE ? P(sp).sett == x.sett && P(sp).Body < 72f && !P(sp).Has(LEVY | JAILED)
            : x.lover != NONE && !P(x.lover).Female && !x.Has(VOW) && r.Chance(0.15f);
        if (!ok || gap <= 11) return true;
        float y = body < 19f ? 0.55f : body < 30f ? 1f : body < 36f ? 0.85f : body < 41f ? 0.55f : 0.18f;
        float room = Clamp(MathF.Pow(pv.land * 0.8f / Math.Max(pv.pop, 1), 0.62f), 0.82f, 1.75f);
        if (r.Chance(KidChance * room * y * FOLKFERT[x.folk] * rare[x.folk] * (0.35f + x.health / 100f) * (hungry ? 0.4f : 1f) * (gap < 22 ? 0.5f : 1f))) Conceive(i, sp != NONE ? sp : x.lover);
        return true;
    }

    /// <summary>The chance of catching each illness in a settlement next month, and how it travels on.</summary>
    static void Contagion(int i)
    {
        var r = rng; int mon = Season; var st = setts[i]; var pv = provs[st.prov]; float pop = Math.Max(st.pop, 1); st.anyrisk = false;
        if ((st.bld & B_CLEAN) != 0 && r.Chance(1f / 72f)) st.bld &= ~B_CLEAN;
        for (int d = 1; d < 8; d++)
        {
            float n = st.inf[d]; st.risk[d] = 0f;
            if (n == 0f) { if (d == PLAGUE) st.bld &= ~B_SHUT; continue; }
            // a far-sighted lord shuts the gates against the pestilence
            if (d == PLAGUE && n > 3f && st.lord != NONE && (st.bld & B_SHUT) == 0 && !P(st.lord).IsPlayer && P(st.lord).attr[INT] > 62 && r.Chance(0.14f))
            { st.bld |= B_SHUT; st.unrest = Min(st.unrest + 0.05f, 1f); }
            bool shut = d == PLAGUE && (st.bld & B_SHUT) != 0, warm = mon >= 4 && mon <= 9;
            float hard = 1f + (1f - pv.ration) * 2f + pv.dev;
            float season = d switch
            {
                PLAGUE => warm ? 1.25f : 0.6f, FLUX => hard * (warm ? 1.3f : 0.7f), TYPHUS => hard * (warm ? 0.65f : 1.15f), FLU => warm ? 0.6f : 1.3f, _ => 1f,
            };
            float dens = st.kind switch { 3 => 1.15f, 2 => 1.05f, _ => 0.92f } * ((st.bld & B_HOSPITAL) != 0 ? 0.93f : 1f) * ((st.bld & B_CLEAN) != 0 ? 0.9f : 1f) * (shut ? 0.6f : 1f);
            float force = spread[d] * (d == PLAGUE ? plagueForce * (month > plagueUntil ? 0.55f : 1f) : 1f) * season * dens * n / pop;
            st.risk[d] = (1f - MathF.Exp(-force)) * (d is FLUX or TYPHUS ? 0.6f : 1f); st.anyrisk = true;
            // carried along the roads and the sea lanes
            float go = (shut ? 0.35f : 1f) * Min(n * d switch { PLAGUE => 0.035f, FLU => 0.10f, SMALLPOX or MEASLES => 0.05f, GREY => 0.025f, _ => 0.012f } * (1f + st.kind * 0.4f), 4f);
            for (int t = r.Round(go); t > 0; t--)
            {
                int to;
                if (r.Chance(0.7f)) to = near[i][r.Below(6)];
                else
                {
                    var a = adj[st.prov]; if (a.Count == 0) continue;
                    var e = a[r.Below(a.Count)]; if (e.Sea && pv.port == 0) continue;
                    var q = provs[e.To]; to = r.Chance(0.6f) ? q.town : SomePlace(e.To);
                }
                SeedIllness(to, d);
            }
            if (d == PLAGUE && n > 40f && st.kind >= 2 && r.Chance(0.1f)) Event(E_EPIDEMIC, 1, i, d, (int)n);
        }
    }
    static void SeedIllness(int s, int d)
    {
        for (int t = 0; t < 4; t++)
        {
            int c = Neighbour(s); if (c == NONE) continue;
            ref var x = ref P(c); if (x.ill != 0 || (x.immune >> d & 1) != 0 || x.IsPlayer) continue;
            x.ill = (byte)d; x.illm = 1; setts[s].inf[d]++; return;
        }
    }
}
