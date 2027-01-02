namespace Lives.Play;

using static Lives.Engine.Defs;
using static Lives.Play.Words;
using Lives.Engine;

// Town councils, growing children, and the year’s seasons and feasts.
public static partial class Game
{
    public static readonly Dictionary<string, Policy> POLICY = new()
    {
        ["sweep"] = new("Clean wells and swept streets", 30, "Fewer people fall sick, for some years", () => { S(Me().sett).bld |= B_CLEAN; G.council!.liked += 4; return T("The dung heaps go out by cart. People complain about the smell of nothing."); }),
        ["bread"] = new("Cheap bread for the poor", 18, "Calms the streets", () =>
        {
            var z = S(Me().sett); z.unrest = (float)(Math.Max(0, z.unrest - 0.15)); G.council!.liked += 8;
            return T("The queue goes round the church twice, and it is a quiet queue.");
        }),
        ["watch"] = new("Pay a proper night watch", 24, "Order, and fewer thieves", () => { var z = S(Me().sett); z.unrest = (float)(Math.Max(0, z.unrest - 0.1)); G.council!.liked += 3; return T("They have lanterns, cudgels and new hats."); }),
        ["fair"] = new("Hold a great fair", 36, "Trade grows", () =>
        {
            Sim.Fair(Me().sett); G.council!.liked += 6; Fame(4);
            return T("Merchants come from four counties. One brings a camel.");
        }),
        ["school"] = new("Found a town school", 130, "Children learn to read", () =>
        {
            S(Me().sett).bld |= B_SCHOOL; G.council!.liked += 6; Fame(8); Deed(T($"founded a school at {SNAME[Me().sett]}"));
            return T("Thirty benches, one master, and a great deal of noise.");
        }),
        ["hospital"] = new("Found a hospital", 170, "The sick live more often", () =>
        {
            S(Me().sett).bld |= B_HOSPITAL; G.council!.liked += 9; Fame(10); Deed(T($"founded a hospital at {SNAME[Me().sett]}"));
            return T("There are twelve beds on the first day, and twenty people in them.");
        }),
        ["walls"] = new("Raise the walls", 150, "Harder to storm", () =>
        {
            var z = S(Me().sett); z.walls = Math.Min(5, z.walls + 1); G.council!.liked += 4; Fame(6);
            Deed(T($"raised the walls of {SNAME[Me().sett]}"));
            return T("Every household owes a week of carrying stone. Everyone will claim later to have done two.");
        }),
        ["skim"] = new("Pay yourself for your trouble", 0, "A third of the chest, and a secret", () =>
        {
            var c = G.council; var g = c.chest / 3.0; c.chest -= g; Gain(g); G.secrets++; c.skim = (c.skim) + 1; Ability(HON, -4);
            return T($"{Coin(g)} becomes \"sundry repairs\".");
        }),
    };

    /// <summary>What a town pays into the chest of its council in a month, in monthly wages. War damage (`dev`) takes up to six parts in ten away, as it does from workshops and harvests.</summary>
    public static double TownDues(Sett z) => z.pop / 900.0 * 0.6 * (1 - z.dev * 0.6);

    static void RegisterTowns()
    {
        Action("stand", "Standing", () => (G.council != null ? T("Stand for mayor") : T("Stand for the town council")),
            "You pay for ale, candles and a speech. The council holds the town chest.",
            p => MayStand(p) && (G.council == null || (G.council!.rank == 1 && Month() - G.council!.since > 23)) && !(Month() - (G.flags.Get("stood", -99)) < 10),
            _ =>
            {
                var c = StandCost();
                if (Money() < c) return T($"It would cost {Coin(c)} to be taken seriously.");
                Gain(-c); G.flags["stood"] = Month(); var q = StandOdds(Me());
                if (!Chance(q))
                {
                    Fame(-2); Mood(-7); var i = SomeoneHere(Grown);
                    if (i != NONE) Bond(i, -10);
                    return i != NONE ? T($"They choose {FullName(i)}. You shake hands, as one must.") : T("They choose somebody else.");
                }
                if (G.council != null)
                {
                    G.council!.rank = 2; G.council!.since = Month(); Fame(12); Deed(T($"became mayor of {SNAME[Me().sett]}"));
                    return T($"You are mayor of {SNAME[Me().sett]}. The chain is heavier than it looks.");
                }
                G.council = new Council { s = Me().sett, rank = 1, since = Month(), chest = 20 * Scale(), liked = 50 };
                Fame(6); Deed(T($"joined the council of {SNAME[Me().sett]}"));
                return T($"You have a seat on the council of {SNAME[Me().sett]}, a key to the chest, and a view of everything that is wrong.");
            },
            odds: StandOdds,
            cost: _ => StandCost());
        Action("policy", "Standing", "Spend from the town chest", "Wells, bread, a fair, a school, walls. A mayor always gets their way; a councillor must persuade.",
            p => Fit(p) && G.council != null,
            arg =>
            {
                string k = arg.Word; var c = G.council;
                if (!POLICY.TryGetValue(k, out var x)) return T("The clerk closes the book again.");
                var cost = CouncilCost(k);
                if (c.chest < cost) return T($"The chest holds {Coin(c.chest)}. This would take {Coin(cost)}.");
                if (k != "skim" && c.rank < 2 && !Try(Ability(CHA) * 0.6 + c.liked * 0.5, 48)) return T("The vote is lost by one hand, and you know whose.");
                c.chest -= cost;
                return x.Run();
            },
            need: "policy");
        Action("unseat", "Standing", "Leave the council", "Hand back the key.",
            p => Fit(p) && G.council != null,
            _ => { G.council = null; Strain(-10); return T("You hand back the key. You sleep until noon."); });
        Happening("tc-bribe", () => 2.2 * OnCouncil(1),
            () =>
            {
                var g = Scale() * 5;
                return Scene(T("A gift from the tanners"), T($"They would like to move upstream of the wells. They have brought {Coin(g)} and a very good ham."),
                    Option(T("Take it, and vote yes"), () => { Gain(g); G.secrets++; CouncilLikes(-10); return T("The ham is excellent. The water is not."); }),
                    Option(T("Send it back"), () => { CouncilLikes(5); Ability(HON, 2); return T("You keep thinking about the ham."); }),
                    Option(T("Read their letter aloud in the square"),
                        () =>
                        {
                            CouncilLikes(12); Fame(4); var i = SomeoneHere(Grown);
                            if (i != NONE) Bond(i, -45, "enemy");
                            return T("There is laughter, and one person who does not laugh.");
                        }));
            },
            40);
        Happening("tc-riot", () => (S(Me().sett).unrest > 0.35 ? 5 : 0.8) * OnCouncil(1),
            () => Scene(T("A crowd at the hall"), T("It started over the price of bread. Now it has torches, and it knows your name."),
                Test(T("Go out and speak"), "Courage and charm", (Ability(CHA) + Ability(BRA)) / 2.0, 52,
                    () => { CouncilLikes(15); Fame(6); S(Me().sett).unrest *= 0.6f; return T("You talk for an hour in the rain. They go home, mostly to argue with one another."); },
                    () => { Heal(-18); CouncilLikes(-6); return G.dead != null ? "" : T("Somebody has a good arm and half a brick."); }),
                Option(T("Open the chest"), () => { G.council!.chest *= 0.4; CouncilLikes(10); S(Me().sett).unrest *= 0.7f; return T("It costs more than half of what the town owns. Nothing burns."); }),
                Option(T("Call out the watch"),
                    () =>
                    {
                        CouncilLikes(-14); S(Me().sett).unrest *= 0.8f;
                        return T("It is over in ten minutes. There are two bodies by the fountain, and it is never quite over again.");
                    }),
                Option(T("Leave by the kitchen"), () => { CouncilLikes(-20); Fame(-6); return T("A child sees you go, and tells everyone, for years."); })),
            30);
        Happening("tc-bridge", () => 1.6 * OnCouncil(1),
            () => Scene(T("The old bridge"), T("The mason says one more flood. He said that before the last flood too."),
                Option(T("Rebuild it now"), () => { G.council!.chest *= 0.6; CouncilLikes(5); Fame(3); return T("The flood comes in March and goes round it, grumbling."); }),
                Option(T("Prop it up"),
                    () =>
                    {
                        if (Chance(0.45)) { CouncilLikes(-22); return T("It goes in the night, with a carter and two mules. His widow comes to every meeting."); }
                        return T("It holds. You never walk on it.");
                    }),
                Option(T("Charge a toll for it"), () => { G.council!.chest += 14 * Scale(); CouncilLikes(-9); return T("People wade."); })),
            60);
        Happening("tc-guild", () => 1.8 * OnCouncil(1),
            () => Scene(T("Masters and journeymen"), T("The journeymen want a shorter day. The masters want them whipped. Both are sitting in your hall, at opposite ends."),
                Option(T("Side with the masters"),
                    () =>
                    {
                        Gain(Scale() * 3); CouncilLikes(-7); S(Me().sett).unrest += 0.08f;
                        return T("The masters send wine. The journeymen send nothing, and are polite in the street.");
                    }),
                Option(T("Side with the journeymen"), () => { CouncilLikes(9); G.favour -= 2; return T("Work stops an hour before sunset. The river fills with swimmers."); }),
                Test(T("Lock the doors until they agree"), "Wits", Ability(INT), 50, () => { CouncilLikes(14); Fame(5); return T("It takes until dawn and all of the cheese."); },
                    () => { CouncilLikes(-4); return T("By dawn they agree on one thing, which is you."); })),
            50);
        Happening("tc-stranger", () => (S(Me().sett).inf[1] > 0 ? 6 : 0) * OnCouncil(1),
            () => Scene(T("Ships in the plague year"), T("There are families on the quay from a town that no longer answers letters."),
                Option(T("Turn them away"), () => { CouncilLikes(4); Ability(KIN, -6); Mood(-10); return T("They sit there until dark, and in the morning they are gone. You do not ask which way."); }),
                Option(T("Put them in the old barns for forty days"),
                    () => { G.council!.chest *= 0.8; Fame(5); Ability(KIN, 2); return T("You bring the bread yourself, and leave it at the line. Most of them walk out in spring."); }),
                Option(T("Let them in"), () => { var z = S(Me().sett); z.inf[1] = (int)(z.inf[1] + 3); CouncilLikes(-10); Ability(KIN, 4); return T("Some of them were well."); })),
            24);
        Happening("tc-audit", () => (G.council != null ? 1.2 * G.council.skim : 0),
            () => Scene(T("The other key"), T("An old clerk has been adding up \"sundry repairs\". He is very sorry to trouble you."),
                Option(T("Pay it all back"),
                    () =>
                    {
                        var c = Math.Min(Money(), Scale() * 12); Gain(-c); G.council!.chest += c; G.council!.skim = 0;
                        return T("He writes it down as a gift. He is not sure whose.");
                    }),
                Test(T("Blame the last man"), "Wits", Ability(INT), 58, () => { G.council!.skim = 0; Ability(HON, -3); return T("The last man is dead, which helps."); },
                    () =>
                    {
                        G.council = null; Fame(-22);
                        if (Chance(0.5)) { Me().Set(JAILED); G.jail = 8; return T("He has kept the receipts. You are sent down for eight months."); }
                        return T("He has kept the receipts. You lose the seat, and a good many friends.");
                    }),
                Option(T("Offer him a share"),
                    () => { G.secrets++; Gain(-Math.Min(Money(), Scale() * 3)); return T("He thinks for a long time, and then he asks whether it could be in kind. His roof leaks."); })),
            30);
        ChildHappening("kd-lie", 5, 11, 1.4,
            (i, n) => Scene(T($"{n} has told a lie"), T("It is a good one, with a dog in it. You would have believed it, but you have no dog."),
                Option(T("Punish it"), () => { ShapeChild(i, HON, 8); Bond(i, -8); return T($"{n} does not lie again, or gets better at it."); }),
                Option(T("Ask what happened to the dog"), () => { ShapeChild(i, INT, 5); ShapeChild(i, CHA, 4); Bond(i, 12); Mood(6); return T("The dog went to sea. It is an admiral now."); }),
                Option(T("Tell one back"), () => { ShapeChild(i, CHA, 7); ShapeChild(i, HON, -5); Bond(i, 8); return T("You are both very serious about it. It lasts until bedtime."); })));
        ChildHappening("kd-bully", 6, 13, 1.4,
            (i, n) => Scene(T($"{n} comes home with a split lip"), T("It is the miller’s boys again."),
                Option(T($"Teach {n} to hit back"),
                    () => { ShapeChild(i, BRA, 8); P(i).arms = Limit(P(i).arms + 8); Bond(i, 8); return T("The miller comes round, very angry, with a boy who has a split lip."); }),
                Option(T("Go and speak to the miller"), () => { Bond(i, -4); Fame(2); return T($"It stops. {n} would rather it had stopped some other way."); }),
                Option(T("Say that it will pass"), () => { ShapeChild(i, BRA, -5); ShapeChild(i, KIN, 3); Bond(i, -10); return T("It does pass. It takes four years."); })));
        ChildHappening("kd-gift", 7, 14, 1.3,
            (i, n) => Scene(T($"{n} is good at something"), T($"{n} has drawn the whole street on the barn door in charcoal, with everyone’s faces right."),
                Option(T("Find a teacher"),
                    () =>
                    {
                        Gain(-Math.Min(Money(), Scale() * 1.5)); P(i).skill = Limit(P(i).skill + 15); ShapeChild(i, INT, 5); Bond(i, 14);
                        return T("The teacher asks who did this, and then asks again.");
                    }),
                Option(T("Say that it is well done"), () => { Bond(i, 16); Mood(5); return T($"{n} pretends not to have heard, and is unbearable for a week."); }),
                Option(T("Have the door scrubbed"), () => { ShapeChild(i, DIL, 6); Bond(i, -14); return T("You can still see it, faintly, when it rains."); })),
            60);
        ChildHappening("kd-death", 5, 12, 1,
            (i, n) => Scene(T("A question at bedtime"), T($"“Will you die?” says {n}, as if asking about the weather."),
                Option(T("Yes, but not for a long time"), () => { Bond(i, 8); return T("“How long?” You settle on a hundred years. It seems to be enough."); }),
                Option(T("Everyone does"), () => { ShapeChild(i, PIE, 5); ShapeChild(i, INT, 3); return T($"{n} thinks, and then asks about the cat."); }),
                Option(T("No"), () => { Bond(i, 12); Ability(HON, -1); return T($"{n} sleeps at once. You do not."); })),
            80);
        ChildHappening("kd-love", 14, 19, 1.4,
            (i, n) => Scene(T($"{n} has been climbing out of the window"), T("You know because there is a boot in the rosemary. You also know whose house is at the end of that lane."),
                Option(T("Nail it shut"), () => { Bond(i, -16); return T("There is a second window. You learn about it in June."); }),
                Option(T("Leave the door unbolted"), () => { Bond(i, 16); P(i).mood = Limit(P(i).mood + 10); return T("Neither of you ever says a word about it."); }),
                Option(T("Wait in the rosemary"), () => { Bond(i, 3); Mood(7); return T($"“Good evening,” you say. {Cap(HeOrShe(i))} screams loud enough to wake the priest."); })),
            50);
        ChildHappening("kd-quarrel", 17, 34, 1.3,
            (i, n) => Scene(T($"{n} says it at last"), T($"“I am not going to be you.” The bread is still in {(P(i).Has(FEMALE) ? "her" : "his")} hand."),
                Option(T("Good"), () => { Bond(i, 18); Mood(3); return T($"{n} had prepared for every answer but that one."); }),
                Option(T("Show the door"), () => { Bond(i, -45); Strain(9); return T("It is a fortnight before either of you walks down the other’s side of the street."); }),
                Option(T("Offer more say in the house"), () => { Bond(i, 10); Ability(AMB, -3); return T($"{n} rearranges the whole barn. It is, annoyingly, better."); })),
            60);
        ChildHappening("kd-debt", 18, 40, 1.1,
            (i, n) =>
            {
                var g = Scale() * 5;
                return Scene(T($"{n} owes money"), T($"It was a sure thing, and then it was {Coin(g)}. There is a man at the gate who is in no hurry."),
                    Option(T("Pay the man"),
                        () =>
                        {
                            if (Money() < g) { Bond(i, -5); return T("You turn out every pot in the house. It is not enough, and he takes the bed as well."); }
                            Gain(-g); Bond(i, 15); ShapeChild(i, AMB, -3);
                            return T($"{n} promises. You have heard that promise before, in your own voice.");
                        }),
                    Option(T("Let them settle it alone"), () => { P(i).wealth *= 0.4; Bond(i, -14); ShapeChild(i, DIL, 8); return T($"{n} works two winters at the tannery, and never bets again."); }),
                    Test(T("Talk to the man at the gate"), "Wits", Ability(INT), 52, () => { Gain(-g * 0.3); Bond(i, 12); return T("He takes a third and a chicken. You find that you quite like him."); },
                        () => { Gain(-Math.Min(Money(), g * 1.2)); return T("He adds a fifth for the conversation."); }));
            },
            80);
        Happening("y-snow", () => 2 * InMonths(11, 0, 1),
            () => Scene(T("Snowed in"), T("The door opens on a wall of white. There are nine days of bread, and all of you."),
                Option(T("Tell stories"),
                    () =>
                    {
                        Mood(8); Strain(-8);
                        foreach (int i in Children(G.id)) { if (Alive(i)) Bond(i, 6); }
                        return T("By the sixth day you are making them up, and they are better.");
                    }),
                Option(T("Dig to the neighbours"), () => { Heal(-4); Fame(4); return G.dead != null ? "" : T("They had four days of bread. Nobody mentions what would have happened."); }),
                Option(T("Mend everything in the house"), () => { Ability(DIL, 2); Gain(Scale() * 0.4); return T("When it thaws you own eleven good chairs."); })),
            40);
        Happening("y-flood", () => 1.4 * InMonths(2, 3),
            () => Scene(T("The river is in the kitchen"), T("It came politely, under the door, at about three in the morning."),
                Option(T("Save the animals"), () => { Heal(-7); return G.dead != null ? "" : T("You are up to the chest in it, holding a goat, who is furious."); }),
                Option(T("Save the money"), () => { Mood(-6); return T("You save every penny. The children talk about the goat for years."); }),
                Option(T("Take the whole street onto your roof"), () => { Fame(8); Gain(-Math.Min(Money(), Scale())); return T("There are fourteen of you up there. Somebody has brought a flute."); })),
            90);
        Happening("y-swallow", () => 1.6 * InMonths(3, 4),
            () => Scene(T("Swallows"), T("They have built over your door again, exactly where everyone must walk."),
                Option(T("Leave them"), () => { Mood(7); return T("You all use the back door until August."); }),
                Option(T("Move the nest"), () => { Mood(-3); return T("They build it back by Thursday."); })),
            70);
        Happening("y-harvest", () => 2 * InMonths(7, 8),
            () => Scene(T("Rain coming"), T("The barley is cut and lying, and the sky over the hill has gone the colour of slate."),
                Option(T("Work through the night"), () => { Gain(Scale() * 1.2); Heal(-5); return G.dead != null ? "" : T("The last cart goes under the roof with the first drops."); }),
                Option(T("Bring in the widow’s field first"),
                    () =>
                    {
                        Fame(7); Ability(KIN, 2); Gain(-Math.Min(Money(), Scale() * 0.4));
                        return T("You lose a third of your own. She leaves eggs on your step until the day she dies.");
                    }),
                Option(T("Trust the wind"),
                    () =>
                    {
                        if (Chance(0.5)) { Mood(9); return T("It blows over. You try not to look clever."); }
                        Gain(-Math.Min(Money(), Scale() * 1.4));
                        return T("It does not blow over.");
                    })),
            34);
        Happening("y-pig", () => 1.7 * InMonths(10, 11),
            () => Scene(T("Killing the pig"), T("You should not have named it."),
                Option(T("Do it quickly"), () => { Gain(Scale() * 0.6); return T("There is bacon until March. Nobody says the name."); }),
                Option(T("Buy bacon instead"), () => { Gain(-Math.Min(Money(), Scale() * 0.7)); Mood(6); return T("The pig lives to be very old, and enormous, and rude."); }),
                Option(T("Ask the neighbour to do it"), () => { Bond(SomeoneHere(Grown), 4); return T("You do theirs. It is an old arrangement, and a kind one."); })),
            60);
        Happening("y-dream", () => 0.9 * Ordinary(),
            () => Scene(T("The same dream"), T("There is a house with one more door than it should have. Tonight you have your hand on the latch."),
                Option(T("Open it"), () => { Mood(Pick(10, -8)); Ability(INT, 1); return T("Everyone you have lost is at a table, and they look up. One chair is pulled out. You wake."); }),
                Option(T("Turn round"), () => { Strain(-5); return T("You never have it again, and you miss it."); })),
            300);
        Happening("y-tooth", () => 1.2 * Ordinary(),
            () => Scene(T("A tooth"), T("It has been all of your thoughts since Sunday."),
                Option(T("Go to the smith"), () => { Heal(-3); Strain(-6); return G.dead != null ? "" : T("He has the tongs, the arms, and a kind of tact. It is over by the time you say no."); }),
                Option(T("Cloves and patience"), () => { Strain(7); return T("It stops by itself in a month. You are not the same person."); }),
                Option(T("Offer it to the saint"),
                    () =>
                    {
                        Ability(PIE, 2);
                        if (Chance(0.3)) { Mood(12); return T("It falls out during the blessing. You are a small local wonder."); }
                        Heal(-6);
                        return G.dead != null ? "" : T("The saint has other people to see.");
                    })),
            90);
        Happening("y-letter", () => 1.2 * Ordinary() * (Me().Has(LITERATE) ? 1 : 0),
            () => Scene(T("A letter for someone else"), T("It is addressed to a person who lived in your house forty years ago. It is a proposal."),
                Option(T("Read it to the end"), () => { Mood(6); return T("It says: I will wait at the mill every Sunday until you answer."); }),
                Test(T("Find them"), "Wits", Ability(INT), 48,
                    () => { Mood(16); Fame(4); return T("She is seventy. She reads it standing up. “The fool,” she says, and asks you to fetch her shoes."); },
                    () => T("Nobody remembers. You go to the mill one Sunday, just to look.")),
                Option(T("Burn it"), () => T("It was private."))),
            400);
        Happening("y-race", () => 1.4 * InMonths(4, 5, 6),
            () => Scene(T("A wager"), T("It is agreed, late, in the tavern, that you cannot swim the river and back."),
                Test(T("Swim it"), "Strength", Ability(STR), 46, () => { Gain(Scale() * 1.5); Fame(5); Mood(10); return T("You touch the far bank, make a rude gesture, and swim home."); },
                    () => { Heal(-15); return G.dead != null ? "" : T("They fish you out by the hair a mile down."); }),
                Option(T("Bet on someone else"),
                    () => { var g = Scale(); if (Chance(0.5)) { Gain(g); return T($"They do it. {Coin(g)} is yours."); } Gain(-Math.Min(Money(), g)); return T("They do half of it."); }),
                Option(T("Agree that you cannot"), () => T("It is the wisest thing said that evening, and nobody hears it."))),
            60);
        Happening("y-graves", () => MyAge() > 30 && Ordinary() != 0 ? 1 : 0,
            () => Scene(T("The churchyard"), T("You came to pull the weeds. You notice that you know more people here than in the street."),
                Option(T("Say all the names"), () => { Ability(PIE, 2); Strain(-6); Mood(3); return T("It takes most of the afternoon. You leave out nobody, even the ones you did not like."); }),
                Option(T("Pick your own spot"), () => { Mood(4); return T("Under the yew, near the wall, with a view of the road. It is good to have it settled."); }),
                Option(T("Go home to the living"), () => { Mood(7); Strain(-3); return T("You buy a cake on the way."); })),
            120);
    }

    static void CouncilMonth()
    {
        var c = G.council;
        if (c == null) return;
        var p = Me(); var z = S(p.sett);
        if (p.sett != c.s || p.title != 0 || p.army != 0 || p.Has(JAILED))
        {
            G.council = null; Say(T("Your seat on the council has gone to somebody else."), "news");
            return;
        }
        c.chest += TownDues(z) * Scale() * (c.rank > 1 ? 1.15 : 1);
        c.liked = Limit(c.liked + (z.unrest > 0.5 ? -0.8 : 0) + (50 - c.liked) * 0.01, 0); Gain(Scale() * (c.rank > 1 ? 0.8 : 0.3));
        if (Chance(0.3)) Strain(1);
        if (Month() - c.since > 0 && (Month() - c.since) % 36 == 0)
        {
            if (Chance(Odds(c.liked * 0.7 + p.rep * 0.3 + Ability(CHA) * 0.2, 48)))
            {
                Fame(3);
                Say(T($"{SNAME[c.s]} votes again, and keeps you as {(c.rank > 1 ? "mayor" : T("a councillor"))}."), "good");
            }
            else
            {
                bool m = c.rank > 1; G.council = null; Mood(-8);
                Say(T($"{SNAME[p.sett]} votes again, and chooses someone else. You are no longer {(m ? "mayor" : T("on the council"))}."), "bad");
            }
        }
    }
}
