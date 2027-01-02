namespace Lives.Engine;

using static Defs;
using static Util;

// Armies, battles, sieges and peace.
public static partial class Sim
{
    static void Disband(int r)
    {
        foreach (int i in armies[r]) { P(i).army = 0; P(i).Clear(LEVY); }
        armies[r].Clear(); realms[r].armymen = 0;
    }

    /// <summary>Call men to arms: professionals first, then a share of the able men of every village.</summary>
    public static void Muster(int r, float zeal)
    {
        var g = realms[r]; var army = armies[r]; int want = (int)(g.pop * 0.021f * zeal), have = army.Count; if (have >= want) return;
        var homes = Enumerable.Range(0, setts.Count).Where(s => { var q = provs[setts[s].prov]; return q.realm == r && q.occup == 255; }).ToList();
        int total = homes.Sum(s => resStart[s + 1] - resStart[s]); if (total == 0) return;
        float share = (want - have) / (total * 0.2f);
        foreach (int s in homes) for (int k = resStart[s]; k < resStart[s + 1]; k++)
        {
            int i = residents[k]; ref var x = ref P(i);
            if (!x.Alive || x.Female || x.army > 0 || x.Has(PLAYER | VOW | JAILED | LEVY) || x.title >= 2 || (x.cond & (MAIMED | BLIND | LAME)) != 0) continue;
            float body = x.Body; if (body < 16f || body > 50f) continue;
            float pr = x.occ switch { SOLDIER or KNIGHT => 0.75f, GUARD => 0.25f, SQUIRE => 0.4f, _ => share * (x.cls is THRALL or CLERGY ? 0f : 0.8f) };
            if (rng.Chance(pr)) { x.Set(LEVY); x.army = (byte)(r + 1); army.Add(i); }
        }
        g.armymen = army.Count; g.armyprov = g.capital;
    }
    public static float Power(int r)
    {
        float v = 0f;
        foreach (int i in armies[r]) { ref var x = ref P(i); v += 0.45f + x.arms * 0.012f + x.occ switch { KNIGHT => 1.6f, SOLDIER => 0.35f, MAGE => 2f, _ => 0f }; }
        v += Hired(r).Sum(b => b.worth);
        int u = LeaderOf(r)?.who ?? Captain(r); if (u != NONE) v *= 0.82f + Fitness(u, MARSHAL) * 0.0036f;
        return v * (realms[r].treasury < 0f ? 0.7f : 1f);
    }
    /// <summary>Some of an army dies, some are hurt, and the rest remember it.</summary>
    static int Lose(int r, float share, int cause)
    {
        int n = 0; var keep = new List<int>(armies[r].Count);
        foreach (int i in armies[r])
        {
            ref var x = ref P(i); if (!x.Alive) continue;
            if (!x.IsPlayer && rng.Chance(share * (x.cls >= GENTRY ? 0.6f : 1f))) { Kill(i, cause); n++; continue; }
            if (cause == C_BATTLE) Note(i, M_BATTLE, r);
            if (rng.Chance(share * 0.35f) && !x.IsPlayer) { x.ill = WOUND; x.illm = 2; if (rng.Chance(0.1f)) { x.cond |= MAIMED; Note(i, M_HURT, MAIMED); } }
            keep.Add(i);
        }
        armies[r] = keep; realms[r].armymen = keep.Count; foreach (var b in Hired(r)) n += b.Thin(share); return n;
    }
    /// <summary>A battle the player commanded: real soldiers fall on both sides and the war's balance moves.</summary>
    public static int Command(int win, int los, float shareWon, float shareLost)
    {
        var (n1, n2) = Clash(win, los, realms[los].armyprov, shareWon, shareLost);
        foreach (var x in wars)
        {
            if (!x.active) continue;
            if (x.att == win && x.def == los) { Weigh(x, x.score + 14f, Turn.Battle, realms[los].armyprov); x.lossa += n1; x.lossd += n2; x.battles++; }
            else if (x.def == win && x.att == los) { Weigh(x, x.score - 14f, Turn.Battle, realms[los].armyprov); x.lossa += n2; x.lossd += n1; x.battles++; }
        }
        return n1 + n2;
    }

    /// <summary>Causes: 0 conquest, 1 an old claim, 2 holy war, 3 rebellion, 4 to unite a people, 5 called by an ally.</summary>
    public static void Declare(int a, int d, int cause, int goal)
    {
        if (a == d || (realms[a].war >> d & 1) == 1 || !OpenWar(a, d, cause, goal)) return;
        Realm x = realms[a], y = realms[d];
        x.ally &= ~(1UL << d); y.ally &= ~(1UL << a); x.opin[d] = -80; y.opin[a] = -100;
        Muster(a, 1f); Muster(d, 1.25f); Event(E_WAR, 3, a, d, cause, goal);
        for (int o = 0; o < realms.Count; o++)
        {
            var z = realms[o]; if (o == a || o == d || !z.alive || (y.ally >> o & 1) == 0 || z.player || (x.war >> o & 1) == 1) continue;
            if (z.war == 0 && Meet(o, a) && rng.Chance(0.55f) && OpenWar(o, a, 5, NONE)) { Muster(o, 0.7f); Event(E_WAR, 1, o, a, 5, NONE); }
        }
    }
    static bool OpenWar(int a, int d, int cause, int goal)
    {
        int k = Array.FindIndex(wars, w => !w.active); if (k < 0) return false;
        wars[k] = new War { start = month, goal = goal, att = a, def = d, cause = cause, active = true };
        realms[a].war |= 1UL << d; realms[d].war |= 1UL << a; return true;
    }
    public static void Peace(int k, Ending why)
    {
        var x = wars[k]; int a = x.att, d = x.def; realms[a].war &= ~(1UL << d); realms[d].war &= ~(1UL << a);
        var (win, los) = x.score > 0f ? (a, d) : (d, a); Realm w = realms[win], l = realms[los]; float s = MathF.Abs(x.score), gold = 0f; int taken = 0; var lands = new List<int>(); var (atn, den) = (realms[a].name, realms[d].name);
        if (s > 25f)
        {
            int max = s > 85f ? 5 : s > 55f ? 3 : 1, last = ProvincesOf(los).Count();
            var c = ProvincesOf(los).Where(q => provs[q].occup == win).OrderBy(q => q != x.goal).ThenBy(q => l.capital == q).ToList();
            foreach (int q in c.Take(max)) { if (last - taken <= 1 && s < 90f) break; Transfer(q, win); lands.Add(q); taken++; }
            float t = gold = Max(l.treasury * 0.4f, 0f); l.treasury -= t; w.treasury += t; w.prestige += 8f; l.prestige -= 6f; l.stability -= 0.12f; l.legit -= 0.1f;
        }
        foreach (var v in provs) if (v.realm == los && v.occup == win || v.realm == win && v.occup == los) { v.occup = 255; v.siege = 0f; }
        int until = month + 60 + rng.Below(80); realms[a].truce[d] = realms[d].truce[a] = until; realms[a].opin[d] = -45; realms[d].opin[a] = -50;
        Close(x, why, s <= 25f ? 2 : win == d ? 1 : 0, (int)gold, lands, atn, den);
        Event(E_PEACE, 2, win, los, taken, x.lossa + x.lossd);
        if (realms[a].war == 0) Disband(a);
        if (realms[d].war == 0) Disband(d);
        if (!ProvincesOf(los).Any()) { Event(E_FALL, 3, los, win); Fall(los); } else FixCapital(los);
    }

    static void WarsMonth() { foreach (var h in hands) if (!Waits(h)) h.war = NONE; for (int k = 0; k < wars.Length; k++) if (wars[k].active) WarMonth(k); }
    static int Manner(Hand h) => Math.Clamp(h.how, 0, 3);
    static void WarMonth(int k)
    {
        var g = wars[k]; int a = g.att, d = g.def; if (!realms[a].alive || !realms[d].alive) { g.active = false; return; }
        var r = rng; int mon = Season; bool winter = mon >= 10 || mon <= 1; float pa = Power(a) + 1f, pd = Power(d) + 1f, ratio = pa / pd;
        // the stronger side presses into the other's land
        Hand? ha = LeaderOf(a), hd = LeaderOf(d); static float zeal(Hand? h) => h == null ? 1f : Manner(h) switch { 0 => 0.65f, 1 => 1f, 2 => 1.3f, _ => 1.15f }; float push = zeal(ha) / zeal(hd);
        var (atk, vic, pr) = ratio * push * r.Range(0.7f, 1.4f) > 0.85f ? (a, d, ratio) : (d, a, 1f / ratio);
        float forAtt = atk == a ? 1f : -1f;
        var front = ProvincesOf(vic).Where(z => provs[z].occup != atk && adj[z].Exists(t => provs[t.To].realm == atk || provs[t.To].occup == atk)).ToList();
        realms[a].exhaust += 0.011f; realms[d].exhaust += 0.009f;
        if (front.Count == 0) { Relieve(g, atk, vic, forAtt, pr); Stuck(k, atk, vic, forAtt); return; }
        Hand? hk = atk == a ? ha : hd, hv = atk == a ? hd : ha; int q = hk != null && front.Contains(hk.aim) ? hk.aim : atk == a && front.Contains(g.goal) ? g.goal : Best(front, z => provs[z].siege - provs[z].fort);
        realms[atk].armyprov = realms[vic].armyprov = q; var v = provs[q];

        if ((ha ?? hd) is { } first && armies[a].Count > 8 && armies[d].Count > 8)
        {
            // when a player leads on either side, the one who came to the world first gives the orders
            if (ha != null && hd != null && hands.IndexOf(hd) < hands.IndexOf(ha)) first = hd;
            float eager(Hand? h) => h == null ? 0f : Manner(h) switch { 0 => 0.05f, 1 => 0.15f, 2 => 0.55f, _ => 0.12f };
            if (ha?.war != k && hd?.war != k && first.war == NONE && r.Chance(MathF.Max(eager(ha), eager(hd)) * (winter ? 0.4f : 1f))) { first.war = k; first.place = q; }
        }
        else if (!winter && r.Chance(0.22f) && armies[a].Count > 20 && armies[d].Count > 20)
        {
            float home = 1.12f + v.fort * 0.08f, sa = (atk == a ? pa : pd) * r.Range(0.65f, 1.4f), sv = (atk == a ? pd : pa) * home * r.Range(0.65f, 1.4f);
            var (wn, ls) = sa > sv ? (atk, vic) : (vic, atk); float gap = Min(Max(sa, sv) / Min(sa, sv), 3f);
            var (l2, l1) = Clash(wn, ls, q, 0.075f / gap + 0.015f, 0.07f + 0.05f * gap);
            g.lossa += ls == a ? l1 : l2; g.lossd += ls == a ? l2 : l1; g.battles++; Weigh(g, g.score + (wn == a ? 1f : -1f) * (6f + 5f * gap), Turn.Battle, q); realms[ls].exhaust += 0.05f;
        }
        v.dev = Min(v.dev + 0.05f, 0.9f); v.siege += (0.10f + 0.09f * Min(pr, 3f)) * (winter ? 0.4f : 1f) * (hk == null ? 1f : Manner(hk) switch { 0 => 0.5f, 1 => 1.4f, 2 => 0.9f, _ => 0.4f }) * (hv == null ? 1f : Manner(hv) switch { 0 => 0.8f, 1 => 1f, 2 => 0.9f, _ => 1.1f });
        if (hk != null && Manner(hk) == 3) { realms[atk].treasury += v.pop * 0.35f; v.dev = Min(v.dev + 0.12f, 0.95f); }
        v.stock[GRAIN] *= 0.97f;
        if (r.Chance(0.10f))
        {
            int t = SomePlace(q); if (setts[t].kind < 2 || r.Chance(0.2f)) Sack(t, 0.035f);
            if (r.Chance(0.35f)) SeedIllness(t, r.Chance(0.6f) ? TYPHUS : FLUX);
        }
        if (v.siege > 0.55f + v.fort * 0.42f + setts[v.town].walls * 0.09f)
        {
            v.siege = 0f;
            if (v.realm == vic)
            {
                v.occup = atk; g.sieges++; Weigh(g, g.score + forAtt * (realms[vic].capital == q ? 24f : 11f), Turn.Siege, q); Event(E_SIEGE, 2, q, atk, vic);
                if (r.Chance(0.3f)) { Sack(v.town, 0.03f); Event(E_SACK, 2, v.town, atk); }
            }
        }
        // relief of occupied land
        Relieve(g, atk, vic, forAtt, pr);
        if (winter && r.Chance(0.25f)) { Lose(a, 0.012f, FLUX); Lose(d, 0.010f, FLUX); }
        Judge(k, q);
    }
    static void Relieve(War g, int atk, int vic, float forAtt, float pr)
    {
        foreach (var z in provs) if (z.realm == atk && z.occup == vic && rng.Chance(0.12f * Min(pr, 2f))) { z.occup = 255; Weigh(g, g.score + forAtt * 7f, Turn.Relief, z.id); }
    }
    static bool Holds(int who, int whose) => provs.Exists(z => z.realm == whose && z.occup == who);
    /// <summary>Can either of two realms march into the other, by land or by sea?</summary>
    static bool Meet(int a, int d) => ProvincesOf(a).Any(q => adj[q].Exists(t => provs[t.To].realm == d));
    /// <summary>The side that presses has nowhere to go. If it holds all it can reach and nobody has moved for half a year, it has won, and keeps at least one province. Only a war in which nobody holds anything fades.</summary>
    static void Stuck(int k, int atk, int vic, float forAtt)
    {
        var g = wars[k]; bool has = Holds(atk, vic), lost = Holds(vic, atk); int age = month - g.start, still = month - (g.diary.FindLast(m => m.why != Turn.Fading)?.month ?? g.start);
        if (has && !lost && g.score * forAtt > 0f)
        {
            if (!provs.Exists(z => z.realm == vic && z.occup == 255)) { Judge(k, realms[vic].capital); return; } // its whole land is taken, as when others took the rest
            if (still < 6) return;
            if (MathF.Abs(g.score) < 26f) Weigh(g, forAtt * 26f, Turn.Reached);
            Peace(k, Ending.Reached); return;
        }
        if (!has && !lost) Weigh(g, g.score * 0.97f, Turn.Fading);
        if (still >= 6 && (age > 20 || !has && !lost && !Meet(atk, vic))) Peace(k, Ending.NoFront); else Judge(k, realms[vic].capital);
    }
    /// <summary>Is it time for peace? If not, new men are called up twice a year.</summary>
    static void Judge(int k, int q)
    {
        var g = wars[k]; int a = g.att, d = g.def; var r = rng; float s = g.score, tired = realms[a].exhaust + realms[d].exhaust; int age = month - g.start; bool mine = realms[a].player || realms[d].player;
        int lost = s > 0f ? d : a; bool all = !provs.Exists(z => z.realm == lost && z.occup == 255);
        if (all) { Weigh(g, s < 0f ? -100f : 100f, Turn.AllTaken, q); Peace(k, Ending.AllTaken); }
        else if (!mine && (MathF.Abs(s) > 62f || age > 14 && tired > 0.55f && r.Chance(0.07f) || age > 60) || mine && (MathF.Abs(s) > 95f || age > 120)) Peace(k, WhyNow(MathF.Abs(s), age, mine));
        else if (age % 6 == 5) { Muster(a, 0.7f); Muster(d, 0.85f); }
    }
    static Ending WhyNow(float lead, int age, bool mine) => lead > (mine ? 95f : 62f) ? Ending.Decided : age > (mine ? 120 : 60) ? Ending.TooLong : Ending.Tired;
    static void Sack(int s, float share)
    {
        setts[s].dev = 1f;
        for (int k = resStart[s]; k < resStart[s + 1]; k++)
        {
            int i = residents[k]; ref var x = ref P(i); if (!x.Alive || x.sett != s || x.IsPlayer) continue;
            if (rng.Chance(share) && x.title == 0) Kill(i, C_SACK); else { x.wealth *= 0.75f; if (x.Age > 3) Note(i, M_SACK, s); }
        }
    }
}
