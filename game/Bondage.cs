namespace Lives.Play;

using static Lives.Engine.Defs;
using Lives.Engine;

// To belong to somebody, to stop belonging to them, and to own others.
public static partial class Game
{
    public static double ThrallPrice() => Scale() * 18;
    static bool CouldOwn(Soul q) => q.cls >= TOWN && BodyAge(q) > 22 && !q.Has(JAILED) && q.i != G.id;
    static int FindOwner()
    {
        int s = Me().sett, best = NONE; double most = -1;
        for (int k = 0; k < 90; k++) { int i = Sim.Neighbour(s); if (i == NONE || !Alive(i) || !CouldOwn(P(i))) continue; var q = P(i); double v = q.cls * 1000 + Math.Min(900, q.wealth / 100) + Rnd() * 1500; if (v > most) { most = v; best = i; } }
        return best != NONE ? best : Alive(S(s).lord) ? S(s).lord : Alive(ProvOf(Me()).lord) ? ProvOf(Me()).lord : NONE;
    }
    /// <summary>Who owns the player, or NONE for the free and the serfs. Somebody of standing in the town, once chosen, stays.</summary>
    public static int Owner()
    {
        if (Me().cls != THRALL) return G.owner = NONE;
        if (Alive(G.owner)) return G.owner;
        G.owner = FindOwner(); if (G.owner != NONE) BondWith(G.owner); return G.owner;
    }
    static void NewOwner() { int old = G.owner; for (int k = 0; k < 6; k++) { G.owner = FindOwner(); if (G.owner != old) break; } if (G.owner != NONE) BondWith(G.owner); }
    /// <summary>Freedom, however it came.</summary>
    static void Unbind() { Me().cls = FREE; G.owner = NONE; if (Me().occ == THRALLW) Job(LABOURER); }
    static void Enslave(int owner, string how)
    {
        var p = Me(); p.cls = THRALL; Job(THRALLW); G.flags["bornunfree"] = 1; G.owner = Alive(owner) ? owner : NONE; Owner();
        Say(how, "bad"); if (G.owner != NONE) Say(T($"You are the property of {FullName(G.owner)}."), "bad"); Mood(-30); Strain(20); Fame(-10); Deed(T("was made a thrall"));
    }

    static void BondageMonth(Soul p)
    {
        G.thralls.RemoveAll(i => !Alive(i) || P(i).cls != THRALL);
        if (p.cls != THRALL || G.dead != null) return;
        int old = G.owner, now = Owner(); if (now == NONE) return;
        if (old != NONE && old != now) Say(T($"{NameOf(old)} is dead. You are counted with the cattle and the chests, and pass to {FullName(now)}."), "bad");
        double v = BondWith(now).v; if (v < -25 && Chance(0.12)) { Heal(-7); Mood(-4); if (G.dead == null) Say(T($"{NameOf(now)} has you beaten over a trifle."), "bad"); }
        else if (v > 45 && Chance(0.05)) { Gain(Scale() * 0.5); Say(T($"{NameOf(now)} lets you keep what you earned at the fair."), "good"); }
    }
    static double AskOdds() { int o = Owner(); return o == NONE ? 0.05 : Odds(BondWith(o).v * 0.6 + P(o).Attr(KIN) * 0.3 + Me().rep * 0.15, 62); }
    static double RisingOdds() { int s = Me().sett, bound = 0, all = 0; foreach (int i in Enumerable.Range(0, 60).Select(_ => Sim.Neighbour(s))) if (i != NONE) { all++; if (P(i).cls < FREE) bound++; } return Odds((Ability(CHA) + Ability(BRA)) / 2.0 + 24.0 * bound / Math.Max(1, all) + S(s).unrest * 20, 66); }

    static void RegisterBondage()
    {
        Action("serveowner", "Bondage", "Make yourself needed", "Learn what your owner forgets, and have it ready.",
            p => Fit(p) && p.cls == THRALL && Alive(Owner()),
            _ =>
            {
                int o = Owner();
                if (Try((Ability(DIL) + Ability(CHA)) / 2.0, 42)) { Bond(o, Between(6, 12)); return T($"{NameOf(o)} begins to say “we” about the house, and means you as well."); }
                Bond(o, -3); return T("The broth is cold, the boots are wet, and both are your fault.");
            },
            odds: _ => Odds((Ability(DIL) + Ability(CHA)) / 2.0, 42));
        Action("askfreedom", "Bondage", "Ask for your freedom", "Some owners give it, to those they have come to care for.",
            p => Fit(p) && p.cls == THRALL && Alive(Owner()) && Month() - G.seen.Get("askfreedom", -99) > 10,
            _ =>
            {
                int o = Owner(); G.seen["askfreedom"] = Month();
                if (!Chance(AskOdds())) { Bond(o, -6); return T($"{NameOf(o)} laughs, not unkindly, and asks who would then see to the horses."); }
                Unbind(); Bond(o, 15); Mood(35); Fame(4); Deed(T("was given freedom")); return T($"{NameOf(o)} says it in front of the whole household. You are free, and do not know where to put your hands.");
            },
            odds: _ => AskOdds());
        Action("rising", "Bondage", "Raise the unfree", "Everyone who belongs to somebody, on one night. There will be no second try.",
            p => Fit(p) && p.cls < FREE && Ability(BRA) > 45,
            _ =>
            {
                int s = Me().sett, lord = S(s).lord;
                if (Chance(RisingOdds()))
                {
                    var l = PeopleWhere(q => q.cls < FREE && q.sett == s); foreach (int i in l) if (i != G.id) { P(i).cls = FREE; if (G.rel.ContainsKey(i)) Bond(i, 30); }
                    Unbind(); if (Alive(lord)) Bond(lord, -90); S(s).unrest = 0.6f; Fame(25); Mood(40); Deed(T($"led the rising at {SNAME[s]}"));
                    return T($"By morning {Commas(l.Count)} people in {SNAME[s]} belong to nobody. They stand in the road and look at it, both ways.");
                }
                if (Chance(0.35)) { Die(C_EXEC); return T("Somebody has told. They are waiting for you with ropes."); }
                Me().Set(JAILED); G.jail = 10; Heal(-20); Fame(6); return G.dead != null ? "" : T("It is over before the moon is up. You are kept alive, so that others can look at you.");
            },
            odds: _ => RisingOdds());
        Action("buythrall", "Livelihood", "Buy a thrall", "Somebody who will work for you and has no choice. You will know their name.",
            p => Fit(p) && p.cls >= FREE && InTown() && Money() > ThrallPrice() && G.thralls.Count < 12,
            _ =>
            {
                int i = SomeoneHere(q => q.cls == THRALL && BodyAge(q) is > 12 and < 55 && !G.thralls.Contains(q.i), 700); if (i == NONE) return T("Nobody is being sold here this month.");
                Gain(-ThrallPrice()); G.thralls.Add(i); P(i).Set(PINNED); BondWith(i); Bond(i, -15); if (CREED[Me().faith].Charity > 0.75) Fame(-3); Ability(KIN, -1);
                return T($"{FullName(i)}, {AgeOf(P(i))}, is yours. {(P(i).Has(FEMALE) ? "She" : "He")} carries a bundle and does not look up.");
            },
            cost: _ => ThrallPrice());
        Happening("b-slavers", () => Ordinary() != 0 && MyAge() is > 14 and < 45 && Class() is > THRALL and <= TOWN && Me().title == 0 && (ProvOf(Me()).port != 0 || ProvOf(Me()).biome is Geo.STEPPE or Geo.DESERT) ? 0.22 : 0,
            () => Scene(T("Slavers"), T("There are riders between you and the village, or perhaps they are sailors. They have ropes, and they are counting."),
                Test(T("Run for the trees"), "Agility", Ability(AGI) + 8, 44, () => { Strain(8); return T("You lie in a ditch until dark and hear them go by, twice."); }, TakenAway),
                Test(T("Stand and fight"), "Arms and courage", (Me().arms + Ability(BRA)) / 2.0, 46, () => { Heal(-10); Fame(10); return G.dead != null ? "" : T("You are more trouble than you would fetch. They say so, and leave."); }, () => { Heal(-14); return G.dead != null ? "" : TakenAway(); }),
                Option(T($"Buy yourself off ({Coin(Scale() * 6)})"), () => { if (Money() < Scale() * 6) return TakenAway(); Gain(-Scale() * 6); return T("They bite the coins, and wish you a good evening."); })),
            200);
        Happening("b-song", () => Class() == THRALL && MyAge() > 10 ? 2.2 : 0,
            () => Scene(T("In the sleeping loft"), T("Forty people breathe in the dark. An old woman is telling where each of them comes from, so that somebody will know."),
                Option(T("Tell her your own"), () => { Mood(8); Strain(-6); return T("She says it back to you twice, without a mistake."); }),
                Option(T("Learn all forty"), () => { Learn("learn", 3); Fame(5); return T("It takes a winter. You are the one who knows, now."); }),
                Option(T("Ask who else has thought of leaving"), () => { G.secrets++; Ability(BRA, 1); return T("Nobody answers. Then a hand finds yours in the dark, and then another."); })), 60);
        Happening("b-letter", () => Class() == THRALL && MyAge() > 14 && Me().Has(LITERATE) && Alive(Owner()) ? 2 : 0,
            () => { int o = Owner(); return Scene(T("The account book"), T($"{NameOf(o)} has found out that you can read, and puts the book in front of you."),
                Option(T("Keep it honestly"), () => { Bond(o, 16); Learn("skill", 3); return T("By the harvest the house cannot be run without you."); }),
                Option(T("Keep it nearly honestly"), () => { Gain(Scale() * 2.5); G.crime += 1; return T("Every candle in the book burns a little faster than those in the house."); }),
                Option(T("Pretend you cannot"), () => { Mood(2); return T("You hold it upside down. It is the best acting of your life."); })); }, 60);
    }
    static string TakenAway()
    {
        var far = Roads(S(Me().sett).prov); int to = far.Count > 0 ? V(PickOf(far)).town : Me().sett; Travel(to, true); Me().lover = NONE;
        Enslave(NONE, T($"You are walked for eleven days with a rope at your neck, and sold in the market of {SNAME[to]}.")); return T("Nobody comes after you.");
    }
}
