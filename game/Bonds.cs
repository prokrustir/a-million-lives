namespace Lives.Play;

using static Lives.Engine.Defs;
using Lives.Engine;

// Love affairs, children born out of wedlock, and families that rise by marriage.
public static partial class Game
{
    static bool Natural(int c) => P(c).Has(BASTARD);
    /// <summary>A natural child who already bears the player's name.</summary>
    static bool Owned(int c) => P(c).surname == Me().surname;
    static bool MyBlood(int i) => P(i).mother == G.id || P(i).father == G.id;
    static bool Wellborn(int cls) => cls >= GENTRY;

    /// <summary>Make a natural child lawful: it takes the player's name and rank, and may inherit.</summary>
    static void Legitimise(int c)
    {
        var q = P(c); var p = Me(); q.Set(BASTARD, false); q.surname = p.surname;
        if (q.cls < p.cls && p.cls != CLERGY) q.cls = p.cls == NOBLE ? NOBLE : p.cls;
        Bond(c, 25);
    }
    static double LegitCost() => Me().title == 3 || Sim.heads[Me().faith] == G.id ? 0 : Scale() * 15;
    static double LegitOdds() { var p = Me(); return p.title == 3 || Sim.heads[p.faith] == G.id ? 0.97 : Odds(G.favour + p.rep * 0.4 + p.title * 12 + (p.occ == BISHOP ? 15 : 0) + 30, 48); }
    static double RaiseOdds() { var p = Me(); int s = p.spouse; return Odds(G.favour * 0.8 + p.rep * 0.3 + p.title * 15 + (Alive(s) && Wellborn(P(s).cls) ? BondWith(s).v * 0.3 + 12 + P(s).title * 10 : 0) + 14, 42); }
    static double ElopeOdds(int i) => Odds(BondWith(i).v * 0.7 + Ability(BRA) * 0.3 + 6, 48);

    static void BondDeeds(int i, Soul p, Soul q, Tie r, Action<string, string, string, double?> add)
    {
        bool grown = BodyAge(p) >= 16 && BodyAge(q) >= 16;
        if (p.lover == i && grown)
        {
            add("tryst", T("Meet in secret"), p.spouse != NONE || q.spouse != NONE ? T("A night together. Someone may find out") : T("A night together. There may be a child"), null);
            add("verses", T("Write them verses"), T("Wits and charm"), Odds((Ability(CHA) + Ability(INT)) / 2.0, 44));
            if (p.spouse == NONE && q.spouse == NONE && p.Has(FEMALE) != q.Has(FEMALE) && !p.Has(VOW) && !q.Has(VOW) && p.cls >= FREE) add("elope", T("Run away and marry"), T("Without asking anybody. Rank and family cannot stop you"), ElopeOdds(i));
        }
        if (G.secret.Contains(i) && !MyBlood(i)) add("claim", T("Claim them as your own"), T("Tell the world whose child this is"), null);
        if (MyBlood(i))
        {
            if (Natural(i) && !Owned(i)) add("own", T("Own them as your child"), T("They take your name, but may not inherit from you"), null);
            if (Natural(i)) add("legit", LegitCost() > 0 ? T($"Have them made lawful ({Coin(LegitCost())})") : T("Declare them lawful"), T("Your name, your rank, and a place among your heirs"), LegitOdds());
            if (!Wellborn(q.cls) && (Wellborn(p.cls) || Alive(p.spouse) && Wellborn(P(p.spouse).cls)) && !Natural(i)) add("raise", T($"Have them received among the nobility ({Coin(Scale() * 20)})"), T("Your house stands surety for them, and for their children"), RaiseOdds());
            if (q.cls < FREE && p.cls >= FREE) add("buykin", T($"Buy their freedom ({Coin(Scale() * 12)})"), T("Nobody of your blood should belong to anyone"), null);
        }
        if (p.Has(BASTARD) && (p.father == i || p.mother == i) && (p.surname != q.surname || Wellborn(q.cls) && !Wellborn(p.cls))) add("recognise", T("Ask to be owned as their child"), T("Their name, and perhaps their rank"), Odds(r.v * 0.7 + p.rep * 0.3 + 10, 48));
        if (G.thralls.Contains(i)) { add("manumit", T("Set them free"), T("Before witnesses, with a paper"), null); add("sellthrall", T($"Sell them ({Coin(ThrallPrice() * 0.7)})"), T("To whoever comes to market"), null); }
    }

    static string BondDeed(string id, int i)
    {
        var p = Me(); var q = P(i); var n = NameOf(i); bool f = p.Has(FEMALE);
        switch (id)
        {
            case "tryst": return Tryst(i);
            case "verses":
                if (Try((Ability(CHA) + Ability(INT)) / 2.0, 44)) { Bond(i, 14); Mood(6); if (Chance(0.2)) Ability(CHA, 1); return T($"{n} knows them by heart before the week is out."); }
                Bond(i, -3); return T($"{n} asks, very kindly, what the second verse is about.");
            case "elope":
                if (!Chance(ElopeOdds(i))) { Bond(i, -12); Mood(-8); return T($"You wait at the crossroads until it is light. {n} does not come."); }
                foreach (int k in People(p.mother, p.father, q.mother, q.father)) if (Alive(k)) Bond(k, -22);
                var keep = p.sett; Sim.Wed(G.id, i); if (Me().sett != keep && P(i).sett == keep) Travel(keep, true);
                Bond(i, 25); Mood(24); Fame(-3); Deed(T($"ran away with {FullName(i)} and married")); return T($"A sleepy priest marries you to {FullName(i)}. Your families hear of it from the baker.") + MarriedInto(i);
            case "claim":
            {
                int man = q.father; G.secret.Remove(i); Sim.SetFather(i, G.id); q.Set(BASTARD); q.surname = p.surname; Bond(i, 10); Fame(-8); Strain(8);
                if (Alive(man)) { Bond(man, -80); P(man).rival = G.id; }
                if (Alive(p.spouse)) Bond(p.spouse, -35);
                Deed(T($"claimed {n} as a natural child")); return T($"You say it aloud, in front of everybody. {n} looks at you as if at a new country.");
            }
            case "own":
                q.surname = p.surname; if (q.cls < TOWN && p.cls > TOWN) q.cls = TOWN; Bond(i, 30); if (Alive(p.spouse)) Bond(p.spouse, -12); Ability(HON, 1); Deed(T($"owned {n} as a natural child"));
                return T($"{n} bears your name from today.");
            case "legit":
            {
                bool can = Chance(LegitOdds()); double c = LegitCost(); if (Money() < c) return T($"The clerks ask {Coin(c)} before they open the book."); Gain(-c);
                if (!can) { G.favour -= 2; return T("The paper goes from desk to desk and comes back without a seal."); }
                Legitimise(i); if (Alive(p.spouse) && q.mother != p.spouse && q.father != p.spouse) Bond(p.spouse, -25);
                Fame(3); Deed(T($"had {n} made lawful")); return T($"The seal is still warm. {n} is your lawful child now, and may inherit.");
            }
            case "raise":
            {
                double c = Scale() * 20; if (Money() < c) return T($"The heralds ask {Coin(c)}."); bool can = Chance(RaiseOdds()); Gain(-(can ? c : c * 0.3));
                if (!can) { G.favour -= 2; return T($"The heralds find a miller among {n}’s forebears and close the book."); }
                Ennoble(i); Bond(i, 20); Fame(4); Deed(T($"had {n} received among the nobility"));
                return T($"{n} is received among the nobility, with arms, a motto, and new shoes that pinch.");
            }
            case "buykin":
                if (Money() < Scale() * 12) return T($"The owner asks {Coin(Scale() * 12)}."); Gain(-Scale() * 12); q.cls = FREE; Bond(i, 40); Mood(12); Deed(T($"bought {n} free")); return T($"{n} walks out through the front gate, not the back one.");
            case "recognise":
                if (!Try(BondWith(i).v * 0.7 + p.rep * 0.3 + 10, 48)) { Bond(i, -10); Mood(-10); return T($"{n} says that you must be mistaken, and does not look at you while saying it."); }
                p.surname = q.surname; G.house = Surname(p.surname); if (Wellborn(q.cls)) { p.Set(BASTARD, false); p.cls = Math.Max(p.cls, GENTRY); }
                Bond(i, 15); Mood(20); Fame(6); Deed(T($"was owned as a child of {FullName(i)}")); return T($"{n} says it before witnesses. You are of that house now.");
            case "manumit": G.thralls.Remove(i); q.cls = FREE; Bond(i, 45); Ability(KIN, 2); Fame(4); Mood(8); Deed(T($"set {n} free")); return T($"{n} reads the paper, or holds it as if reading, and then sits down on the step.");
            case "sellthrall": G.thralls.Remove(i); Gain(ThrallPrice() * 0.7); Bond(i, -60); Ability(KIN, -2); return T($"{n} is led away. You are given {Coin(ThrallPrice() * 0.7)}.");
        }
        return "";
    }
    /// <summary>Raise somebody and the children who live under their roof to the gentry.</summary>
    static void Ennoble(int i) { P(i).cls = GENTRY; foreach (int c in Children(i)) if (Alive(c) && P(c).cls < GENTRY) P(c).cls = GENTRY; }

    static bool CanConceive(Soul w) => BodyAge(w) is > 16 and < 45 && (w.cond & BARREN) == 0 && Month() - w.lastb > 11;
    static string Tryst(int i)
    {
        var p = Me(); var q = P(i); var n = NameOf(i); bool f = p.Has(FEMALE), affair = p.spouse != NONE || q.spouse != NONE;
        Bond(i, Between(8, 16)); Mood(9); Strain(-7); if (affair) G.crime += 0.3;
        if (f != q.Has(FEMALE) && p.folk == q.folk && !Sim.Kin(i, G.id) && Chance(0.14))
        {
            if (f && G.preg == null && CanConceive(p)) { G.preg = new Pregnancy { m = 1, fa = i, wed = i == p.spouse }; Say(T($"You are with child, and {n} is the father."), "good"); }
            else if (!f && Other(i) is { } her)
            {
                int me = G.id; if (Sim.For(her, () => { if (G.preg != null || !CanConceive(Me())) return false; G.preg = new Pregnancy { m = 1, fa = me, wed = me == Me().spouse }; Say(T($"You are with child, and {NameOf(me)} is the father."), "good"); return true; })) Say(T($"{n} is with child, and it is yours."), "good");
            }
            else if (!f && q.preg == 0 && CanConceive(q))
            {
                Sim.Conceive(i, q.spouse != NONE ? q.spouse : G.id); if (q.spouse != NONE) G.hidden[i] = Month();
                Say(q.spouse != NONE ? T($"{n} is with child, and is nearly sure that it is yours.") : T($"{n} is with child, and it is yours."), "good");
            }
        }
        if (affair && Chance(0.11) && G.pending == null) G.pending = FoundOut(i);
        return Pick(T($"{n} leaves by the window, with one shoe."), T($"You and {n} lie listening to the rain, and to the stairs."), T($"The whole way home you smell of {n}’s hair."), T($"Nobody has ever looked at you as {n} does tonight."));
    }
    static SceneData FoundOut(int i)
    {
        var p = Me(); var q = P(i); var n = NameOf(i); int mine = p.spouse, theirs = q.spouse, angry = Alive(theirs) ? theirs : mine;
        void known(double much) { if (Alive(mine)) Bond(mine, -45 * much); if (Alive(theirs)) { Bond(theirs, -70 * much); P(theirs).rival = G.id; } Fame(-7 * much); }
        return Scene(T("Somebody has told"), T($"{FullName(angry)} is standing in the doorway, and knows about you and {n}."),
            Test(T("Deny everything"), "Charm", Ability(CHA) * 0.7 + G.secrets * 3 + 10, 50, () => { known(0.2); return T("It is a good story. You almost believe it yourself."); }, () => { known(1.2); return T("There is a glove on the table. It is yours."); }),
            Option(T("Tell the truth and end it"), () => { known(0.6); if (Alive(i)) q.lover = NONE; p.lover = NONE; Bond(i, -30); Mood(-10); return T($"You do not see {n} again, except across the church."); }),
            Option(T("Say that you would do it again"), () => { known(1.4); Bond(i, 20); if (Alive(angry) && P(angry).Attr(TEM) > 55) { Heal(-15); return G.dead != null ? "" : T("The chair misses you. The table does not."); } return T("It is very quiet in the house after that. It stays quiet for a year."); }));
    }

    /// <summary>Children of the player that another man takes for his own.</summary>
    static void HiddenBirths()
    {
        foreach (var (w, since) in G.hidden.ToList())
        {
            if (!Alive(w) || Month() - since > 11) { G.hidden.Remove(w); continue; }
            int c = P(w).child; if (c == NONE || P(c).birth <= since || !Alive(c)) continue;
            G.hidden.Remove(w); if (MyBlood(c)) continue; G.secret.Add(c); P(c).Set(PINNED); BondWith(c);
            Say(T($"{NameOf(w)} has borne a {(P(c).Has(FEMALE) ? "daughter" : "son")}, {NameOf(c)}. Only the two of you know whose child it is."), "good");
        }
    }
    /// <summary>What the player says of a child born out of wedlock.</summary>
    static SceneData NaturalChild(int c)
    {
        var p = Me(); var n = NameOf(c); int other = p.Has(FEMALE) ? P(c).father : P(c).mother, home = p.spouse;
        if (p.Has(FEMALE)) return Scene(T("Whose child is this?"), T($"{NameOf(home)} counts the months on one hand, and then on the other. {n} has {NameOf(other)}’s ears."),
            Test(T("Say that the child came early"), "Charm", Ability(CHA) * 0.7 + BondWith(home).v * 0.3 + 12, 46, () => { Sim.SetFather(c, home); P(c).Set(BASTARD, false); P(c).cls = Math.Max(P(c).cls, P(home).cls == CLERGY ? TOWN : P(home).cls); P(c).surname = P(home).surname; G.secrets++; return T($"{NameOf(home)} takes {n} to the window, looks for a long time, and smiles."); }, () => { Bond(home, -45); Fame(-5); return T("The midwife is asked, and the midwife cannot lie."); }),
            Option(T("Tell the truth"), () => { Bond(home, -40); if (Alive(other)) Bond(other, 15); Fame(-5); Ability(HON, 2); return T("It is said, and cannot be put back. The child sleeps through it."); }));
        return Scene(T("A child of yours"), T($"{NameOf(other)} has come with {n} in a shawl, and does not ask for anything. That is the worst of it."),
            Option(T("Own the child before witnesses"), () => BondDeed("own", c), T("They take your name, but may not inherit from you")),
            Option(T("Send money, and say nothing"), () => { Gain(-Math.Min(Money(), Scale() * 3)); if (Alive(other)) Bond(other, 6); return T("Every quarter day a boy carries a purse across the town. Everyone knows the boy."); }),
            Option(T("Say that it is not yours"), () => { if (Alive(other)) Bond(other, -55); Bond(c, -40); Ability(HON, -3); Fame(-3); return T("She looks at you, and at the child, and at you. Then she goes."); }));
    }

    /// <summary>What a marriage above or below one's rank brings, and children the two already had together.</summary>
    static string MarriedInto(int i)
    {
        var p = Me(); var q = P(i); var said = "";
        foreach (int c in Children(G.id)) if (Alive(c) && Natural(c) && (P(c).mother == i || P(c).father == i)) { Legitimise(c); said += T($" {NameOf(c)} is born again in the eyes of the law, as your lawful child."); }
        if (Wellborn(q.cls) && !Wellborn(p.cls) && p.cls != CLERGY) p.cls = GENTRY;
        else return said;
        said += T(" You are counted among the nobility from now on.");
        if (Children(G.id).Any(c => Alive(c) && !Wellborn(P(c).cls))) said += T(" Your elder children are not, unless you have them received as well.");
        return said;
    }
    static void RegisterBonds()
    {
        Happening("love-letter", () => Me().lover != NONE && Alive(Me().lover) && Ordinary() != 0 ? 2.2 : 0,
            () =>
            {
                int i = Me().lover; var n = NameOf(i);
                return Scene(T("A letter under the door"), T($"It is from {n}. It is four pages long, and two of them are about your hands."),
                    Option(T("Answer the same night"), () => { Bond(i, 12); Mood(6); Strain(-3); return T("The candle is gone before you are done."); }),
                    Option(T("Keep it in your shoe"), () => { Bond(i, 4); Mood(5); return T("You walk differently for a month."); }),
                    Option(T("Burn it"), () => { Bond(i, -8); return T("You know it by heart anyway. That is the trouble with letters."); }));
            }, 20);
        Happening("love-rival", () => Me().lover != NONE && Alive(Me().lover) && Me().spouse == NONE && P(Me().lover).spouse == NONE && Ordinary() != 0 ? 1.6 : 0,
            () =>
            {
                int i = Me().lover, o = SomeoneHere(q => q.Has(FEMALE) == Me().Has(FEMALE) && q.spouse == NONE && BodyAge(q) is > 16 and < 45); if (o == NONE) return null; var n = NameOf(i);
                return Scene(T("Somebody else is asking"), T($"{FullName(o)} has been seen three times at {n}’s gate, each time with a better hat."),
                    Test(T("Dance the whole night, and dance better"), "Charm", Ability(CHA), 48, () => { Bond(i, 18); Mood(10); return T("By midnight the hat has gone home."); }, () => { Bond(i, -10); return T("You step on a foot. It is the wrong foot."); }),
                    Test(T("Take them behind the barn"), "Strength", Ability(STR), 50, () => { Bond(o, -40); Bond(i, 4); return T("The hat is never seen again."); }, () => { Heal(-10); Bond(o, -20); return G.dead != null ? "" : T("You explain the eye to your mother. She has heard better."); }),
                    Option(T($"Ask {n} plainly"), () => { Bond(i, BondWith(i).v > 45 ? 15 : -25); return BondWith(i).v > 30 ? T("There is a long laugh, and then there is no need for an answer.") : T("There is a long silence, and that is the answer."); }));
            }, 30);
    }
}
