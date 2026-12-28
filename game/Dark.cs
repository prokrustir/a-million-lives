namespace Lives.Play;

using static Lives.Engine.Defs;
using static Lives.Play.Words;
using Lives.Engine;

/// <summary>The cult the player serves: where it meets, its god, and how pleased that god is.</summary>
public sealed class Cult { public int s, god, since; public double favour; }

// What nobody speaks of aloud: the cults, their rites and favours. And the hand of a god, when the player wants to be one for a while.
public static partial class Game
{
    /// <summary>The four that are not prayed to in any temple: name, what they are, what they give, and what their hour is like.</summary>
    public static readonly (string Name, string What, string Gift, string Hour)[] COVEN =
    [
        ("the Pale Mother", "She takes the sick in her arms, and does not give them back.", "Those who serve her do not fall ill.", "A grey sickness comes out of the wells."),
        ("the Red King", "He was crowned on a battlefield, by nobody who was still alive.", "Those who serve him are strong, and seldom sorry.", "Neighbours turn on neighbours, and the drains run red."),
        ("the Hollow Night", "It is what was there before the stars, and it would like the room back.", "Those who serve it are obeyed by the dead.", "The graves open, one after another, like doors in a street."),
        ("the Golden Worm", "It sleeps under every treasury, and turns over when somebody counts.", "Those who serve it find money where there was none.", "Every chest in the land is a little lighter in the morning, and one is much heavier."),
    ];
    static string God(int k) => T(COVEN[k].Name);
    static Coven? CultHere() { int v = S(Me().sett).prov; return Sim.covens.Find(c => S(c.s).prov == v); }
    /// <summary>The cult the player belongs to, as the world knows it now.</summary>
    public static Coven? MyCult() => G.cult is { } m ? Sim.covens.Find(c => c.s == m.s && c.god == m.god) : null;
    public static Coven? CultKnown() => CultHere() is { } c && G.knows == c.s + " " + c.god ? c : null;
    static void KnowCult(Coven c) => G.knows = c.s + " " + c.god;
    static void Rouse(Coven c, double power, double heat) { c.power = (float)Math.Max(1, c.power + power); c.heat = (float)Limit(c.heat + heat); }
    static void StirUp(double power, double heat, double favour = 0) { if (MyCult() is not { } c) return; Rouse(c, power, heat); G.cult!.favour = Limit(G.cult.favour + favour); }
    static void JoinCult(Coven c) { Me().Set(CULTIST); G.cult = new Cult { s = c.s, god = c.god, favour = 10, since = Month() }; G.knows = ""; Ability(PIE, -4); }
    static void QuitCult() { Me().Set(CULTIST, false); G.cult = null; }
    static int Hunt(Coven c) { int n = Sim.HuntCult(c); G.lastEv = Sim.eventCount; return n; }
    static void Slay(int i, int cause) { Sim.Kill(i, cause); G.lastEv = Sim.eventCount; }
    static void DarkMonth(Soul p)
    {
        if (G.cult == null) { if (p.Has(CULTIST)) p.Set(CULTIST, false); return; } var c = MyCult();
        if (c == null || c.heat >= 100 && c.lead == G.id)
        {
            if (c != null) Hunt(c); int god = G.cult.god; QuitCult(); if (G.pending == null && !p.Has(JAILED)) { G.pending = CaughtBelow(god); G.pending.id = "dk-found"; } else G.suspect += 3; return;
        }
        G.cult.favour = Limit(G.cult.favour - 0.4); if (c.god == 0 && p.ill != 0 && G.cult.favour > 15) { p.ill = 0; p.illm = 0; Heal(8); Say(T("You wake up well. There is a wet footprint beside the bed, and it is not yours.")); }
        if (c.god == 1 && G.cult.favour > 20 && Chance(0.04)) Ability(STR, 1);
        if (c.god == 3 && G.cult.favour > 15 && Chance(0.15)) { double g = Scale() * (0.5 + Rnd() * 2); Gain(g); Say(T($"There are {Coin(g)} under your pillow. They are cold, and slightly wet.")); }
        if (c.power >= 100 && c.lead == G.id && G.flags["hour"] == 0) { G.flags["hour"] = 1; Say(T($"Everything is ready. {God(c.god)} only waits for you to say the word."), "big"); }
    }
    static void Gaol(int from, int to) { Me().Set(JAILED); G.jail = Between(from, to); }
    static SceneData CaughtBelow(int god) => Scene(T("They have a list"), T("Soldiers have broken down the cellar door. One of your friends has been talking all night, and your name comes early in the alphabet."),
        Option(T("Leave by the back window"), () => { Me().Set(WANTED); Fame(-15); if (Me().title < 2 && Roads(S(Me().sett).prov) is { Count: > 0 } l) Travel(V(PickOf(l)).town); return T("You hear them come in as you go out. There is a price on your head now."); }),
        Test(T("Swear that you were only passing"), "Charm", Ability(CHA) - (S(Me().sett).faith == 1 ? 6 : 0), 52, () => { Fame(-6); return T("You weep at the right moment. They let you go, and one of them lends you a handkerchief."); }, () =>
        {
            if (Chance(0.55) && Me().title < 2) { Die(C_WITCH); return T("They have heard better lies this week. The wood is dry."); } Gaol(8, 24); Fame(-20); return T("They do not burn you. They say that it is because of the rain.");
        }),
        Option(T($"Pay the captain ({Coin(Scale() * 60)})"), () =>
        {
            if (Money() < Scale() * 60) { Gaol(6, 18); Fame(-15); return T("You offer more than you have. He counts it twice, and calls the guard."); } Gain(-Scale() * 60); return T("He crosses out one line, and blots it. You were never on the list.");
        }),
        Test(T("Name the others first"), "Wits", Ability(INT), 40, () => { Fame(4); Ability(HON, -5); return T($"You give them eleven names, and {God(god)} your last prayer. You are a hero, for about a week."); }, () => { Heal(-20); Fame(-10); return G.dead != null ? "" : T("They already had those names. They keep you for three days anyway, and you do not talk about it afterwards."); }));
    static int WorstFoe() => G.rel.Where(r => r.Value.v < -25 && Alive(r.Key)).OrderBy(r => r.Value.v).Select(r => r.Key).FirstOrDefault(NONE);
    static bool DarkFree() => MyAge() > 14 && Me().army == 0 && !Me().Has(JAILED);
    static int SickHere() { var z = S(Me().sett); return z.inf[PLAGUE] + z.inf[GREY]; }

    static void RegisterDark()
    {
        const string DARK = "The dark"; bool servant(Soul p) => Fit(p) && MyCult() != null;
        double wits() => (Ability(INT) + Ability(CHA)) / 2.0; double hunter() => (Ability(INT) + Ability(BRA)) / 2.0 + 12; double claim() => wits() + G.cult!.favour * 0.4; double words() => Ability(INT) * 0.5 + Me().learn * 0.3 + G.spells * 2;
        Action("whisper", DARK, "Listen to what is whispered", "Taverns, wells and churchyards after dark. Something may be going on here.", p => Fit(p) && MyAge() > 13 && G.cult == null && CultKnown() == null, _ =>
        {
            var c = CultHere(); Strain(3); if (c == null || !Try(wits() + G.secrets * 2 + c.power * 0.3, 46)) return Pick(T("You hear that the miller cheats. You had hoped for something worse."), T("An old woman tells you that the end is near. She has said so since your grandmother was young."), T("Nobody whispers anything. That is a little strange as well."));
            KnowCult(c); return T($"There is a cellar in {SNAME[c.s]}, and people go down there who do not buy wine. They serve {God(c.god)}. {T(COVEN[c.god].What)}");
        });
        Action("cultjoin", DARK, () => T($"Go down into the cellar in {SNAME[CultHere()!.s]}"), "Join the cult. There are gifts, and a fire if you are found.", p => Fit(p) && MyAge() > 13 && G.cult == null && CultKnown() != null, _ => { var c = CultKnown()!; JoinCult(c); Strain(6); return T($"They cut your palm and pour the blood into a bowl with everybody else’s. {T(COVEN[c.god].Gift)} You know eleven of the faces."); });
        Action("cultrite", DARK, "Take part in a rite", "A black goat, a song without a tune. The cult grows stronger, and so do the rumours.", servant, _ =>
        {
            StirUp(2 + Ability(PIE) * 0.01, 2.5, 7); Strain(4); Learn("learn", 0.5);
            return Pick(T("The goat looks at you the whole time. The candles go out all at once, and nobody has opened a door."), T("You sing until you do not know which voice is yours. Something joins in on the low notes."), T("The bowl goes round. It is only wine, says the baker, and does not drink it."), T("For a moment there is one more shadow on the wall than there are people."));
        });
        Action("cultword", DARK, "Bring somebody new to the cult", "Those who are hungry, angry or lonely listen best.", servant, _ =>
        {
            int i = Sim.Neighbour(Me().sett); if (i == NONE || i == G.id || !Alive(i) || BodyAge(P(i)) < 16 || P(i).Has(CULTIST)) return T("You talk half the night with somebody who only wanted to sell you a cow.");
            if (Try(Ability(CHA) + (50 - P(i).Attr(PIE)) * 0.4, 48)) { P(i).Set(CULTIST); StirUp(1.5, 1, 6); Bond(i, 20); return T($"{FullName(i)} comes with you, and does not ask where the stairs lead."); }
            StirUp(0, 5); G.suspect += 0.5; Bond(i, -15); return T($"{FullName(i)} listens to the end, says good night, and goes straight to the priest.");
        }, odds: _ => Odds(Ability(CHA), 48));
        Action("cultblood", DARK, "Bring a human offering", "Somebody nobody will miss. This is murder, and what lives below knows the difference.", p => servant(p) && MyAge() > 15, _ =>
        {
            int g = MyCult()!.god, v = SomeoneHere((q, i) => !q.Has(CULTIST) && q.title == 0 && !G.rel.ContainsKey(i), 12); if (v == NONE) return T("Everybody is indoors tonight."); Ability(KIN, -5); Strain(14); G.crime += 5; G.dark++; var n = FullName(v);
            if (!Try(hunter(), 42)) { StirUp(0, 16); Me().Set(WANTED); Fame(-12); return T($"{n} gets away, screaming, with your hood in one hand."); }
            Slay(v, C_RITE); StirUp(8, 9, 26); return T($"{n} goes missing on a Tuesday. {God(g)} is pleased. You can tell by the birds, because there are none.");
        }, odds: _ => Odds(hunter(), 42));
        Action("cultgift", DARK, () => T($"Ask {God(MyCult()!.god)} for a gift"), "It costs 25 of the favour you have earned below.", p => servant(p) && G.cult!.favour >= 25, _ =>
        {
            int g = MyCult()!.god; StirUp(-1, 1, -25); var p = Me();
            if (g == 0) { p.ill = 0; p.illm = 0; p.cond &= ~31; Ability(CON, 4); Heal(60); return T("She kisses you on the forehead in a dream. In the morning every scar you had is gone, and milk goes sour when you look at it."); }
            if (g == 1) { Ability(STR, 5); Ability(BRA, 4); Learn("arms", 10); return T("You dream of a red crown and wake with bruised knuckles. The bedpost is broken. You feel splendid."); }
            if (g == 2)
            {
                if (p.title > 0 || HostMen() > 0) { int n = Between(8, 20); AddHost("risen", n); PushHost(); return T($"{n} of the dead stand in your yard at dawn, in a neat row, waiting to be told. The dog has moved out."); }
                G.spells += 5; p.Set(GIFTED); return T("You wake up knowing words that no mouth was made for. The dead turn their heads when you say them.");
            }
            double c = Scale() * Between(60, 140); Gain(c); return T($"You dig where the dream told you to. There are {Coin(c)} in the pot, and one tooth.");
        });
        Action("cultcurse", DARK, () => T($"Set {God(MyCult()!.god)} on {FullName(WorstFoe())}"), "It costs 20 of the favour you have earned below.", p => servant(p) && G.cult!.favour >= 20 && WorstFoe() != NONE, _ =>
        {
            int i = WorstFoe(), g = MyCult()!.god; var n = FullName(i); StirUp(0, 4, -20); G.dark++; Ability(KIN, -2);
            if (Try(48 + MyCult()!.power * 0.3 - P(i).Attr(PIE) * 0.2, 46)) { Slay(i, C_RITE); return g == 3 ? T($"{n} is found in a locked room, with a mouth full of gold.") : g == 1 ? T($"{n} is found in the fields. The crows will not come near.") : T($"{n} goes to bed in good health, and does not get up. The window was open."); }
            P(i).ill = WOUND; P(i).illm = 1; P(i).health = Math.Max(5, P(i).health - 35); return T($"{n} wakes up screaming, grows thin, and sleeps with a lamp. But {n} lives.");
        });
        Action("cultlead", DARK, "Take the knife from whoever leads", "The cult has one master. It could be you.", p => servant(p) && MyCult()!.lead != G.id, _ =>
        {
            var c = MyCult()!; int l = c.lead; if (l == NONE || Try(claim(), 58)) { c.lead = G.id; Fame(-1); StirUp(3, 2, 8); return l == NONE ? T("There is nobody left who dares. You pick up the knife.") : T($"{FullName(l)} looks round the cellar and finds no friends in it. You are handed the knife, handle first."); }
            G.cult!.favour = Limit(G.cult.favour - 12); Heal(-18); Bond(l, -40); return G.dead != null ? "" : T($"{FullName(l)} was waiting for this. You are carried up the stairs, and left in the rain.");
        }, odds: _ => Odds(claim(), 58));
        Action("culthour", DARK, "Call down the hour", "What the cult has worked for. Many will die, and there is no way back.", p => servant(p) && MyCult()!.lead == G.id && MyCult()!.power >= 100, _ =>
        {
            var c = MyCult()!; int g = c.god; var n = SNAME[c.s]; Sim.CultHour(c); G.lastEv = Sim.eventCount; G.flags.Remove("hour"); G.cult!.favour = 100; Strain(20);
            if (g == 1) { Ability(STR, 10); Ability(BRA, 10); } if (g == 0) Ability(CON, 15); if (g == 2) { AddHost("risen", Between(60, 120)); PushHost(); G.spells += 10; }
            Deed(T($"called down the hour of {God(g)} at {n}")); return T($"You say the last word. The bells of {n} ring once, all together, and nobody is holding the ropes. {T(COVEN[g].Hour)}");
        });
        Action("cultnew", DARK, "Begin a cult of your own", "You have done enough in the dark to be heard down there.", p => Fit(p) && MyAge() > 17 && G.cult == null && CultHere() == null && (G.dark > 0 && G.secrets > 3 || p.Has(GIFTED) && G.spells > 10), a =>
        {
            int g = Math.Clamp(a.Number, 0, 3); JoinCult(Sim.FoundCult(Me().sett, g, G.id)); return T($"You draw the sign of {God(g)} on the cellar floor, and wait. After an hour, something breathes out. Three people come on the first night.");
        }, need: "coven");
        Action("cultleave", DARK, "Leave the cult", "They do not like that.", servant, _ =>
        {
            var c = MyCult()!; QuitCult(); if (c.lead == G.id) c.lead = NONE; else if (c.lead != NONE) Bond(c.lead, -30);
            if (Chance(0.35)) { Heal(-22); return G.dead != null ? "" : T("Somebody waits for you by the bridge, with a sack over their head and a knife. You know the shoes."); }
            Ability(PIE, 4); return T("You wash your hands for a long time. For some weeks there is a dead bird on your step every morning, and then there is not.");
        });
        Action("cultdenounce", DARK, "Denounce the cult", "You know the cellar, and who goes down there.", p => Fit(p) && (MyCult() ?? CultKnown()) != null, _ =>
        {
            var c = (MyCult() ?? CultKnown())!; bool was = G.cult != null; int l = c.lead; QuitCult(); if (was && !Try((Ability(CHA) + Me().rep) / 2 + 25, 45)) { G.suspect += 3; Fame(-4); return T("The priest writes everything down, and then asks how you know all this."); }
            int n = Hunt(c); G.knows = ""; Fame(12); G.favour += 6; Deed(T($"brought down the cult of {God(c.god)}")); if (Alive(l) && l != G.id) Bond(l, -70); return T($"They go in at dawn with axes. {n} people burn on the market square. Children throw things, and you go home early.");
        });
        Action("inquisit", "Lordship", "Send for inquisitors", "They look for cults in your land, and they always find something.", p => Fit(p) && p.title > 0, _ =>
        {
            if (!PayFor(Scale() * 25)) return T($"It would cost {Coin(Scale() * 25)}."); var p = Me(); int mine = S(p.title == 1 ? p.tid : p.sett).prov;
            var c = Sim.covens.Find(c => (p.title == 3 ? V(S(c.s).prov).realm == p.tid : S(c.s).prov == mine) && c.lead != G.id);
            if (c != null && Chance(0.35 + c.power * 0.006 + c.heat * 0.004)) { if (MyCult() == c) QuitCult(); int burnt = Hunt(c); Fame(8); return T($"In {SNAME[c.s]} they lift a flagstone. They served {God(c.god)} there. {burnt} people burn."); }
            int n = 0; for (int k = 0; k < 3; k++) { int i = Sim.Neighbour(p.sett); if (i != NONE && i != G.id && Alive(i) && P(i).title == 0 && Chance(0.6)) { Slay(i, C_WITCH); n++; } }
            Stir(ProvOf(p), 0.05); Fame(-2); return n > 0 ? T($"They find no cult. They burn {n} people all the same, so as not to go home with empty hands.") : T("They find no cult, drink the cellar dry, and praise your faith.");
        }, cost: _ => 25 * Scale());
        Action("graves", DARK, "Raise the dead of the churchyard", "Soldiers who ask for no pay. People will notice.", p => Fit(p) && p.Has(GIFTED) && G.spells >= 10 && (p.title > 0 || G.cult?.god == 2), _ =>
        {
            G.spells -= 4; Strain(16); G.suspect += 2; Ability(PIE, -3); if (!Try(words(), 48)) { Heal(-15); return G.dead != null ? "" : T("Something does come up. It is not what you called, and it is gone by morning, and so is the cow."); }
            int n = Between(6, 16); AddHost("risen", n); PushHost(); return T($"{n} of them climb out, brush off the earth, and stand very straight. You think you recognise your old schoolmaster.");
        }, odds: _ => Odds(words(), 48));

        // what comes to the door
        Happening("dk-visit", () => DarkFree() && G.cult == null && CultHere() is { } c ? 1.6 + c.power * 0.02 : 0, () =>
        {
            var c = CultHere()!; return Scene(T("Somebody at the back door"), T($"It is a neighbour, in a hood, who has never been so polite. “You look tired,” they say. “There are some of us who meet. {God(c.god)} does not ask what you have done.”"),
                Option(T("Take your cloak and go with them"), () => { JoinCult(c); return T($"It is a cellar like any other, except for the drawing on the floor. {T(COVEN[c.god].What)}"); }),
                Option(T("Say no, and bolt the door"), () => { Strain(4); KnowCult(c); return T("They stand outside for a while. In the morning there is chalk on your door."); }),
                Test(T("Follow them home, and remember the house"), "Wits", Ability(INT), 48, () => { KnowCult(c); G.secrets++; return T("You count the steps, the knocks and the names. That is worth something to the right person."); }, () => { Heal(-14); return G.dead != null ? "" : T("Somebody was following you as well."); }));
        }, 30);
        Happening("dk-missing", () => DarkFree() && CultHere() is { power: > 15 } ? 1.6 : 0, () =>
        {
            var c = CultHere()!; return Scene(T("The third this year"), T($"Another child has not come home in {SNAME[Me().sett]}. People have stopped saying that it was wolves."),
                Option(T("Go out with the torches"), () => { Fame(2); Strain(5); if (Try(Ability(INT), 55)) { Rouse(c, -8, 12); return T("You find the child, alive, in a barn with writing on the walls. The child will not say who wrote it."); } return T("You search until morning. You find one shoe."); }),
                Option(T("Keep your own indoors"), () => { Mood(-4); return T("You sleep with a chair against the door, like everybody else."); }),
                G.cult != null ? Option(T("Say nothing. You know where the child is"), () => { Ability(KIN, -6); Strain(12); StirUp(4, 3, 10); return T("You hold a torch with the others, and shout the name louder than anyone."); }) : null);
        }, 24);
        Happening("dk-ask", () => DarkFree() && MyCult() is { } c && c.lead != G.id ? 2.4 : 0, () =>
        {
            int l = MyCult()!.lead, f = KnownHere(20); if (l == NONE || f == NONE || f == l) return null; var n = NameOf(f);
            return Scene(T("It wants somebody you love"), T($"{NameOf(l)} says it quite kindly. The one below has asked for {FullName(f)}."),
                Option(T("Bring them"), () => { Slay(f, C_RITE); Ability(KIN, -10); Strain(28); Mood(-20); StirUp(10, 6, 45); G.dark++; return T($"{n} trusts you all the way down the stairs."); }),
                Test(T("Offer something else"), "Wits", Ability(INT), 50, () => { Gain(-Math.Min(Money(), Scale() * 4)); StirUp(1, 0, -4); return T("You bring a white calf with a ribbon on it, and talk very fast. It is accepted, this time."); }, () => { Heal(-24); G.cult!.favour = Limit(G.cult.favour - 20); return G.dead != null ? "" : T("Nobody answers. That night something sits on your chest until dawn."); }),
                Option(T($"Warn {n} and leave the cult"), () => { Bond(f, 25); QuitCult(); G.suspect += 1; return T($"{n} is gone before light, and so is your place in the circle."); }));
        }, 40);
        Happening("dk-risen", () => BeastNear(Me()) is { menace: Sim.RISEN } && Me().army == 0 ? 7 : 0, () => Scene(T("They are back"), T("The dead are walking near the village. They do not hurry. One of them is wearing your uncle’s good coat."),
            Test(T("Stand at the gate with an axe"), "Courage and arms", (Ability(BRA) + Me().arms) / 2, 46, () => { Fame(8); Learn("arms", 2); return T("It is like cutting wood, if wood came back. By morning they lie still."); }, () => { Heal(-26); if (G.dead != null) return ""; Fame(2); return T("You hold the gate for an hour. It is a good hour, and you limp for a year."); }),
            Option(T("Bar the door and put out the lamp"), () => { Strain(9); return T("They go past all night. One of them knocks, twice, the way your uncle did."); }),
            Me().Has(GIFTED) ? Test(T("Speak to them in their own words"), "Magic", 30 + G.spells * 3, 50, () => { G.spells++; Fame(6); return T("You tell them to go home, and they do. It takes them a while to remember where it is."); }, () => { Heal(-18); return G.dead != null ? "" : T("They listen politely, and then they come for you."); }) : null), 14);
        Happening("dk-vampire", () => BeastNear(Me()) is { menace: Sim.VAMPIRE } && Me().army == 0 ? 7 : 0, () => Scene(T("Two small marks"), T("People are found in the morning, pale as cheese and very calm about it. Tonight there is somebody at your window, on the second floor, asking nicely to come in."),
            Option(T("Say no"), () => { Strain(10); return T("It bows, and thanks you, and tries the neighbours."); }),
            Test(T("Let it in, with a stake behind your back"), "Courage", Ability(BRA), 56, () => { if (BeastNear(Me()) is { } z) { Sim.Event(E_SLAIN, 2, G.id, z.menace, z.id); G.lastEv++; z.menace = 0; } Fame(24); Deed(T("killed a vampire in the bedroom")); return T("It says that this is very rude. Then it is a great deal of dust, and you will never get the carpet clean."); }, () => { Heal(-45); return G.dead != null ? "" : T("It is much faster than you. In the morning you are pale as cheese, and very calm about it."); }),
            G.cult != null ? Option(T("Let it in, as one servant of the night to another"), () => { Ability(CON, 5); Ability(CHA, 5); Heal(-15); if (G.dead != null) return ""; StirUp(5, 3, 15); return T("You talk until the cock crows. It has known four of your ancestors, and says that you are the most sensible."); }) : null), 14);
        Happening("dk-dream", () => MyAge() > 11 && Sim.covens.Count > 0 ? 0.8 : 0, () =>
        {
            int g = PickOf(Sim.covens).god; return Scene(T("The same dream"), T($"Everybody in {SNAME[Me().sett]} had the same dream last night. Nobody will say what it was, but the baker has stopped using the big oven."),
                Option(T("Ask the priest"), () => { Ability(PIE, 1); return T("He had it too. He gives you a candle, and keeps two."); }), Option(T("Write it down"), () => { G.secrets++; Strain(3); return T($"You write three pages. In the morning they say the same thing on every line: {God(g)}."); }),
                Option(T("Drink until you sleep without dreams"), () => { Heal(-3); Mood(3); return T("It works. Half the street has had the same idea."); }));
        }, 60);
        Happening("dk-flagel", () => DarkFree() && SickHere() > 0 ? 5 : 0, () => Scene(T("They whip themselves in the square"), T("Forty strangers, two by two, bare to the waist. They say that the sickness is a punishment, and that it is yours."),
            Option(T("Give them bread and water"), () => { Gain(-Math.Min(Money(), Scale() * 0.5)); Ability(PIE, 2); if (Chance(0.15) && Me().ill == 0) { Me().ill = GREY; Me().illm = 1; } return T("They bless you, and cough."); }),
            Test(T("Drive them out of the gate"), "Courage", Ability(BRA), 45, () => { Fame(5); return T("Without them the square is very quiet. Fewer people fall ill that week, though nobody says so."); }, () => { Heal(-12); Fame(-4); return G.dead != null ? "" : T("They have whips, and practice."); }),
            Option(T("Join them for a day"), () => { Heal(-10); if (G.dead != null) return ""; Ability(PIE, 5); Mood(6); return T("It hurts, and for one evening you are not afraid."); })), 18);
        Happening("dk-pit", () => DarkFree() && SickHere() > 12 ? 5 : 0, () => Scene(T("The pit behind the church"), T("There is no more room, and nobody left to dig. They are paying in silver for anybody with a shovel."),
            Option(T("Dig"), () => { Gain(Scale() * 4); Strain(12); if (Chance(0.1) && Me().ill == 0) { Me().ill = PLAGUE; Me().illm = 1; } Ability(CON, 1); return T("You are paid by the head. You stop counting at sixty."); }),
            Option(T("Read the names aloud"), () => { Fame(4); Ability(KIN, 3); Mood(-6); return T("There is nobody else to do it. It takes until dark."); }),
            Option(T("Look away and walk on"), () => { Mood(-3); return T("You hold a cloth to your face, and look at the sky. There are a great many birds."); })), 14);
        Happening("dk-lordcult", () => DarkFree() && Me().title > 0 && G.cult == null && CultHere() is { power: > 25 } ? 3 : 0, () =>
        {
            var c = CultHere()!; return Scene(T("Names in a sealed letter"), T($"An old priest has walked all night to bring it. There is a cult of {God(c.god)} in {SNAME[c.s]}, and two of your own servants are on the list."),
                Option(T("Send soldiers at dawn"), () => { int n = Hunt(c); Fame(9); Strain(6); return T($"They bring up {n} people and a great many bones. The square smells of smoke until Easter."); }),
                Option(T("Burn the letter, and watch them"), () => { KnowCult(c); G.secrets += 2; return T("Now you know who goes down there. They bring your supper every evening, and you watch them do it."); }),
                Option(T("Ask for a seat at their table"), () => { JoinCult(c); G.cult!.favour = 30; return T("Your servant puts down the tray, and smiles for the first time in nine years. “We had hoped so, my lord.”"); }));
        }, 40);
    }

    // ---- the hand of a god
    /// <summary>Acts upon the world, by the number the engine knows them by: name, what they do, and how the chronicle tells it.</summary>
    public static readonly Dictionary<int, (string Name, string Why, string News)> ACTS = new()
    {
        [1] = ("Send a sickness", "It spreads by itself from there.", "A sickness falls from a clear sky."), [2] = ("Send famine", "Stores rot and fields fail.", "The grain turns to black dust in the barns."), [3] = ("Give plenty", "Barns fill and the sky is kind.", "The barns are full overnight, and nobody can say who filled them."), [4] = ("Destroy", "Fire, earth and falling stone.", "Fire falls, the earth opens, and walls that stood for ages lie flat."),
        [5] = ("Send a monster", "Pick what crawls out.", "Something with teeth has been set loose."), [6] = ("Heal the sick", "All who are ill get up.", "The sick get up, fold their blankets, and ask what there is to eat."), [7] = ("Stir up revolt", "The land rises against its rulers.", "A voice in the night has told people to rise, and they have."), [8] = ("Calm the people", "Anger leaves them like a fever.", "Everybody woke in a good mood, and it has not passed."),
        [9] = ("Make peace", "Wars of the realm end at once.", "Swords have become too hot to hold. The war is over."), [10] = ("Send them to war", "Pick whom they march against.", "The ruler has had a vision, and the vision wants a war."), [11] = ("Darken the sun", "A year or more without summer, for the whole world.", "The sun is as pale as the moon."), [12] = ("Change their faith", "Pick what they believe in from now on.", "A bright shape on the hill has told everybody what to believe."),
        [13] = ("Let it rain coins", "Every grown person gets some.", "It has rained silver, and there are a good many bruises."), [14] = ("Bless the cradles", "Many married women are with child.", "The midwives will have no sleep next winter."), [15] = ("Plant a cult", "Pick what they serve down there.", ""), [16] = ("Burn out the dark", "Cults and monsters are gone.", "A white light has gone through every cellar and every cave."),
    };
    /// <summary>Do something to the world. Returns what to say about it.</summary>
    public static string Heaven(int act, int scope, int s, int force, int x)
    {
        int n = Sim.ActOfGod(act, scope, s, force, x); if (Living) { TakeSeat(); if (act == 11) Say(T(ACTS[11].News), "big"); } var name = T(ACTS[act].Name);
        return act switch
        {
            10 => n > 0 ? T("Drums. They march within the month.") : T("There is no war to be had from that. They may be the same realm, or bound by a truce."), 15 => n > 0 ? T($"A door opens in a cellar in {SNAME[s]}. {God(x)} has servants there now.") : T("There is a cult in that province already, or too many in the world."),
            5 => n > 0 ? T($"Let loose: {T(BEAST[x])}. Places: {n}.") : T("That place has trouble enough already."), 9 => n > 0 ? T($"Wars ended: {n}.") : T("They are not at war."), 7 => T($"They rise. New crowns: {n}."), _ => n > 0 ? T($"{name}: it is done. It touches {Commas(n)} people.") : T($"{name}: it is done."),
        };
    }
    /// <summary>Lay the hand of a god on one person. `n` is a sum or a number of men, `k` a kind of soldier, `ill` a sickness and `v` a province.</summary>
    public static string Touch(string what, int i, int n = 0, string k = "foot", int ill = 1, int v = NONE)
    {
        if (i < 0 || i >= Sim.peopleCount) return T("Choose somebody first."); var p = P(i); bool mine = G != null && i == G.id; var name = FullName(i); n = Math.Clamp(n, 0, 1000000);
        if (what == "wake") { if (Alive(i) || mine) return T($"{name} is alive already."); return Sim.Wake(i) ? T($"{name} sits up, asks what year it is, and wants breakfast.") : T("Nothing happens."); }
        if (!Alive(i)) return T($"{name} is dead. You could wake them."); void News() { if (G != null) G.lastEv = Sim.eventCount; }
        switch (what)
        {
            case "coin": p.wealth += n * 100.0; return T($"{name} now has {Coin(p.wealth)}.");
            case "poor": p.wealth = 0; return T($"{name} opens the chest and finds a moth.");
            case "troops":
                var t = TroopOf(k); if (mine) { AddHost(k, n); PushHost(); return T($"{T(t.Name)}: {n} more stand before your door and ask for orders. They want their pay every month."); }
                var had = Sim.Followers(i); Sim.Follow(i, 255, (had?.men ?? 0) + n, (had?.worth ?? 0) + (float)(n * t.Worth)); return T($"{name} now has {Commas(Sim.Followers(i)?.men ?? 0)} soldiers.");
            case "kill": if (mine) { Die(C_WRATH); return T("A finger comes down out of the clouds. It is yours."); } Sim.Kill(i, C_WRATH); News(); return T($"Lightning, from a blue sky. {name} is no more.");
            case "heal": p.ill = 0; p.illm = 0; p.health = 100; p.cond = 0; return T($"{name} feels twenty again, wherever it used to hurt.");
            case "ill": p.ill = Math.Clamp(ill, 1, 7); p.illm = 1; return T($"{name} has a headache, and it will get worse.");
            case "bless": for (int a = 0; a < 12; a++) if (a != TEM) p.SetAttr(a, Math.Min(100, p.Attr(a) + 15)); return T($"{name} wakes up stronger, wiser and better in every way.");
            case "young": double b = BodyAge(p); if (b < 19) return T($"{name} is young enough."); Sim.people[i].birth += (short)Math.Round((b - 18) / 60 * (AgeOf(p) * 12) * 0.9 * Math.Min(1, 60 / b)); return T($"{name} looks into the mirror and drops it.");
            case "gift": p.Set(GIFTED); if (mine) G!.spells += 10; return T($"{name} sneezes, and every candle in the house lights up.");
            case "free": p.Set(JAILED | WANTED, false); if (mine) G!.jail = 0; return T($"Doors open for {name}, and the wanted posters are blank.");
            case "love": if (mine || !Living) return T("Choose somebody else for that."); Bond(i, 200); return T($"{name} thinks of you, and smiles, and does not know why.");
            case "crown": if (p.title == 3) return T($"{name} wears a crown already."); int r = V(v).realm; Sim.Crown(r, i); if (mine) { SetPlayer(i); TakeSeat(); } News(); return T($"The crown flies across the hall and lands on {name}. {RealmName(r)} has a new ruler.");
            case "county": if (p.title == 3) return T($"{name} wears a crown already."); if (R(V(v).realm).capital == v) return T("The ruler keeps this county for the crown."); Sim.GiveProv(v, i); if (mine) TakeSeat(); News(); return T($"{name} now holds the county of {VNAME[v]}.");
            default: return "";
        }
    }
}
