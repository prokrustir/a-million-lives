namespace Lives.Play;

using static Lives.Engine.Defs;
using static Lives.Play.Words;
using Lives.Engine;

// Ranks within each calling, and stories told in several steps.
public static partial class Game
{
    // ---- the way up
    /// <summary>What days spent on each routine do for a calling, beside plain hard work.</summary>
    static readonly Dictionary<string, string[]> Fitting = new()
    {
        ["arms"] = ["arms"], ["church"] = ["pray", "study"], ["learning"] = ["study"], ["magic"] = ["study"], ["trade"] = ["people"], ["service"] = ["people"], ["stage"] = ["people", "revel"], ["shadow"] = ["scheme"],
    };
    /// <summary>How far a month brings the player towards the next rank, in hundredths of the way. Without the skill or the name for it the way ends just before the goal.</summary>
    static double CareerPace(Soul p)
    {
        int r = CareerRank(); var need = PromoNeed(r); bool war = CareerKind() == "arms" && p.army != 0;
        double days = G.routine == "work" || Fitting.GetValueOrDefault(CareerKind(), []).Contains(G.routine) ? 1.7 : G.routine == "steady" ? 1 : 0.45;
        double able = 0.9 + Math.Max(0, p.skill - 25) * 0.022 + Math.Max(0, p.rep) * 0.012 + Math.Min(20, G.favour) * 0.02 + (p.Attr(AMB) - 50) * 0.008 + (p.Attr(DIL) - 50) * 0.008;
        if (p.skill < need[0] || p.rep < need[1]) able *= 0.5;
        return Math.Max(0.1, able * days * (war ? 2 : 1) / (1 + r * 0.55));
    }
    static void CareerMonth(Soul p)
    {
        if (!Fit(p) || p.title != 0 || CareerKind() == "" || CareerRank() >= TopRank()) { if (G.career != null) G.career.pace = 0; return; }
        var c = G.career!; var need = PromoNeed(c.r); bool ready = p.skill >= need[0] && p.rep >= need[1];
        c.pace = CareerPace(p); c.p = Math.Min(ready ? 100 : 95, c.p + c.pace);
        if (c.p >= 100 && G.pending == null) { var name = LADDER[c.k].ranks[c.r + 1]; Rise(); Say(T($"Your work has not gone unseen. You are raised to {name}."), "big"); }
    }
    /// <summary>A step up the ladder of the player's calling.</summary>
    static string Rise()
    {
        int r = CareerRank(); var p = Me(); var nm = LADDER[CareerKind()].ranks[r + 1];
        G.career!.r++; G.career.at = Month(); G.career.p = 0;
        if (CareerKind() == "craft") G.flags["master"] = p.occ;
        Fame(6 + r * 4); Mood(14);
        if (r == 2 && p.cls < PATRICIAN && p.cls > SERF) p.cls = PATRICIAN;
        if (CareerKind() == "church" && r + 1 >= 3 && (!p.Has(FEMALE) || CREED[p.faith].Women)) { p.occ = BISHOP; G.occ = BISHOP; }
        if (CareerKind() == "arms" && r + 1 >= 3 && p.cls < GENTRY && p.cls > SERF) p.cls = GENTRY;
        Deed(T($"became {A(nm)}"));
        return T($"It is settled. You are {A(nm)} now.");
    }
    /// <summary>What still keeps the player from the next rank, besides time, or nothing.</summary>
    public static string CareerLacks()
    {
        var p = Me(); var need = PromoNeed(CareerRank()); var l = new List<string>();
        if (p.skill < need[0]) l.Add(T($"skill {need[0]} (you have {Math.Round(p.skill)})")); if (p.rep < need[1]) l.Add(T($"renown {need[1]} (you have {Math.Round(p.rep)})"));
        return l.Count == 0 ? "" : T($"It also asks for {string.Join(T(" and "), l)}.");
    }
    /// <summary>The player's calling as a ladder: its ranks from the first, what each pays, and where the player stands. Null for those without one.</summary>
    public static (string Name, string[] Ranks, double[] Pay, int Rank, double Way, double Pace)? Way()
    {
        var p = Me(); if (p.title != 0 || CareerKind() == "" || BodyAge(p) < 14) return null; int r = CareerRank(); var l = LADDER[CareerKind()];
        return (Words.OCC[p.occ], [Words.OCC[p.occ == BISHOP ? PRIEST : p.occ], .. l.ranks.Skip(1)], RPAY, r, G.career!.p, r < TopRank() ? CareerPace(p) : 0);
    }

    static void RegisterCareers()
    {
        Action("promote", "Standing", () => T($"Ask early to become {A(LADDER[CareerKind()].ranks[CareerRank() + 1])}"),
            "Work alone brings the next rank in time. Asking may bring it sooner, or set you back.",
            p => Fit(p) && CareerKind() != "" && CareerRank() < TopRank() && p.title == 0 && G.career!.p >= 55 && p.skill >= PromoNeed(CareerRank())[0] && p.rep >= PromoNeed(CareerRank())[1],
            _ =>
            {
                if (Try(PromoVal(Me()), 40 + CareerRank() * 8)) return Rise();
                G.career!.p -= 25; Mood(-5);
                return T("Another is chosen this time. You are told to be patient.");
            },
            odds: p => Odds(PromoVal(p), 40 + CareerRank() * 8));
        Action("voyage", "Livelihood", "Lead a trading journey", "Carry the best bargain you can find to a neighbouring market. Two months, real prices.",
            p => Fit(p) && p.occ is MERCHANT or PEDLAR or SAILOR or BANKER && Money() > Scale() * 5,
            _ =>
            {
                var v0 = S(Me().sett).prov; var l = Roads(v0); (int q, int g, double m, double buy, double sell)? found = null;
                foreach (int q in l)
                {
                    for (int g = 0; g < 12; g++)
                    {
                        var buy = V(v0).price[g]; var sell = V(q).price[g]; var m = (double)sell / buy;
                        if (V(v0).stock[g] > 30 && (found == null || m > found.Value.m)) found = (q, g, m, buy, sell);
                    }
                }
                if (found == null || found.Value.m < 1.12) return T("No price nearby is worth the journey this month.");
                var best = found.Value;
                var c = Math.Min(Money() * 0.6, V(v0).stock[best.g] * 0.25 * best.buy); var n = (double)c / best.buy; G.away = 2; Gain(-c);
                V(v0).stock[best.g] = (float)(V(v0).stock[best.g] - n);
                var guard = Odds((Me().arms + Ability(AGI)) / 2.0 + 12 * CareerRank(), 26);
                if (!Chance(guard))
                {
                    Heal(-14);
                    return G.dead != null ? "" : T($"Robbers take the whole load of {GOODS[best.g].ToLower()} on the way to {VNAME[best.q]}. You come home with your skin.");
                }
                var back = c * (1 + (best.m - 1) * 0.55); V(best.q).stock[best.g] = (float)(V(best.q).stock[best.g] + n); Gain(back);
                Learn("skill", 2);
                return T($"You carry {GOODS[best.g].ToLower()} to {VNAME[best.q]} and clear {Coin(back - c)}.");
            });
        Action("book2", "Mind and body", "Write a book", "Months of candles. It may be read for centuries, or by nobody.",
            p => Fit(p) && p.Has(LITERATE) && p.learn >= 45,
            _ =>
            {
                Strain(12); G.flags["pages"] = G.flags["pages"] + 1;
                if (G.flags["pages"] < 4)
                {
                    return Pick(T("A chapter is done. It is not good yet."), T("You strike out more than you write."), T("The argument begins to stand by itself."));
                }
                G.flags["pages"] = 0; bool g = Try((Me().learn + Ability(INT)) / 2.0, 58);
                var t = Pick(T("On the Motions of Tides"), T("A History of the Realm"), T("The Physic Garden"), T("Of Kings and their Follies"), T("The Consolation of Reason"), T("A Mirror for Merchants"));
                Deed(T($"wrote “{t}”")); Fame(g ? 18 : 3); Learn("learn", 4);
                if (g) G.favour += 5;
                return g ? T($"“{t}” is copied in three cities before the year is out.") : T($"“{t}” is finished. Your friends are polite about it.");
            });
        Action("teachall", "Standing", "Take on a pupil", "Pass on what you know to a young person, for a fee and some loyalty.",
            p => Fit(p) && BodyAge(p) > 28 && (p.skill > 65 || p.learn > 60) && G.pupil == NONE,
            _ =>
            {
                var i = SomeoneHere(q => BodyAge(q) > 9 && BodyAge(q) < 17);
                if (i == NONE) return T("Nobody suitable comes forward.");
                G.pupil = i; Bond(i, 25, "pupil"); Gain(Scale() * 2);
                return T($"{FullName(i)}, {AgeOf(P(i))}, comes to learn from you.");
            });

        // soldiers and guards
        Happening("ca-gate", () => 2 * Career("arms") * (Me().occ != KNIGHT ? 1 : 0),
            () => Scene(T("Night watch"), T("A cart comes to the gate an hour after curfew. The driver offers you a coin not to look under the sacks."),
                Option(T("Take the coin"), () => { Gain(Scale() * 0.8); Ability(HON, -1); G.crime += 0.5; return T("The cart rolls through. You do not sleep well."); }),
                Test(T("Search it"), "Wits", Ability(INT), 40, () => { Fame(6); Learn("skill", 2); return T("Under the sacks are forty swords. Your captain learns your name."); },
                    () => { Fame(-1); return T("Turnips. He charges you for the bruised ones."); }),
                Option(T("Send him away until morning"), () => T("He swears at you, and goes."))));
        Happening("ca-mutiny", () => 2 * Career("arms", 1),
            () => Scene(T("The men have not been paid"), T("It has been five months. They are looking at you."),
                Option(T("Pay them yourself"), () => { var c = Math.Min(Money(), Scale() * 10); Gain(-c); Fame(12); return T($"It costs you {Coin(c)}, and they would walk into fire for you."); }),
                Test(T("Talk them round"), "Charm", Ability(CHA), 46, () => { Fame(5); return T("They grumble back to their fires."); },
                    () => { Heal(-10); Fame(-6); return T("Somebody throws a helmet. It was yours."); }),
                Option(T("Lead them to the paymaster’s door"),
                    () => { if (Chance(0.4)) return Caught("mutiny", 1.5); Gain(Scale() * 8); Fame(6); G.favour -= 8; return T("He finds the money. He also writes down your name."); })));
        Happening("ca-siege", () => (Me().army != 0 ? 6 : 0) * Career("arms", 1),
            () => Scene(T("Under the walls"), T("The siege is in its fourth month. The camp stinks, and the walls look exactly as they did in spring."),
                Test(T("Lead the storming party"), "Arms and courage", (Me().arms + Ability(BRA)) / 2.0 + 4 * CareerRank(), 56,
                    () =>
                    {
                        Fame(20); G.war++; Gain(Scale() * 14); Deed(T("was first over the wall in a siege"));
                        return T("You are first through the breach. They will sing about it, with the wrong name in the second verse.");
                    },
                    () =>
                    {
                        if (Chance(0.25)) { Die(C_BATTLE); return T("The ladder goes over backwards."); }
                        Heal(-35);
                        return G.dead != null ? "" : T("You wake in the ditch among the others.");
                    }),
                Test(T("Dig a mine under the tower"), "Wits", Ability(INT), 52, () => { Fame(9); Learn("skill", 3); return T("The tower sits down in its own dust like a tired old man."); },
                    () => { Heal(-15); return G.dead != null ? "" : T("The gallery floods. You lose nine men and your boots."); }),
                Option(T("Wait for hunger to do the work"), () => { Heal(-6); return G.dead != null ? "" : T("It does. It works on both sides of the wall."); })),
            12);

        // clergy
        Happening("cc-confess", () => 2.2 * Career("church"),
            () =>
            {
                var i = SomeoneHere(q => Grown(q) && q.cls >= TOWN);
                if (i == NONE) return null;
                return Scene(T("Under the seal"), T($"{FullName(i)} kneels and tells you of a killing, long ago, for which another man was hanged."),
                    Option(T("Keep the seal"), () => { Ability(PIE, 3); Strain(8); return T("You carry it. That is the work."); }),
                    Option(T("Urge them to confess to the court"), () => { Bond(i, Try(Ability(CHA), 50) ? 5 : -25); Ability(HON, 2); return T("You part at the door without speaking."); }),
                    Option(T("Remember it, in case it is useful"), () => { G.secrets++; Bond(i, 5, T("has a secret")); Ability(HON, -4); return T("You fold it away carefully."); }));
            });
        Happening("cc-poor", () => 2 * Career("church"),
            () => Scene(T("The alms box"), T("It is empty, and there are thirty people at the door."),
                Option(T("Sell the silver candlesticks"), () => { Fame(12); G.favour -= 3; Ability(KIN, 2); return T("They eat. Your superior asks about the candlesticks."); }),
                Option(T("Preach patience"), () => { Fame(-6); return T("They have heard it."); }),
                Option(T("Give your own dinner, and next week’s"), () => { Heal(-6); Fame(8); Ability(PIE, 2); return G.dead != null ? "" : T("It is not enough. It is not nothing."); })));
        Happening("cc-heresy", () => 2 * Career("church", 1),
            () =>
            {
                var i = (SomeoneHere(q => Grown(q) && q.occ is PRIEST or MONK or SCHOLAR) != 0 ? SomeoneHere(q => Grown(q) && q.occ is PRIEST or MONK or SCHOLAR) : NONE);
                var j = i == NONE ? SomeoneHere(Grown) : i;
                if (j == NONE) return null;
                return Scene(T("A dangerous sermon"), T($"{FullName(j)} has been teaching that the faithful need no priests. You are asked to judge."),
                    Option(T("Condemn it"),
                        () =>
                        {
                            G.favour += 5; Bond(j, -60); Ability(KIN, -3);
                            if (Chance(0.3)) { Sim.Kill(j, C_EXEC); return T($"{NameOf(j)} will not recant, and burns."); }
                            return T($"{NameOf(j)} recants, badly.");
                        }),
                    Option(T("Find nothing wrong"), () => { Fame(6); G.favour -= 4; Bond(j, 40); return T("You are watched more closely after that."); }),
                    Test(T("Debate it openly"), "Learning", Me().learn, 52, () => { Fame(14); Learn("learn", 3); return T("You win, and shake hands, and everyone goes home alive."); },
                        () => { Fame(-8); return T("You lose. People repeat the best lines for months."); }));
            });

        // crafts
        Happening("cg-secret", () => 2 * Career("craft"),
            () => Scene(T("A rival’s method"), T("His work is better than yours and takes half the time. His apprentice drinks."),
                Option(T("Buy the apprentice a drink"), () => { G.crime += 0.5; Learn("skill", 6); Ability(HON, -2); return T("By midnight you know everything but his name."); }),
                Test(T("Work it out for yourself"), "Diligence", Ability(DIL), 50, () => { Learn("skill", 8); return T("It takes eleven spoiled pieces. The twelfth is better than his."); },
                    () => { Strain(8); return T("Eleven spoiled pieces, and a twelfth."); }),
                Option(T("Ask him"), () => { if (Chance(0.35)) { Learn("skill", 5); Fame(2); return T("He shows you. Nobody had ever asked."); } return T("He laughs until he has to sit down."); })));
        Happening("cg-journeymen", () => 2 * Career("craft", 1),
            () => Scene(T("The journeymen want more"), T("They have stopped work, and they are singing outside your window."),
                Option(T("Raise their pay"), () => { Gain(-Math.Min(Money(), Scale() * 5)); Fame(7); return T("The singing improves."); }),
                Option(T("Hire others"), () => { Gain(-Math.Min(Money(), Scale() * 2)); Fame(-7); return T("The new men are slower, and somebody breaks your shutters."); }),
                Option(T("Take your turn at the bench beside them"), () => { Strain(9); Fame(4); Learn("skill", 1); return T("You had forgotten how much your back hurts."); })));
        Happening("cg-order", () => 2.4 * Career("craft", 1),
            () => Scene(T("An order from the palace"), T("It is large, urgent and unpaid."),
                Test(T("Accept, and do it superbly"), "Skill", Me().skill, 60,
                    () => { G.favour += 9; Gain(Scale() * 9); Fame(8); return T("The ruler touches it with one finger and nods. The money arrives in spring."); },
                    () => { G.favour -= 3; Strain(12); return T("It is late, and the lid does not fit."); }),
                Option(T("Ask for half in advance"), () => { Gain(Scale() * 4); return T("The clerk is astonished, and pays."); }),
                Option(T("Send your regrets"), () => { G.favour -= 6; return T("The palace remembers."); })));

        // merchants and innkeepers
        Happening("ct-scales", () => 2 * Career("trade"),
            () => Scene(T("The weights"), T("Your new weights are a little light. Nobody has noticed."),
                Option(T("Say nothing"), () => { Gain(Scale() * 2.5); Ability(HON, -3); if (Chance(0.2)) return Caught(T("false measure"), 0.7); return T("A little, every day, adds up."); }),
                Option(T("Have them corrected"), () => { Fame(6); Ability(HON, 2); return T("The market warden shakes your hand in front of everybody."); })));
        Happening("ct-monopoly", () => 1.8 * Career("trade", 1),
            () =>
            {
                var v = ProvOf(Me()); var g = Pick(FISHER, MINER, MILLER, SMITH);
                return Scene(T($"All the {GOODS[g].ToLower()} in {VNAME[S(Me().sett).prov]}"), T("For the right sum, you could own every load of it by Friday, and name your price by Sunday."),
                    Option(T($"Corner the market ({Coin(Scale() * 25)})"),
                        () =>
                        {
                            if (Money() < Scale() * 25) return T("You do not have the money to frighten anybody.");
                            Gain(-Scale() * 25); v.stock[g] = (float)(v.stock[g] * 0.5);
                            if (Chance(0.6)) { Gain(Scale() * 45); Fame(-9); return T("You sell it back to them at double. Nobody greets you in the street."); }
                            return T("A ship nobody expected comes in, loaded to the rail with the stuff.");
                        }),
                    Option(T("Warn the others"), () => { Fame(8); return T("The guild votes you a silver cup."); }),
                    Option(T("Leave it"), () => T("By Sunday somebody else has done it.")));
            });
        Happening("ct-guest", () => 3 * (Me().occ == INNKEEPER ? 1 : 0),
            () => Scene(T("A guest who will not say"), T("The lady in the upper room pays in gold and has not left it for nine days. Now there are riders asking."),
                Option(T("You have seen nobody"), () => { G.favour += Chance(0.5) ? 10 : -4; Gain(Scale() * 6); return T("She leaves by the kitchen, and leaves a ring in the flour."); }),
                Option(T("Send them up"), () => { Gain(Scale() * 4); Ability(HON, -3); Fame(-6); return T("It is very quick. You change the sheets yourself."); }),
                Test(T("Water their horses with something strong"), "Wits", Ability(INT), 50, () => { Fame(5); Mood(8); return T("The horses are asleep before the riders are."); },
                    () => { Heal(-15); return G.dead != null ? "" : T("They were not fools. You lose two teeth."); })));

        // the sea
        Happening("cs-storm", () => 3 * Career("sea"),
            () => Scene(T("The sea gets up"), T("The sky goes green, then black. The mast is talking."),
                Test(T("Cut the mast away"), "Agility", Ability(AGI), 46, () => { Fame(6); Learn("skill", 3); return T("She rights herself, bald and alive."); },
                    () => { Heal(-22); return G.dead != null ? "" : T("It comes down on the wrong side, and on you."); }),
                Test(T("Run before it"), "Seamanship", Me().skill, 50, () => { Learn("skill", 5); return T("Three days later you are off a coast nobody aboard can name."); },
                    () =>
                    {
                        if (Chance(0.14)) { Die(C_ACCIDENT); return T("The sea takes all of you."); }
                        Heal(-15);
                        return G.dead != null ? "" : T("You are eleven when you start, and seven when it stops.");
                    }),
                Option(T("Pray"), () => { Ability(PIE, 2); if (Chance(0.06)) { Die(C_ACCIDENT); return T("Nobody answers."); } return T("It passes. You keep the promise you made for nearly a year."); })));
        Happening("cs-pirate", () => 1.8 * Career("sea"),
            () => Scene(T("A black sail"), T("She is fast, and she has already turned towards you."),
                Test(T("Fight at the rail"), "Arms", (Me().arms + Ability(BRA)) / 2.0, 48, () => { Gain(Scale() * 9); Fame(8); return T("You take her instead, and everything in her."); },
                    () => { Heal(-25); Gain(-Money() * 0.3); return G.dead != null ? "" : T("They take the cargo and leave you the boat."); }),
                Option(T("Join them"), () => { Job(OUTLAW); Me().Set(WANTED); Gain(Scale() * 6); Fame(-12); return T("The captain has a gold tooth and excellent manners. You sign."); }),
                Test(T("Outrun her"), "Seamanship", Me().skill, 48, () => { Learn("skill", 3); return T("You take the shoal channel. She does not."); },
                    () => { Gain(-Money() * 0.3); return T("She is faster."); })));
        Happening("cs-shore", () => 1.6 * Career("sea", 1),
            () => Scene(T("An unknown shore"), T("White sand, tall birds, and smoke from many fires. None of your charts have this."),
                Option(T("Land and trade"),
                    () =>
                    {
                        if (Chance(0.15)) { Heal(-30); return G.dead != null ? "" : T("It was the wrong gift. You leave quickly."); }
                        Gain(Scale() * 22); Fame(10); Deed(T("traded on an unknown shore"));
                        return T("Iron nails for black pearls. Everybody thinks they have robbed the other.");
                    }),
                Option(T("Chart it and go home"), () => { Fame(14); Learn("learn", 4); G.favour += 7; Deed(T("charted an unknown coast")); return T("There is a bay with your name on it now."); }),
                Option(T("Sail on and tell nobody"), () => { Mood(5); return T("You think of it sometimes, in winter."); })),
            90);

        // learning
        Happening("cl-dispute", () => 2.4 * Career("learning"),
            () => Scene(T("A public disputation"), T("Your opponent is famous, old and wrong."),
                Test(T("Take him apart"), "Learning", Me().learn, 54, () => { Fame(12); Learn("learn", 2); return T("He is gracious. His students are not."); },
                    () => { Fame(-7); Learn("learn", 3); return T("He was not wrong. It takes you a year to see why."); }),
                Test(T("Let him save his face"), "Charm", Ability(CHA), 40, () => { Fame(5); G.favour += 5; return T("He writes to three friends about you."); },
                    () => T("He does not notice that you did.")),
                Option(T("Fall ill that day"), () => { Fame(-3); return T("It is a common illness among scholars."); })));
        Happening("cl-corpse", () => 2.4 * (Me().occ == PHYSICIAN ? 1 : 0),
            () => Scene(T("What the body knows"), T("The gravedigger says there is one nobody will miss. It is against every law there is."),
                Option(T("Open it"),
                    () =>
                    {
                        Learn("skill", 9); Learn("learn", 4); G.crime += 1;
                        if (Chance(0.15)) return Caught(T("defiling the dead"), 1.3);
                        return T("The heart is not where the books say. Neither is anything else.");
                    }),
                Option(T("Send him away"), () => { Ability(PIE, 1); return T("You go back to the books, and begin to doubt them."); })));
        Happening("cl-patron", () => 2 * Career("learning", 1),
            () => Scene(T("A patron’s request"), T("He will pay for your work for ten years. He would only like his family tree to begin a little earlier."),
                Option(T("Find him a hero for an ancestor"), () => { Gain(Scale() * 20); Ability(HON, -5); G.favour += 6; return T("He is descended from three, by the time you are done."); }),
                Option(T("Refuse"), () => { Fame(6); Ability(HON, 3); return T("You are poorer, and quoted."); }),
                Option(T("Write exactly what you find"), () => { G.favour -= 8; Fame(9); return T("They were tanners. Honest ones, for the most part."); })),
            60);

        // magic
        Happening("cm-spirit", () => 2.6 * (Me().Has(GIFTED) && G.spells >= 4 ? 1 : 0),
            () => Scene(T("Something answers"), T("You asked a small question of the dark, and it leaned closer."),
                Test(T("Bind it"), "Intellect and craft", Ability(INT) * 0.6 + G.spells * 2, 52,
                    () => { G.spells += 3; Ability(INT, 2); return T("It gives you one true answer, then another, resentfully."); },
                    () => { Heal(-26); Strain(20); return G.dead != null ? "" : T("It lets you go. That is the only word for it."); }),
                Option(T("Close the circle"), () => { Strain(4); return T("The candles straighten. You sleep with the lamp lit."); }),
                Option(T("Ask it what it wants"),
                    () =>
                    {
                        Ability(KIN, 1);
                        if (Chance(0.5)) { G.spells += 2; return T("To be asked, it turns out."); }
                        Ability(PIE, -6); Mood(-12);
                        return T("It tells you. You wish it had not.");
                    })),
            14);
        Happening("cm-cure", () => 2 * (Me().Has(GIFTED) && G.spells >= 6 && MyAge() > 14 ? 1 : 0),
            () =>
            {
                var i = (SomeoneHere(q => q.ill > 0) != 0 ? SomeoneHere(q => q.ill > 0) : NONE);
                if (i == NONE) return null;
                return Scene(T("They come after dark"), T($"The family of {FullName(i)} carry them in on a door. The physicians have gone home."),
                    Test(T("Use the gift"), "Intellect and craft", Ability(INT) * 0.4 + G.spells * 2.2, 46,
                        () =>
                        {
                            P(i).ill = 0; P(i).health = 70; Bond(i, 60); Fame(10);
                            if (Chance(0.25)) G.suspect = G.suspect + 1;
                            return T($"{NameOf(i)} sits up and asks for soup.");
                        },
                        () => { Heal(-12); G.suspect = G.suspect + 1; return G.dead != null ? "" : T("It is not enough, and now they are afraid of you as well."); }),
                    Option(T("Say you cannot help"), () => { Ability(KIN, -2); Mood(-6); return T("They do not believe you. They thank you anyway."); }));
            });

        // service and court
        Happening("cv-master", () => 2.2 * Career("service"),
            () => Scene(T("Behind the door"), T("You were only bringing the wine. They did not hear you, and they said a name."),
                Option(T("Forget it"), () => { Ability(HON, 1); return T("You are very good at forgetting. It is most of the work."); }),
                Option(T("Tell the person they named"),
                    () =>
                    {
                        G.favour += 9;
                        if (Chance(0.3)) { Heal(-18); return G.dead != null ? "" : T("You are thanked, and one night beaten on the back stairs."); }
                        return T("You are thanked by someone who does not thank people.");
                    }),
                Option(T("Remember it"), () => { G.secrets++; return T("You pour the wine with a steady hand."); })));
        Happening("cv-seal", () => 2 * Career("service", 2),
            () => Scene(T("The seal"), T("The ruler is drunk, the treaty is terrible, and the seal is in your hand."),
                Option(T("Seal it"), () => { G.favour += 4; Ability(HON, -2); return T("You did as you were told. It is written on many tombs."); }),
                Test(T("Lose it until morning"), "Wits", Ability(INT), 50,
                    () =>
                    {
                        G.favour += 14; Fame(6); Deed(T("kept a bad treaty from being sealed"));
                        return T("In the morning the ruler reads it again, and then looks at you for a long time.");
                    },
                    () => { G.favour -= 14; return T("You are told to find it. Now."); }),
                Option(T("Change one word"), () => { G.secrets++; if (Chance(0.3)) return Caught("forgery", 1.6); G.favour += 6; return T("One word. Four villages stay where they were."); })),
            50);

        // thieves
        Happening("ch-share", () => 2.4 * Career("shadow"),
            () =>
            {
                var i = KnownHere(-50, 90) == NONE ? SomeoneHere(q => q.occ == THIEF || q.occ == OUTLAW || q.cls < TOWN) : KnownHere(-50, 90);
                if (i == NONE) return null;
                return Scene(T("The split"), T($"There should be ten coins each. {FullName(i)} has counted nine, twice, without looking at you."),
                    Option(T("Say so"),
                        () =>
                        {
                            Bond(i, -15); Fame(2);
                            if (Chance(0.25)) { Heal(-14); return G.dead != null ? "" : T("It comes to knives. You get your coin."); }
                            return T("The tenth coin was in a sleeve.");
                        }),
                    Option(T("Let it go, and remember"), () => { G.secrets++; return T("It is worth more than a coin."); }),
                    Option(T("Take the whole purse that night"), () => { Gain(Scale() * 4); Bond(i, -60); P(i).rival = G.id; return T("You are three valleys away by dawn."); }));
            });
        Happening("ch-kid", () => 1.8 * Career("shadow", 1),
            () => Scene(T("Small hands"), T("She is eight, she has your purse, and she nearly got away with it."),
                Option(T("Teach her properly"), () => { G.crime += 0.5; Mood(6); return T("She is better than you within the year."); }),
                Option(T("Find her a place in a kitchen"), () => { Ability(KIN, 2); return T("She steals from the kitchen, but she eats."); }),
                Option(T("Take the purse back"), () => T("She sticks out her tongue."))));

        // the land, the works and the road
        Happening("cf-wolf", () => 2 * Career("land"),
            () => Scene(T("Eyes by the fold"), T("Something has been at the sheep three nights running."),
                Test(T("Sit up with a spear"), "Courage", Ability(BRA), 44, () => { Gain(Scale()); Fame(4); return T("You sell the pelt and keep the teeth."); },
                    () => { Heal(-16); return G.dead != null ? "" : T("There were two of them."); }),
                Option(T("Pay the hunter"), () => { Gain(-Math.Min(Money(), Scale() * 0.5)); return T("He gets it on the second night."); }),
                Option(T("Bring the flock in"), () => { Strain(5); return T("You sleep beside the sheep until the moon changes."); })));
        Happening("cf-common", () => 2 * Career("land", 1),
            () => Scene(T("A fence across the common"), T("The lord’s men have enclosed the lower meadow. Forty families graze there."),
                Option(T("Pull it down at night"), () => { Fame(10); G.crime += 1; if (Chance(0.25)) return Caught(T("breaking enclosures"), 1); return T("In the morning it is a very fine bonfire."); }),
                Test(T("Find the old charter"), "Learning", Me().learn + 10, 44,
                    () => { Fame(14); Deed(T("saved the village common")); return T("It is in the church chest, under the mice. The fence comes down by law."); },
                    () => T("There is a charter. It says the opposite of what everyone remembers.")),
                Option(T("Take the lord’s coin to keep them quiet"), () => { Gain(Scale() * 6); Fame(-14); return T("You are given a new coat. You wear it indoors."); })),
            60);
        Happening("cp-seam", () => 2.4 * Career("pit"),
            () => Scene(T("Water in the works"), T("It is over the ankles, and it was not there an hour ago."),
                Option(T("Get everyone out"), () => { Fame(8); return T("The roof comes in behind the last of you."); }),
                Test(T("Shore it and dig on"), "Skill", Me().skill, 52, () => { Gain(Scale() * 5); return T("Behind the water is the richest seam anyone has seen."); },
                    () => { Heal(-24); if (G.dead == null && Chance(0.15)) Me().cond |= MAIMED; return G.dead != null ? "" : T("You are dug out on the second day."); }),
                Option(T("Run"), () => { Fame(-8); return T("You are first up the ladder. Everyone remembers who was first."); })));
        Happening("cw-song", () => 3 * Career("stage"),
            () => Scene(T("A song about someone important"), T("It is very funny, it rhymes, and he is sitting in the front row."),
                Test(T("Sing it"), "Charm", Ability(CHA), 52, () => { Fame(14); Gain(Scale() * 4); return T("He laughs first. After that everyone may."); },
                    () => { Heal(-12); G.favour -= 5; return G.dead != null ? "" : T("He does not laugh. His men are waiting by the stable."); }),
                Option(T("Change the name"), () => { Fame(3); return T("Everyone knows. He buys you a drink."); }),
                Option(T("Sing the one about the shepherdess"), () => { Gain(Scale()); return T("They throw small coins, politely."); })));
        Happening("pupil", () => G.pupil != NONE && Alive(G.pupil) && BodyAge(P(G.pupil)) > 17 ? 6 : 0,
            () =>
            {
                var i = G.pupil; G.pupil = NONE;
                return Scene(T($"{NameOf(i)} is ready"), T("There is nothing more you can teach. You both know it."),
                    Option(T("Send them off with your blessing"),
                        () =>
                        {
                            P(i).skill = Limit(P(i).skill + 30); P(i).learn = Limit(P(i).learn + 20); Bond(i, 30, "pupil"); Fame(6);
                            return T($"{NameOf(i)} will speak of you for the rest of their life.");
                        }),
                    Option(T("Keep them working for you"), () => { Gain(Scale() * 6); Bond(i, -20); return T("It is profitable. It is not kind."); }));
            });

        // those who rule in wartime
        Happening("k-dearth", () => Me().title == 3 && ProvOf(Me()).ration < 0.95 ? 6 : 0,
            () =>
            {
                var r = R(Me().tid);
                return Scene(T("Empty granaries"), T("The bakers have shut their doors, and the crowd has found out which windows are yours."),
                    Option(T("Open the royal stores"),
                        () =>
                        {
                            r.treasury -= 2500; Fame(14); r.stability = (float)(Math.Min(1, r.stability + 0.08)); var v = ProvOf(Me());
                            v.stock[0] = (float)(v.stock[0] + v.pop * 0.8);
                            return T("Bread is given out at the palace gate until the harvest.");
                        }),
                    Option(T("Fix the price of bread"), () => { Fame(5); r.stability = (float)(Math.Max(0, r.stability - 0.02)); return T("Bread is cheap now. There is not any."); }),
                    Option(T("Send in the guard"), () => { Fame(-14); r.stability = (float)(Math.Max(0, r.stability - 0.06)); return T("The square is empty by evening. Somebody washes the stones."); }));
            },
            14);
        Happening("story",
            () =>
            {
                var s = G.story;
                if (s == null || s.k == 0) return 0;
                if (s.d.who != NONE && !Alive(s.d.who)) { Say(T($"{NameOf(s.d.who)} is dead, and what lay between you is finished."), "bad"); G.story = null; return 0; }
                return Month() >= s.due ? 400 : 0;
            },
            NextStep,
            0);
        Story("map", () => 0.9, Someone(q => Grown(q) && q.cls < GENTRY),
            d => Scene(T("Half a map"), T("A dying sailor in the alehouse presses a scrap of hide into your hand. It shows a coast, a tower and the word SEVEN, torn through."),
                Option(T("Ask who has the other half"), () => { Later(1, Between(1, 3)); return T($"“{FullName(d.who)},” he says. “Do not trust {Pronoun(d.who).o}.”"); }),
                Option(T("Sell it to the next fool"), () => { Gain(Scale() * 1.5); return End(T("The next fool is delighted.")); })),
            d => Scene(T($"{NameOf(d.who)} has the other half"), T($"{Cap(Pronoun(d.who).s)} lays it on the table with one finger on the corner. “Half each,” {Pronoun(d.who).s} says."),
                Option(T("Agree"), () => { Later(2, 2, ("ally", 1)); Bond(d.who, 20); return T("You spit and shake on it."); }),
                Test(T("Take it in the night"), "Agility", Ability(AGI), 50, () => { Later(2, 1, ("ally", 0)); Bond(d.who, -70); G.crime++; return T("You are gone before the dog wakes."); },
                    () => { Heal(-12); Bond(d.who, -50); return G.dead != null ? "" : End(T("The dog was already awake.")); }),
                Option(T("Walk away"), () => End(T("You burn your half, and feel lighter.")))),
            d => Scene(T("The tower at low tide"), T("It stands where the map says, black and dripping. There are seven doors and one lamp."),
                Test(T("Try the seventh door"), "Wits", Ability(INT) + (d["ally"] != 0 ? 10 : 0), 50, () => { Later(3, 1); return T("It opens inwards, as if someone were expected."); },
                    () => { Heal(-20); if (G.dead != null) return ""; Later(3, 1, ("hurt", 1)); return T("It was the other seventh door. You get there bleeding."); }),
                Option(T("Follow the draught"),
                    () =>
                    {
                        if (Chance(0.7)) { Later(3, 1); return T("Cold air, then steps going down."); }
                        Heal(-15);
                        return G.dead != null ? "" : End(T("The tide comes in. You leave everything, and swim."));
                    })),
            d =>
            {
                var g = Scale() * Between(40, 160);
                return Scene(T("What was under the tower"),
                    T($"Seven chests. Six hold sand. The seventh holds {Coin(g)} in old gold{(d["ally"] != 0 ? T($", and {NameOf(d.who)} is very quiet behind you") : "")}."),
                    d["ally"] != 0 ? Option(T("Share it as you swore"),
                        () =>
                        {
                            Gain(g / 2.0); P(d.who).wealth += g / 2.0; Bond(d.who, 50); Fame(6); Deed(T("found the gold of the seven doors"));
                            return End(T($"Half is still more than either of you had ever seen. {NameOf(d.who)} weeps."));
                        }) : null,
                    d["ally"] != 0 ? Test(T("Strike first"), "Arms", (Me().arms + Ability(AGI)) / 2.0, 45,
                        () =>
                        {
                            var n = NameOf(d.who); Sim.Kill(d.who, C_MURDER); Gain(g); G.crime += 5; Strain(30); Ability(KIN, -8);
                            return End(T($"You carry it all up alone. You hear {n} for years afterwards."));
                        },
                        () => { Heal(-40); return G.dead != null ? "" : End(T("You were not the only one thinking it. You wake to an empty tower.")); }) : null,
                    d["ally"] == 0 ? Option(T("Take it and go"), () => { Gain(g); Fame(3); Deed(T("found the gold of the seven doors")); return End(T("It takes three journeys, and you tell a different lie at each inn.")); }) : null,
                    Option(T("Leave it where it is"), () => { Mood(12); Ability(PIE, 3); return End(T("Somebody went to great trouble to put it there. You put the lamp out.")); }));
            });
        Story("well", () => 0.8, Someone(q => Grown(q)),
            d => Scene(T("The body in the well"), T($"The pedlar has been missing since the fair. Now the water tastes wrong. Everyone is already looking at {FullName(d.who)}."),
                Option(T("Ask questions"), () => { Later(1, 1, ("guilty", Chance(0.5) ? 1 : 0), ("clue", 0)); return T("You begin with the rope, which is new."); }),
                Option(T("Let the bailiff see to it"), () => End(T("The bailiff sees to it, in his fashion.")))),
            d => Scene(T("What the neighbours saw"), T($"One saw a light. One heard a quarrel. {NameOf(d.who)} says {Pronoun(d.who).s} was asleep."),
                Test(T("Press the witness"), "Charm", Ability(CHA), 46,
                    () =>
                    {
                        Later(2, 1, ("clue", 1));
                        return d["guilty"] != 0 ? T($"It comes out slowly. The voice in the quarrel was {NameOf(d.who)}’s.") : T("It comes out slowly. The light was carried by a taller person.");
                    },
                    () => { Later(2, 1); return T("The door closes in your face."); }),
                Test(T("Look at the body"), "Learning", (Me().learn + Ability(INT)) / 2.0, 44,
                    () =>
                    {
                        Later(2, 1, ("clue", 1));
                        return d["guilty"] != 0 ? T($"In the fist is a button. {NameOf(d.who)}’s coat wants one.") : T("He was struck by a left hand. Your suspect is right-handed.");
                    },
                    () => { Later(2, 1); return T("You learn only that you have a weak stomach."); })),
            d => Scene(T("The village wants a name"),
                T($"The whole street is outside. {NameOf(d.who)} stands between two men with staves.{(d["clue"] != 0 ? (d["guilty"] != 0 ? T(" You are nearly sure of it.") : T(" You are nearly sure it was not so.")) : T(" You do not know."))}"),
                Option(T($"Say it was {NameOf(d.who)}"),
                    () =>
                    {
                        var n = NameOf(d.who); var g = d["guilty"]; Sim.Kill(d.who, C_EXEC); Fame(g != 0 ? 12 : 4);
                        if (g == 0) { Strain(25); Mood(-15); }
                        Deed(T($"gave evidence that hanged {n}"));
                        return End(g != 0 ? T($"{n} confesses on the ladder. The water is sweet again by spring.") : T($"{n} hangs. In summer the pedlar’s partner is taken two towns away, wearing his ring."));
                    }),
                Test(T("Speak for them"), "Charm and renown", Ability(CHA) * 0.7 + Me().rep * 0.4 + (d["clue"] != 0 ? 14 : 0), 50,
                    () =>
                    {
                        Bond(d.who, 80);
                        if (d["guilty"] == 0) { Fame(12); Deed(T("saved an innocent neighbour from the rope")); }
                        return End(d["guilty"] != 0 ? T($"They listen, and let go. That night {NameOf(d.who)} thanks you in a way that makes you cold.") : T("They listen. A week later the true killer is taken with the pedlar’s ring."));
                    },
                    () => { var n = NameOf(d.who); if (Chance(0.5)) Sim.Kill(d.who, C_MURDER); Fame(-6); return End(T($"They do not listen. {n} is dragged away.")); })));
        Story("book", () => Me().Has(LITERATE) ? 1.4 : 0, null,
            _ => Scene(T("The book without a title"), T("It comes in a crate of cheap psalters. The hand is beautiful, and the first line reads: do not lend me."),
                Option(T("Read it"), () => { Later(1, 2); Learn("learn", 3); return T("You read until the candle drowns."); }),
                Option(T("Give it to the clergy"), () => { Fame(4); return End(T("They thank you, and lock it in a room.")); }),
                Option(T("Sell it"), () => { Gain(Scale() * 5); return End(T("The buyer wears gloves.")); })),
            _ => Scene(T("The second reading"), T("The words are not the same as last time. There is a chapter about you."),
                Option(T("Read your chapter"), () => { Later(2, 3, ("deep", 1)); Strain(12); Ability(INT, 3); return T("It is accurate, and it is not finished."); }),
                Option(T("Copy out the useful parts"), () => { Later(2, 3); Learn("learn", 7); return T("Herbs, stars, and a way of setting bones that works."); }),
                Option(T("Burn it"), () => { Ability(PIE, 2); return End(T("It burns like any other book. You had expected something more.")); })),
            d => Scene(T("Three men and a warrant"), T("They know the title, though it has none. “Give it to us,” says the eldest, “and we were never here.”"),
                Option(T("Hand it over"), () => End(T("They wrap it in lead. The eldest looks sorry for you."))),
                Test(T("Deny everything"), "Wits", Ability(INT), 50, () => { Later(3, 4); return T("They search, and do not find it. It was on the table."); },
                    () => { G.suspect = G.suspect + 1; Gain(-Money() * 0.25); return End(T("They find it, and fine you, and write down your name.")); }),
                d["deep"] != 0 ? Option(T("Ask the book"), () => { Later(3, 2); G.secrets++; return T("It tells you the eldest’s secret. You say it aloud, and they leave."); }) : null),
            d => Scene(T("The last page"),
                d["deep"] != 0 ? T("Your chapter has one line left. It is waiting for you to write it.") : T("There is a blank page at the end, and a pen that was not there before."),
                Option(T("Write"),
                    () =>
                    {
                        if (!Me().Has(GIFTED) && Chance(0.5))
                        {
                            Me().Set(GIFTED); G.flags["knowsGift"] = 1; G.spells = 3; Deed(T("woke the gift through a nameless book"));
                            return End(T("The ink is warm. When you lift the pen, the lamps in the street are all alight."));
                        }
                        G.spells += 3; Learn("learn", 12); Ability(INT, 3);
                        return End(T("You write one true sentence. It thanks you, and closes."));
                    }),
                Option(T("Close it and bury it"), () => { Mood(8); Ability(PIE, 3); return End(T("Nothing grows there, but nothing dies either.")); })));
        Story("feud", () => (Class() >= FREE ? 0.9 : 0.3), Someone(q => Grown(q) && q.spouse != NONE && !Sim.Kin(q.i, G.id)),
            d => Scene(T("It begins with a dog"), T($"{FullName(d.who)} has killed your dog, or says it was a fox. Words are said in the street that cannot be taken back."),
                Option(T("Kill one of theirs"), () => { Bond(d.who, -40); Later(1, 3, ("heat", 2)); return T("It was only a goose. It does not stay only a goose."); }),
                Option(T("Demand payment before the reeve"), () => { Bond(d.who, -20); Later(1, 3, ("heat", 1)); return T("You are awarded four pence, which is not paid."); }),
                Option(T("Swallow it"), () => { Mood(-8); Ability(TEM, -2); return End(T("You bury the dog, and say good morning the next day. It is the hardest thing you do that year.")); })),
            d => Scene(T("The barn"), T($"Your hay burns on a still night. {NameOf(d.who)} brings a bucket, a little late."),
                Option(T("Burn theirs"), () => { G.crime += 2; Bond(d.who, -40); Later(2, 4, ("heat", d["heat"] + 2)); return T("It lights the whole valley. You can see your own hands."); }),
                Test(T("Prove it in court"), "Learning", (Me().learn + Ability(INT)) / 2.0, 46,
                    () => { Gain(Scale() * 6); Later(2, 5, ("heat", d["heat"])); return T("They pay for the hay. The judge asks you both to stop."); },
                    () => { Later(2, 3, ("heat", d["heat"] + 1)); return T("Nobody saw anything. Everybody knows."); }),
                Option(T("Carry the bucket back to them"),
                    () =>
                    {
                        if (Chance(0.5))
                        {
                            Bond(d.who, 60); Fame(8);
                            return End(T($"{NameOf(d.who)} looks at the bucket for a long time. In the spring there is new hay in your loft."));
                        }
                        Later(2, 4, ("heat", d["heat"]));
                        return T("The bucket is thrown after you.");
                    })),
            d => Scene(T("A knife at the fair"),
                d["heat"] > 2 ? T($"{NameOf(d.who)}’s people are waiting by the horse lines, and so are yours.") : T($"{NameOf(d.who)} steps in front of you with half the town watching."),
                Test(T("Fight"), "Arms", (Me().arms + Ability(STR)) / 2.0, 48,
                    () =>
                    {
                        if (Chance(0.4))
                        {
                            var n = NameOf(d.who); Sim.Kill(d.who, C_DUEL); G.crime += 3; Deed(T("ended a feud with a killing"));
                            return End(T($"{n} dies on the straw between the horses. It is over, and nobody has won."));
                        }
                        Fame(5);
                        return End(T("You have them on the ground, and you let them up. It is over after that."));
                    },
                    () =>
                    {
                        if (Chance(0.12)) { Die(C_MURDER); return T("You did not see the second knife."); }
                        Heal(-30);
                        return G.dead != null ? "" : End(T("You are carried home on a gate. Honour, it seems, is satisfied."));
                    }),
                Test(T("Offer peace before everyone"), "Charm", Ability(CHA) + 6, 46,
                    () =>
                    {
                        Bond(d.who, 70); Fame(14); Deed(T("made peace in an old feud"));
                        return End(T("You drink from one cup, both of you grimacing. Your grandchildren will not know why there is a feast that day."));
                    },
                    () => { Fame(-5); return End(T("They laugh, but the crowd does not. Somehow it cools after that.")); })));
        Story("blood", () => Class() < GENTRY && Class() > THRALL && MyAge() < 40 ? 0.45 : 0, null,
            _ => Scene(T("An old nurse"), T("She has walked nine days to look at your face. “You have his eyes,” she says. “The old lord’s. They told him you were born dead.”"),
                Option(T("Hear her out"), () => { Later(1, 2, ("real", Chance(0.4) ? 1 : 0)); return T("She has a christening spoon with a crest on it, wrapped in a stocking."); }),
                Option(T("Give her supper and send her home"), () => { Ability(KIN, 1); return End(T("She leaves the spoon on the table. You use it for salt.")); })),
            d => Scene(T("The spoon"), T("The crest belongs to a house that has a great deal of land and an heir who has a great deal of temper."),
                Test(T("Search the parish books"), "Learning", (Me().learn + Ability(INT)) / 2.0, 46,
                    () =>
                    {
                        Later(2, 3, ("know", 1));
                        return d["real"] != 0 ? T("There is a page cut out. It is cut out very neatly, on the day you were born.") : T("The dates do not fit, by almost a year. But only you have seen the book.");
                    },
                    () => { Later(2, 3); return T("The priest says the mice ate that year."); }),
                Option(T("Write to the house"), () => { Later(2, 2, ("warned", 1)); return T("No reply comes. Somebody does begin to follow you home."); }),
                Option(T("Say it aloud in the alehouse"), () => { Later(2, 2, ("warned", 1)); Fame(-2); return T("They call you “my lord” for a week, and throw bread."); })),
            d => Scene(d["warned"] != 0 ? T("Two men on the bridge") : T("The lawyer"),
                d["warned"] != 0 ? T("“The young lord,” one of them says, “would like there to be fewer lords.”") : T("He is thin, expensive and interested. He will take the case to the ruler’s own court."),
                d["warned"] != 0 ? Test(T("Fight"), "Arms", Me().arms + 8, 46, () => { Later(3, 2); return T("One goes into the river. The other tells you who paid him."); },
                    () =>
                    {
                        Heal(-35);
                        if (G.dead != null) return "";
                        if (Chance(0.5)) { Later(3, 3); return T("They leave you for dead. That was their mistake."); }
                        return End(T("You live. You decide that you are nobody’s child but your mother’s."));
                    }) : null,
                d["warned"] != 0 ? Test(T("Jump"), "Agility", Ability(AGI), 42, () => { Later(3, 3); return T("The water is very cold and very welcome."); },
                    () => { Heal(-20); return G.dead != null ? "" : End(T("You are fished out at the mill, and you let the matter drop.")); }) : null,
                d["warned"] == 0 ? Option(T($"Pay him ({Coin(Scale() * 8)})"),
                    () =>
                    {
                        if (Money() < Scale() * 8) return End(T("He looks at your shoes, and remembers another appointment."));
                        Gain(-Scale() * 8); Later(3, 4, ("law", 1));
                        return T("He begins by buying himself a hat.");
                    }) : null,
                d["warned"] == 0 ? Option(T("Let it lie"), () => End(T("You keep the spoon."))) : null),
            d => Scene(T("Before the ruler"), T("The hall is full. The young heir will not look at you. The ruler asks you, simply, who you are."),
                Test(T("Tell your story"), d["real"] != 0 ? "Charm, and the truth" : "Charm, and nerve",
                    Ability(CHA) * 0.6 + Me().rep * 0.3 + (d["real"] != 0 ? 22 : 4) + (d["know"] != 0 ? 8 : 0) + (d["law"] != 0 ? 8 : 0),
                    52,
                    () =>
                    {
                        var p = Me(); p.cls = Math.Max(p.cls, 6); p.land += Scale() * 60; Fame(20); G.favour += 12;
                        Deed(d["real"] != 0 ? T("was proved the lost child of a noble house") : T("convinced a court of noble birth"));
                        return End(d["real"] != 0 ? T("The old lord’s portrait is carried in and held beside you. Nobody speaks. You are given your name, and a share of the land.") : T("They believe you. In the night you take out the spoon, and wonder who the real child was."));
                    },
                    () =>
                    {
                        if (d["real"] == 0 && Chance(0.4)) return End(Caught(T("false claim to a noble name"), 1.2));
                        Fame(-10);
                        return End(T("The ruler sighs. You are given a small purse and shown the kitchen door."));
                    }),
                Option(T("Say that you are nobody"), () => { Mood(6); Gain(Scale() * 10); return End(T("The young heir closes his eyes. That evening a purse arrives, without a letter.")); })));
        Story("heist", () => Career("shadow") != 0 ? 4 : G.crime > 3 ? 1.5 : Me().cls < TOWN ? 0.3 : 0, Someone(q => Grown(q) && q.cls < CLERGY),
            d => Scene(T("The abbey plate"), T($"{FullName(d.who)} knows a mason who knows a drain. “In and out,” {Pronoun(d.who).s} says. “Gold cups. Asleep by nine, all of them.”"),
                Option(T("You are in"), () => { Bond(d.who, 15); Later(1, 2, ("ready", 0)); return T("You shake hands under the table."); }),
                Option(T("Not for any money"), () => End(T("You go home by the front street, where people can see you."))),
                Option(T("Warn the abbot"),
                    () =>
                    {
                        Bond(d.who, -80); P(d.who).rival = G.id; Fame(6); G.favour += 3; Gain(Scale() * 3);
                        return End(T("There are lanterns in the drain that night. You are thanked, and hated."));
                    })),
            d => Scene(T("Preparations"), T("There is one month until the feast day, when they all drink."),
                Test(T("Get hired in the kitchen"), "Charm", Ability(CHA), 42, () => { Later(2, 1, ("ready", 18)); return T("You learn every door, and gain a taste for their cheese."); },
                    () => { Later(2, 1); return T("They have enough cooks."); }),
                Option(T("Spend money on good tools"), () => { Gain(-Math.Min(Money(), Scale() * 2)); Later(2, 1, ("ready", 12)); return T("Oiled, wrapped, and silent."); }),
                Option(T("Trust to luck"), () => { Later(2, 1); return T("It has been good to you, on the whole."); })),
            d => Scene(T("The drain"), T("It is narrower than the mason said. Above you somebody is singing very badly."),
                Test(T("Go on"), "Agility and nerve", (Ability(AGI) + Ability(BRA)) / 2.0 + d["ready"] + G.secrets, 56,
                    () => { Later(3, 2, ("loot", Scale() * Between(30, 80))); G.crime += 4; return T("Eleven cups, two plates and a jewelled hand that gives you bad dreams."); },
                    () => { G.story = null; return Caught(T("robbing an abbey"), 1.8); }),
                Option(T("Turn back"), () => { Bond(d.who, -20); return End(T("Your partner calls you a name, and turns back too, faster.")); })),
            d => Scene(T("Selling it"), T($"The gold is too well known to sell. {NameOf(d.who)} wants to melt it. The buyer wants it whole, tomorrow, at the old mill."),
                Option(T("Melt it down and split it"),
                    () =>
                    {
                        Gain(d["loot"] * 0.4); P(d.who).wealth += d["loot"] * 0.4; Bond(d.who, 30);
                        return End(T("A great deal of beauty goes into the pot. A smaller amount of money comes out."));
                    }),
                Test(T("Meet the buyer"), "Wits", Ability(INT), 50,
                    () =>
                    {
                        Gain(d["loot"]); Fame(-2); Deed(T("robbed an abbey and was never caught"));
                        return End(T("He counts it out without a word. Years later you see the cups on a very high table."));
                    },
                    () => { G.story = null; return Caught(T("robbing an abbey"), 1.6); }),
                Option(T("Leave it on the altar one night"),
                    () => { Ability(PIE, 8); Mood(10); Strain(-15); Bond(d.who, -50); return End(T("It is called a miracle. You are the only one who knows how heavy it was.")); })));
        Story("bridge", () => S(Me().sett).kind < 3 && Me().rep > 5 && Me().title == 0 ? 1 : 0, null,
            _ => Scene(T("The ford"), T("Two children drowned at it this spring, and a carter. Everyone has always said there should be a bridge."),
                Option(T("Say you will see to it"), () => { Later(1, 2, ("fund", 0)); Fame(4); return T("You are surprised to hear yourself."); }),
                Option(T("Agree that there should"), () => End(T("Everyone goes on saying so.")))),
            _ =>
            {
                var c = Scale() * 10;
                return Scene(T("Stone costs money"), T("You have promises, a mule and a drawing."),
                    Option(T($"Give {Coin(c)} yourself"),
                        () =>
                        {
                            if (Money() < c) { Later(2, 6, ("fund", 5)); return T("You give what you have. It is not what you said."); }
                            Gain(-c); Later(2, 5, ("fund", 25));
                            return T("The first stone goes in with your coin under it.");
                        }),
                    Test(T("Go from door to door"), "Charm", Ability(CHA) + Me().rep * 0.2, 44,
                        () => { Fame(5); Later(2, 6, ("fund", 22)); return T("Pennies, eggs, a goat, and nine days of work from the miller."); },
                        () => { Later(2, 7, ("fund", 6)); return T("They are for the bridge. They are not for paying for it."); }),
                    Option(T("Petition the lord"), () => { Later(2, 9, ("fund", G.favour > 5 ? 28 : 8)); return T("A clerk writes it down, sighing."); }));
            },
            d => Scene(T("The river rises"), T("It has rained for eleven days. The middle pier is up, but the mortar is still wet."),
                Test(T("Work through the night with everyone"), "Strength", (Ability(STR) + Ability(DIL)) / 2.0 + d["fund"], 58,
                    () => { Later(3, 4, ("good", 1)); return T("At dawn the pier is there, and so are you, holding it."); },
                    () => { Heal(-12); if (G.dead != null) return ""; Later(3, 6, ("good", 0)); return T("It goes with a sound like a cough. You begin again, smaller."); }),
                Option(T("Pull back and wait"), () => { Later(3, 8, ("good", Chance(0.5) ? 1 : 0)); return T("You lie awake and listen to it."); })),
            d => Scene(T("Opening day"),
                d["good"] != 0 ? T("Three arches, and a stone with a hole in it where a name should go.") : T("It is made of wood, it leans, and you can walk across it with dry feet."),
                Option(T("Leave the stone blank"),
                    () =>
                    {
                        Fame(d["good"] != 0 ? 22 : 12); Mood(20); Ability(KIN, 2); var v = ProvOf(Me()); v.unrest = (float)(Math.Max(0, v.unrest - 0.03));
                        Deed(T("built a bridge where there had been only a ford"));
                        return End(T("They call it by your name anyway."));
                    }),
                Option(T("Have your name cut"),
                    () => { Fame(d["good"] != 0 ? 15 : 7); Deed(T("built a bridge, and put their name on it")); return End(T("The mason misspells it. It is there for ever.")); }),
                Option(T("Charge a toll"), () => { Gain(Scale() * 14); Fame(-10); return End(T("People use the ford.")); })));
    }
}
