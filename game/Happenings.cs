namespace Lives.Play;

using static Lives.Engine.Defs;
using static Lives.Play.Words;
using Lives.Engine;

// Things that happen to the player and ask for a choice, from childhood to old age.
public static partial class Game
{
    static void RegisterHappenings()
    {
        OwnHappening(); GeneralHappening();
        // childhood
        Happening("c-frog", () => MyAge() > 4 && MyAge() < 10 ? 3 : 0,
            () => Scene(T("The mill pond"), T("The older children dare you to walk the wet beam over the mill race."),
                Test(T("Walk it"), "Agility", Ability(AGI), 42, () => { Fame(2); Ability(BRA, 2); Mood(8); return T("You touch the far post and walk back with your arms out like a king."); },
                    () => { Heal(-14); return T("You go in. A miller’s boy hauls you out by the hair."); }),
                Option(T("Say it is stupid"), () => { Ability(INT, 1); return T("They laugh, but nobody else tries it either."); }),
                Option(T("Push the loudest one in"), () => { Ability(TEM, 2); Ability(BRA, 1); return T("You are whipped for it. It was worth it."); })));
        Happening("c-tale", () => MyAge() > 5 && MyAge() < 13 ? 3 : 0,
            () => Scene(T("A story by the fire"), T("An old soldier, drunk and kind, tells you about the world beyond the hills."),
                Option(T("Ask about the battles"), () => { Ability(BRA, 2); return T("You dream of banners."); }),
                Option(T("Ask about the far cities"), () => { Ability(INT, 2); return T("You draw the towers in the ash with a stick."); }),
                Option(T("Ask what became of his friends"), () => { Ability(KIN, 2); return T("He is quiet a long time, then puts a hand on your head."); })));
        Happening("c-bully", () => MyAge() > 5 && MyAge() < 14 ? 3 : 0,
            () =>
            {
                var i = SomeoneHere(q => BodyAge(q) < 16 && BodyAge(q) > 5);
                if (i == NONE) return null;
                return Scene(T($"{NameOf(i)} takes your bread"), T($"{NameOf(i)} is bigger than you, and has done it three days running."),
                    Test(T("Fight"), "Strength", Ability(STR), 50, () => { Bond(i, -10); Ability(BRA, 2); Fame(2); return T("It does not happen a fourth time."); },
                        () => { Heal(-6); Bond(i, -12); Ability(BRA, 1); return T("You lose a tooth, but not your pride."); }),
                    Test(T("Make a friend of them"), "Charm", Ability(CHA), 46, () => { Bond(i, 35); return T($"You bring two pieces the next day. {NameOf(i)} does not know what to say."); },
                        () => { Bond(i, -5); return T("They take both pieces."); }),
                    Option(T("Tell a grown-up"), () => { Bond(i, -20); return T("They are beaten for it, and look at you all the while."); }));
            });
        Happening("c-letters", () => MyAge() > 6 && MyAge() < 13 && !Me().Has(LITERATE) ? 2.5 : 0,
            () => Scene(T("Marks on a page"), T($"A travelling {FAITH[Me().faith][1]} sees you staring at a book and offers to teach you for as long as the rain lasts."),
                Option(T("Learn every letter you can"),
                    () =>
                    {
                        Learn("learn", 8 + Round(Ability(INT) / 12.0));
                        if (Me().learn > 14) Me().Set(LITERATE);
                        return Me().Has(LITERATE) ? T("By the time the sky clears, you can read.") : T("You learn half the letters, and your own name.");
                    }),
                Option(T("Ask to hear the holy stories instead"), () => { Ability(PIE, 5); return T("You remember them all your life."); }),
                Option(T("Slip away to play"), () => { Mood(6); Ability(AGI, 1); return T("The puddles are excellent."); })),
            200);
        Happening("c-help", () => MyAge() > 7 && MyAge() < 14 && MyParent() != NONE ? 3 : 0,
            () =>
            {
                var q = MyParent();
                return Scene(T("Help at home"), T($"Your {KinWord(q)} is worn out, and there is twice the work there should be."),
                    Option(T("Work beside them until dark"), () => { Bond(q, 14); Ability(DIL, 3); Strain(5); return T($"Your {KinWord(q)} says nothing, and gives you the bigger bowl."); }),
                    Option(T("Do your share and no more"), () => T("Fair is fair.")),
                    Option(T("Hide in the hayloft"), () => { Bond(q, -8); Ability(DIL, -3); Mood(4); return T("You sleep very well."); }));
            });
        Happening("c-gift", () => MyAge() > 7 && Me().Has(GIFTED) && G.flags["knowsGift"] == 0 ? 30 : 0,
            () => Scene(T("The candle"), T("You are cold and angry, and you look at the dead candle, and it lights."),
                Option(T("Tell your family"),
                    () =>
                    {
                        G.flags["knowsGift"] = 1; var q = MyParent();
                        if (q != NONE) Bond(q, P(q).Attr(PIE) > 60 ? -15 : 10);
                        return T("They make you swear never to do it where others can see.");
                    }),
                Option(T("Tell nobody"), () => { G.flags["knowsGift"] = 1; G.secrets++; Strain(8); return T("You blow it out. You light it again. You blow it out."); }),
                Option(T("Try it again, bigger"), () => { G.flags["knowsGift"] = 1; G.spells += 2; Heal(-8); return T("Half the thatch burns. Everyone blames the lamp."); })),
            999);
        Happening("c-pet", () => MyAge() > 4 && MyAge() < 13 ? 2 : 0,
            () => Scene(T("A starving dog"), T("It follows you home and lies down across the door."),
                Option(T("Keep it"), () => { Mood(12); G.flags["dog"] = Month(); Ability(KIN, 1); return T("You call it Bramble."); }),
                Option(T("Drive it off"), () => { Mood(-4); return T("It looks back twice."); })),
            999);
        Happening("dogdies", () => G.flags["dog"] != 0 && Month() - G.flags["dog"] > 110 ? 4 : 0,
            () =>
            {
                G.flags["dog"] = 0;
                return Scene(T("The old dog"), T("It did not get up this morning. It had been with you more than nine years."),
                    Option(T("Bury it under the apple tree"), () => { Mood(-8); Ability(KIN, 1); return T("You sit there until the light goes."); }),
                    Option(T("Get on with the day"), () => { Mood(-5); return T("There is work to do."); }));
            },
            999);

        // youth and love
        Happening("y-love", () => MyAge() > 14 && MyAge() < 40 && Me().spouse == NONE && Me().lover == NONE && !Me().Has(VOW) ? 2.6 : 0,
            () =>
            {
                var i = SomeoneHere(q => (q.Has(FEMALE)) != (IsF()) && q.spouse == NONE && q.folk == Me().folk && Math.Abs(BodyAge(q) - MyAge()) < 9 && BodyAge(q) > 15 && !Sim.Kin(q.i, G.id));
                if (i == NONE) return null;
                return Scene($"{FullName(i)}",
                    T($"You have seen {Pronoun(i).o} before, at the market and at the feast days. Today {Pronoun(i).s} looks back. {Cap(Pronoun(i).s)} is {AgeOf(P(i))}, {A(OCC[P(i).occ])}, {Describe(i)}."),
                    Test(T("Go and speak"), "Charm", Ability(CHA), 44,
                        () =>
                        {
                            Bond(i, 32); Mood(12); Me().lover = i; P(i).lover = G.id;
                            return T($"You talk until the bells ring for evening. You are in love, and so is {Pronoun(i).s}.");
                        },
                        () => { Bond(i, 4); Mood(-3); return T("You say something about the weather. You will think about it for weeks."); }),
                    Option(T("Send a small gift"), () => { Gain(-Math.Min(Money(), Scale() * 0.3)); Bond(i, 18); return T($"{NameOf(i)} wears the ribbon on the next feast day."); }),
                    Option(T("Look away"), () => { Mood(-2); return T("The moment goes by."); }));
            },
            10);
        Happening("y-match", () => MyAge() > 16 && MyAge() < 34 && Me().spouse == NONE && MyParent() != NONE && !Me().Has(VOW) ? 2.2 : 0,
            () =>
            {
                var i = First(Matches(G.id).Where(j => Math.Abs(P(j).cls - Class()) < 2));
                if (i == NONE) return null;
                var q = MyParent();
                return Scene(T("Your family has found a match"),
                    T($"Your {KinWord(q)} has spoken with the family of {FullName(i)}, {AgeOf(P(i))}, {A(OCC[P(i).occ])} of {SNAME[P(i).sett]}. {Cap(Pronoun(i).s)} is said to be {Describe(i)}."),
                    Option(T("Accept"),
                        () =>
                        {
                            Bond(q, 15); Bond(i, 12); var s = Me().sett; Sim.Wed(G.id, i);
                            if (Me().sett != s && Me().title == 0) Say(T($"You go to live in {SNAME[Me().sett]}."));
                            Mood(6); Deed(T($"married {FullName(i)}"));
                            return T($"You are wed to {FullName(i)}.") + MarriedInto(i);
                        }),
                    Option(T("Ask to meet them first"),
                        () =>
                        {
                            BondWith(i); Bond(i, 10);
                            return BondWith(i).v > 10 ? T($"You like {NameOf(i)}. There is time to decide.") : T($"You and {NameOf(i)} have nothing to say to each other.");
                        }),
                    Option(T("Refuse"), () => { Bond(q, -14); return T($"Your {KinWord(q)} does not speak to you for a week."); }));
            },
            14);
        Happening("y-dance", () => MyAge() > 14 && MyAge() < 45 && Month() % 12 == 5 ? 6 : 0,
            () => Scene(T("Midsummer night"), T("There is a fire on the hill, a fiddle, and too much ale."),
                Option(T("Dance until dawn"),
                    () =>
                    {
                        Mood(14); Strain(-10); var i = Meet();
                        if (i != NONE) Bond(i, 12);
                        return i != NONE ? T($"You dance with {FullName(i)} most of the night.") : T("Your shoes do not survive.");
                    }),
                Option(T("Leap the fire"), () => { if (Chance(0.12)) { Heal(-14); return T("You land badly and singe your legs."); } Ability(BRA, 1); Mood(12); return T("Everyone roars."); }),
                Option(T("Go home early"), () => { Heal(3); return T("You hear it through the shutters."); })),
            11);
        Happening("runaway-love", () => Me().lover != NONE && Alive(Me().lover) && Me().spouse == NONE && P(Me().lover).spouse == NONE && MyAge() > 16 ? 5 : 0,
            () =>
            {
                var i = Me().lover;
                return Scene(T($"{NameOf(i)} wants an answer"), T($"\"We cannot go on meeting behind the tithe barn,\" {Pronoun(i).s} says. \"Marry me, or let me go.\""),
                    (P(i).Has(FEMALE)) != (IsF()) ? Option(T("Marry"),
                        () =>
                        {
                            Sim.Wed(G.id, i); Bond(i, 25); Mood(20); Deed(T($"married for love: {FullName(i)}"));
                            return T($"You marry {FullName(i)} on a windy morning with six guests.") + MarriedInto(i);
                        }) : null,
                    Option(T("Ask for more time"), () => { Bond(i, -16); return T($"{NameOf(i)} nods, and looks somewhere else."); }),
                    Option(T("Let them go"), () => { Bond(i, -30); P(i).lover = NONE; Me().lover = NONE; Mood(-14); return T("You watch the lantern go down the lane."); }));
            },
            12);

        // family
        Happening("f-quarrel", () => Alive(Me().spouse) ? 2.4 : 0,
            () =>
            {
                var i = Me().spouse;
                return Scene(T($"A quarrel with {NameOf(i)}"),
                    Pick(T("It began with the milk jug and now it is about everything."), T("You came home late. Again."), T($"{NameOf(i)} says you care more for your work than for this house."), T("It is about your mother-in-law.")),
                    Test(T("Listen, and say you are sorry"), "Kindness", Ability(KIN), 38, () => { Bond(i, 12); return T("You sit up late, and by the end you are laughing about the jug."); },
                        () => { Bond(i, -4); return T("You say sorry in the wrong tone of voice."); }),
                    Option(T("Shout back"), () => { Bond(i, -14); Strain(-3); Ability(TEM, 1); return T("The neighbours hear all of it."); }),
                    Option(T("Go to the alehouse"), () => { Bond(i, -8); Gain(-Scale() * 0.1); Mood(3); return T("The ale is sour, and so are you."); }));
            },
            16);
        Happening("f-temptation", () => Alive(Me().spouse) && MyAge() < 55 && BondWith(Me().spouse).v < 45 ? 1.6 : 0.2 * (Alive(Me().spouse) ? 1 : 0),
            () =>
            {
                var i = SomeoneHere(q => (q.Has(FEMALE)) != (IsF()) && BodyAge(q) > 18 && BodyAge(q) < 48 && !Sim.Kin(q.i, G.id) && q.folk == Me().folk && q.i != Me().spouse);
                if (i == NONE) return null;
                return Scene(T("A hand on your sleeve"), T($"{FullName(i)} stands closer than is needful. \"Nobody would know.\""),
                    Option(T("Go with them"),
                        () =>
                        {
                            Me().lover = i; P(i).lover = G.id; Bond(i, 40); Mood(14); Strain(6); G.crime += 1;
                            if (Chance(0.3)) { Bond(Me().spouse, -45); Fame(-8); return T($"By morning {NameOf(Me().spouse)} knows, because the whole street knows."); }
                            return T("Nobody knows. For now.");
                        }),
                    Option(T("Take your sleeve back"), () => { Ability(HON, 1); Bond(i, -8); Bond(Me().spouse, 3); return T("You go home the short way."); }));
            },
            40);
        Happening("f-childsick", () => MyChild(0, 12) != NONE ? 2 : 0,
            () =>
            {
                var i = MyChild(0, 12);
                if (i == NONE) return null;
                var c = Scale() * 1.5;
                return Scene(T($"{NameOf(i)} has a fever"), T($"Your {KinWord(i)} is hot as a stone from the fire and will not wake properly."),
                    Money() > c ? Option(T($"Fetch the physician ({Coin(c)})"),
                        () =>
                        {
                            Gain(-c);
                            if (Chance(0.1)) { Sim.Kill(i, FEVER); return T($"Nothing helps. {NameOf(i)} dies before dawn."); }
                            Bond(i, 8);
                            return T($"{NameOf(i)} opens {Pronoun(i).p} eyes on the third day and asks for bread.");
                        }) : null,
                    Option(T("Sit up through the nights"),
                        () =>
                        {
                            Heal(-5); Strain(8); Bond(i, 14);
                            if (Chance(0.17)) { Sim.Kill(i, FEVER); return T($"You are holding {Pronoun(i).p} hand when it ends."); }
                            return T("The fever breaks at sunrise.");
                        }),
                    Option(T("Trust in the faith"),
                        () =>
                        {
                            if (Chance(0.24)) { Sim.Kill(i, FEVER); Ability(PIE, Chance(0.5) ? 6 : -12); return T($"{NameOf(i)} dies. People say it was meant."); }
                            Ability(PIE, 2);
                            return T("A miracle, says the neighbour. Perhaps.");
                        }));
            },
            30);
        Happening("f-childtalent", () => MyChild(6, 14) != NONE ? 1.8 : 0,
            () =>
            {
                var i = MyChild(6, 14);
                if (i == NONE) return null;
                var q = P(i); var k = Enumerable.Range(0, 7).MaxBy(q.Attr);
                return Scene(T($"{NameOf(i)} shows promise"), T($"Everyone remarks on it: your {KinWord(i)} has unusual {ATTR[k].ToLower()}."),
                    Option(T("Encourage it"), () => { q.SetAttr(k, Limit(q.Attr(k) + 7)); Bond(i, 8); return T($"{NameOf(i)} glows."); }),
                    Option(T("Teach them humility"), () => { q.SetAttr(KIN, Limit(q.Attr(KIN) + 5)); q.SetAttr(HON, Limit(q.Attr(HON) + 5)); Bond(i, -3); return T("Pride is a poor supper."); }),
                    Option(T("Put it to work"), () => { Gain(Scale() * 0.8); q.SetAttr(DIL, Limit(q.Attr(DIL) + 5)); Bond(i, -5); return T("It pays a little already."); }));
            },
            36);
        Happening("f-wayward", () => MyChild(14, 26) != NONE ? 1.6 : 0,
            () =>
            {
                var i = MyChild(14, 26);
                if (i == NONE) return null;
                return Scene(T($"Trouble with {NameOf(i)}"),
                    T($"Your {KinWord(i)} has been {Pick(T("gaming away money that is not theirs"), T("seen with a married neighbour"), T("brawling behind the alehouse"), T("talking about leaving for the wars"))}."),
                    Option(T("Be stern"), () => { Bond(i, -12); P(i).SetAttr(DIL, Limit(P(i).Attr(DIL) + 3)); return T("There is a silence in the house for a month, but it works."); }),
                    Test(T("Talk it through"), "Charm", Ability(CHA), 44, () => { Bond(i, 12); return T($"{NameOf(i)} listens. Properly listens."); },
                        () => { Bond(i, -4); return T($"{NameOf(i)} rolls {Pronoun(i).p} eyes."); }),
                    Option(T("Pay the debts and say nothing"), () => { Gain(-Math.Min(Money(), Scale() * 3)); Bond(i, 7); P(i).SetAttr(DIL, Limit(P(i).Attr(DIL) - 3)); return T("It will happen again."); }));
            },
            30);
        Happening("f-parentold", () => MyParent() != NONE && BodyAge(P(MyParent())) > 62 && MyAge() > 22 ? 2 : 0,
            () =>
            {
                var i = MyParent();
                return Scene(T($"Your {KinWord(i)} is failing"), T($"{NameOf(i)} can no longer manage alone."),
                    Option(T("Take them in"),
                        () =>
                        {
                            P(i).sett = Me().sett; Bond(i, 25); Strain(5); Fame(3); P(i).health = Limit(P(i).health + 12);
                            foreach (int s in Siblings(G.id)) { if (Alive(s)) Bond(s, 5); }
                            return T($"{NameOf(i)} sits by your fire and complains about the soup.");
                        }),
                    Option(T("Send money each month"), () => { Gain(-Math.Min(Money(), Scale() * 4)); Bond(i, 6); return T("It eases your conscience."); }),
                    Option(T("Leave it to the others"), () => { Bond(i, -22); Fame(-3); foreach (int s in Siblings(G.id)) { if (Alive(s)) Bond(s, -12); } return T("Your family remembers."); }));
            },
            80);
        Happening("f-inherit", () => { var s = MySibling(); return s != NONE && !new[] { Me().mother, Me().father }.Any(Alive) && MyAge() > 18 ? 1.5 : 0; },
            () =>
            {
                var i = MySibling();
                if (i == NONE) return null;
                return Scene(T("The inheritance"), T($"{NameOf(i)} says the good pasture was promised to {Pronoun(i).o}, and that you have always known it."),
                    Option(T("Give way"), () => { Me().land *= 0.8; Bond(i, 24); return T("Peace costs a field."); }),
                    Test(T("Take it to law"), "Intellect", Ability(INT) + Me().learn * 0.2, 52,
                        () => { Me().land += Scale() * 10; Bond(i, -40); return T("You win the field, and lose your place at the winter table."); },
                        () => { Gain(-Math.Min(Money(), Scale() * 5)); Bond(i, -35); return T("You lose the field and pay both lawyers."); }),
                    Option(T("Split it"), () => { Bond(i, 8); return T("You pace it out together, arguing about the length of your feet."); }));
            },
            200);

        // work and money
        Happening("w-offer", () => MyAge() > 16 && Me().title == 0 && Me().skill > 30 ? 2 : 0,
            () => Scene(T("A rich commission"), T($"Word of your skill as {A(OCC[Me().occ])} has spread. A wealthy stranger wants something done by the end of the month."),
                Test(T("Take it"), "Skill", Me().skill, 42,
                    () => { var g = Scale() * 3.5; Gain(g); Fame(3); Learn("skill", 2); return T($"It is the best work you have done. You are paid {Coin(g)}."); },
                    () => { Fame(-3); return T("You cannot finish in time. The stranger leaves without paying."); }),
                Option(T("Refuse; you have enough to do"), () => { Strain(-3); return T("You sleep soundly."); })),
            14);
        Happening("w-accident", () => Me().occ is WOODCUTTER or MINER or SMITH or CARPENTER or MASON or SAILOR or FISHER or SHIPWRIGHT or FARMER or LABOURER ? 1.6 : 0,
            () => Scene(T("An accident at work"), Pick(T("The rope snaps."), T("The beam shifts."), T("The horse bolts."), T("The scaffold groans and goes.")),
                Test(T("Throw yourself clear"), "Agility", Ability(AGI), 40, () => { Strain(5); return T("You lie on your back and look at the sky, whole."); },
                    () =>
                    {
                        Heal(-24);
                        if (G.dead == null && Chance(0.12)) { Me().cond |= Pick(FARMER, WOODCUTTER); return T("You will carry this for the rest of your life."); }
                        return G.dead != null ? "" : T("Two ribs and a wrist.");
                    }),
                Test(T("Pull a workmate out first"), "Strength", Ability(STR), 50,
                    () =>
                    {
                        Fame(8); Ability(BRA, 2); var i = SomeoneHere(Grown);
                        if (i != NONE) { Bond(i, 50); return T($"{FullName(i)} owes you a life, and says so to everyone."); }
                        return T("You both get out.");
                    },
                    () => { Heal(-32); Fame(6); return G.dead != null ? "" : T("You are crushed against the wall, but he lives."); })),
            40);
        Happening("w-master", () => MyAge() > 12 && MyAge() < 22 && Me().occ > 6 && Me().occ < 18 ? 2.5 : 0,
            () => Scene(T("A hard master"), T("You are cuffed for a mistake that was not yours."),
                Option(T("Bear it and learn"), () => { Learn("skill", 4); Ability(DIL, 1); Mood(-5); return T("You become very good, very quietly."); }),
                Option(T("Answer back"),
                    () =>
                    {
                        Ability(BRA, 1);
                        if (Chance(0.4)) { Job(LABOURER); return T("You are out in the street before you finish the sentence."); }
                        Fame(1);
                        return T("He stares, and then grunts. It does not happen again.");
                    }),
                Option(T("Spoil the next batch"), () => { G.crime++; Ability(HON, -2); Mood(6); return T("He never works out why."); })),
            20);
        Happening("w-bandits", () => Me().occ is MERCHANT or PEDLAR or SAILOR ? 2.4 : 0,
            () => Scene(T("Men on the road"), T("Four of them, and one has a crossbow."),
                Test(T("Fight"), "Arms", (Me().arms + Ability(BRA)) / 2.0, 46, () => { Fame(6); Learn("arms", 3); return T("Two run. Two do not get up."); },
                    () => { Heal(-28); Gain(-Money() * 0.25); return G.dead != null ? "" : T("You wake in the ditch without your boots."); }),
                Test(T("Talk your way through"), "Charm", Ability(CHA), 52, () => T("It turns out you once knew his cousin."),
                    () => { Gain(-Money() * 0.25); return T("They let you finish before they rob you."); }),
                Option(T("Hand it over"), () => { Gain(-Money() * 0.2); return T("They are polite about it."); })),
            18);
        Happening("w-harvest", () => Me().occ is FARMER or THRALLW && Month() % 12 == 7 ? 8 : 0,
            () =>
            {
                var w = ProvOf(Me()).weather;
                return Scene(w > 1.03 ? T("A golden harvest") : w < 0.85 ? T("A ruined harvest") : T("Harvest"),
                    w > 1.03 ? T("The ears hang heavy. Every pair of hands is needed before the rain.") : w < 0.85 ? T("Black stalks and mud. There will not be enough.") : T("It will do. It has to."),
                    Option(T("Work until you drop"), () => { Gain(Scale() * 1.2 * w); Strain(8); Ability(DIL, 1); return T("You bring in every sheaf."); }),
                    Option(T("Help the widow next door as well"),
                        () =>
                        {
                            Fame(4); Ability(KIN, 1); var i = SomeoneHere(q => q.Has(WIDOWED));
                            if (i != NONE) Bond(i, 30);
                            return i != NONE ? T($"{FullName(i)} will not forget it.") : T("It is seen.");
                        }),
                    Option(T("Hide a few sacks from the lord’s reeve"),
                        () =>
                        {
                            if (Chance(0.2)) return Caught(T("cheating the lord"), 0.7);
                            Gain(Scale() * 1.6); G.crime++;
                            return T("They are under the floor, and nobody counts floors.");
                        }));
            },
            11);
        Happening("w-price", () => ProvOf(Me()).price[0] > 17 ? 3 : 0,
            () => Scene(T("Bread is dear"), T("There is a crowd outside the baker’s, and somebody has picked up a stone."),
                Option(T("Join them"),
                    () =>
                    {
                        if (Chance(0.25)) return Caught("riot", 1);
                        Gain(Scale() * 0.4); G.crime++; V(S(Me().sett).prov).unrest += 0.02f;
                        return T("The shutters go in. You run home with six loaves under your shirt.");
                    }),
                Test(T("Calm them"), "Charm", Ability(CHA) + Me().rep * 0.3, 55, () => { Fame(10); return T("They put down the stones. Someone starts to weep."); },
                    () => { Heal(-10); return G.dead != null ? "" : T("The first stone hits you."); }),
                Money() > Scale() * 12 ? Option(T("Buy bread for all of them"), () => { Gain(-Scale() * 10); Fame(15); Ability(KIN, 2); return T("They carry you home."); }) : null,
                Option(T("Go home and bar the door"), () => T("You hear glass."))),
            14);
        Happening("w-rich", () => Money() > Scale() * 120 && MyAge() > 20 ? 1.4 : 0,
            () => Scene(T("A cousin with a scheme"), T("He has a map, a partner and a ship that only needs a little money."),
                Option(T("Invest a tenth of your coin"),
                    () =>
                    {
                        var c = Money() * 0.1; Gain(-c);
                        if (Chance(0.38)) { Gain(c * 3.4); return T($"Against all sense, it comes back threefold: {Coin(c * 3.4)}."); }
                        return T("You never see the money again. You see the cousin at every wedding.");
                    }),
                Option(T("Decline"), () => T("He finds someone else within the hour."))),
            30);
        Happening("w-tax", () => Class() < GENTRY && MyAge() > 18 && Me().title == 0 ? 1.4 : 0,
            () =>
            {
                var c = Scale() * 2;
                return Scene(T("The tax collector"), T($"He says you owe {Coin(c)} from the year before last."),
                    Option(T("Pay"), () => { Gain(-Math.Min(Money(), c)); return T("He writes something down and does not show you."); }),
                    Test(T("Ask to see the ledger"), "Learning", (Me().learn + Ability(INT)) / 2.0, 44, () => { Fame(3); return T("The sum is not there. He remembers another appointment."); },
                        () => { Gain(-Math.Min(Money(), c * 1.3)); return T("He charges you for the reading of it."); }),
                    Option(T("Hide in the cellar"), () => { if (Chance(0.5)) return T("He knocks for a while."); Gain(-Math.Min(Money(), c * 1.6)); Fame(-2); return T("He looks in the cellar."); }));
            },
            40);

        // neighbours
        Happening("n-dispute", () => MyAge() > 18 ? 1.6 : 0,
            () =>
            {
                var i = SomeoneHere(Grown);
                if (i == NONE) return null;
                return Scene(T($"{FullName(i)} moves the boundary stone"), T("Only a yard. Only in the night."),
                    Option(T("Move it back, in daylight"), () => { Bond(i, -12); Ability(BRA, 1); return T($"{NameOf(i)} watches from the door."); }),
                    Option(T("Move it back two yards"), () => { Bond(i, -20); Me().land += Scale() * 2; return T("It is war now."); }),
                    Test(T("Share a jug and settle it"), "Charm", Ability(CHA), 44, () => { Bond(i, 28); return T("By the bottom of the jug you have agreed to dig the ditch together."); },
                        () => { Bond(i, -10); return T("By the bottom of the jug you are both shouting."); }),
                    Option(T("Let it go"), () => { Fame(-2); return T("Next year it moves again."); }));
            },
            40);
        Happening("n-fire", () => 0.9,
            () => Scene(T("Fire!"), T("The thatch three doors down is burning, and the wind is wrong."),
                Option(T("Run in for whoever is inside"),
                    () =>
                    {
                        if (Chance(0.05)) { Die(C_ACCIDENT); return T("The roof comes down."); }
                        Heal(-14); Fame(16); Ability(BRA, 3); var i = SomeoneHere();
                        if (i != NONE) Bond(i, 60);
                        Deed(T("saved a life from a fire"));
                        return i != NONE ? T($"You carry {FullName(i)} out through the smoke.") : T("You get them out.");
                    }),
                Option(T("Join the bucket chain"), () => { Fame(3); Strain(3); return T("By dawn there are only two houses lost."); }),
                Option(T("Save your own things"), () => { Fame(-5); return T("Your house does not burn. People saw you carrying out the pewter."); })),
            70);
        Happening("n-accuse", () => G.suspect > 0 || (Me().Has(GIFTED) && G.spells > 3 && S(Me().sett).faith is 1 or 3 or 9 or 10) ? 2.5 + G.suspect * 2 : 0,
            () => Scene(T("Witch"), T("The word is painted on your door in pitch."),
                Test(T("Face them in the square"), "Charm and renown", Ability(CHA) * 0.7 + Me().rep * 0.5, 50,
                    () => { G.suspect = 0; Fame(4); return T("You ask which of them you have harmed. Nobody answers."); },
                    () =>
                    {
                        if (Chance(0.45)) { Die(C_WITCH); return T("They have already gathered the wood."); }
                        Heal(-25); Fame(-15);
                        return G.dead != null ? "" : T("They put you to the water. You are pulled out alive, barely.");
                    }),
                Option(T("Leave tonight"),
                    () =>
                    {
                        G.suspect = 0; var s = V(Pick(S(Me().sett).prov)).town;
                        var t = s == Me().sett ? Sim.SomePlace(S(s).prov) : s;
                        if (Me().title < 2) Travel(t);
                        Gain(-Money() * 0.3);
                        return T("You take what fits on a mule.");
                    }),
                Option(T("Accuse someone else"),
                    () =>
                    {
                        G.suspect = 0; var i = KnownHere(-100, 10); var j = i != NONE ? i : SomeoneHere(Grown); Ability(HON, -8); Ability(KIN, -8);
                        Strain(25);
                        if (j != NONE) { Sim.Kill(j, C_WITCH); return T($"{FullName(j)} burns in your place."); }
                        return T("The crowd turns away, for now.");
                    })),
            14);
        Happening("n-stranger", () => MyAge() > 12 ? 1.2 : 0,
            () => Scene(T("A stranger at the door"), T("Soaked, limping, and polite. They ask for a corner by the fire."),
                Option(T("Let them in"),
                    () =>
                    {
                        Ability(KIN, 1); var r = Rnd();
                        if (r < 0.12) { Gain(-Money() * 0.15); return T("In the morning they are gone, and so is the silver."); }
                        if (r < 0.2)
                        {
                            Gain(Scale() * 12); Deed(T("sheltered a stranger who proved to be a great lord")); G.favour += 10;
                            return T("A month later a rider brings a purse and a letter with a seal on it.");
                        }
                        if (r < 0.32) { Learn("learn", 5); return T("They have read everything. You talk until dawn."); }
                        Mood(4);
                        return T("They mend your gate before they leave.");
                    }),
                Option(T("Point them to the church"), () => T("They thank you anyway.")),
                Option(T("Set the dog on them"), () => { Fame(-2); Ability(KIN, -2); return T("You listen to them go."); })),
            60);
        Happening("n-elder", () => MyAge() > 40 && Me().rep > 25 && Me().title == 0 ? 2 : 0,
            () => Scene(T("They want you to speak for them"), T($"The people of {SNAME[Me().sett]} ask you to sit as {(InTown() ? T("an alderman") : "reeve")}."),
                Option(T("Accept"),
                    () =>
                    {
                        Fame(10); Strain(8); G.favour += 6; Deed(T($"was chosen to speak for the people of {SNAME[Me().sett]}"));
                        return T("You inherit forty quarrels and a very large key.");
                    }),
                Option(T("Refuse"), () => { Fame(-2); return T("They choose a fool instead."); })),
            200);
        Happening("n-friend", () => MyAge() > 9 && Me().friend == NONE ? 2 : 0,
            () =>
            {
                var i = KnownHere(18);
                if (i == NONE) return null;
                return Scene(T($"{NameOf(i)} in trouble"), T($"{FullName(i)} comes to you at night. \"I would not ask if there were anyone else.\""),
                    Option(T("Help, whatever it is"),
                        () =>
                        {
                            Gain(-Math.Min(Money() * 0.15, Scale() * 6)); Bond(i, 35); Me().friend = i; P(i).friend = G.id;
                            return T($"It costs you. {NameOf(i)} is your friend for life.");
                        }),
                    Option(T("Give advice"), () => { Bond(i, 3); return T("It is good advice, and no help."); }),
                    Option(T("Say you are busy"), () => { Bond(i, -25); return T("The step does not creak as they go. They must have run."); }));
            },
            40);
        Happening("n-enemy", () => KnownHere(-101, -35) != NONE ? 2.4 : 0,
            () =>
            {
                var i = KnownHere(-101, -35);
                if (i == NONE) return null;
                return Scene(T($"{FullName(i)} spreads lies"), T($"People stop talking when you come in. {NameOf(i)} has been busy."),
                    Test(T("Answer in public"), "Charm", Ability(CHA), 48, () => { Fame(6); P(i).rep -= 10; return T("You make the whole room laugh, and not at you."); },
                        () => { Fame(-8); return T("The more you say, the worse it sounds."); }),
                    Option(T("Wait in the alley"),
                        () =>
                        {
                            Bond(i, -15); bool w = Chance(DuelOdds(i));
                            if (w) { P(i).health = Math.Max(5, P(i).health - 30); G.crime += 2; return T($"{NameOf(i)} says nothing more, for lack of teeth."); }
                            Heal(-20);
                            return G.dead != null ? "" : T($"{NameOf(i)} brought friends.");
                        }),
                    Option(T("Rise above it"), () => { Fame(-4); Ability(TEM, -1); return T("It is a long climb."); }));
            },
            24);

        // faith and wonder
        Happening("r-doubt", () => MyAge() > 16 && Ability(PIE) > 55 ? 1 : 0,
            () => Scene(T("A question in the night"), T("You wake before dawn, and the certainty is not there."),
                Option(T("Pray until it returns"), () => { Ability(PIE, 3); Strain(3); return T("It does, changed a little."); }),
                Option(T("Read what the doubters wrote"), () => { Learn("learn", 3); Ability(PIE, -6); return T("They too were afraid."); }),
                Option(T("Go back to sleep"), () => T("The rooster settles the matter."))),
            90);
        Happening("r-vision", () => Ability(PIE) > 72 ? 1.2 : 0.05,
            () => Scene(T("The light in the field"), T("It stands above the barley, and it says your name."),
                Option(T("Tell everyone"),
                    () =>
                    {
                        bool g = Try(Ability(CHA) + Ability(PIE) * 0.3, 70); Fame(g ? 24 : -8);
                        if (g) Deed(T("saw a vision, and was believed"));
                        return g ? T("By the end of the week there are pilgrims.") : T("By the end of the week you are a joke.");
                    }),
                Option(T("Tell nobody"), () => { Ability(PIE, 5); Mood(20); return T("You keep it like a coal in your hands."); }),
                Option(T("Ask it what it wants"),
                    () =>
                    {
                        Ability(INT, 1); G.spells += Me().Has(GIFTED) ? 3 : 0;
                        return T("It says: \"Mend the north wall.\" You mend the north wall. That winter the storm comes from the north.");
                    })),
            200);
        Happening("r-heretic", () => CREED[S(Me().sett).faith].Tol < 0.6 && Me().faith != S(Me().sett).faith && MyAge() > 14 ? 4 : 0,
            () => Scene(T("They ask what you believe"), T($"Three men of {FAITH[S(Me().sett).faith][0]} stand in your doorway."),
                Option(T("Tell the truth"),
                    () =>
                    {
                        Ability(BRA, 2); Ability(PIE, 3);
                        if (Chance(0.10)) { Die(C_EXEC); return T("You die for it."); }
                        if (Chance(0.4)) { Gain(-Money() * 0.3); return T("They take a third of what you own, for the good of your soul."); }
                        return T("They look at your hands, your children, your clean floor, and go.");
                    }),
                Option(T("Lie"), () => { Ability(HON, -2); Strain(6); return T("They make you say it twice."); }),
                Option(T("Change your faith"), () => { Me().faith = S(Me().sett).faith; Ability(PIE, -12); return T($"You kneel with {FAITH[Me().faith][0]}."); })),
            26);
        Happening("r-relic", () => MyAge() > 16 && InTown() ? 0.9 : 0,
            () => Scene(T("A relic for sale"), T("A pedlar swears it is the finger of a saint."),
                Option(T($"Buy it ({Coin(Scale() * 2)})"),
                    () =>
                    {
                        Gain(-Math.Min(Money(), Scale() * 2));
                        if (Chance(0.15)) { Heal(20); Ability(PIE, 5); return T("You sleep with it under the pillow, and wake without pain for the first time in years."); }
                        Mood(4);
                        return T("It is probably a chicken. You keep it anyway.");
                    }),
                Test(T("Expose the fraud"), "Learning", Me().learn, 30, () => { Fame(5); return T("You count the joints aloud. The crowd does the rest."); },
                    () => { Fame(-3); return T("The crowd prefers the finger."); }),
                Option(T("Walk on"), () => T("He finds a buyer before you reach the corner."))),
            80);
        Happening("r-fey", () => (Sim.geo.biome[S(Me().sett).cell] is Geo.ELDER or Geo.ASH || S(Me().sett).kind == 0) && MyAge() > 6 ? 0.8 : 0.1,
            () => Scene(T("Lights between the trees"), T("Music, very faint. The path you know well has a turning you have never seen."),
                Option(T("Take the turning"),
                    () =>
                    {
                        var r = Rnd();
                        if (r < 0.3)
                        {
                            Ability(CHA, 6); Mood(20);
                            return T("You dance until your feet bleed. When you come home, people look at you differently, and cannot say why.");
                        }
                        if (r < 0.55) { Gain(Scale() * 14); return T("They pay you for a song with leaves. In the morning the leaves are silver."); }
                        if (r < 0.75) { G.away = 12; return T("You stay for one evening. When you step out, a year has gone."); }
                        if (r < 0.9) { Heal(-20); return G.dead != null ? "" : T("You run, and something runs beside you all the way to the door."); }
                        Ability(INT, 5); Me().Set(GIFTED);
                        return T("Someone with no shadow touches your forehead. Since then you can feel fire before it is lit.");
                    }),
                Option(T("Turn your coat inside out and go home"), () => { Ability(INT, 1); return T("Your grandmother would be proud."); })),
            240);

        // war
        Happening("x-levy",
            () => AtWar() && !IsF() && MyAge() > 16 && MyAge() < 50 && Me().army == 0 && Me().cls != CLERGY && Me().title < 2 && (Me().cond & (MAIMED | BLIND | LAME)) == 0 ? 5 : 0,
            () =>
            {
                var c = Scale() * 7;
                return Scene(T("The levy"), T($"The serjeants of {RealmShort(RealmOf(Me()))} are in the square with a list, and your name is on it."),
                    Option(T("Go to war"), () => { Enlist(G.id, RealmOf(Me())); return T("You are given a spear with somebody else’s initials on it."); }),
                    Money() > c ? Option(T($"Pay for a substitute ({Coin(c)})"), () => { Gain(-c); Fame(-3); return T("A hungry boy goes in your place."); }) : null,
                    Test(T("Hide"), "Agility", Ability(AGI), 46, () => { Fame(-5); return T("You lie in the reeds for two days, breathing through a straw."); },
                        () => { Enlist(G.id, RealmOf(Me())); Heal(-8); return T("They drag you out and put you in the front rank."); }));
            },
            16);
        Happening("x-battle", () => Me().army != 0 && Me().title < 3 && Leads() == NONE ? 16 : 0,
            () =>
            {
                var e = FightingRealm();
                return Scene(T("The line of battle"), T($"Across the wet field stands the army of {(e != NONE ? RealmShort(e) : T("the enemy"))}. Somebody near you is being sick."),
                    Test(T("Stand in the front rank"), "Arms and courage", (Me().arms * 1.2 + Ability(BRA) + Ability(STR) * 0.4) / 2.6, 44,
                        () =>
                        {
                            Fame(10); Learn("arms", 4); G.favour += 5; G.war++;
                            if (G.war == 3) Deed(T("fought in three battles"));
                            var g = Scale() * Between(1, 7); Gain(g);
                            return T($"You hold. When it is over you take {Coin(g)} from men who will not need it.");
                        },
                        () =>
                        {
                            if (Chance(0.2)) { Die(C_BATTLE); return T("You do not see who does it."); }
                            Heal(-Between(18, 45));
                            if (G.dead == null && Chance(0.16)) Me().cond |= Pick(FARMER, WOODCUTTER);
                            return G.dead != null ? "" : T("You wake under a cart among the wounded.");
                        }),
                    Test(T("Keep your head down"), "Wits", Ability(INT), 36, () => { Learn("arms", 1); return T("You live. That was the plan."); },
                        () =>
                        {
                            if (Chance(0.1)) { Die(C_BATTLE); return T("An arrow finds you in the third rank."); }
                            Heal(-15);
                            return G.dead != null ? "" : T("A horse goes over you.");
                        }),
                    Test(T("Run"), "Agility", Ability(AGI), 45, () => { Enlist(G.id, 99); Fame(-14); Me().Set(WANTED); return T("You are three valleys away by nightfall."); },
                        () => Caught("desertion", 1.7)));
            },
            3);
        Happening("x-camp", () => Me().army != 0 ? 5 : 0,
            () => Scene(T("Winter camp"), T("Rain, dice, bad meat and stories."),
                Option(T("Dice"),
                    () =>
                    {
                        if (Chance(0.45)) { var g = Scale() * 1.5; Gain(g); return T($"You win {Coin(g)}."); }
                        Gain(-Math.Min(Money(), Scale() * 1.5));
                        return T("You lose, and then lose the next one too.");
                    }),
                Option(T("Keep your gear clean and train"), () => { Learn("arms", 4); Ability(DIL, 1); return T("The serjeant notices."); }),
                Option(T("Write home, or have someone write"),
                    () => { foreach (int i in People(Me().spouse, Me().mother, Children(G.id))) { if (Alive(i)) Bond(i, 10); } return T("You say that the food is good."); })),
            5);
        Happening("x-prisoner", () => Me().army != 0 ? 2.4 : 0,
            () => Scene(T("A prisoner"), T("He is about sixteen, and he offers you his boots."),
                Option(T("Let him go"), () => { Ability(KIN, 3); G.crime += 0; return T("He runs without looking back. You hope someone does the same for your son one day."); }),
                Option(T("Hold him for ransom"), () => { var g = Scale() * Between(2, 14); Gain(g); return T($"His people send {Coin(g)}."); }),
                Option(T("Kill him"), () => { Ability(KIN, -8); Strain(12); Learn("arms", 1); return T("The boots fit."); })),
            14);
        Happening("x-discharge", () => Me().army != 0 && !AtWar() ? 60 : 0,
            () =>
            {
                Enlist(G.id, 99);
                return Scene(T("Peace"), T("The banners are rolled up. You may go home."),
                    Option(T("Go home"), () => { Mood(18); return T("The road is the same. You are not."); }),
                    Option(T("Stay on as a soldier"), () => { if (Me().title == 0 && Me().cls < GENTRY) Job(SOLDIER); return T("You have forgotten how to do anything else."); }));
            },
            1);
        Happening("x-soldiers", () => ProvOf(Me()).dev > 0.15 && MyAge() > 8 ? 5 : 0,
            () => Scene(T("Soldiers in the lane"), T("They are hungry, and they are not from here."),
                Option(T("Give them everything"), () => { Gain(-Money() * 0.35); return T("They take the pig as well, and leave the house standing."); }),
                Test(T("Hide the family in the woods"), "Wits", Ability(INT), 42, () => { Gain(-Money() * 0.12); return T("You come back to a mess, but you all come back."); },
                    () => { Heal(-18); Gain(-Money() * 0.4); return G.dead != null ? "" : T("They find you by the smoke."); }),
                Test(T("Bar the door and fight"), "Arms", (Me().arms + Ability(BRA)) / 2.0, 56, () => { Fame(10); return T("They decide there are easier houses."); },
                    () =>
                    {
                        if (Chance(0.2)) { Die(C_SACK); return T("There are too many of them."); }
                        Heal(-35); Gain(-Money() * 0.5);
                        return G.dead != null ? "" : T("They beat you senseless in your own yard.");
                    })),
            8);
        Happening("x-knight", () => (Me().occ == SQUIRE && MyAge() > 19) || (Me().arms > 62 && G.war >= 2 && Me().cls >= FREE && Me().cls < GENTRY && !IsF() && Me().cls != CLERGY) ? 8 : 0,
            () => Scene(T("Kneel"), T($"After the fighting, {Titled(Liege())} sends for you by name."),
                Option(T("Kneel"),
                    () =>
                    {
                        var p = Me(); Job(KNIGHT); p.skill = Math.Max(p.skill, 35);
                        if (p.cls < GENTRY) p.cls = GENTRY;
                        Fame(18); G.favour += 6; Deed(T("was made a knight"));
                        return T("The flat of the sword is very cold. You stand up a knight.");
                    }),
                Option(T("Ask for silver instead"), () => { Gain(Scale() * 60); return T($"You are given {Coin(Scale() * 60)} and a strange look."); })),
            999);

        // sickness in the world
        Happening("s-plague",
            () => S(Me().sett).inf[1] > 0 && G.flags["shut"] == 0 ? 20 : 0,
            () => Scene(T("The pestilence is here"), T($"They are marking doors in {SNAME[Me().sett]}. {S(Me().sett).inf[1]} are sick already."),
                Option(T("Shut your house and wait"), () => { G.flags["shut"] = Month() + 8; Strain(10); Gain(-Math.Min(Money(), Scale() * 2)); return T("You nail the shutters closed from within."); }),
                Me().title < 2 && MyAge() > 13 && Me().cls > SERF ? Option(T("Flee"),
                    () =>
                    {
                        var v = S(Me().sett).prov; var q = V(Pick(Roads(v))); var best = q.s0;
                        foreach (int s in Sim.PlacesOf(q.id)) { if (S(s).inf[1] == 0 && S(s).pop < S(best).pop) best = s; }
                        Travel(best); Gain(-Math.Min(Money(), Scale()));
                        return T("You walk past carts you do not look into.");
                    }) : null,
                Option(T("Nurse the sick"),
                    () =>
                    {
                        Fame(18); Ability(KIN, 4); G.flags["shut"] = 0;
                        if ((Me().immune & 2) == 0 && Chance(0.4)) { Me().ill = 1; Me().illm = 1; return T("On the ninth day you feel the lump under your arm."); }
                        Deed(T("nursed the sick in the plague"));
                        return T("You carry water, and then you carry the dead.");
                    }),
                Option(T("Live as if it were the last month"), () => { Mood(20); Strain(-20); Gain(-Money() * 0.2); return T("The taverns have never been so full."); })),
            9);
        Happening("s-shutend", () => G.flags["shut"] != 0 && Month() > G.flags["shut"] ? 50 : 0,
            () =>
            {
                G.flags["shut"] = 0;
                return Scene(T("The door opens"), T("The bells have stopped. Grass is growing in the street."),
                    Option(T("Step outside"), () => { Mood(10); return T("It smells of rain."); }));
            },
            1);
        Happening("s-famine", () => ProvOf(Me()).ration < 0.88 && MyAge() > 12 ? 7 : 0,
            () => Scene(T("Hungry months"), T("There is bark in the bread now."),
                Option(T("Eat less, so the others can eat"),
                    () =>
                    {
                        Heal(-12);
                        foreach (int i in People(Me().spouse, Children(G.id))) { if (Alive(i)) { Bond(i, 12); P(i).health = Limit(P(i).health + 8); } }
                        return G.dead != null ? "" : T("You tell them you already had yours.");
                    }),
                Option(T("Slaughter the last beast"), () => { Heal(6); Gain(-Math.Min(Money(), Scale() * 2)); return T("It is a good night, and a bad bargain."); }),
                Test(T("Raid a granary"), "Agility", Ability(AGI), 50, () => { Heal(8); G.crime += 2; return T("Four sacks. You do not sleep, but you eat."); },
                    () => Caught(T("robbing a granary"), 1.3)),
                Money() > Scale() * 8 ? Option(T("Buy grain at any price"), () => { Gain(-Scale() * 7); Heal(5); return T("The merchant does not meet your eye."); }) : null),
            5);
        Happening("s-injury", () => 0.8,
            () => Scene(T("A bad fall"), Pick(T("Ice on the step."), T("The ladder was older than you thought."), T("The cow did not mean it.")),
                Option(T("Have it set properly"), () => { Gain(-Math.Min(Money(), Scale() * 0.8)); Heal(-6); return T("It aches in the rain, but it is straight."); }),
                Option(T("Bind it and carry on"),
                    () =>
                    {
                        Heal(-10);
                        if (G.dead == null && Chance(0.12)) { Me().cond |= LAME; return T("It heals crooked. You will limp from now on."); }
                        return G.dead != null ? "" : T("You curse for a month.");
                    })),
            60);

        // rank and rule
        Happening("l-peasants", () => Me().title > 0 ? 3 : 0,
            () => Scene(T("A crowd at the gate"), Pick(T("They say the mill dues are robbery."), T("They want the common woods opened again."), T("They say your steward beats people.")),
                Option(T("Grant what they ask"),
                    () =>
                    {
                        Fame(8); Gain(-Math.Min(Money(), Scale() * 12)); var v = V(S(Me().sett).prov); v.unrest = (float)(Math.Max(0, v.unrest - 0.05));
                        return T("They go home singing. Your steward does not.");
                    }),
                Test(T("Explain why you cannot"), "Charm", Ability(CHA), 50, () => { Fame(2); return T("They grumble, but they go."); },
                    () => { Fame(-5); V(S(Me().sett).prov).unrest += 0.04f; return T("Somebody throws a turnip."); }),
                Option(T("Have the ringleaders flogged"), () => { Fame(-12); Ability(KIN, -4); var v = V(S(Me().sett).prov); v.unrest += 0.03f; return T("It is very quiet afterwards."); })),
            14);
        Happening("l-rival", () => Me().title > 0 && Me().title < 3 ? 2 : 0,
            () =>
            {
                var v = S(Me().sett).prov; var i = V(Pick(Roads(v))).lord;
                if (!Alive(i) || i == G.id) return null;
                return Scene(T($"{Titled(i)} claims your woods"), T("There is a charter. It may even be real."),
                    Test(T("Fight it in law"), "Learning", (Me().learn + Ability(INT)) / 2.0, 46, () => { Bond(i, -20); G.favour += 2; return T("The seal is upside down. The court laughs him out."); },
                        () => { Me().land *= 0.9; Bond(i, -10); return T("The charter is real."); }),
                    Test(T("Ride out with your men"), "Arms", Me().arms, 50, () => { Fame(6); Bond(i, -40); Me().land *= 1.06; return T("You take back the woods, and a little more."); },
                        () => { Heal(-20); Me().land *= 0.88; Bond(i, -30); return G.dead != null ? "" : T("You come home with fewer men and no woods."); }),
                    Option(T("Propose a marriage between your houses"), () => { Bond(i, 25); Fame(2); return T($"{NameOf(i)} is interested. The woods can be a dowry."); }));
            },
            30);
        Happening("l-plot", () => Me().title >= 2 ? 1.5 + (Ability(KIN) < 35 ? 1 : 0) : 0,
            () => Scene(T("A whisper of knives"), T("Your cupbearer will not meet your eye tonight."),
                Option(T("Give him the cup to drink first"),
                    () => { if (Chance(0.5)) { Fame(4); return T("He weeps, and tells you everything. Three names."); } return T("He drinks it down, hurt and puzzled."); }),
                Option(T("Drink and laugh at your fears"),
                    () =>
                    {
                        if (Chance(0.2)) { Die(C_MURDER); return T("It tastes of almonds."); }
                        if (Chance(0.3)) { Heal(-35); return G.dead != null ? "" : T("You are sick for a month, and hire a new cupbearer."); }
                        return T("It is only wine.");
                    }),
                Option(T("Double the guard"), () => { Gain(-Scale() * 10); Strain(8); return T("You sleep badly behind three doors."); })),
            50);
        Happening("l-heir", () => Me().title >= 2 && !Children(G.id).Any(Alive) && MyAge() > 32 ? 3 : 0,
            () => Scene(T("No heir"), T("Your council has stopped hinting and begun to say it."),
                Option(T("Name a kinsman"),
                    () => { Fame(3); Strain(-6); if (Me().title == 3) R(Me().tid).legit = (float)(Math.Min(1, R(Me().tid).legit + 0.05)); return T("It quiets them, for a year."); }),
                Option(T("Tell them it is not their concern"), () => { if (Me().title == 3) R(Me().tid).stability -= 0.05f; return T("It is entirely their concern."); })),
            60);
        Happening("k-council", () => Me().title == 3 ? 4 : 0,
            () =>
            {
                var r = R(Me().tid);
                return Scene(T("The council disagrees"),
                    Pick(T("The treasurer wants higher tolls. The merchants’ friend wants none."), T("Two lords have drawn swords over a seating plan."), T("The clergy ask you to forbid the new teachings.")),
                    Option(T("Side with the great lords"), () => { r.stability = (float)(Math.Min(1, r.stability + 0.06)); r.treasury -= 1500; return T("They toast you, at your expense."); }),
                    Option(T("Side with the towns"), () => { r.treasury += 4000; r.stability -= 0.04f; return T("Silver flows in, and scowls with it."); }),
                    Test(T("Find a middle way"), "Wits", Ability(INT), 52,
                        () =>
                        {
                            r.stability = (float)(Math.Min(1, r.stability + 0.05)); r.legit = (float)(Math.Min(1, r.legit + 0.04));
                            return T("Nobody is happy, and nobody is angry. That is statecraft.");
                        },
                        () => { r.stability -= 0.03f; return T("You please nobody."); }));
            },
            8);
        Happening("k-envoy", () => Me().title == 3 ? 3 : 0,
            () =>
            {
                var k = Pick(Sim.realms.Where(x => x.alive && x.id != Me().tid).Select(x => x.id));
                if (k == NONE) return null;
                var r = R(Me().tid);
                return Scene(T($"Envoys from {RealmShort(k)}"), T("They bring a falcon, a casket and a long speech."),
                    Option(T("Receive them with honour"),
                        () =>
                        {
                            Gain(-Math.Min(Money(), Scale() * 8)); R(k).opin[Me().tid] = (int)(Limit(R(k).opin[Me().tid] + 14, -100, 100));
                            return T("They will speak well of you.");
                        }),
                    Option(T("Keep them waiting"), () => { R(k).opin[Me().tid] = (int)(Limit(R(k).opin[Me().tid] - 12, -100, 100)); r.prestige += 2; return T("They stand in the hall for six days."); }),
                    Option(T("Keep the falcon"), () => T("It is a very good falcon.")));
            },
            14);

        // age
        Happening("a-body", () => MyAge() > 48 ? 1.4 : 0,
            () => Scene(T("The body keeps its own calendar"),
                Pick(T("Your knees announce the rain two days before it comes."), T("You hold the page further away, and then further."), T("You tell a story, and see on their faces that you have told it before.")),
                Option(T("Slow down"), () => { G.routine = "rest"; Heal(5); return T("You buy a better chair."); }),
                Option(T("Pretend otherwise"), () => { Ability(BRA, 1); Heal(-3); return G.dead != null ? "" : T("You carry the barrel yourself."); }),
                Option(T("Teach someone what you know"),
                    () =>
                    {
                        Fame(4); var i = SomeoneHere(q => BodyAge(q) < 22 && BodyAge(q) > 9);
                        if (i != NONE) { Bond(i, 30); P(i).skill = Limit(P(i).skill + 15); return T($"{FullName(i)} is a good listener."); }
                        return T("They are good listeners.");
                    })),
            40);
        Happening("a-will", () => MyAge() > 55 && G.flags["will"] == 0 ? 3 : 0,
            () =>
            {
                G.flags["will"] = 1; var c = Children(G.id).Where(Alive).ToList();
                Opt Favour(int i) => Option(T($"Favour {NameOf(i)}"),
                    () =>
                    {
                        var g = Money() * 0.3; Gain(-g); P(i).wealth += g; Bond(i, 25);
                        foreach (int j in c) { if (j != i) Bond(j, -15); }
                        return T($"{NameOf(i)} receives {Coin(g)} now, and the others hear of it.");
                    });
                return Scene(T("Putting affairs in order"), T("The notary has a sharp pen and a soft voice."),
                    c.Count > 1 ? Favour(c[0]) : null, c.Count > 1 ? Favour(c[1]) : null, c.Count > 2 ? Favour(c[2]) : null,
                    Option(T("Share alike"), () => { foreach (int i in c) Bond(i, 6); return T("The law will see to it."); }),
                    Option(T("Leave a tenth to the poor"), () => { Gain(-Money() * 0.1); Fame(10); return T("They will light candles for you."); }));
            },
            999);
        Happening("a-memoir", () => MyAge() > 58 && Me().Has(LITERATE) && Me().learn > 30 ? 1.6 : 0,
            () => Scene(T("A blank book"), T("It has been on the shelf for years."),
                Option(T("Write down your life"), () => { Fame(8); Learn("learn", 3); Deed(T("wrote an account of their own life")); return T("It takes two winters. You are honest in most of it."); }),
                Option(T("Leave it blank"), () => T("Someone will find a use for the parchment."))),
            999);
        Happening("a-grand", () => Children(G.id).Any(i => Children(i).Any(Alive)) ? 1.2 : 0,
            () =>
            {
                var g = Pick(Children(G.id).SelectMany(Children).Where(i => Alive(i) && BodyAge(P(i)) < 12));
                if (g == NONE) return null;
                return Scene(T($"{NameOf(g)} asks for a story"), T("Small hands, sticky, and no patience at all."),
                    Option(T("Tell the one about the dragon"), () => { Mood(8); Bond(g, 20); P(g).SetAttr(BRA, Limit(P(g).Attr(BRA) + 3)); return T("You do all the voices."); }),
                    Option(T("Tell the true one"),
                        () =>
                        {
                            Mood(3); Bond(g, 14); P(g).SetAttr(INT, Limit(P(g).Attr(INT) + 3));
                            return T($"{NameOf(g)} is quiet, and then asks if you were frightened. You say yes.");
                        }));
            },
            14);
        Happening("prison", () => Me().Has(JAILED) ? 12 : 0,
            () => Scene(T("In the cell"), T("Straw, dark, and a man who sings."),
                Option(T("Learn from the others"), () => { Ability(AGI, 1); G.secrets++; return T("You learn how locks think."); }),
                Test(T("Try to escape"), "Agility", Ability(AGI) + G.secrets * 2, 62,
                    () => { Me().Set(JAILED, false); Me().Set(WANTED); G.jail = 0; Job(OUTLAW); return T("The drain is narrow, but so are you now."); },
                    () => { Heal(-15); G.jail += 6; return G.dead != null ? "" : T("They put you somewhere deeper."); }),
                Option(T("Keep your faith"), () => { Ability(PIE, 2); return T("You scratch the days into the wall."); })),
            4);
        Happening("wanted", () => Me().Has(WANTED) && InTown() ? 3 : 0,
            () => Scene(T("A face on the church door"), T("It is a poor likeness, but the scar is right."),
                Option(T("Leave town"), () => { if (Me().title < 2) Travel(Sim.SomePlace(S(Me().sett).prov)); return T("You go before the market opens."); }),
                Option(T($"Pay to have it forgotten ({Coin(Scale() * 6)})"),
                    () => { if (Money() < Scale() * 6) return T("You do not have it."); Gain(-Scale() * 6); Me().Set(WANTED, false); return T("By evening the door is bare."); }),
                Option(T("Do nothing"), () => { if (Chance(0.4)) return Caught(T("old crimes"), 1.2); return T("It rains, and the ink runs."); })),
            10);
        Happening("omen", () => 0.7,
            () => Scene(T("A comet"), T("It hangs over the hills three nights running, with a tail like a torn sleeve."),
                Option(T("Take it as a good sign"), () => { Mood(8); return T("You begin things you had put off."); }),
                Option(T("Take it as a warning"), () => { Strain(5); Ability(PIE, 1); return T("You check the stores twice."); }),
                Test(T("Work out what it is"), "Learning", Me().learn, 55, () => { Learn("learn", 4); Fame(5); return T("You write to a scholar, who writes back, astonished."); },
                    () => T("You draw it, at least."))),
            260);
    }

    static SceneData SickEvent(int d)
    {
        var c = Scale() * 2;
        return Scene(T($"You are sick with {ILL[d]}"),
            (new[]
            {
                "", T("The swelling in your armpit is black and hard. Everyone knows what it means."), T("The fever comes first, then the blisters."),
                T("Red spots, a burning head, eyes that cannot bear the light."), T("Your bowels have turned to water and blood."),
                T("Your head pounds and a rash creeps over your chest."), T("It came between breakfast and noon. You are drenched and shaking."),
                T("Your fingertips have gone the colour of ash, and you cannot feel them."),
            })[d],
            Option(T("Lie still and drink clean water"), () => { G.care = 0.18; return T("You keep to your bed."); }),
            Money() > c ? Option(T($"Send for a physician ({Coin(c)})"),
                () =>
                {
                    Gain(-c); G.care = Chance(0.65) ? 0.34 : -0.08;
                    return G.care > 0 ? T("The physician is quiet, clean and sensible.") : T("The physician bleeds you until you faint.");
                }) : null,
            Option(T("Pray for deliverance"), () => { G.care = Ability(PIE) > 65 ? 0.22 : 0.05; if (Chance(0.3)) Ability(PIE, 1); return T("You give yourself into other hands."); }),
            Me().Has(GIFTED) && G.spells > 5 ? Option(T("Turn the gift upon yourself"), () => { G.care = 0.55; return T("You burn the sickness out, thread by thread."); }) : null,
            Option(T("Work through it"), () => { Gain(Scale() * 0.5); G.care = -0.25; return T("You go on as if nothing were wrong."); }));
    }

    static SceneData ChildTrade(int c)
    {
        var q = P(c); var n = NameOf(c); bool f = q.Has(FEMALE);
        void set(int occ) { q.occ = occ; q.skill = 14; Bond(c, 6); }
        return Scene(T($"{n} is fourteen"), T($"Your {(f ? "daughter" : "son")} {n} is old enough to begin a working life. {Cap(Pronoun(c).s)} is {Describe(c)}."),
            Option(T("Let them follow your trade"), () => { set(Me().title != 0 ? COURTIER : Me().occ is > CHILD and < RETIRED ? Me().occ : FARMER); return T($"{n} will learn from you."); }),
            Money() > Scale() * 6 && InTown() ? Option(T($"Buy an apprenticeship ({Coin(Scale() * 6)})"),
                () =>
                {
                    Gain(-Scale() * 6); var t = Pick(SMITH, WEAVER, MERCHANT, JEWELLER, MASON, BAKER, TAILOR); set(t); q.skill = 24;
                    return T($"{n} is bound to a master {OCC[t]}.");
                }) : null,
            q.learn > 14 || Class() >= PATRICIAN ? Option(T("Send them to study"),
                () =>
                {
                    Gain(-Math.Min(Money(), Scale() * 5)); q.learn = Limit(q.learn + 18); q.Set(LITERATE); set(q.learn > 40 ? SCHOLAR : SCRIBE);
                    return T($"{n} leaves with ink on both hands.");
                }) : null,
            Option(T("Give them to the faith"), () => { set(MONK); q.cls = CLERGY; if (CELIBATE(q.faith)) q.Set(VOW); Fame(3); return T($"{n} enters the cloister."); }),
            Option(T("Let them choose"), () => { Sim.ChooseWork(c); Bond(c, 12); return T($"{n} chooses to become {A(OCC[P(c).occ])}."); }));
    }
}
