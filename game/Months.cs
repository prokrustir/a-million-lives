namespace Lives.Play;

using static Lives.Engine.Defs;
using static Lives.Play.Words;
using Lives.Engine;

// What happens to the player every month: income, health, moods, children, news.
public static partial class Game
{
    public static string KinWord(int i)
    {
        var p = Me(); var q = P(i); bool f = q.Has(FEMALE);
        if (i == p.mother) return "mother";
        if (i == p.father) return "father";
        if (i == p.spouse || G.exSpouse == i) return f ? "wife" : "husband";
        if (q.mother == G.id || q.father == G.id) return f ? "daughter" : "son";
        if ((q.mother != NONE && q.mother == p.mother) || (q.father != NONE && q.father == p.father)) return f ? "sister" : "brother";
        G.rel.TryGetValue(i, out var r);
        if (p.lover == i) return "beloved";
        if (r != null && r.tag != "") return r.tag;
        if (r != null && r.v > 45) return "friend";
        if (r != null && r.v < -40) return "enemy";
        foreach (int g in Children(G.id)) { if (q.mother == g || q.father == g) return f ? "granddaughter" : "grandson"; }
        return "acquaintance";
    }

    public static Income IncomeOf()
    {
        var p = Me(); var v = ProvOf(p); var b = BodyAge(p);
        if (b < 9 || p.Has(JAILED)) return new Income { work = 0, land = 0, rent = 0, biz = 0 };
        var eff = (0.55 + p.skill * 0.006 + p.Attr(DIL) * 0.003) * (0.5 + Math.Min(60, p.health) / 120.0);
        if (b < 14) eff *= 0.25;
        if (p.ill != 0) eff *= 0.2;
        if ((p.cond & (MAIMED | BLIND)) != 0) eff *= 0.7;
        eff *= G.routine == "work" ? 1.3 : G.routine is "study" or "pray" or "rest" or "revel" or "scheme" ? 0.7 : 1;
        if (p.Has(LEVY) && p.occ is not (SOLDIER or KNIGHT)) eff = 0.35;
        var cls = (new[] { 0.3, 0.72, 1, 1, 1, 1, 1, 1 })[p.cls]; var o = b < 14 && p.occ == CHILD ? LABOURER : p.occ; double rent = 0;
        var share = (new[] { 0.6, 1, 1.5 })[G.tax];
        if (p.title == 1) rent = S(p.tid).pop * 1.1 * share;
        else if (p.title == 2) rent = V(p.tid).pop * 0.32 * share; else if (p.title == 3) rent = R(p.tid).pop * 0.09;
        double biz = 0;
        biz += G.thralls.Count(i => Alive(i)) * v.wage * 0.3;
        if (Sim.heads[p.faith] == G.id && p.title == 0) rent = Followers(p.faith) * 0.012;
        foreach (var a in G.assets) { var q = V(S(a.s).prov); biz += a.price * (ASSETS[a.k].yield / 12.0) * Limit(q.wage / 26.0, 0.4, 1.8) * a.run; }
        return new Income { work = (p.title != 0 && rent != 0 ? 0 : v.inc[o]) * eff * cls * RPAY[p.title != 0 ? 0 : CareerRank()], land = p.land * 0.0035 * Math.Min(1.2, v.weather), rent = rent, biz = biz };
    }

    public static double CostOf()
    {
        var p = Me(); var v = ProvOf(p); var b = BodyAge(p);
        if (b < 14 && new[] { p.mother, p.father }.Any(Alive)) return 0;
        var minors = Children(G.id).Where(i => Alive(i) && BodyAge(P(i)) < 14).Count(); bool wife = p.spouse != NONE && !p.Has(FEMALE);
        if (p.Has(FEMALE) && p.spouse != NONE && Alive(p.spouse)) return v.foodcost * 0.3 * LIVING[G.living].Cost;
        var rank = p.title == 3 ? 14 : p.title == 2 ? 7 : p.cls >= GENTRY ? 4 : p.cls == PATRICIAN ? 2.4 : p.cls == THRALL ? 0.1 : 1;
        // monks eat at the common table, and servants and soldiers partly at their master's
        var table = p.cls == THRALL ? 0.25 : p.occ == MONK ? 0.4 : p.occ is SERVANT or SOLDIER or SQUIRE ? 0.65 : 1;
        var plain = v.foodcost * 0.74 * table * (1 + (wife ? 0.5 : 0) + Math.Min(5, minors) * 0.18) * LIVING[G.living].Cost * rank;
        return plain * (1 + G.items["home"] * 0.05) + (G.items["horse"] != 0 ? v.foodcost * 0.35 * G.items["horse"] : 0);
    }

    /// <summary>What the player tells the world before a month passes, and how things stand.</summary>
    static Before BeforeMonth()
    {
        GiveOrders(); PushVotes(); PushHost(); G.sum = NONE; var p = Me(); return new(Children(G.id).ToHashSet(), p.title, p.tid, RealmOf(p));
    }
    /// <summary>What the month has brought the player.</summary>
    static void AfterMonth(Before was)
    {
        var (oldKids, wasTitle, wasTid, realm0) = was;
        G.hostLost += HostBack();
        var p = Me(); G.acts = 2;
        foreach (int j in G.kinAlive)
        {
            if (!Alive(j))
            {
                var q = P(j); var w = KinWord(j);
                if (q.death >= Month() - 1)
                {
                    bool heavy = w is "mother" or "father" or "wife" or "husband" or "son" or "daughter" or "beloved";
                    if (w == "enemy") { Say(T($"Your enemy {FullName(j)} {DiedOf(q.cause)}."), "good"); Mood(6); }
                    else { Say(T($"Your {w} {NameOf(j)} {DiedOf(q.cause)}, aged {AgeOf(q)}."), "bad"); Mood(heavy ? -22 : -9); Strain(heavy ? 14 : 5); }
                }
            }
        }
        if (p.spouse != NONE && !Alive(p.spouse)) { p.spouse = NONE; p.Set(WIDOWED); }
        foreach (int i in Children(G.id))
        {
            if (!oldKids.Contains(i) && Alive(i))
            {
                P(i).Set(PINNED);
                Say(T($"{(p.Has(FEMALE) ? T("You have borne") : (Alive(p.spouse) ? NameOf(P(i).mother) + T(" has borne you") : T("You have")))} a {(P(i).Has(FEMALE) ? "daughter" : "son")}, {NameOf(i)}."), "good");
                Mood(14); G.newborn = i; if (!p.Has(FEMALE) && P(i).mother != p.spouse) G.natural = i;
            }
        }
        foreach (int i in G.kinAlive)
        {
            if (Alive(i))
            {
                var q = P(i);
                if (q.sett != p.sett && G.seen.Get("s" + i, NONE) == p.sett && KinWord(i) is "son" or "daughter" or "brother" or "sister")
                {
                    Say(T($"Your {KinWord(i)} {NameOf(i)} has left for {SNAME[q.sett]}."));
                }
                G.seen["s" + i] = q.sett;
                if (q.spouse != NONE && G.seen["w" + i] == 0 && KinWord(i) is "son" or "daughter" or "brother" or "sister")
                {
                    if (G.seen["k" + i] != 0) Say(T($"Your {KinWord(i)} {NameOf(i)} has married {FullName(q.spouse)}."), "good");
                    G.seen["w" + i] = 1;
                }
                G.seen["k" + i] = 1;
            }
        }
        if (p.title > wasTitle) { Say(T($"You are now {Titled(G.id)}, holding {Holds(p)}."), "big"); Fame(15); }
        else if (p.title < wasTitle) Say(T($"You no longer hold {(wasTitle == 3 ? VNAME[R(wasTid).name] : wasTitle == 2 ? VNAME[wasTid] : SNAME[wasTid])}."), "bad");
        if (RealmOf(p) != realm0 && p.title < 3) Say(T($"{VNAME[S(p.sett).prov]} now answers to the {RealmName(RealmOf(p))}."), "bad");
        TakeSeat(); HiddenBirths(); News(); BodyMonth(p);
        if (G.dead != null) return;
        Livelihood(p); Routine(p); CareerMonth(p); BondageMonth(p); Social(p); Household(p);
        if (G.dead != null) return;
        WorksMonth(); HostMonth(); DarkMonth(p); if (G.dead != null) return;
        CouncilMonth(); SnapshotKin();
        if (Month() % 12 == 0)
        {
            var w = Round(Money() + p.land); bool first = G.wealthLog.Count == 0; var b = first ? 0 : G.wealthLog[^1].Worth;
            G.wealthLog.Add(new(YearOf(Month()), w));
            if (!first && BodyAge(p) >= 14)
            {
                Say(T($"{YearOf(Month()) - 1} is over. You are worth {Coin(w)}{(Math.Abs(w - b) < 5 ? T(", much as before") : T($", {Coin(Math.Abs(w - b))} {(w > b ? "more" : "less")} than a year ago"))}."), "news");
            }
        }
        G.pending ??= VoteScene() ?? FightNow(); if (G.pending == null) DrawEvent();
        CheckAmbition();
    }

    static void News()
    {
        var n = Sim.eventCount; var p = Me(); var rl = RealmOf(p); var pv = S(p.sett).prov;
        for (int k = Math.Max(G.lastEv, n - 8000); k < n; k++)
        {
            var e = Sim.events[k % 8192]; var t = EvText(e);
            if (string.IsNullOrEmpty(t)) continue;
            if (Concerns(e, rl, pv, p.sett)) Say(t, "news");
        }
        G.lastEv = n; WarNews();
    }
    /// <summary>Whether something in the wide world touches the player's realm, county or town.</summary>
    static bool Concerns(Ev e, int realm, int county, int town) => e.kind switch
    {
        E_WAR or E_PEACE or E_FALL or E_REVOLT => e.a == realm || e.b == realm,
        E_RULER => e.b == realm, E_SEAT => e.b == realm && e.a != G.id, E_CONVERT => e.a == realm,
        E_SIEGE or E_FAMINE => e.a == county,
        E_BEAST => S(e.a).prov == county, E_SLAIN or E_HERESY => S(e.c).prov == county,
        E_EPIDEMIC or E_WITCH or E_SACK => e.a == town,
        E_HEAD => e.b == Me().faith, E_REFORM => e.a == Me().faith,
        E_PLACE => V(S(e.a).prov).realm == realm && e.b != G.id, E_CULT => S(e.a).prov == county, E_VOLCANO or E_DOOM => true, _ => false,
    };

    static void BodyMonth(Soul p)
    {
        var b = BodyAge(p); var s = S(p.sett); var v = ProvOf(p); var con = p.Attr(CON);
        var wounded = (p.cond & (MAIMED | BLIND | LAME | LEPER | CONSUMPTIVE | MAD)) != 0 ? 6 : 0;
        var goal = 64 + (con - 50) * 0.45 - Math.Max(0, b - 45) * 0.75 - wounded - G.strain * 0.14 + (p.cls >= PATRICIAN ? 5 : 0) + LIVING[G.living].Mood * 2 + G.items["home"] * 2 + (G.routine == "rest" ? 9 : 0) - (v.ration < 0.95 && Larder() < 400 ? 14 : 0);
        p.health = Limit(p.health + (goal - p.health) * 0.12 + (Rnd() - 0.5) * 2, 1);
        if (p.ill == 0)
        {
            if (s.anyrisk)
            {
                for (int d = 1; d < 8; d++)
                {
                    var k = s.risk[d];
                    if (k > 0 && ((p.immune >> d) & 1) == 0 && Chance(k * (G.flags["shut"] != 0 ? 0.35 : 1)))
                    {
                        p.ill = d; p.illm = 1; Say(T($"You have fallen ill with {ILL[d]}."), "bad"); G.pending = SickEvent(d);
                        return;
                    }
                }
            }
            if (Sim.geo.biome[s.cell] == Geo.MARSH && Chance(0.02)) { p.ill = AGUE; p.illm = 3; Say(T("The marsh ague has you shaking."), "bad"); }
        }
        else
        {
            var risk = (new[] { 0, 0.44, 0.15, 0.03, 0.08, 0.15, 0.01, 0.36, 0.02, 0.10, 0.07 })[p.ill];
            var care = G.care; G.care = 0;
            if (Chance(risk * (1.45 - p.health / 110.0) * (1 - care))) { Die(p.ill); return; }
            if (p.ill < 8) p.immune |= (1 << p.ill);
            p.illm = Math.Max(0, p.illm - 1);
            if (p.illm == 0)
            {
                Say(T($"You recover from {ILL[p.ill]}."), "good");
                if (p.ill == 2 && Chance(0.5)) { p.cond |= SCARRED; Say(T("The pox has left its scars.")); }
                p.ill = 0;
            }
            Heal(-7);
            if (G.dead != null) return;
        }
        if ((p.cond & CONSUMPTIVE) != 0 && Chance(0.014)) { Die(C_CONSUMP); return; }
        if ((p.cond & LEPER) != 0 && Chance(0.006)) { Die(C_LEPER); return; }
        if (b > 25 && Chance(0.00012 * (s.kind >= 2 ? 2 : 1)))
        {
            p.cond |= CONSUMPTIVE;
            Say(T("A cough settles in your chest and does not leave. The healers call it consumption."), "bad");
        }
        var y = YearlyRisk(b) / 12.0 * (p.health < 25 ? 2.2 + (25 - p.health) * 0.3 : Math.Max(0.4, 2.2 - p.health * 0.022));
        if (Chance(y)) { Die(b > 60 ? C_AGE : b < 1 ? C_INFANT : Chance(0.2) ? C_ACCIDENT : C_ILL); return; }
        if (v.ration < 0.8 && Larder() < v.foodcost * 2 && Chance((0.8 - v.ration) * 0.05)) { Die(C_HUNGER); return; }
        if (p.title == 0 && v.occup != 255 && s.dev > 0.9 && Chance(0.02)) { Die(C_SACK); return; }
        if (p.Has(FEMALE))
        {
            if (G.preg != null)
            {
                G.preg.m++;
                if (G.preg.m == 4) Say(T("You feel the child quicken."), "good");
                if (G.preg.m > 9)
                {
                    var fa = G.preg.fa; bool wed = G.preg.wed; G.preg = null; p.lastb = Month();
                    if (Chance(0.03)) { Say(T("The child was stillborn."), "bad"); Mood(-25); }
                    else
                    {
                        var c = Sim.Birth(G.id, fa != NONE && fa < Sim.peopleCount ? fa : NONE, wed); P(c).Set(PINNED); G.newborn = c; if (fa != NONE && Natural(c) && Alive(p.spouse)) G.natural = c;
                        int me = G.id; if (fa != NONE) Tell(fa, () => T($"{NameOf(me)} has borne you a {(P(c).Has(FEMALE) ? "daughter" : "son")}."), "good", () => Mood(14));
                        Say(T($"After a long labour you bear a {(P(c).Has(FEMALE) ? "daughter" : "son")}, {NameOf(c)}."), "good");
                        Mood(14);
                    }
                    var g = P(G.id);
                    if (Chance(g.health < 40 ? 0.03 : 0.011)) { Die(C_BIRTH); return; }
                    Heal(-12);
                }
            }
            else if (b > 16 && b < 46 && (p.cond & BARREN) == 0 && Month() - p.lastb > 11 && !p.Has(VOW))
            {
                var f = p.spouse != NONE && P(p.spouse).sett == p.sett ? p.spouse : p.lover != NONE && !P(p.lover).Has(FEMALE) ? p.lover : NONE;
                var wish = G.flags["nochild"] != 0 ? 0.15 : 1;
                if (f != NONE && P(f).folk == p.folk && Chance((f == p.spouse ? 0.06 : 0.02) * wish * (b < 30 ? 1 : b < 38 ? 0.7 : 0.2)))
                {
                    G.preg = new Pregnancy { m = 1, fa = f, wed = f == p.spouse };
                    Say(f == p.spouse ? T("You are with child.") : T($"You are with child, and {NameOf(f)} is the father."), "good");
                }
            }
        }
    }

    static void Livelihood(Soul p)
    {
        var inc = IncomeOf(); var v = ProvOf(p); var tax = (inc.work + inc.land + inc.biz) * (p.title != 0 ? 0 : v.tax + 0.05);
        var cost = CostOf(); var net = inc.work + inc.land + inc.rent + inc.biz - tax - cost;
        inc.tax = tax; inc.cost = cost; inc.net = net; G.last = inc;
        if (net >= 0) Gain(net);
        else
        {
            if (Money() + net < 0)
            {
                Gain(-Money()); var b = BodyAge(p);
                if (b >= 14)
                {
                    G.broke++;
                    if (p.health > 24) Heal(-1.5);
                    Mood(-3);
                    if (G.broke == 3) Say(T("The larder is empty and nobody will give you credit."), "bad");
                }
            }
            else { Gain(net); G.broke = 0; }
        }
        foreach (var a in G.assets.ToList())
        {
            var k = ASSETS[a.k];
            if (k.risk != 0 && Chance(k.risk))
            {
                G.assets.Remove(a);
                Say(a.k == "ship" ? T("Your ship was lost at sea with all her cargo.") : T("A murrain has carried off your flock."), "bad");
                Mood(-10);
            }
        }
        foreach (var l in G.loans.ToList())
        {
            if (Month() >= l.due)
            {
                G.loans.Remove(l);
                if (l.owe)
                {
                    if (Money() >= l.sum) { Gain(-l.sum); Say(T($"You repay your debt of {Coin(l.sum)}.")); }
                    else
                    {
                        Say(T("You cannot repay your debt. The creditors seize what they can."), "bad"); Gain(-Money()); if (G.assets.Count > 0) G.assets.RemoveAt(G.assets.Count - 1); Fame(-12);
                        if (p.cls <= TOWN && p.cls > THRALL && Chance(0.25)) Enslave(l.to, T("The court gives you to your creditor, body and labour, until somebody pays what you owe."));
                        else if (p.cls <= TOWN && Chance(0.4)) { p.Set(JAILED); G.jail = 6; Say(T("You are thrown into the debtors’ gaol."), "bad"); }
                    }
                }
                else if (Alive(l.to) && Chance(0.86)) { Gain(l.sum); Say(T($"{FullName(l.to)} repays you {Coin(l.sum)}."), "good"); }
                else Say(T("A loan you made will never be repaid."), "bad");
            }
        }
        if (G.jail != 0) { G.jail--; if (G.jail <= 0) { p.Set(JAILED, false); Say(T("You walk free from gaol."), "good"); } else { Heal(-1.5); Mood(-3); } }
        if (p.title != 0 && G.tax == 2)
        {
            var q = p.title == 1 ? S(p.tid).prov : p.title == 2 ? p.tid : NONE;
            if (q != NONE) V(q).unrest += 0.004f;
            if (Chance(0.05)) Fame(-1);
        }
        else if (p.title != 0 && G.tax == 0 && Chance(0.1)) Fame(1);
    }

    static void Routine(Soul p)
    {
        var r = G.routine; var b = BodyAge(p);
        void Up(int k, double c) { if (Chance(c * (b < 20 ? 2 : b > 50 ? 0.4 : 1)) && Ability(k) < 96) Ability(k, 1); }
        var (ease, joy) = r switch
        {
            "work" => (2.2, -0.8), "study" => (0.3, 0), "arms" => (0.6, 0.1), "people" => (-1.6, 0.9), "pray" => (-2, 0.4),
            "family" => (-1.4, 0.9), "revel" => (-3.2, 1.6), "rest" => (-5, 0.6), "scheme" => (1.2, -0.2), _ => (-1.5, 0.1),
        };
        Strain(ease - LIVING[G.living].Mood * 0.4); Mood(joy + LIVING[G.living].Mood * 0.3 - (G.strain > 70 ? 1.5 : 0));
        p.mood = Limit(p.mood + (52 - p.mood) * 0.02);
        if (b > 9 && Chance(0.09 * (r == "work" ? 2 : 1) * (1.1 - p.skill / 100.0)) && p.occ != 0 && p.occ != RETIRED) Learn("skill", 1);
        if (r == "study")
        {
            if (Chance((0.34 + G.items["books"] * 0.12) * Ability(INT) / 50.0)) Learn("learn", 1);
            Up(INT, 0.03);
            if (p.learn > 14 && !p.Has(LITERATE)) { p.Set(LITERATE); Say(T("The letters on the page have begun to speak to you. You can read."), "good"); }
        }
        else if (r == "arms")
        {
            if (Chance(0.34)) Learn("arms", 1);
            Up(STR, 0.05); Up(CON, 0.03); Up(BRA, 0.03);
            if (Chance(0.01)) { Heal(-8); Say(T("You take a hard knock at practice.")); }
        }
        else if (r == "people")
        {
            Up(CHA, 0.04); var f = Known().Where(i => Alive(i) && P(i).sett == p.sett);
            if (f.Count() != 0) Bond(Pick(f), 3);
            if (Chance(0.12)) Fame(1);
            if (Chance(0.25)) Meet();
        }
        else if (r == "pray") { Up(PIE, 0.08); if (Chance(0.1)) Fame(1); }
        else if (r == "family")
        {
            Up(KIN, 0.03);
            foreach (int i in People(p.spouse, Children(G.id), p.mother, p.father))
            {
                if (Alive(i)) { Bond(i, 1.2); var q = P(i); if (BodyAge(q) < 16 && Chance(0.12)) { q.learn = Limit(q.learn + 1); q.health = Limit(q.health + 1); } }
            }
        }
        else if (r == "revel") { Gain(-Math.Min(Money() * 0.05, Scale() * 0.6)); if (Chance(0.06)) Fame(-2); if (Chance(0.2)) Meet(); if (Chance(0.03)) Heal(-5); }
        else if (r == "scheme")
        {
            if (Chance(0.16 * Ability(INT) / 50.0))
            {
                G.secrets++; var i = SomeoneHere(q => q.cls >= TOWN && Grown(q));
                Say(i != NONE ? T($"You learn something {FullName(i)} would pay to keep quiet.") : T("You learn a secret worth keeping."));
                if (i != NONE) Bond(i, 0, T("has a secret"));
            }
            if (Chance(0.04)) Fame(-2);
        }
        if (b < 14 && Chance(0.05)) Learn("learn", p.cls >= PATRICIAN ? 2 : p.cls == TOWN ? 1 : Chance(0.3) ? 1 : 0);
        if (b >= 50 && Chance(0.012)) Ability(Pick(STR, AGI), -1);
        if ((p.cond & MAIMED) != 0 && r == "arms" && Chance(0.2)) Learn("arms", -1);
    }

    static void Social(Soul p)
    {
        foreach (var (id, r) in G.rel.ToList())
        {
            if (!Alive(id)) { if (Month() - P(id).death > 24 && !Sim.Kin(id, G.id)) G.rel.Remove(id); continue; }
            var usual = Sim.Kin(id, G.id) ? 25 : P(id).spouse == G.id ? 20 : 0; r.v += (usual - r.v) * (P(id).sett == p.sett ? 0.004 : 0.012);
            if (P(id).sett != p.sett && Math.Abs(r.v) < 8 && usual == 0 && r.tag == "") G.rel.Remove(id);
        }
        if (Known().Count() < 6 && BodyAge(p) > 5 && Chance(0.4)) Meet();
        if (BodyAge(p) >= 12) { foreach (int i in People(p.mother, p.father, p.spouse, p.lover, Children(G.id), Siblings(G.id))) { if (Alive(i)) BondWith(i); } }
        if (p.spouse != NONE) { var r = BondWith(p.spouse); if (r.v < -20) Mood(-0.8); else if (r.v > 40) Mood(0.5); }
    }

    static void Household(Soul p)
    {
        if (G.newborn != NONE && G.pending == null)
        {
            var c = G.newborn; G.newborn = NONE;
            if (Alive(c))
            {
                G.pending = new SceneData { title = T("A child is born"), text = T($"Your {(P(c).Has(FEMALE) ? "daughter" : "son")} is healthy and loud. The midwife waits for a name."), name = c, opts = Options(
                    new Opt { t = T($"Call the child {NameOf(c)}") },
                    new Opt { t = T("Give a name of your own"), ask = T("Name of the child") }) };
            }
            return;
        }
        if (G.pending != null) return;
        if (G.natural != NONE) { int c = G.natural; G.natural = NONE; if (Alive(c)) { G.pending = NaturalChild(c); return; } }
        if (SeatEmpty() is { } seat) { G.pending = seat; return; }
        foreach (int c in Children(G.id))
        {
            if (Alive(c))
            {
                var q = P(c); var a = Floor(BodyAge(q));
                if (a == 14 && G.seen["j" + c] == 0 && (Month() - q.birth) % 12 < 2) { G.seen["j" + c] = 1; G.pending = ChildTrade(c); return; }
            }
        }
    }

    /// <summary>Who may be played next: children, or else grandchildren, or else nephews, nieces, brothers and sisters.</summary>
    static List<int> HeirsOf(int i)
    {
        var children = Children(i).Where(Alive).ToList(); if (children.Count > 0) return children;
        var grandchildren = Children(i).SelectMany(Children).Where(Alive).ToList(); if (grandchildren.Count > 0) return grandchildren;
        return Siblings(i).SelectMany(Children).Concat(Siblings(i)).Where(Alive).ToList();
    }

    /// <summary>A line of the chronicle, or nothing for what is not worth telling.</summary>
    public static string EvText(Ev e)
    {
        string n(int i) => i == NONE || i >= Sim.peopleCount ? T("an unnamed claimant") : Titled(i);
        string sv(int i) => SNAME[i]; string pv(int i) => VNAME[i]; string rn(int i) => "the " + RealmName(i);
        switch (e.kind)
        {
            case E_WAR:
            {
                return e.c == 3 ? T($"War: {rn(e.a)} marches against the rebels of {RealmShort(e.b)}.") : T($"War: {rn(e.a)} attacks {rn(e.b)} over {WARCAUSE[e.c]}{(e.d >= 0 && e.d < Sim.provs.Count ? T($", aiming for {pv(e.d)}") : "")}.");
            }
            case E_PEACE:
            {
                return T($"Peace between {rn(e.a)} and {rn(e.b)}{(e.c != 0 ? T($". {RealmShort(e.a)} gains {e.c} {(e.c > 1 ? "provinces" : "province")}") : T(", with nothing gained"))}. {Commas(e.d)} soldiers are dead.");
            }
            case E_BATTLE: return T($"{RealmShort(e.a)} beats {RealmShort(e.b)} in battle in {pv(e.c)}. {e.d} fall.");
            case E_SIEGE: return T($"{pv(e.a)} falls to the armies of {RealmShort(e.b)}.");
            case E_RULER: return T($"{n(e.a)} comes to power in {rn(e.b)}{(e.d != 0 ? "" : T(" after a disputed succession"))}.");
            case E_REVOLT: return T($"{pv(e.a < Sim.realms.Count ? R(e.a).name : 0)} rises against {rn(e.b)} and declares itself free.");
            case E_FALL: return T($"{Cap(rn(e.a))} is no more. {RealmShort(e.b)} has swallowed it.");
            case E_EPIDEMIC: return T($"{Cap(ILL[e.b])} rages in {sv(e.a)}: {e.c} are sick.");
            case E_FAMINE: return T($"Famine in {pv(e.a)}. There is food for {e.b} in every hundred.");
            case E_BEAST: return e.b == 4 ? T($"Dire wolves haunt {sv(e.a)}.") : T($"{sv(e.a)}: a {BEAST[e.b]}|beast") is var seen && Polish ? seen : $"A {BEAST[e.b]} {(e.b == 5 ? "haunts" : "has been seen near")} {sv(e.a)}.";
            case E_SLAIN: return T($"{n(e.a)} has rid {sv(e.c)} of its {BEAST[e.b]}.");
            case E_WED: return T($"{n(e.a)} weds {n(e.b)}.");
            case E_ALLY: return T($"{Cap(rn(e.a))} and {rn(e.b)} swear an alliance.");
            case E_HERESY: return T($"A new teaching, {FAITH[e.a][0]}, spreads from {sv(e.c)}, breaking with {FAITH[e.b][0]}.");
            case E_HEAD: return T($"{n(e.a)} is chosen to lead {FAITH[e.b][0]}.");
            case E_REFORM: return T($"{FAITH[e.a][0]}: {T(REFORMS[(Sim.Reform)e.b].News)}|reform") is var r && Polish ? r : $"{Cap(FAITH[e.a][0])}: {REFORMS[(Sim.Reform)e.b].News}";
            case E_CONVERT: return T($"{Cap(rn(e.a))} adopts {FAITH[e.b][0]}.");
            case E_WITCH: return T($"Witch trials in {sv(e.a)}: {e.b} put to death.");
            case E_SEAT: return T($"{n(e.a)} becomes {T(SEAT[e.c].Name)} of {RealmShort(e.b)}.");
            case E_BUILD: return T($"{sv(e.a)} raises {A(BUILD[System.Numerics.BitOperations.Log2((uint)e.b)])}.");
            case E_LORD: return T($"{n(e.a)} becomes lord of {pv(e.b)}.");
            case E_DEATH: return e.c >= 2 ? T($"{n(e.a)}{(e.c == 3 && e.d < Sim.realms.Count ? T($", ruler of {RealmShort(e.d)},") : "")} {DiedOf(e.b)}.") : "";
            case E_VOLCANO: return T("A far mountain has burst. Ash dims the sun, and the summers will be cold.");
            case E_MURDER: return T($"{n(e.a)} has been murdered by {n(e.b)}.");
            case E_SACK: return T($"{sv(e.a)} is sacked by the soldiers of {RealmShort(e.b)}.");
            case E_ENNOBLE: return e.a != NONE ? T($"{n(e.a)} is raised to the gentry.") : "";
            case E_UNION: return T($"The crowns of {RealmShort(e.a)} and {RealmShort(e.b)} are joined under {n(e.c)}.");
            case E_RAIN: return T($"The rain has not stopped since spring around {pv(e.a)}. The old people remember what that means.");
            case E_CAPITAL: return T($"The seat of {rn(e.a)} moves to {pv(e.b)}.");
            case E_PLACE: return e.d == 2 ? e.c > 2 ? T($"{sv(e.a)} is made a city.") : T($"{sv(e.a)} is given the rights of a town.") : e.d == 3 ? T($"A castle rises over {sv(e.a)}.") : e.d == 1 ? T($"A new castle, {sv(e.a)}, is built in {pv(S(e.a).prov)}.") : e.c >= 2 ? T($"A new town, {sv(e.a)}, is founded in {pv(S(e.a).prov)}.") : T($"A new village, {sv(e.a)}, is founded in {pv(S(e.a).prov)}.");
            case E_CULT: return e.c == 1 ? T($"A cult of {God(e.b)} is dug out of its cellar in {sv(e.a)}. {e.d} people burn.") : T($"{sv(e.a)}: the hour of {God(e.b)} has come. {T(COVEN[e.b].Hour)}");
            case E_DOOM: return T("Sailors speak of a pestilence greater than any before it. They speak of it from far off, and nobody lets them come closer.");
            case E_ACT:
                if (e.a == 20) return e.b == NONE ? "" : T($"{n(e.b)} has been seen walking about, who was buried."); if (!ACTS.TryGetValue(e.a, out var act) || act.News == "") return "";
                return T(act.News) + " " + (e.c == 3 ? T("It is the same in every land.") : e.c == 2 ? T($"All of {RealmShort(V(S(e.b).prov).realm)} speaks of it.") : e.c == 1 ? T($"It happened in {pv(S(e.b).prov)}.") : T($"It happened at {sv(e.b)}."));
            default: return "";
        }
    }
}
