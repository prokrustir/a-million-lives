namespace Lives.Play;

using static Lives.Engine.Defs;
using static Lives.Play.Words;
using Lives.Engine;

// Happenings that belong to one age of life: childhood, youth, marriage, old age.
public static partial class Game
{
    static void RegisterAges()
    {
        Happening("c-dare", () => KidAge(6, 13, 2.4),
            () => Scene(T("The church roof"), T("Nobody has ever touched the weathercock. The others are all looking at you."),
                Test(T("Climb"), "Agility", Ability(AGI), 46, () => { Ability(BRA, 5); Ability(AGI, 3); Fame(2); return T("It is a hen. You are the only person in the parish who knows."); },
                    () => { Heal(-20); Ability(BRA, 2); return G.dead != null ? "" : T("You come down faster than you went up. The arm sets nearly straight."); }),
                Option(T("Say that it is a stupid idea"), () => { Ability(INT, 3); Mood(-4); return T("It is. They call you a name for it until harvest."); }),
                Option(T("Dare somebody else"), () => { Ability(CHA, 3); Ability(KIN, -3); return T("They go up. They come down. You learn something about yourself, and like it."); })),
            60);
        Happening("c-steal", () => KidAge(5, 12, 2),
            () => Scene(T("Apples"), T("They hang over the priest’s wall, and the priest is asleep. You can hear it from here."),
                Test(T("Fill your shirt"), "Agility", Ability(AGI), 40, () => { Ability(AGI, 3); Ability(HON, -2); Mood(8); return T("Eleven apples. You are sick on the ninth."); },
                    () => { Mood(-5); Ability(PIE, 2); return T("He was not asleep. He makes you learn a psalm for every apple."); }),
                Option(T("Take the fallen ones"), () => { Mood(4); Ability(HON, 2); return T("They are bruised, and nobody’s, and very sweet."); }),
                Option(T("Knock and ask"), () => { Ability(BRA, 2); Ability(HON, 4); return T("He gives you a basket, and the ladder, and the job of picking the rest."); })),
            60);
        Happening("c-question", () => KidAge(5, 11, 2.2),
            () => Scene(T("Why?"), T($"You have asked {Mum()} why the moon follows the cart, where the candle goes, and what is under the bottom."),
                Option(T("Ask again"),
                    () =>
                    {
                        Ability(INT, 5);
                        return T("You are sent to ask the miller, who sends you to ask the smith. The smith does not know either, and says so. It is the best answer you get.");
                    }),
                Option(T("Make up an answer"), () => { Ability(CHA, 4); Ability(INT, 1); return T("The moon is fond of the horse. By Sunday the whole lane believes it."); }),
                Option(T("Stop asking"), () => { Ability(DIL, 4); return T("You sweep the yard. The moon goes on following the cart."); })),
            70);
        Happening("c-friend", () => KidAge(6, 14, 2.4),
            () =>
            {
                var i = SomeoneHere(q => BodyAge(q) > 5 && BodyAge(q) < 15);
                return i == NONE ? null : Scene(T("Somebody at the ditch"), T($"{NameOf(i)} is building a dam, badly, and does not look up."),
                    Option(T("Help to build it"), () => { Bond(i, 38); Ability(DIL, 2); Mood(9); return T($"It holds until spring. You and {NameOf(i)} will hold rather longer."); }),
                    Option(T("Show how it should be done"), () => { Bond(i, 12); Ability(INT, 2); return T($"{NameOf(i)} listens with folded arms, and then does it your way."); }),
                    Option(T("Kick it down"), () => { Bond(i, -35); Ability(KIN, -4); Mood(3); return T($"{NameOf(i)} does not cry, which is worse."); }));
            },
            26);
        Happening("c-sleepless", () => KidAge(4, 10, 1.8),
            () => Scene(T("Something under the bed"), T("It breathes when you breathe. It stops when you stop."),
                Option(T("Look"), () => { Ability(BRA, 6); return T("It is the cat, and four new cats."); }),
                Option(T($"Call {Mum()}"),
                    () =>
                    {
                        Mood(6); var i = MyParent();
                        if (i != NONE) Bond(i, 6);
                        return T("Somebody comes with a light and stays until you are asleep. You remember the light all your life.");
                    }),
                Option(T("Lie quite still until morning"), () => { Ability(TEM, -4); Strain(4); return T("You win. You are not sure at what."); })),
            90);
        Happening("c-work", () => MyAge() > 6 && MyAge() < 14 && Class() < CLERGY ? 2.2 : 0,
            () => Scene(T("Scaring crows"), T("From dawn until dark, with a rattle, in a field with no end."),
                Option(T("Do it properly"), () => { Ability(DIL, 5); Gain(Scale() * 0.1); return T("You are paid a penny. You sleep with it in your hand."); }),
                Option(T("Teach a crow to talk"), () => { Ability(INT, 3); Ability(KIN, 2); Mood(9); return T("It learns one word. It is not a word you can repeat at home."); }),
                Option(T("Sleep in the hedge"), () => { Ability(DIL, -4); Mood(4); return T("The crows are very grateful. The farmer is not."); })),
            50);
        Happening("c-hunger", () => MyAge() > 4 && MyAge() < 14 && ProvOf(Me()).ration < 0.85 ? 6 : 0,
            () => Scene(T("A thin winter"), T($"{Cap(Mum())} says {(MyParent() != NONE ? T("they have") : T("she has"))} eaten already. The bowl is dry, and has been dry all day."),
                Option(T("Eat your share"), () => { Heal(5); Mood(-6); return T("You eat. You know. You will know it for sixty years."); }),
                Option(T("Push half of it back"),
                    () =>
                    {
                        Heal(-6); Ability(KIN, 6); var i = MyParent();
                        if (i != NONE) Bond(i, 18);
                        return G.dead != null ? "" : T("Neither of you says anything. The spoon goes back and forth across the table.");
                    }),
                Option(T("Go out and find something"),
                    () =>
                    {
                        if (Try(Ability(AGI), 48)) { Heal(6); Ability(BRA, 4); return T("Two eggs and a turnip. You do not say where from, and nobody asks."); }
                        Heal(-8);
                        return G.dead != null ? "" : T("There is nothing out there but other children, looking.");
                    })),
            14);
        Happening("c-soldiers", () => MyAge() > 5 && MyAge() < 14 && AtWar() ? 2.6 : 0,
            () => Scene(T("Soldiers on the road"), T("They take all morning to go by. One of them winks, and he has no ears."),
                Option(T("March along behind them"), () => { Ability(BRA, 4); Me().arms = Limit(Me().arms + 5); Mood(6); return T("You go as far as the bridge. A drummer lets you hold the sticks."); }),
                Option(T("Count them"), () => { Ability(INT, 3); return T("Six hundred and twelve. In autumn you count them again, coming back. It does not take all morning."); }),
                Option(T("Hide the hens"), () => { Ability(INT, 2); Gain(Scale() * 0.2); return T("Yours is the only house in the lane with eggs that week."); })),
            40);
        MarriageHappening("m-habits", 16, 40, 1.4,
            (i, n, f) => Scene(T($"{n} hums"), T($"{(f ? T("She") : T("He"))} hums at breakfast. It is always the first half of the same song."),
                Option(T("Ask for silence"), () => { Bond(i, -8); return T("You get it. It is much louder."); }),
                Option(T("Hum the other half"), () => { Bond(i, 14); Mood(7); return T($"{n} puts down the spoon and looks at you as if you had just come in."); }),
                Option(T("Eat in the barn"), () => { Bond(i, -4); Strain(-3); return T("The cow hums too."); })),
            200);
        MarriageHappening("m-money", 18, 60, 1.4,
            (i, n, _) =>
            {
                var g = Scale() * 1.5;
                return Scene(T($"{n} has bought a clock"), T($"It cost {Coin(g)}. It has one hand, and it is wrong, and {n} is delighted."),
                    Option(T("Delight in it too"), () => { Gain(-Math.Min(Money(), g)); Bond(i, 14); Mood(5); return T("You are late for everything from then on, together."); }),
                    Option(T("Make them take it back"), () => { Bond(i, -14); return T("The seller has left town. The clock stays. So does the silence."); }),
                    Option(T("Take over the purse"), () => { Bond(i, -22); Ability(AMB, 2); return T("There is more in it by winter. There is less of everything else."); }));
            },
            160);
        MarriageHappening("m-dead", 20, 48, 0.9,
            (i, n, _) => Scene(T("An empty cradle"), T($"{n} has been sitting beside it since the lamp went out. It was never used."),
                Option(T("Sit down too"), () => { Bond(i, 20); Mood(-4); Strain(-6); return T("You do not talk. In the morning you carry it up to the loft together."); }),
                Option(T("Say that there will be others"), () => { Bond(i, -8); return T("It is the wrong thing. There is no right one."); }),
                Option(T("Go out and chop wood"), () => { Bond(i, -4); Strain(-3); return T("You chop enough for three winters."); })),
            300);
        MarriageHappening("m-sickbed", 20, 90, 1.1,
            (i, n, f) => Scene(T($"{n} cannot get warm"), T("There is every blanket in the house on that bed, and your coat."),
                Option(T("Stay beside the bed"),
                    () =>
                    {
                        Bond(i, 22); Gain(-Math.Min(Money(), Scale())); P(i).health = Limit(P(i).health + 14, 1);
                        return T($"On the ninth day {n} asks what on earth you have done to the kitchen.");
                    }),
                Option(T("Pay for a physician"),
                    () => { Gain(-Math.Min(Money(), Scale() * 1.4)); Bond(i, 8); P(i).health = Limit(P(i).health + 9, 1); return T("He prescribes broth, at the price of wine."); }),
                Option(T("Go to work as usual"),
                    () => { Bond(i, -20); P(i).health = Limit(P(i).health - 8, 1); return T($"{n} gets up again alone. {(f ? T("She") : T("He"))} mentions it once, eleven years later."); })),
            90);
        MarriageHappening("m-long", 45, 100, 1.5,
            (i, n, _) => Scene(T("After all this time"), T($"{n} asks whether you would do it again."),
                Option(T("Yes"), () => { Bond(i, 25); Mood(12); return T($"“Good,” says {n}, “because I have hidden your boots.”"); }),
                Option(T("Ask for time to think"), () => { Bond(i, 5); Mood(5); return T("You are both laughing too hard to finish the washing."); }),
                Option(T("Tell the truth"),
                    () =>
                    {
                        if (BondWith(i).v > 20) { Bond(i, 14); return T("The truth turns out to be yes, with some remarks."); }
                        Bond(i, -20); Strain(-8);
                        return T("It has been waiting in the room for years. It is almost a relief to see its face.");
                    })),
            240);
        Happening("l-poach", () => Lordly(1.8),
            () => Scene(T("A deer out of season"), T("He is perhaps fifteen. It was a very small deer, and there are six at home."),
                Option(T("Hang him, as the law says"), () => { Fame(-8); Ability(KIN, -5); FolkSeat().unrest += 0.08f; return T("Nobody poaches again. Nobody looks up when you ride by, either."); }),
                Option(T("Make him a gamekeeper"),
                    () =>
                    {
                        Fame(6); FolkSeat().unrest = (float)(Math.Max(0, FolkSeat().unrest - 0.04));
                        return T("He knows every gap in the fence. There are more deer than there have been for years.");
                    }),
                Option(T("Fine him"), () => { Gain(Scale() * 0.5); return T("He pays it off by the time he is thirty."); })),
            40);
        Happening("l-steward", () => Lordly(1.8),
            () => Scene(T("The steward’s new house"), T("It has a second floor. You pay him, so you know exactly how that is not possible."),
                Test(T("Go through the books yourself"), "Learning", Me().learn, 42,
                    () => { Gain(Scale() * 14); Fame(3); return T("He has written “candles” four hundred times. You take the house, too."); },
                    () => { Gain(-Math.Min(Money(), Scale() * 4)); return T("You understand nothing, and he understands that."); }),
                Option(T("Dismiss him"), () => { Gain(Scale() * 3); Strain(6); return T("The next one is honest. Nothing is ever ready on time again."); }),
                Option(T("Raise his pay"), () => { Gain(-Math.Min(Money(), Scale() * 3)); G.favour += 1; return T("He cries a little. He steals less, and with more respect."); })),
            60);
        Happening("l-guest", () => Lordly(Me().title < 3 ? 1.4 : 0),
            () => Scene(T("A royal visit"), T("Forty horses, ninety people and a leopard. They will stay until the wine runs out."),
                Option(T("Spare nothing"), () => { Gain(-Math.Min(Money(), Scale() * 22)); G.favour += 9; Fame(8); return T("You are embraced in public. The leopard eats two sheep and a rug."); }),
                Option(T("Water the wine"), () => { Gain(-Math.Min(Money(), Scale() * 9)); G.favour += Ability(INT) > 60 ? 3 : -2; return T("They leave on the fourth day, very sober."); }),
                Option(T("Announce a fever in the house"), () => { G.favour -= 3; return T("Forty horses, ninety people and a leopard go round you at a gallop."); })),
            90);
        Happening("l-petition", () => Lordly(2),
            () => Scene(T("Two women and one cow"), T("Each of them swears that it is hers. The cow is looking at you."),
                Test(T("Let the cow decide"), "Wits", Ability(INT), 44, () => { Fame(7); return T("You open the gate, and it walks home. It is told as a story about you for two hundred years."); },
                    () => { Fame(-2); return T("It walks to the river, and lies down."); }),
                Option(T("Give it to the poorer one"), () => { Fame(3); Ability(KIN, 1); return T("It was not hers. She sends you the first cheese, and cannot look at you."); }),
                Option(T("Keep the cow"), () => { Gain(Scale()); Fame(-6); return T("It settles the matter. Nobody brings you another."); })),
            40);
        Happening("l-ghost", () => Lordly(1),
            () => Scene(T("The room nobody sleeps in"), T("Your grandfather had the door bricked up. The masons are here about the damp, and are asking."),
                Option(T("Open it"),
                    () =>
                    {
                        if (Chance(0.4)) { Gain(Scale() * 18); return T("A bed, a dry cup, and a chest with somebody else’s initials. Inside there is silver."); }
                        Strain(8);
                        return T("A bed, a dry cup, and a small pair of shoes. You have it bricked up again.");
                    }),
                Option(T("Leave it shut"), () => { Ability(PIE, 1); return T("The damp goes round it, very neatly, as if along a line."); })),
            400);
        Happening("a-memory", () => Old(62, 1.8),
            () => Scene(T("The wrong name"), T("You have called the girl by your sister’s name. Your sister has been dead for forty years."),
                Option(T("Laugh it off"), () => { Mood(3); return T("She answers to it from then on, whenever you are tired."); }),
                Option(T("Write things down"), () => { Learn("learn", 2); Ability(INT, 1); return T("There are notes all over the house. One of them only says: not the blue one."); }),
                Option(T("Tell her about your sister"),
                    () => { Mood(9); var i = MyChild(4, 60); if (i != NONE) Bond(i, 10); return T("You talk until the fire is out. Now there are two people who remember her."); })),
            80);
        Happening("a-bench", () => Old(58, 2),
            () => Scene(T("The bench in the sun"), T("There are four places on it, and there has been a vacancy since Tuesday."),
                Option(T("Sit down"), () => { Mood(10); Strain(-8); Fame(2); return T("They move up. They have been discussing a horse that died before the war, and they need a fourth opinion."); }),
                Option(T("Not yet"), () => { Ability(DIL, 1); Mood(2); return T("You walk past it very upright, all the way round the corner."); })),
            150);
        Happening("a-apprentice", () => Old(55, Me().skill > 50 ? 1.8 : 0),
            () => Scene(T("Somebody younger"), T("They do it faster than you, and without looking. They learned it from you."),
                Option(T("Tell them so"), () => { Fame(6); Mood(5); return T("They drop the hammer. In twenty years nobody has heard you say such a thing."); }),
                Option(T("Find a fault"), () => { Fame(-2); return T("It takes you all afternoon. It is a very small one."); }),
                Test(T("Show them you still can"), "Skill", Me().skill, 60,
                    () => { Fame(8); Mood(12); Heal(-4); return G.dead != null ? "" : T("You can. You cannot lift your arm for a week, and it is worth it."); },
                    () => { Heal(-9); Mood(-6); return G.dead != null ? "" : T("You could."); })),
            120);
        Happening("a-last", () => Old(70, 1.2),
            () => Scene(T("One more time"), T("Before the leaves are down there is one thing you would like to do again."),
                Option(T("Swim in the river"), () => { Mood(20); Heal(-8); return G.dead != null ? "" : T("It is exactly as cold as it was when you were nine."); }),
                Option(T("See the place where you were born"), () => { Mood(15); Strain(-10); return T("The door is another colour. The step still has the dip in it, where your foot goes."); }),
                Option(T("Make peace with an enemy"),
                    () =>
                    {
                        var l = Known().Where(i => Alive(i) && BondWith(i).v < -15); var i = Pick(l);
                        if (i == NONE) { Mood(6); return T("You think it over carefully, and there is nobody left to forgive."); }
                        Bond(i, 60, ""); Mood(12);
                        return T($"{FullName(i)} opens the door, and then opens it wider.");
                    }),
                Option(T("Dance"), () => { Mood(14); Fame(3); return T("The fiddler slows down, out of kindness. You tell him to stop that at once."); })),
            90);
    }
}
