namespace Lives.Play;

using static Lives.Engine.Defs;
using static Lives.Play.Words;
using Lives.Engine;

/// <summary>What the player has told the army: whether a ruler leads it in person, how it fights, and which land it should march on.</summary>
public sealed class Orders { public bool self = true; public int how = 1, aim = Defs.NONE; }
/// <summary>A battle fought order by order: the spirit of both sides, the shares of each that have fallen, and what the enemy is about to do.</summary>
public sealed class Fight { public int war, foe, place, turn, plan, sign, over; public double a = 70, b = 70, la, lb, ground; public bool spare = true; }
/// <summary>One side of a battle as it is drawn.</summary>
public readonly record struct Host(int Realm, int Men, double Spirit);

// The great offices of a realm, and the command of its army: whom a ruler seats at the council, what a councillor may do, and battles.
public static partial class Game
{
    public static readonly (string Name, string Why)[] SEAT =
    [
        ("grand marshal", "Leads the army and fights its battles."), ("chancellor", "Speaks to other courts, and keeps them friendly."), ("treasurer", "Counts the taxes, and sees that they arrive."),
        ("spymaster", "Hears of revolts before they begin."), ("chief justice", "Judges in the ruler’s name, and keeps the realm steady."), ("court chaplain", "Reminds the people who set the crown where it is."),
    ];
    public static readonly (string Name, string Why)[] MANNERS = [("Keep back", "Avoid battle and tire them out."), ("Lay siege", "Take their towns and castles first."), ("Seek battle", "Find their army and fight it."), ("Plunder", "Live off their land, and send the spoils home.")];
    /// <summary>The office the player holds in the realm they live in, or -1.</summary>
    public static int MyOffice() => G.dead != null ? -1 : Array.IndexOf(Sim.council[RealmOf(Me())], G.id);
    /// <summary>The realm whose army the player leads, or NONE: a ruler who has not left it to somebody else, the grand marshal, or anybody who has risen to marshal.</summary>
    public static int Leads()
    {
        var p = Me(); if (!Living || !Fit(p)) return NONE;
        if (p.title == 3) return G.orders.self || Sim.council[p.tid][Sim.MARSHAL] == NONE ? p.tid : NONE;
        return MyOffice() == Sim.MARSHAL || CareerKind() == "arms" && CareerRank() >= 4 ? Sim.Taken(RealmOf(p)) ? NONE : RealmOf(p) : NONE;
    }
    static void GiveOrders() { int r = Leads(); if (r == NONE) Sim.Lead(NONE, NONE, 1); else Sim.Lead(r, G.orders.aim, G.orders.how); }
    /// <summary>Lands of the enemy that the army of realm k could march on next.</summary>
    public static List<int> Fronts(int k) => Sim.provs.Where(v => v.realm != k && v.occup != k && AtWarWith(k, v.realm) && Roads(v.id).Exists(q => V(q).realm == k || V(q).occup == k)).OrderByDescending(v => v.pop).Take(12).Select(v => v.id).ToList();
    public static double SiegeShare(int q) { var v = V(q); return Limit(v.siege / (0.55 + v.fort * 0.42 + S(v.town).walls * 0.09) * 100); }
    public static string WorthWord(int r, int k) => Sim.Worth(r, k) switch { > 0.6f => T("excellent"), > 0.25f => T("good"), > -0.05f => T("middling"), _ => T("poor") };

    // ---- battles
    static readonly string[] GROUND = ["open fields", "open fields", "the shore of a lake", "snow", "a dark wood", "a wood", "open fields", "the grassland", "dry hills", "the sand", "a marsh", "the hills", "a mountain pass", "an ancient wood", "a plain of ash"];
    /// <summary>What the enemy is about to do: riders, a wall of shields, or arrows. Riders break archers, shields stop riders, arrows wear shields down.</summary>
    static readonly string[][] SIGNS =
    [
        ["Their riders are gathering on the left.", "Horses are being walked up and down behind their line.", "You hear hooves before you see them."],
        ["Their shields are closing up, edge over edge.", "They stand very close together, and do not move.", "Their front rank kneels."],
        ["Their archers are putting arrows in the ground beside them.", "Their bowmen come out to the front.", "Somebody over there is wetting a finger and holding it to the wind."],
    ];
    static SceneData? FightNow()
    {
        if (!Sim.FightWaits) { G.fight = null; return null; }
        int r = Leads(); if (r == NONE || r != Sim.Mine.realm) return null; var w = W(Sim.fightWar); int foe = w.att == r ? w.def : w.att;
        if (G.fight == null || G.fight.war != Sim.fightWar || G.fight.foe != foe) G.fight = new() { war = Sim.fightWar, foe = foe, place = Sim.fightPlace, a = 70 + G.flags["drill"] * 5, plan = Between(0, 2), sign = Between(0, 2) };
        return G.fight.over > 0 ? EndBattle(G.fight.over == 1) : G.fight.turn > 0 ? BattleTurn("") : BattleEve();
    }
    static double BattleSkill() => Sim.Fitness(G.id, Sim.MARSHAL) + G.items["blade"] * 2 + G.items["armour"] * 2;
    static SceneData BattleScene(string title, string text, params Opt?[] opts)
    {
        var s = Scene(title, text, opts); var f = G.fight!; int r = Leads();
        s.mine = new(r, Round(MenOf(r) * (1 - f.la)), f.a); s.foe = new(f.foe, Round(MenOf(f.foe) * (1 - f.lb)), f.b); s.land = V(f.place).biome; return s;
    }
    static void CloseBattle(bool won, double mine, double theirs, double weight, out int dead, out int slain) { PushHost(); (dead, slain) = Sim.Settle(won, (float)mine, (float)theirs, (float)weight); G.hostLost += HostBack(); G.fight = null; G.lastEv = Sim.eventCount; WarNews(); G.sum = Sim.BattleCount - 1; }
    static SceneData BattleEve()
    {
        var f = G.fight!; int r = Leads(), s = Ability(INT); string go(string t) { f.turn = 1; G.pending = BattleTurn(t); return t; }
        void plan(double a, double b, double g = 0) { f.a = Limit(f.a + a, 5); f.b = Limit(f.b + b, 5); f.ground += g; }
        return BattleScene(T($"The army of {RealmShort(f.foe)}"), T($"Your scouts have found them near {VNAME[f.place]}, in {T(GROUND[V(f.place).biome])}. They have {Commas(MenOf(f.foe))} men and you have {Commas(MenOf(r))}. It will be tomorrow. How will you meet them?"),
            Test(T("Take the high ground before dawn"), "Wits", s, 44, () => { plan(4, 0, 9); return go(T("By sunrise you are looking down at them, and they do not like it.")); }, () => { plan(-6, 0); return go(T("They had the same thought, and got up earlier.")); }),
            Test(T("Hide a company in the trees"), "Wits and arms", (s + BattleSkill()) / 2, 56, () => { plan(0, -20); return go(T("Your men come out behind them, shouting. Half their rear rank runs at once.")); }, () => { plan(-10, 0); return go(T("A dog barks. The hidden company comes home smaller than it left.")); }),
            Test(T("Strike their camp by night"), "Courage", Ability(BRA), 60, () => { plan(0, -26); f.lb += 0.05; return go(T("Tents burn like paper. They form up in their shirts.")); }, () => { plan(-16, 6); f.la += 0.04; return go(T("In the dark your men fight each other for a while.")); }),
            Test(T("Speak to your soldiers"), "Charm", Ability(CHA), 42, () => { plan(16, 0); return go(T("You say very little, and they shout for a long time.")); }, () => { plan(-4, 0); return go(T("The wind takes most of it. The front rank hears something about pies.")); }),
            Option(T("Slip away before morning"), () => { CloseBattle(false, 0.01, 0, 4, out _, out _); Fame(-4); return T("You leave the fires burning. It costs you nothing but the story."); }));
    }
    /// <summary>One order given in the thick of it: 0 riders, 1 shields, 2 arrows, 3 yourself at the front, 4 the reserve.</summary>
    static string Clash(int order)
    {
        var f = G.fight!; int foe = f.plan; string t; double weight = Limit(Math.Log((Sim.Power(Leads()) + 2) / (Sim.Power(f.foe) + 2)), -1.1, 1.1), x = weight * 13 + (BattleSkill() - 45) * 0.2 + f.ground + (Rnd() - 0.5) * 22;
        if (order < 3)
        {
            int c = order == foe ? 0 : (order, foe) is (0, 2) or (1, 0) or (2, 1) ? 1 : -1; x += c * 17 + HostHelp(order);
            t = (c, order) switch
            {
                (1, 0) => T("Your riders go through their archers like a cart through a hedge."), (1, 1) => T("Their horses will not run onto the spears. They turn, and then they all turn."), (1, _) => T("They stand like a wall, and the arrows take the wall down stone by stone."),
                (-1, 0) => T("Your riders break on the shields."), (-1, 1) => T("Your men stand close together, and the arrows cannot miss."), (-1, _) => T("Their riders are among your archers before the third arrow."),
                (_, 0) => T("Riders meet riders. For a while nobody can tell who is winning, least of all the riders."), (_, 1) => T("Two walls of shields lean on each other and swear."), _ => T("Arrows go both ways all morning."),
            };
        }
        else if (order == 3)
        {
            bool brave = Try((Ability(BRA) + Me().arms) / 2.0, 46); x += brave ? 24 : -4; Heal(-Round(4 + Rnd() * (brave ? 14 : 30))); if (G.dead != null) return "";
            if (!brave && Chance(0.05)) { CloseBattle(false, f.la + 0.12, f.lb + 0.04, 16, out _, out _); Die(C_BATTLE); return T("You go down in the press, and the banner with you."); }
            t = brave ? T("You are the first to reach them. Nobody behind you wants to be the last.") : T("You are knocked flat, and carried back on a shield.");
        }
        else { f.spare = false; x += 15; f.a = Limit(f.a + 12); t = T("Fresh men come down the slope at a run. The tired ones find that they are not so tired."); }
        if (x > 0) { f.b = Limit(f.b - 10 - x * 0.8); f.a = Limit(f.a - 5); f.lb += 0.03 + x * 0.0012; f.la += 0.018; } else { f.a = Limit(f.a - 10 + x * 0.8); f.b = Limit(f.b - 5); f.la += 0.03 - x * 0.0012; f.lb += 0.018; }
        f.plan = Between(0, 2); f.sign = Between(0, 2); f.turn++;
        if (f.a <= 15 || f.b <= 15 || f.turn > 5) { f.over = f.b < f.a ? 1 : 2; G.pending = EndBattle(f.over == 1); } else G.pending = BattleTurn(t);
        return t;
    }
    static SceneData BattleTurn(string t)
    {
        var f = G.fight!; var state = f.b < 35 ? T("Their line is wavering.") : f.a < 35 ? T("Your line is wavering.") : "";
        return BattleScene(f.turn < 2 ? T("The armies meet") : T($"The battle near {VNAME[f.place]}"), string.Join(" ", new[] { t, state, T(SIGNS[f.plan][f.sign]), T("What is your order?") }.Where(s => s != "")),
            Option(T("Send in the riders"), () => Clash(0), T("They ride down archers, and break on shields.")), Option(T("Close the wall of shields"), () => Clash(1), T("It stops riders, and suffers under arrows.")), Option(T("Loose the arrows"), () => Clash(2), T("They wear down shields, and fall to riders.")),
            Option(T("Lead them yourself"), () => Clash(3), T("Nothing gives more heart. People die of it.")), f.spare && f.turn > 1 ? Option(T("Send in the reserve"), () => Clash(4), T("You can do this only once.")) : null,
            Option(T("Sound the retreat"), () => { CloseBattle(false, f.la + 0.03, f.lb, 9, out _, out _); Fame(-5); return T("You bring most of them home. Nobody makes a song of that, but their mothers might."); }));
    }
    static SceneData EndBattle(bool won)
    {
        var f = G.fight!; int r = Leads();
        string end(double a, double b, double weight, string t)
        {
            int foe = f.foe, place = f.place; CloseBattle(won, Math.Min(0.5, f.la + a), Math.Min(0.6, f.lb + b), weight, out int dead, out int slain); if (won) G.flags["won"]++; Fame(won ? 10 : -6);
            if (won) { Deed(T($"beat the army of {RealmShort(foe)} near {VNAME[place]}")); G.favour += 5; if (Me().title == 3) R(r).legit = Math.Min(1, R(r).legit + 0.05f); }
            Learn("arms", 1); return T($"{t} You lost {Commas(dead)} men, and they lost {Commas(slain)}.");
        }
        if (won) return BattleScene(T("They break"), T("First a few men run, then a banner goes down, then there is no line any more, only backs."),
            Option(T("Ride them down"), () => end(0.01, 0.16, 20, T("It goes on until dark.")), T("More of them fall, and the war turns further.")),
            Option(T("Take prisoners for ransom"), () => { double c = Scale() * 40; if (Me().title == 3) R(r).treasury += (float)c * 6; Gain(c); return end(0, 0.05, 14, T($"Their families pay. Your own share comes to {Coin(c)}.")); }),
            Option(T("Let them go home"), () => { Fame(5); Mood(8); R(f.foe).opin[r] = Math.Min(100, R(f.foe).opin[r] + 15); return end(0, 0, 12, T("They leave their spears in a heap, and look back often.")); }));
        return BattleScene(T("Your line breaks"), T("It begins on the right, where you were not looking. Then it is everywhere."),
            Test(T("Hold the bridge while the others cross"), "Courage", Ability(BRA), 50, () => { Fame(8); return end(0.02, 0.03, 12, T("Four of you hold it for an hour. Afterwards there is a song, and it gets the number right.")); }, () => { Heal(-25); return G.dead != null ? "" : end(0.06, 0.01, 16, T("You hold it for as long as it takes to be hit on the head.")); }),
            Option(T("Everyone for himself"), () => { Fame(-6); return end(0.09, 0, 17, T("You find out that you can still run.")); }),
            Test(T("Rally them behind the wagons"), "Charm", Ability(CHA), 54, () => end(0.02, 0.03, 10, T("They stop, turn round, and look rather surprised at themselves.")), () => end(0.08, 0.01, 17, T("They run past you, politely, on both sides."))));
    }

    // ---- what a ruler or a commander may order
    public static string OrderManner(int how)
    {
        if (Leads() == NONE) return T("The army is not yours to command."); G.orders.how = how; GiveOrders();
        return how switch { 0 => T("The army is told to keep its distance and burn no more than it must."), 1 => T("Ladders, ropes and patience are sent for."), 2 => T("The scouts are told to find them, and not to be found first."), _ => T("The army stops asking for bread and begins to take it.") };
    }
    public static string OrderAim(int q) { if (Leads() == NONE) return T("The army is not yours to command."); G.orders.aim = q; GiveOrders(); return q == NONE ? T("Your captains choose the road.") : T($"The army turns towards {VNAME[q]}."); }
    public static string LeadMyself(bool self)
    {
        if (Me().title != 3) return T("You do not rule."); G.orders.self = self; GiveOrders(); if (self) return T("You will lead the army yourself.");
        int m = Sim.council[Me().tid][Sim.MARSHAL]; return m == NONE ? T("You have no grand marshal to leave it to. Choose one first.") : T($"{FullName(m)} will lead the army in your name.");
    }
    /// <summary>Give an office to somebody, or take it away with NONE.</summary>
    public static string GiveSeat(int k, int i)
    {
        var p = Me(); if (p.title != 3) return T("You do not rule."); int r = p.tid, old = Sim.council[r][k]; if (old == i) return ""; if (old != NONE) { Bond(old, -30); R(r).stability -= 0.01f; }
        Sim.Seat(r, k, i); GiveOrders(); if (i == NONE) return T($"{FullName(old)} leaves the council without a word.");
        Bond(i, 25); G.lastEv = Sim.eventCount; return T($"{FullName(i)} kneels, and gets up as {T(SEAT[k].Name)}.");
    }

    // ---- those who serve, and those who would like to
    static bool MayServe(Soul p) => Fit(p) && p.title < 3 && BodyAge(p) >= 20 && p.cls > 1 && MyOffice() < 0 && R(RealmOf(p)).ruler != NONE;
    static (int Seat, double Over) WantedOffice()
    {
        var c = Sim.council[RealmOf(Me())]; int best = 0; double top = -1e9;
        for (int k = 0; k < Sim.SEATS; k++) { if (k == Sim.CHAPLAIN && Me().occ is not (PRIEST or MONK or BISHOP)) continue; double v = Sim.Fitness(G.id, k) - (c[k] == NONE ? 0 : Sim.Fitness(c[k], k)); if (v > top) { top = v; best = k; } }
        return (best, top);
    }
    static double OfficeOdds() { var p = Me(); var (k, v) = WantedOffice(); return Odds(Sim.Fitness(G.id, k) * 0.5 + v * 0.35 + G.favour * 0.7 + p.rep * 0.15 + p.title * 8 + Math.Max(0, p.cls - 3) * 4 + CareerRank() * 4 + (R(RealmOf(p)).faith == p.faith ? 3 : -8), 62); }
    static void TakeOffice(int k) { int r = RealmOf(Me()); Sim.Seat(r, k, G.id); G.orders = new(); if (Me().cls < GENTRY && Me().cls != CLERGY) Me().cls = GENTRY; Mood(12); Deed(T($"became {T(SEAT[k].Name)} of {RealmShort(r)}")); G.lastEv = Sim.eventCount; }
    static int Officer(int k) { if (Me().title != 3) return NONE; int i = Sim.council[Me().tid][k]; return Alive(i) ? i : NONE; }
    static readonly string[] DUTY = ["Marching, mud, and marching.", "Better words than swords. Cheaper, too.", "Somebody has been counting the same cow twice.", "Not yourself. You have people for that.", "Forty cases, thirty-eight of them about fences.", "Half of them will be awake."];

    static void RegisterCourt()
    {
        Action("askoffice", "Standing", "Ask for a great office", "Offer the crown your service at its council table.",
            p => MayServe(p) && (p.cls >= GENTRY || p.title > 0 || CareerRank() >= 3 || p.rep > 40 || G.favour > 12),
            _ =>
            {
                int k = WantedOffice().Seat, r = RealmOf(Me());
                if (Chance(OfficeOdds())) { TakeOffice(k); return T($"The ruler of {RealmShort(r)} looks at you for a long time and says yes. You are the {T(SEAT[k].Name)}."); }
                G.favour = Math.Max(0, G.favour - 2); Strain(5); return T($"The crown thanks you for your interest in the seat of the {T(SEAT[k].Name)}, and wishes you a pleasant journey home.");
            }, odds: _ => OfficeOdds());
        Action("duty", "Standing", "Do the work of your office", "The realm is better for it, and the crown takes note.", p => Fit(p) && MyOffice() >= 0,
            _ =>
            {
                int k = MyOffice(), kr = RealmOf(Me()); var r = R(kr);
                if (!Try(Sim.Fitness(G.id, k), 42)) { G.favour = Math.Max(0, G.favour - 1); Strain(4); return T(DUTY[k]) + " " + T("This month nothing comes of it."); }
                G.favour += 2; Fame(1);
                switch (k)
                {
                    case Sim.MARSHAL: G.flags["drill"] = Math.Min(3, G.flags["drill"] + 1); Learn("arms", 1); r.prestige += 0.5f; return T("By the end of the month they turn left together, and nearly all of them mean it.");
                    case Sim.CHANCELLOR: foreach (var o in Sim.realms) if (o.id != kr && o.alive) o.opin[kr] = Math.Min(100, o.opin[kr] + 4); return T("The envoys come home with cheese, a hunting dog, and kinder letters than last year.");
                    case Sim.TREASURER: float c = MathF.Round(r.pop * 0.35f); r.treasury += c; return T($"You find {Coin(c)} that had been resting in the wrong chest.");
                    case Sim.SPYMASTER: var w = Sim.provs.Where(v => v.realm == kr).MaxBy(v => v.unrest)!; w.unrest = Math.Max(0, w.unrest - 0.12f); G.secrets++; return T($"There was to have been a rising in {VNAME[w.id]}. Now there is to be a wedding there instead, and you know a secret more.");
                    case Sim.JUDGE: r.stability = Math.Min(1, r.stability + 0.02f); return T("People leave your court poorer, and strangely satisfied.");
                    default: r.legit = Math.Min(1, r.legit + 0.025f); return T("You say that the crown was given from above. The crown sends you a ham.");
                }
            }, odds: _ => Odds(Sim.Fitness(G.id, MyOffice()), 42));
        Action("skim", "Standing", "Help yourself from your office", "Everyone does it. That is what everyone says at the trial.", p => Fit(p) && MyOffice() >= 0,
            _ =>
            {
                int k = MyOffice(), kr = RealmOf(Me()); double c = Scale() * (k == Sim.TREASURER ? 45 : 18);
                if (Try(Ability(INT) + (100 - Ability(HON)) * 0.15, 48)) { Gain(c); R(kr).treasury -= (float)c; Ability(HON, -1); return T($"{Coin(c)} goes missing, and you help to look for it."); }
                Sim.Seat(kr, k, NONE); Fame(-18); G.favour = 0; Gain(-Math.Min(Money(), c)); return T("The books are read aloud to you, slowly. You lose your office and pay it all back.");
            }, odds: _ => Odds(Ability(INT) + (100 - Ability(HON)) * 0.15, 48));
        Action("resign", "Standing", "Lay down your office", "Go home while people are still sorry to see it.", p => Fit(p) && MyOffice() >= 0, _ => { Sim.Seat(RealmOf(Me()), MyOffice(), NONE); Strain(-15); return T("You hand over the seal. It is lighter than you remembered."); }, freeAct: true);
        Action("callcouncil", "Lordship", "Call the great council", "All the high officers of the realm round one table.", p => Fit(p) && p.title == 3,
            _ =>
            {
                int k = Me().tid; var r = R(k); var c = Sim.council[k].Where(i => i != NONE).ToList(); if (c.Count < 2) return T("You sit at a long table with a great many empty chairs.");
                double w = Enumerable.Range(0, Sim.SEATS).Average(s => (double)Sim.Worth(k, s)); foreach (int i in c) Bond(i, 3);
                if (Try(Ability(CHA) * 0.5 + w * 40 + 20, 45)) { r.stability = Math.Min(1, r.stability + 0.03f); r.prestige += 1; return T("They argue until midnight and agree by morning. Something is actually going to be done."); }
                Strain(6); return T("The chancellor and the treasurer have not spoken since spring. They do not start now.");
            });

        // what happens round the table
        Happening("ct-offer", () => MayServe(Me()) && (CareerRank() >= 3 || Me().title == 2 || G.favour > 18) && WantedOffice().Over > 6 ? 5 : 0, () =>
        {
            int k = WantedOffice().Seat, r = RealmOf(Me());
            return Scene(T("A letter from the crown"), T($"The seal is heavy and the letter is short. The ruler of {RealmShort(r)} wants you as {T(SEAT[k].Name)}."),
                Option(T("Accept"), () => { TakeOffice(k); return T($"You are {T(SEAT[k].Name)} of {RealmShort(r)}. People you have never met remember your childhood."); }), Option(T("Say that you are not worthy"), () => { Fame(4); Mood(4); return T("It is taken for modesty, which is worth something too."); }));
        }, 60);
        Happening("ct-theft", () => Officer(Sim.TREASURER) != NONE ? 2.2 : 0, () =>
        {
            int i = Officer(Sim.TREASURER); var n = NameOf(i); var r = R(Me().tid);
            return Scene(T("The treasurer’s new house"), T($"{n} is building a house with four chimneys. A treasurer is paid enough for one."),
                Option(T("Ask for the books"), () =>
                {
                    if (P(i).Attr(HON) < 48) { r.treasury += 1800; Sim.Seat(r.id, Sim.TREASURER, NONE); Bond(i, -60); return T($"The books have been kept beautifully, twice. {n} leaves by the back door, and the house is yours."); }
                    Bond(i, -15); return T($"Every penny is there. {n} married well, and has now been insulted.");
                }), Option(T("Look the other way"), () => { r.treasury -= 900; Bond(i, 12); return T("There are now five chimneys."); }), Option(T("Take half"), () => { Gain(Scale() * 25); Ability(HON, -2); Bond(i, 8); return T("You understand each other perfectly, which is not a comfortable feeling."); }));
        }, 48);
        Happening("ct-quarrel", () => Officer(Sim.CHANCELLOR) != NONE && Officer(Sim.MARSHAL) != NONE ? 2.2 : 0, () =>
        {
            int a = Officer(Sim.MARSHAL), b = Officer(Sim.CHANCELLOR); var r = R(Me().tid);
            return Scene(T("Two chairs at one table"), T($"{NameOf(a)}, who leads your army, says that {NameOf(b)} is a coward. {NameOf(b)}, who writes your letters, says that {NameOf(a)} cannot read them."),
                Option(T($"Side with {NameOf(a)}"), () => { Bond(a, 18); Bond(b, -20); r.prestige += 2; return T("The army cheers. The letters get shorter."); }), Option(T($"Side with {NameOf(b)}"), () => { Bond(b, 18); Bond(a, -20); r.stability = Math.Min(1, r.stability + 0.02f); return T("The letters improve. The army marches past your window rather slowly."); }),
                Test(T("Lock them in until they agree"), "Charm", Ability(CHA), 50, () => { Bond(a, 8); Bond(b, 8); Fame(4); return T("By morning they have found something they both dislike, and it is the soup."); }, () => { Bond(a, -8); Bond(b, -8); return T("By morning the furniture will need to be replaced."); }));
        }, 48);
        Happening("ct-plot", () => Officer(Sim.SPYMASTER) != NONE ? 2 : 0, () =>
        {
            int i = Officer(Sim.SPYMASTER), k = Me().tid; var l = Sim.provs.Where(v => v.realm == k && v.lord != NONE && v.lord != G.id && Alive(v.lord)).ToList(); if (l.Count == 0) return null; var v = PickOf(l); int z = v.lord; var r = R(k);
            return Scene(T("A list of names"), T($"{NameOf(i)} puts a paper on your table. {Titled(z)} has been buying spears, and not for the wall."),
                Option(T("Have them arrested"), () => { r.stability = Math.Max(0, r.stability - 0.03f); v.unrest = Math.Max(0, v.unrest - 0.15f); Bond(z, -70); P(z).Set(JAILED); return T("They are taken at supper. The spears are real. So is the silence among the other lords."); }),
                Test(T("Invite them to hunt"), "Charm", Ability(CHA), 48, () => { Bond(z, 30); v.unrest = Math.Max(0, v.unrest - 0.1f); return T("You ride side by side all day, and speak of dogs. The spears are sent to you as a gift."); }, () => { v.unrest += 0.12f; return T("They send their regrets, and a very small pheasant."); }),
                Option(T("Burn the list"), () => { v.unrest += 0.06f; Bond(i, -10); return T("You will sleep better. Perhaps not for long."); }));
        }, 48);
        Happening("ct-pay", () => Officer(Sim.MARSHAL) != NONE && R(Me().tid).war != 0 ? 4 : 0, () =>
        {
            int i = Officer(Sim.MARSHAL); var r = R(Me().tid);
            return Scene(T("The army has not been paid"), T($"{NameOf(i)} does not sit down. The men have had promises for breakfast since the new moon."),
                Option(T("Pay them from the treasury"), () => { r.treasury -= 2500; Bond(i, 12); G.flags["drill"] = Math.Min(3, G.flags["drill"] + 1); return T("They count it twice, and then they sharpen things."); }),
                Option(T("Pay them from your own chest"), () => { Gain(-Math.Min(Money(), Scale() * 60)); Fame(10); Bond(i, 15); return T("They drink your health for three days. On the fourth they march."); }),
                Option(T("Promise them the next town"), () => { Fame(-6); r.prestige -= 1; G.orders.how = 3; GiveOrders(); return T("Nobody asks which town. That is the worst of it."); }));
        }, 18);
        Happening("ct-sermon", () => Officer(Sim.CHAPLAIN) != NONE ? 1.8 : 0, () =>
        {
            int i = Officer(Sim.CHAPLAIN); var r = R(Me().tid);
            return Scene(T("A sermon about pride"), T($"{NameOf(i)} preaches for an hour about a king who dressed too well. Everyone looks at the floor. You are wearing the blue."),
                Option(T("Laugh, and give the blue to the poor"), () => { Fame(8); r.legit = Math.Min(1, r.legit + 0.03f); return T("A beggar at the gate is now the best dressed man in the realm."); }),
                Option(T("Have a word afterwards"), () => { Bond(i, -12); return T("Next week it is about humble priests."); }), Option(T("Ask for a shorter one"), () => { Bond(i, -4); Mood(5); return T("It is cut to fifty minutes, and you are handed a copy of the rest."); }));
        }, 60);
        Happening("ct-fence", () => Officer(Sim.JUDGE) != NONE ? 1.8 : 0, () =>
        {
            int i = Officer(Sim.JUDGE); var r = R(Me().tid);
            return Scene(T("The case of the bishop’s mill"), T($"{NameOf(i)} has judged against a bishop and for a miller. The bishop would like you to judge again."),
                Option(T("Let the judgement stand"), () => { r.stability = Math.Min(1, r.stability + 0.03f); Bond(i, 14); Fame(5); return T("The miller names a very ugly donkey after you, and means it well."); }),
                Option(T("Judge for the bishop"), () => { r.legit = Math.Min(1, r.legit + 0.03f); r.stability = Math.Max(0, r.stability - 0.02f); Bond(i, -20); return T("The bishop sends flour."); }));
        }, 60);
    }
}
