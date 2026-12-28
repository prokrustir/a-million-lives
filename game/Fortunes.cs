namespace Lives.Play;

using static Lives.Engine.Defs;
using static Lives.Play.Words;
using Lives.Engine;

// Possessions, edicts, and more happenings of sickness, rule and chance.
public static partial class Game
{
    static readonly (int Month, string Name, string Text)[] FEAST =
    {
        (0, "The long night", "The boats are up on the shore, the horn goes round, and each guest must boast of something they will do before spring."),
        (1, "The burning of winter", "They carry a straw woman through the snow to the river, and the whole town sings at her."),
        (9, "The harvest dance", "There are nine trestle tables, a pig, and a band that only knows one tune."),
        (10, "The night of the open mounds", "Tonight the hills are open, and nobody goes home by the short way."),
        (4, "The May tournament", "There are ribbons on every lance. The baker’s children ride each other round the well."),
        (2, "The masked week", "For seven days nobody may ask a mask its name."),
        (5, "The chariot games", "Blue or green: a person must choose, and may not change."),
        (7, "The running of the bulls", "The gates open at dawn. Sensible people are on the balconies."),
        (8, "The night of lamps", "Every roof has a light on it, and every door is open until morning."),
        (6, "The great race", "Forty horses, thirty miles, and the youngest riders are six."),
        (3, "The drums of first rain", "The first drops fall at noon. By evening nobody has dry clothes, or wants them."),
        (11, "The naming of the hammers", "Every tool made this year is carried through the hall and given a name."),
        (9, "The opening of the deep cask", "It was sealed ninety years ago by people who hoped you would like it."),
        (5, "The silent moon", "For one night no one speaks, and everybody hears."),
        (7, "The day of scars", "Each of you shows a scar and tells the truth about it."),
        (8, "The great pie", "It takes four ovens, eleven cooks and a door taken off its hinges to serve."),
    };

    public static readonly Dictionary<string, Edict> EDICTS = new()
    {
        ["schools"] = new("A school in every county town", p => 140 * Scale() * 0.5 * Math.Sqrt(R(p.tid).provs), () =>
        {
            foreach (int k in CrownLands()) S(V(k).town).bld |= B_SCHOOL;
            Fame(10); Deed(T("opened a school in every county"));
            return T("In ten years there will be a generation that can read your other edicts.");
        }),
        ["hospitals"] = new("A hospital in every county town", p => 200 * Scale() * 0.5 * Math.Sqrt(R(p.tid).provs), () =>
        {
            foreach (int k in CrownLands()) S(V(k).town).bld |= B_HOSPITAL;
            Fame(12); Deed(T("built a hospital in every county"));
            return T("There are beds, clean water, and people whose work it is to stay.");
        }),
        ["progress"] = new("Ride through every county", p => 20 * Scale() * Math.Sqrt(R(p.tid).provs), () =>
        {
            foreach (int k in CrownLands()) V(k).unrest *= 0.6f;
            R(Me().tid).legit = (float)(Math.Min(1, R(Me().tid).legit + 0.06)); G.away = 2; Fame(6);
            return T("Two months of rain, speeches and small children with flowers. They have seen your face now.");
        }),
        ["coin"] = new("Mint lighter coins", _ => 0, () =>
        {
            var r = R(Me().tid); var g = r.pop * 1.6; r.treasury += (float)g; r.legit = (float)(Math.Max(0, r.legit - 0.08));
            r.stability = (float)(Math.Max(0, r.stability - 0.06));
            foreach (int k in CrownLands()) V(k).unrest += 0.05f;
            Fame(-8);
            return T($"The treasury gains {Coin(g)}. The bakers have scales, and are not fooled.");
        }),
        ["amnesty"] = new("Pardon every outlaw and prisoner", _ => 0, () =>
        {
            var n = 0;
            foreach (int i in PeopleWhere(q => q.Has(WANTED) && RealmOf(q) == Me().tid)) { P(i).Set(WANTED, false); if (P(i).occ == OUTLAW) P(i).occ = LABOURER; n++; }
            Fame(5); R(Me().tid).stability = (float)(Math.Max(0, R(Me().tid).stability - 0.02));
            return n != 0 ? T($"{n} people come out of the woods, blinking. Most of them go home.") : T("There is nobody to pardon. It is well received anyway.");
        }),
        ["holywar"] = new("Preach a holy war", p => 30 * Scale(), () =>
        {
            var k = Me().tid; var r = R(k); var l = new List<int>();
            for (int j = 0; j < Sim.realms.Count; j++)
            {
                if (j != k && RealmStands(j) && R(j).faith != r.faith && !AtWarWith(k, j) && !(r.truce[j] > Month())) l.Add(j);
            }
            int foe = Pick(l.Where(j => CrownLands().Any(q => Roads(q).Any(z => V(z).realm == j))));
            if (foe == NONE) return T("There is no neighbour of another faith to march on.");
            Sim.Declare(k, foe, 2, R(foe).capital); Muster(k, 2); G.lastEv++; r.stability = (float)(Math.Min(1, r.stability + 0.05));
            Deed(T($"preached a holy war against {RealmShort(foe)}"));
            return T($"Bells ring in every village. {Commas(r.armymen)} march for the faith, against {RealmShort(foe)}.");
        }),
    };

    static void RegisterFortunes()
    {
        Happening("feastday", () => Month() % 12 == FEAST[S(Me().sett).culture].Month && MyAge() > 5 ? 5 : 0,
            () =>
            {
                var f = FEAST[S(Me().sett).culture];
                return Scene(f.Name, f.Text,
                    Test(T("Put yourself at the middle of it"), "Charm", Ability(CHA), 46,
                        () =>
                        {
                            Fame(5); Mood(15); Strain(-10); var i = Meet();
                            if (i != NONE) Bond(i, 14);
                            return i != NONE ? T($"By midnight you know everybody, and {FullName(i)} rather well.") : T("By midnight you know everybody.");
                        },
                        () => { Mood(4); Fame(-2); return T("You are remembered for it. You had hoped for something else."); }),
                    Option(T("Keep it with your family"),
                        () =>
                        {
                            foreach (int i in People(Me().spouse, Me().mother, Me().father, Children(G.id))) { if (Alive(i)) Bond(i, 6); }
                            Mood(10); Strain(-6);
                            return T("You will remember this one, though nothing happened.");
                        }),
                    Option(T("Work while the others are away"), () => { Gain(Scale() * 0.6); Strain(5); return T("It is very quiet. You can hear the music from here."); }));
            },
            11);
        Happening("fastday", () => Month() % 12 == 2 && Ordinary() != 0 ? 2 : 0,
            () => Scene(T("The fast"), T($"It is the thin season of {FAITH[Me().faith][0]}. There is bread and water until the moon turns."),
                Option(T("Keep it strictly"), () => { Ability(PIE, 3); Heal(-4); Fame(1); return G.dead != null ? "" : T("By the third week the light looks different."); }),
                Option(T("Keep it where people can see"), () => { Ability(HON, -1); return T("You are very fond of the back pantry."); }),
                Option(T("Feed someone who is hungrier"), () => { Ability(KIN, 2); Fame(3); Gain(-Math.Min(Money(), Scale() * 0.4)); return T("That, says an old woman, is what it was for."); })),
            11);

        // those who are not free
        Happening("u-sold", () => Class() == THRALL && MyAge() > 8 ? 3 : 0,
            () => Scene(T("The market post"), T("Your owner has debts. You are stood on a box, and a stranger looks at your teeth."),
                Test(T("Catch the eye of the kind-looking one"), "Charm", Ability(CHA), 48, () => { NewOwner(); if (G.owner != NONE) Bond(G.owner, 15); Mood(6); Heal(6); return T("She is not kind, exactly. She is fair, and the food is better."); },
                    () => { NewOwner(); if (G.owner != NONE) Bond(G.owner, -15); Heal(-10); Mood(-10); return G.dead != null ? "" : T("The one who buys you did not look at your eyes at all."); }),
                Option(T("Stare at the ground"), () => { Mood(-8); return T("Nobody bids enough. You walk back the way you came."); }),
                Test(T("Run"), "Agility", Ability(AGI), 62,
                    () =>
                    {
                        Unbind(); Me().Set(WANTED); Job(LABOURER); Deed(T("ran from the slave market and was free")); Mood(30);
                        return T("You do not stop for two days. Nobody owns the third.");
                    },
                    () => { Heal(-25); return G.dead != null ? "" : T("You get as far as the fountain."); })),
            30);
        Happening("u-overseer", () => Class() < FREE && MyAge() > 12 ? 2.4 : 0,
            () => Scene(T("The overseer"), T("He has the stick raised over someone old enough to be your grandfather."),
                Option(T("Catch his wrist"),
                    () => { Fame(12); Ability(BRA, 3); Heal(-16); return G.dead != null ? "" : T("You are beaten in his place. People begin to save you a seat by the fire."); }),
                Option(T("Look away"), () => { Mood(-9); return T("You count the strokes. You wish that you did not."); }),
                Test(T("Say that the lord is coming"), "Wits", Ability(INT), 44,
                    () => { Fame(5); return T("He straightens his hat and listens for horses. The old man is gone when he turns round."); },
                    () => { Heal(-9); return G.dead != null ? "" : T("He has heard that one."); })),
            18);
        Happening("u-boon", () => Class() == SERF && Ordinary() != 0 ? 2 : 0,
            () => Scene(T("Boon work"), T("It is the one dry week of the year. The steward wants your hands in the lord’s field, and your own hay is lying cut."),
                Option(T("Go to the lord’s field"), () => { Gain(-Math.Min(Money(), Scale() * 0.5)); Strain(4); return T("It rains on Friday, on your hay."); }),
                Option(T("Send word that you are ill"),
                    () =>
                    {
                        if (Chance(0.4)) { Fame(-2); Gain(-Math.Min(Money(), Scale())); return T("He finds you on top of the haystack, looking well. There is a fine."); }
                        Gain(Scale() * 0.8);
                        return T("You are extremely ill until the last cart is in.");
                    }),
                Test(T("Get everyone to refuse together"), "Charm", Ability(CHA) + Me().rep * 0.3, 54,
                    () =>
                    {
                        Fame(14); ProvOf(Me()).unrest += 0.01f; Deed(T("led the refusal of boon work"));
                        return T("He looks at sixty people, sitting quietly on a wall. He goes away.");
                    },
                    () => { Heal(-14); Fame(4); return G.dead != null ? "" : T("Six of you sit on the wall. It is not enough of you."); })),
            24);
        Happening("u-reward", () => Class() < FREE && Me().skill > 45 && MyAge() > 20 ? 1.2 : 0,
            () => Scene(T("A question from the lord"), T("“They tell me you are the only one here who knows what he is doing. What would you have, if I gave you one thing?”"),
                Test(T("“My freedom.”"), "Renown", Me().rep + 40, 50,
                    () => { Me().cls = FREE; Mood(30); Fame(6); Deed(T("was freed by the lord’s own hand")); return T("He laughs, then stops laughing, and sends for the clerk."); },
                    () => { Gain(Scale() * 3); return T("He gives you a coat instead. It is a good coat."); }),
                Option(T("“Schooling for my children.”"),
                    () =>
                    {
                        foreach (int c in Children(G.id)) { if (Alive(c)) { P(c).learn = Limit(P(c).learn + 22); Bond(c, 10); if (P(c).learn > 14) P(c).Set(LITERATE); } }
                        return T("The chaplain is told to see to it, and he does.");
                    }),
                Option(T("“Seed corn.”"), () => { Gain(Scale() * 6); return T("You get six sacks, and a long look."); })),
            60);

        // bodies that fail
        Happening("d-leper", () => 5 * Suffering(LEPER),
            () => Scene(T("The bell and the grey cloak"), T("The physician washes his hands twice. You must live apart now, he says, and ring when you walk."),
                Option(T("Go to the leper house"), () => { Mood(-6); Strain(-10); Ability(PIE, 2); G.flags["lazar"] = 1; return T("There is a garden. There is even music. Nobody there flinches."); }),
                Option(T("Hide it under gloves"),
                    () =>
                    {
                        Strain(10);
                        if (Chance(0.4)) { Fame(-20); return T("A glove comes off at the market. You had not known a square could empty so fast."); }
                        return T("You learn to shake hands with no one.");
                    }),
                Option(T("Seek the holy spring"),
                    () =>
                    {
                        if (Chance(0.12))
                        {
                            Me().cond &= ~LEPER; Deed(T("was healed of leprosy")); Mood(30);
                            return T("You go in grey, and come out new. Nobody can explain it, least of all you.");
                        }
                        Ability(PIE, 3);
                        return T("You are not healed. You are less afraid.");
                    })),
            20);
        Happening("d-blind", () => 4 * Suffering(BLIND),
            () => Scene(T("The dark"), T("It has been a season now. You know the house by its corners."),
                Option(T("Learn to work by touch"), () => { Learn("skill", 5); Ability(DIL, 3); return T("Your hands knew most of it already."); }),
                Option(T("Learn the old songs"), () => { Ability(CHA, 4); if (Chance(0.3)) Job(MINSTREL); Fame(4); return T("People come to hear you. They bring their children."); }),
                Option(T("Curse whoever is near"),
                    () =>
                    {
                        foreach (int i in People(Me().spouse, Children(G.id))) { if (Alive(i)) Bond(i, -6); }
                        Mood(-4);
                        return T("They go on putting things where you can find them.");
                    })),
            24);
        Happening("d-cough", () => 4 * Suffering(CONSUMPTIVE),
            () => Scene(T("Blood on the sleeve"), T("You have become good at hiding it."),
                Option(T("Go to the mountains for the air"),
                    () =>
                    {
                        Gain(-Math.Min(Money(), Scale() * 5));
                        if (Chance(0.2))
                        {
                            Me().cond &= ~CONSUMPTIVE; Mood(20);
                            return T("You breathe thin, cold air all winter. In spring you notice that you have not coughed for a week.");
                        }
                        Heal(12);
                        return T("It helps. It does not cure.");
                    }),
                Option(T("Tell the people you love"), () => { foreach (int i in People(Me().spouse, Children(G.id))) { if (Alive(i)) Bond(i, 14); } Strain(-8); return T("They already knew."); }),
                Option(T("Say nothing and work"), () => { Gain(Scale()); Heal(-6); return G.dead != null ? "" : T("There is a great deal you would like to finish."); })),
            20);
        Happening("d-mind", () => 4 * Suffering(MAD),
            () => Scene(T("The other voice"), T("It is polite. It uses your name. No one else turns round."),
                Option(T("Argue with it"),
                    () =>
                    {
                        Strain(8);
                        if (Chance(0.25)) { Me().cond &= ~MAD; Mood(20); return T("One morning you win. The quiet is enormous."); }
                        return T("It is better at this than you are.");
                    }),
                Option(T("Ask the cloister to take you in for a while"),
                    () =>
                    {
                        Gain(-Math.Min(Money(), Scale() * 2)); Strain(-20); Mood(8);
                        if (Chance(0.35)) Me().cond &= ~MAD;
                        return T("They give you a bed, a spade and a row of beans. It is the beans that help.");
                    }),
                Option(T("Write down what it says"), () => { Fame(Chance(0.4) ? 10 : -8); Learn("learn", 2); return T("Some think it is prophecy. Some think it is what it is."); })),
            20);

        // the older peoples
        Happening("p-dwarf", () => Me().folk == 1 && Ordinary() != 0 ? 1.6 : 0,
            () => Scene(T("A grudge in the book"), T("It is written in your great-grandfather’s hand: nine silver nails, never paid for. The debtor’s heirs live two halls down."),
                Option(T("Go and ask for the nails"),
                    () =>
                    {
                        if (Chance(0.5)) { Fame(6); Gain(Scale() * 2); return T("They have been waiting to be asked. They have kept them polished."); }
                        Fame(2);
                        return T("They have a book as well. In theirs, you owe them a goat.");
                    }),
                Option(T("Strike the line out"), () => { Ability(KIN, 2); Fame(-3); return T("The ink is a hundred and forty years old. It takes a knife."); }),
                Option(T("Write it out again, more clearly"), () => { Ability(DIL, 1); Mood(5); return T("It is good to leave something for the children."); })),
            90);
        Happening("p-dwarf2", () => Me().folk == 1 && Ordinary() != 0 && Me().occ is MINER or SMITH or MASON or JEWELLER or ARMOURER ? 2 : 0,
            () => Scene(T("The stone is singing"), T("You hear it through the hammer: a high note, very far down, where no one has dug."),
                Test(T("Dig towards it"), "Skill", Me().skill, 56,
                    () => { Gain(Scale() * 25); Fame(14); Deed(T("opened a singing vein")); return T("It opens like a door. You are the first to bring light in here."); },
                    () => { Heal(-20); return G.dead != null ? "" : T("It was water. A great deal of water."); }),
                Option(T("Mark the wall and leave it"), () => { Fame(3); return T("The old ones nod. Some doors are not for this year."); })),
            60);
        Happening("p-elf", () => Me().folk == 2 && Ordinary() != 0 ? 1.8 : 0,
            () => Scene(T("A mortal grown old"), T("You met when they were seven, and gave you a wooden horse. Now they are carried to your door in a chair, to say goodbye."),
                Option(T("Bring out the horse"), () => { Mood(-6); Ability(KIN, 3); return T("You had kept it. They hold it all afternoon."); }),
                Option(T("Say that you do not remember"), () => { Mood(-14); return T("They are kind about it. That is the worst thing."); }),
                Option(T("Vow not to befriend them again"), () => { Ability(CHA, -3); Strain(6); return T("You have vowed it before."); })),
            80);
        Happening("p-elf2", () => Me().folk == 2 && Ordinary() != 0 ? 1.2 : 0,
            () => Scene(T("They want the elder trees"), T("The town needs beams, and offers a price that would roof every hall you have."),
                Option(T("Refuse"), () => { Fame(6); Ability(PIE, 2); return T("They will ask again in thirty years. It will be other people."); }),
                Option(T("Choose three, and ask their pardon"), () => { Gain(Scale() * 10); return T("You sing to each of them first. The axemen take their hats off, and do not know why."); }),
                Test(T("Turn the paths about"), "Intellect", Ability(INT), 48, () => { Mood(8); return T("The axemen walk all day, and come out where they went in."); },
                    () => { Fame(-4); return T("One of them has a compass."); })),
            80);
        Happening("p-orc", () => Me().folk == 3 && Ordinary() != 0 ? 1.8 : 0,
            () => Scene(T("A challenge at the fire"), T("A younger one wants your place in the circle. It must be answered before the meat is cold."),
                Test(T("Fight"), "Strength and arms", (Ability(STR) + Me().arms) / 2.0, 48,
                    () => { Fame(10); return T("You put them down, and give them the first cut of the meat. That is how it is done."); },
                    () => { Heal(-18); Fame(-6); return G.dead != null ? "" : T("You sit further from the fire now."); }),
                Option(T("Move over and make room"), () => { Fame(Chance(0.5) ? 6 : -8); return T("Nobody has seen that before. They talk about it for a long time."); }),
                Test(T("Make the circle laugh"), "Charm", Ability(CHA), 54, () => { Fame(8); return T("It is hard to fight someone while you are wheezing."); },
                    () => { Heal(-10); Fame(-4); return G.dead != null ? "" : T("They did not think it was funny."); })),
            40);
        Happening("p-orc2", () => Me().folk == 3 && Ordinary() != 0 && RealmOf(Me()) != NONE ? 1.2 : 0,
            () => Scene(T("They close the shutters"), T("You have come to sell hides. The street empties in front of you like water."),
                Option(T("Set up your stall and wait"), () => { Gain(Scale() * 1.5); Ability(TEM, -2); return T("By afternoon a child comes, on a dare. By evening you have sold everything."); }),
                Option(T("Give them something to be afraid of"), () => { Fame(-8); Mood(5); G.crime += 0.5; return T("It is very satisfying. The price of hides next year is not."); }),
                Option(T("Leave the hides at the church door"), () => { Fame(8); return T("Next year there is one shutter open."); })),
            50);
        Happening("p-half", () => Me().folk == 4 && Ordinary() != 0 ? 1.8 : 0,
            () => Scene(T("A matter of the prize marrow"), T("Yours has been measured and so has your cousin’s. There is a thumb’s breadth in it, and whose thumb is disputed."),
                Option(T("Demand a second measuring"), () => { Fame(Chance(0.5) ? 7 : -5); return T("A committee is formed. It is still sitting."); }),
                Option(T("Let your cousin have it"), () => { var i = MySibling(); if (i != NONE) Bond(i, 12); Mood(4); return T("You are given the second-best rosette, and the best slice of pie."); }),
                Test(T("Swap them in the night"), "Agility", Ability(AGI), 46, () => { Fame(6); Ability(HON, -2); return T("You win, and must live with it. You live with it well."); },
                    () => { Fame(-9); return T("You meet your cousin in the dark, carrying yours."); })),
            60);
        Happening("p-half2", () => Me().folk == 4 && Ordinary() != 0 ? 0.9 : 0,
            () => Scene(T("A map falls out of a cookery book"), T("It is behind the page for seed cake. It goes over the hills, and a long way past them."),
                Option(T("Go, without a handkerchief"),
                    () =>
                    {
                        G.away = 3; Ability(BRA, 6); Fame(8); Gain(Scale() * Between(2, 30)); Deed(T("went over the hills and came back"));
                        return T("You are back by the end of the season, thinner, with a sword you use for toasting.");
                    }),
                Option(T("Bake the cake"), () => { Mood(8); return T("It is an excellent cake."); })),
            200);

        // women's lives and great households
        Happening("h-consort", () => Alive(Me().spouse) && P(Me().spouse).title == 3 && Me().title == 0 ? 6 : 0,
            () =>
            {
                var i = Me().spouse;
                return Scene(T("Beside the throne"), T($"{Titled(i)} has not slept. There is a treaty on the bed, and two of the lords are lying about it."),
                    Test(T("Say which two"), "Wits", Ability(INT), 46,
                        () =>
                        {
                            Bond(i, 14); G.favour += 6; Fame(4); R(P(i).tid).stability = (float)(Math.Min(1, R(P(i).tid).stability + 0.04));
                            return T("You are asked again the next night, and the next.");
                        },
                        () => { Bond(i, -6); G.favour -= 2; return T("You name the wrong ones. It takes a year to mend."); }),
                    Option(T("Take the treaty away and put out the candle"), () => { Bond(i, 12); Mood(5); return T("It is the best thing anyone does for the realm that week."); }),
                    Option(T("Ask for a post for your brother"), () => { Bond(i, -4); G.favour += 3; Gain(Scale() * 8); return T("He is made keeper of something. He does not know what it is."); }));
            },
            10);
        Happening("h-regent", () => Me().title == 0 && CrownedChild() != NONE ? 9 : 0,
            () =>
            {
                var c = CrownedChild(); var r = R(P(c).tid);
                return Scene(T("Regent"), T($"{Titled(c)} is {AgeOf(P(c))}, and wants to go outside. The council wants a decision about the salt tax."),
                    Option(T("Take the chair yourself"),
                        () =>
                        {
                            Fame(8); Strain(8); r.stability = (float)(Math.Min(1, r.stability + 0.05)); G.favour += 5; Deed(T("ruled as regent for a child"));
                            return T("You rule from beside an empty chair with a cushion on it.");
                        }),
                    Option(T("Let the great lords decide"), () => { r.stability = (float)(Math.Max(0, r.stability - 0.04)); Bond(c, 6); return T("They decide. It is very good for the great lords."); }),
                    Option(T("Let the child hear the arguments"), () => { P(c).SetAttr(INT, Limit(P(c).Attr(INT) + 4)); Bond(c, 8); return T("“Why not half?” asks the child. Nobody has an answer."); }));
            },
            12);
        Happening("h-gossip", () => IsF() && Ordinary() != 0 ? 1.4 : 0,
            () => Scene(T("At the washing stones"), T("Everything that happens in the parish is decided here, some days before it happens."),
                Option(T("Listen"), () => { G.secrets += Chance(0.5) ? 1 : 0; return T("You learn who, and when, and what she said when she found out."); }),
                Option(T("Speak up for the one who is not there"), () => { Fame(4); Ability(HON, 1); return T("There is a pause. Then somebody says, well, that is true."); }),
                Option(T("Add something of your own"),
                    () =>
                    {
                        var i = KnownHere(-101, 0);
                        if (i != NONE) P(i).rep -= 6;
                        Mood(5);
                        return i != NONE ? T($"By supper the whole town knows about {NameOf(i)}.") : T("It is not even true. It goes very well.");
                    })),
            20);
        Happening("h-midwife", () => Me().occ == MIDWIFE ? 3 : 0,
            () => Scene(T("A birth in the snow"), T("The child is lying crosswise, and the mother has stopped shouting. That is the bad sign."),
                Test(T("Turn the child"), "Skill", Me().skill, 48, () => { Fame(8); Learn("skill", 3); return T("They call her after you. That makes nineteen."); },
                    () => { Mood(-15); Learn("skill", 2); return T("You save one of them. You walk home by the river."); }),
                Option(T("Send for the surgeon"), () => { Fame(-2); return T("He comes in the morning, when it is over, and sends a bill."); })),
            14);

        // childhood
        Happening("c-fair", () => MyAge() > 5 && MyAge() < 13 ? 2.4 : 0,
            () => Scene(T("The fair comes"), T("You have one penny, and there is a two-headed calf."),
                Option(T("See the calf"), () => { Mood(8); return T("One of the heads is stitched on. You tell nobody."); }),
                Option(T("Buy gingerbread for your mother"),
                    () => { var q = Me().mother; if (Alive(q)) Bond(q, 14); Ability(KIN, 1); return T("It is broken when you get home. She keeps the pieces in a tin."); }),
                Test(T("Win something at the coconuts"), "Agility", Ability(AGI), 50,
                    () => { Mood(12); Gain(5); return T("You win a wooden knight with a chipped nose. He goes everywhere with you."); },
                    () => T("You hit the man who runs it."))),
            24);
        Happening("c-secret", () => MyAge() > 7 && MyAge() < 14 ? 1.8 : 0,
            () =>
            {
                var i = SomeoneHere(q => BodyAge(q) > 6 && BodyAge(q) < 14);
                if (i == NONE) return null;
                return Scene(T("A den in the woods"), T($"You and {FullName(i)} have built it out of branches and a stolen door. There is an oath."),
                    Option(T("Swear it in blood"), () => { Bond(i, 45); Me().friend = i; P(i).friend = G.id; return T($"You both have the scar for life. {NameOf(i)} faints."); }),
                    Option(T("Appoint yourself ruler"), () => { Ability(AMB, 3); Bond(i, -4); return T($"There are two of you. {NameOf(i)} is a duke by teatime."); }),
                    Option(T("Use it to read alone"), () => { Learn("learn", 4); return T("It leaks on the page about dragons."); }));
            },
            60);
        Happening("c-loss", () => MyAge() > 5 && MyAge() < 14 && new[] { Me().mother, Me().father }.Any(i => i != NONE && !Alive(i)) ? 2 : 0,
            () => Scene(T("The empty place at the table"), T("Nobody sits in it. Nobody moves the bowl."),
                Option(T("Sit in it"), () => { Ability(BRA, 2); Ability(DIL, 2); return T("There is a silence. Then somebody passes you the bread."); }),
                Option(T("Ask what they were like"), () => { Mood(5); Strain(-6); return T("You hear about the time with the goose. You had not known they were ever young."); }),
                Option(T("Run away for a day"), () => { Mood(-4); return T("You are found in the churchyard. No one is angry."); })),
            200);
        Happening("c-page", () => MyAge() > 7 && MyAge() < 13 && Class() >= GENTRY ? 3 : 0,
            () => Scene(T("Sent to another house"), T("It is what is done. You will carry cups for a stranger until you are grown."),
                Option(T("Learn to fight"), () => { Learn("arms", 9); Ability(STR, 2); return T("You are knocked down every morning for a year, and then you are not."); }),
                Option(T("Learn to please"), () => { Ability(CHA, 5); G.favour += 5; return T("You know everybody’s wine, and most of their quarrels."); }),
                Option(T("Cry until they send you back"), () => { Mood(-6); Fame(-3); return T("It takes eleven days."); })),
            300);

        // middle of life
        Happening("o-crossroad", () => Ordinary() != 0 && MyAge() > 34 && MyAge() < 52 ? 1.6 : 0,
            () => Scene(T("Someone you might have been"), T("You meet them on the road: same age, same village, another life entirely."),
                Option(T("Envy them"), () => { Ability(AMB, 4); Mood(-8); return T("You walk home faster than you came."); }),
                Option(T("Buy them a drink"), () => { Mood(8); return T("It turns out that they had been envying you."); }),
                Option(T("Change something"), () => { if (G.career != null) G.career.p = Math.Min(95, G.career.p + 20); Ability(BRA, 2); Strain(-6); return T("You cannot say what is different. Others can."); })),
            200);
        Happening("o-lawsuit", () => Ordinary() != 0 && Me().land > Scale() * 10 ? 1.5 : 0,
            () => Scene(T("A question of title"), T("A lawyer has found that your best field was sold twice in your grandfather’s time."),
                Test(T("Fight it"), "Learning", (Me().learn + Ability(INT)) / 2.0, 46, () => { Fame(4); return T("The other deed is dated on a day that did not exist."); },
                    () => { Me().land *= 0.75; return T("You lose the field, and pay for the wax."); }),
                Option(T("Settle"), () => { Me().land *= 0.9; return T("You keep most of it, and all of your evenings."); }),
                G.secrets > 0 ? Option(T("Mention what you know about the judge"), () => { G.secrets--; Fame(-2); return T("The case is found to be without merit."); }) : null),
            60);
        Happening("o-orphan", () => Ordinary() != 0 && Alive(Me().spouse) && MyAge() > 22 ? 1.1 : 0,
            () =>
            {
                var i = SomeoneHere(q => BodyAge(q) < 10 && !new[] { q.mother, q.father }.Any(Alive));
                if (i == NONE) return null;
                return Scene(T("Nobody’s child"), T($"{FullName(i)}, aged {AgeOf(P(i))}, has been sleeping in your woodshed. Both parents are dead."),
                    Option(T("Set another place at the table"),
                        () =>
                        {
                            Bond(i, 60, "ward"); P(i).health = 75; P(i).wealth += Scale() * 3; Gain(-Math.Min(Money(), Scale() * 3)); Ability(KIN, 3);
                            Fame(8); Deed(T($"took in the orphan {FullName(i)}"));
                            return T($"{Cap(Pronoun(i).s)} eats as if someone might take the bowl away. After a month {Pronoun(i).s} stops.");
                        }),
                    Option(T("Take the child to the cloister"), () => { P(i).health = Math.Max(P(i).health, 55); Fame(2); return T("The door has a little hatch in it, at just that height."); }),
                    Option(T("Leave food out, and say nothing"), () => { Ability(KIN, 1); return T("The bowl is empty every morning, and washed."); }));
            },
            60);
        Happening("o-beastnews", () => Ordinary() != 0 && BeastNear(Me()) != null ? 4 : 0,
            () =>
            {
                var z = BeastNear(Me())!; var n = BEAST[z.menace];
                return Scene(T($"Word of the {n}"), T($"It has come as far as {SNAME[z.id]}. People are sleeping in the church."),
                    Option(T("Send what help you can"), () => { Gain(-Math.Min(Money(), Scale() * 2)); Fame(5); return T("You send blankets, bread and arrows. It is not a small thing."); }),
                    Option(T("Bar your door"), () => { Strain(5); return T("You lie awake and tell yourself that it is the wind."); }),
                    Test(T("Track it to its lair"), "Agility", Ability(AGI), 48,
                        () => { G.flags["lair"] = Month(); Learn("arms", 6); Fame(6); return T("You know where it sleeps now. That is worth ten spears."); },
                        () => { Heal(-18); return G.dead != null ? "" : T("It knew where you were first."); }));
            },
            14);

        // a new teaching, and gates against the plague
        Action("newfaith", "Faith", "Found a new faith", "Break with the old teaching and gather your own followers. Those in power will notice.",
            p => Fit(p) && Ability(PIE) > 68 && p.rep > 30 && p.title == 0 && G.flags["prophet"] == 0,
            _ =>
            {
                if (!Try((Ability(CHA) + Ability(PIE)) / 2.0 + Me().rep * 0.15, 62))
                {
                    Fame(-10); Strain(12);
                    if (Chance(0.3)) return Caught("heresy", 1.3);
                    return T("They came to hear a sermon and heard something else. Most of them leave before the end.");
                }
                var f = Sim.FoundFaith(G.id);
                if (f == NONE) return T("The world is already full of new teachings. Yours is taken for one of the others.");
                G.flags["prophet"] = 1; G.lastEv++; Fame(20); Deed(T("founded a new faith"));
                newFaiths[f] = FAITH[f][0];
                G.pending = Scene(T("What shall it be called?"), T("They are sitting on the hillside in the dusk, a few hundred of them, waiting for you to say it."),
                    new Opt { t = T("Give it a name"), ask = T("Name your faith"), f = t => { if (t != "") newFaiths[f] = t; NameFaiths(); return T($"They say it back to you, all together: {FAITH[f][0]}."); } },
                    Option(T($"Keep the name the people use: {FAITH[f][0]}"), () => T("It was already theirs.")));
                return T("You say aloud what you have thought for years.");
            },
            odds: p => Odds((Ability(CHA) + Ability(PIE)) / 2.0 + p.rep * 0.15, 62));
        Action("close", "Lordship", "Shut the gates against plague", "Fewer will catch it, trade stops, and people will hate it.",
            p => p.title > 0 && Seats(p).Any(z => z.inf[1] > 0 && (z.bld & B_SHUT) == 0),
            _ =>
            {
                var n = 0;
                foreach (var z in Seats(Me())) { if (z.inf[1] > 0 && (z.bld & B_SHUT) == 0) { z.bld |= B_SHUT; z.unrest = (float)(Math.Min(1, z.unrest + 0.08)); n++; } }
                Fame(-2);
                return T($"The gates of {n} {(n == 1 ? T("place are") : T("places are"))} barred, and food is passed over the wall in baskets.");
            });
        Happening("i-proposal", () => Ordinary() != 0 && MyAge() > 16 && MyAge() < 45 && Me().spouse == NONE && !Me().Has(VOW) ? 1.6 : 0,
            () =>
            {
                var i = First(Matches(G.id).Where(i => BondWith(i).v > -10).OrderByDescending(i => BondWith(i).v));
                if (i == NONE) return null;
                var q = P(i);
                return Scene(T($"{NameOf(i)} has come to ask"), T($"{FullName(i)}, {AgeOf(q)}, {A(OCC[q.occ])} of {SNAME[q.sett]}, stands in your doorway in borrowed shoes and asks you to marry."),
                    Option(T("Say yes"),
                        () =>
                        {
                            Sim.Wed(G.id, i); Bond(i, 35); Mood(16); Deed(T($"married {FullName(i)}"));
                            return T($"You say it before the end of the question. {NameOf(i)} forgets the rest of the speech.") + MarriedInto(i);
                        }),
                    Option(T("Ask for time"), () => { Bond(i, 6); return T($"“Take all you like,” says {NameOf(i)}, and means a week."); }),
                    Option(T("Say no"), () => { Bond(i, -22); return T($"{NameOf(i)} nods several times, and leaves the flowers."); }));
            },
            16);
        Happening("i-friend", () => Ordinary() != 0 && Me().mood < 45 ? 3 : 0,
            () =>
            {
                var i = Acquaintance((q, _, v) => v > 35 && IsHere(q));
                if (i == NONE) return null;
                return Scene(T($"{NameOf(i)} has noticed"), T($"“You are not yourself,” says {FullName(i)}, and puts a pot of something hot on the table without being asked."),
                    Option(T("Tell them everything"), () => { Strain(-14); Mood(14); Bond(i, 14); return T("It is dark by the time you finish. Nothing is solved, and it is better."); }),
                    Option(T("Say that you are only tired"), () => { Mood(4); return T($"{NameOf(i)} does not believe it, and stays anyway."); }));
            },
            14);
        Happening("i-attack", () => Ordinary() != 0 && Acquaintance((q, _, v) => v < -55 && IsHere(q)) != NONE ? 2.4 : 0,
            () =>
            {
                var i = Acquaintance((q, _, v) => v < -55 && IsHere(q));
                if (i == NONE) return null;
                return Scene(T("Footsteps behind you"), T($"It is late, and the lane is narrow. {FullName(i)} has been waiting for this, and has brought a cudgel."),
                    Test(T("Turn and fight"), "Arms", (Me().arms + Ability(STR)) / 2.0, 46,
                        () => { P(i).health = Math.Max(6, P(i).health - 30); Bond(i, -5); Fame(3); return T($"You leave {NameOf(i)} sitting in the gutter, looking at the cudgel."); },
                        () => { Heal(-24); return G.dead != null ? "" : T("You are found by the lamplighter."); }),
                    Test(T("Talk"), "Charm", Ability(CHA), 56, () => { Bond(i, 45); return T("It turns out that neither of you is sure any more how it began."); },
                        () => { Heal(-18); return G.dead != null ? "" : T($"{NameOf(i)} did not come to talk."); }),
                    Test(T("Run"), "Agility", Ability(AGI), 42, () => T("You know the lanes better."),
                        () => { Heal(-14); Fame(-3); return G.dead != null ? "" : T("You run into the wall at the end of the lane."); }));
            },
            16);
        Happening("i-childletter", () => (Children(G.id).Any(i => Alive(i) && P(i).sett != Me().sett && BodyAge(P(i)) > 15) ? 1.6 : 0),
            () =>
            {
                var i = Pick(Children(G.id).Where(i => Alive(i) && P(i).sett != Me().sett && BodyAge(P(i)) > 15));
                if (i == NONE) return null;
                var q = P(i); var c = Children(i).Where(Alive).Count();
                return Scene(T($"A letter from {NameOf(i)}"),
                    T($"{Cap(Pronoun(i).s)} is {A(OCC[q.occ])} in {SNAME[q.sett]}{(q.spouse != NONE && Alive(q.spouse) ? T($", married to {NameOf(q.spouse)}") : T(", and still alone"))}{(c != 0 ? T($", with {(c == 1 ? T("one child") : c + " children")}") : "")}. {(q.health < 40 ? T("The handwriting is not steady.") : q.wealth < Scale() * 2 ? T("There is a line crossed out, about money.") : T("It is a cheerful letter, and rather short."))}"),
                    Option(T("Write back at length"), () => { Bond(i, 14); Mood(5); return T("You put in the weather, the neighbours and the cat. You leave out how much you look down the road."); }),
                    Option(T($"Send {Coin(Scale() * 2)}"), () => { var g = Math.Min(Money(), Scale() * 2); Gain(-g); q.wealth += g; Bond(i, 20); return T("You sew it into the hem of a shirt."); }),
                    Option(T("Ask them to come home"),
                        () =>
                        {
                            if (Chance(0.35))
                            {
                                MoveTo(i, Me().sett); Bond(i, 8); Mood(14);
                                return T($"At the end of the month there is {NameOf(i)}, on the road, with everything on one cart.");
                            }
                            Bond(i, -5);
                            return T("The next letter does not mention it.");
                        }));
            },
            14);
        Happening("i-sibloan", () => (Ordinary() != 0 && Money() > Scale() * 8 && Siblings(G.id).Any(i => Alive(i) && P(i).wealth < Scale() * 3 && BodyAge(P(i)) > 17) ? 1.6 : 0),
            () =>
            {
                var i = Pick(Siblings(G.id).Where(i => Alive(i) && P(i).wealth < Scale() * 3 && BodyAge(P(i)) > 17));
                if (i == NONE) return null;
                var c = Math.Min(Money() * 0.3, Scale() * 5);
                return Scene(T($"Your {KinWord(i)} is in trouble"), T($"{NameOf(i)} does not sit down. It is {Coin(c)}, it is urgent, and it is the last time."),
                    Option(T("Give it"), () => { Gain(-c); P(i).wealth += c; Bond(i, 28); return T("It is not the last time. You had not thought it would be."); }),
                    Option(T("Lend it, in writing"),
                        () =>
                        {
                            Gain(-c); P(i).wealth += c; G.loans.Add(new Loan { sum = c * 1.05, due = Month() + 18, to = i }); Bond(i, 4);
                            return T($"{NameOf(i)} signs without reading it.");
                        }),
                    Option(T("Refuse"), () => { Bond(i, -30); return T("The door does not slam. That is worse."); }));
            },
            24);
        Happening("i-betrayal", () => (Ordinary() != 0 && G.crime > 2) || (G.secrets > 1 && Ordinary() != 0) ? 1.4 : 0,
            () =>
            {
                var i = Acquaintance((q, _, v) => v > 10 && IsHere(q) && q.Attr(HON) < 45);
                if (i == NONE) return null;
                return Scene(T("Someone has been talking"), T($"The bailiff knows something that you told to one person only. That person was {FullName(i)}."),
                    Option(T("Confront them"), () => { Bond(i, -30); Fame(2); return T($"{NameOf(i)} weeps, and says that they were frightened. It may be true."); }),
                    Option(T("Say nothing, and feed them lies from now on"), () => { G.secrets++; Ability(HON, -2); return T("The bailiff spends a cold night in the wrong barn."); }),
                    Option(T("Pay the bailiff"), () => { Gain(-Math.Min(Money(), Scale() * 3)); G.crime = Math.Max(0, G.crime - 2); return T("He finds that he misheard."); }));
            },
            30);
        Happening("i-bequest",
            () => Ordinary() != 0 && Acquaintance((q, i, v) => v > 45 && BodyAge(q) > 58 && !Children(i).Any(Alive) && !Sim.Kin(i, G.id) && q.wealth > Scale() * 3) != NONE ? 4 : 0,
            () =>
            {
                var i = Acquaintance((q, i, v) => v > 45 && BodyAge(q) > 58 && !Children(i).Any(Alive) && !Sim.Kin(i, G.id) && q.wealth > Scale() * 3);
                if (i == NONE) return null;
                var g = P(i).wealth * 0.5;
                return Scene(T($"{NameOf(i)} has no children"), T($"“So I have been thinking,” says {FullName(i)}, “about who has actually been here.” There is {Coin(g)} in the box on the table."),
                    Option(T("Accept it"), () => { P(i).wealth -= g; Gain(g); Bond(i, 10); return T("You are told not to make a fuss about it."); }),
                    Option(T("Ask that it go to the poor"), () => { P(i).wealth -= g; Fame(12); Ability(KIN, 2); Bond(i, 14); return T("The old face is delighted. It was a test, or it is one now."); }),
                    Option(T("Ask for the story behind the box instead"), () => { Mood(12); Bond(i, 20); return T("It takes until morning, and there is a duchess in it."); }));
            },
            60);
        Happening("i-noblefavour", () => Ordinary() != 0 && Class() < GENTRY ? 1.1 : 0,
            () =>
            {
                var l = S(Me().sett).lord;
                if (l == NONE || !Alive(l) || l == G.id || Sim.Kin(l, G.id)) return null;
                return Scene(T($"{Titled(l)} wants something"), T("It is only a small thing, says the steward: a letter to be carried, at night, to a house that has no name on it."),
                    Option(T("Carry it"),
                        () =>
                        {
                            Bond(l, 18); G.favour += 5; Gain(Scale());
                            if (Chance(0.5)) G.secrets++;
                            return T("A hand takes it through the crack of the door. You did not see the ring. You did see the ring.");
                        }),
                    Test(T("Read it first"), "Learning", Me().learn + 12, 44,
                        () => { G.secrets += 2; Bond(l, 8); return T("You seal it again with a warm knife. Now you know who will be count next year."); },
                        () => { Bond(l, -35); return T("You tear the seal. The steward looks at the seal, and then at you."); }),
                    Option(T("Say that you are ill"), () => { Bond(l, -8); return T("The steward writes your name down on a second list."); }));
            },
            40);
        Happening("i-marriedlove", () => Ordinary() != 0 && Alive(Me().spouse) ? 1 : 0,
            () =>
            {
                var i = Me().spouse; var v = BondWith(i).v;
                return v > 40 ? Scene(T($"Something {NameOf(i)} has been hiding"), T($"{Cap(Pronoun(i).s)} has been getting up before dawn for weeks. Today there is a parcel on your chair."),
                    Option(T("Open it"),
                        () =>
                        {
                            Mood(18); Bond(i, 8);
                            return Pick(T("It is a coat, and it fits. Every stitch was made in the dark."), T("It is your father’s knife, bought back from the man you sold it to."), T("It is a chair for your back. It is not a beautiful chair. You sit in it for the rest of your life."));
                        }),
                    Option(T("Pretend not to have seen it"), () => { Mood(10); Bond(i, 4); return T("You are given it formally, after supper, with a speech."); })) : v < -15 ? Scene(T($"{NameOf(i)} is packing"), T("There are two bundles by the door. One is very small."),
                    Test(T("Ask them to stay"), "Charm", Ability(CHA) + Ability(KIN) * 0.2, 54,
                        () => { Bond(i, 35); return T("The bundles stay by the door for a week, and then they are gone, back into the chest."); },
                        () => { Bond(i, -20); Mood(-14); return T($"{NameOf(i)} goes to {Pronoun(i).p} sister’s, and comes back for the winter, and does not talk about it."); }),
                    Option(T("Help carry them"), () => { Bond(i, -10); Mood(-8); return T("You walk as far as the bridge together. It is the longest talk you have had for years."); })) : null;
            },
            30);
        Action("buyitem", "Livelihood", "Buy something for yourself", "A better house, a horse, arms, books or clothes. Each one changes your chances.",
            p => Fit(p) && p.cls > THRALL,
            arg =>
            {
                string k = arg.Word; var x = NextItems().Find(q => q.k == k);
                if (x == null) return T("There is nothing better to be had.");
                if (Money() < x.c) return T($"{Cap(x.n)} would cost {Coin(x.c)}.");
                Gain(-x.c); G.items[k] = x.l; Mood(6);
                if (k == "home" && x.l > 2) Fame(4);
                return T($"You now have {x.n}.");
            },
            need: "item");
        Action("sellitem", "Livelihood", "Sell your best belongings", "You get about half of what they cost.",
            p => Fit(p) && G.items.Values.Any(v => v > 0),
            _ =>
            {
                var (k, v) = G.items.Where(e => e.Value > 0).MaxBy(e => ITEMS[e.Key].cost[(int)e.Value]); var l = (int)v;
                var c = ITEMS[k].cost[l] * Scale() * 0.5; G.items[k] = l - 1; Gain(c); Mood(-5);
                return T($"You sell {ITEMS[k].n[l]} for {Coin(c)}.");
            });

        // strain that breaks
        Happening("breaking", () => G.strain > 80 && MyAge() > 12 ? 14 : 0,
            () => Scene(T("You cannot get up"), T("It is an ordinary morning. Your boots are beside the bed. You look at them for an hour."),
                Option(T("Stay in bed"), () => { G.away = 2; Strain(-55); Mood(6); return T("You sleep for most of two months. The world goes on, which is both a pity and a relief."); }),
                Option(T("Get up"),
                    () =>
                    {
                        Heal(-12); Strain(-12);
                        if (Chance(0.12)) Me().cond |= MAD;
                        return G.dead != null ? "" : T("You manage it. You manage it again the next day. Something in you goes quiet.");
                    }),
                Option(T("Shout at whoever comes in"),
                    () => { Strain(-30); foreach (int i in People(Me().spouse, Children(G.id))) { if (Alive(i)) Bond(i, -12); } return T("You feel better. Nobody else does."); }),
                Option(T("Go and dig in the garden"), () => { Strain(-28); G.routine = "rest"; return T("By evening there is a row of beans, and you have not thought about anything for six hours."); })),
            10);
        Happening("t-hot", () => Ordinary() != 0 && HasTrait(T("Hot-headed")) ? 1.4 : 0,
            () =>
            {
                var i = SomeoneHere(Grown);
                if (i == NONE) return null;
                return Scene(T("It takes one word"), T($"{FullName(i)} says it, smiling, in front of everybody. Your ears are already ringing."),
                    Option(T("Hit them"), () => { Bond(i, -35); Fame(-3); Heal(-5); return G.dead != null ? "" : T("It is over before you have decided. Your knuckles hurt for a week."); }),
                    Test(T("Count to ten"), "Calm", 100 - Ability(TEM), 40, () => { Ability(TEM, -3); Fame(4); return T("You reach ten. There is a silence. They seem smaller."); },
                        () => { Bond(i, -30); Fame(-3); return T("You reach four."); }));
            },
            20);
        Happening("t-greed", () => Ordinary() != 0 && (HasTrait(T("Ambitious")) || Ability(AMB) > 72) ? 1.2 : 0,
            () => Scene(T("A place above you"), T("It is empty for the first time in years, and the person who ought to have it is an honest old friend."),
                Option(T("Ask for it first"),
                    () =>
                    {
                        G.favour += 4; Fame(-3);
                        if (G.career != null) G.career.p = Math.Min(95, G.career.p + 20);
                        var i = KnownHere(20);
                        if (i != NONE) Bond(i, -30);
                        return T("You are told that you are being considered. You do not tell your friend.");
                    }),
                Option(T("Speak for your friend"), () => { Fame(6); var i = KnownHere(20); if (i != NONE) Bond(i, 25); Mood(5); return T("Your friend gets it, and never learns why."); }),
                Option(T("Say nothing"), () => { Mood(-4); return T("It goes to a third person, who is a fool."); })),
            60);
        Happening("t-kind", () => Ordinary() != 0 && (HasTrait(T("Kind")) || Ability(KIN) > 72) ? 1.2 : 0,
            () => Scene(T("Word has got about"), T("There are eleven people in your kitchen this morning. You know two of them."),
                Option(T("Feed them all"), () => { Gain(-Math.Min(Money(), Scale() * 0.8)); Fame(7); Mood(6); return T("There are fourteen the next day."); }),
                Option(T("Give them all work"), () => { Gain(Scale() * 0.6); Fame(4); return T("You get a new wall out of it, and three of them stay on."); }),
                Option(T("Bar the door, just for today"), () => { Strain(-6); Mood(-4); return T("You sit on the other side of it, and listen to them being quiet."); })),
            40);
        Action("edict", "Lordship", "Proclaim an edict", "Schools, hospitals, pardons, lighter coin, a royal progress or a holy war.",
            p => p.title == 3 && Fit(p),
            arg =>
            {
                string k = arg.Word; if (!EDICTS.TryGetValue(k, out var e)) return T("The clerk waits with a dry pen.");
                var c = e.Cost(Me()); var r = R(Me().tid); bool fromT = r.treasury > c;
                if (!fromT && Money() < c) return T($"Neither the treasury nor your purse can find {Coin(c)}.");
                if (fromT) r.treasury -= (float)c; else Gain(-c);
                return e.Run();
            },
            need: "edict");
    }

    /// <summary>A child of the player who already wears a crown, or NONE.</summary>
    static int CrownedChild() => First(Children(G.id).Where(k => Alive(k) && P(k).title == 3 && BodyAge(P(k)) < 15));
}
