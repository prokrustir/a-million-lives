namespace Lives.Play;

using static Lives.Engine.Defs;
using static Lives.Play.Words;
using Lives.Engine;

/// <summary>Something being built or founded: a kind of work, the province, and either an empty cell of the map or a settlement that already stands.</summary>
public sealed class Work { public string k = "", name = ""; public int v, cell = Defs.NONE, s = Defs.NONE, done; }
public sealed record WorkKind(string Name, string Why, double Cost, int Months, bool Wild);
/// <summary>A kind of paid soldier. Hire and Pay are in monthly wages; Worth is what one counts for in the field.</summary>
public sealed record Troop(string Id, string Name, string Why, double Hire, double Pay, double Worth);
/// <summary>An empty spot in words: what the land is, what lies beside it, and who the neighbours are.</summary>
public readonly record struct Spot(int Cell, string Land, string By, string Near, int Far);

// What a lord does with land and money: the seat they live in, the places they found, and the soldiers they pay. And battles and wars, told afterwards.
public static partial class Game
{
    /// <summary>All the soldiers of a realm: levies, and those who fight for pay.</summary>
    public static int MenOf(int r) => R(r).armymen + Sim.HiredMen(r);
    /// <summary>The town a county or a crown is ruled from, or NONE.</summary>
    public static int SeatOf(Soul p) => p.title == 3 ? V(R(p.tid).capital).town : p.title == 2 ? V(p.tid).town : NONE;
    /// <summary>Somebody who comes into a county or a crown goes to live in its chief town, and holds that town too.</summary>
    public static void TakeSeat()
    {
        if (!Living) return; var p = Me(); int s = SeatOf(p); if (s == NONE) { G.seat = NONE; return; }
        if (p.title == 2 && S(s).lord != G.id && (S(s).lord == NONE || P(S(s).lord).title < 3)) Sim.GiveSett(s, G.id);
        if (G.seat == s || p.Has(JAILED)) return; G.seat = s; if (p.sett == s) return; int from = p.sett; Travel(s, true); G.council = null;
        Say(p.title == 3 ? T($"You move from {SNAME[from]} to {SNAME[s]}, because a realm is ruled from its capital.") : T($"You move from {SNAME[from]} to {SNAME[s]}, the chief town of your county. Its castle is yours now, and so are its draughts."), "big");
    }

    // ---- moving the capital
    const int MOVE_REST = 60;
    public static double MoveCost() => 260 * Scale();
    public static int MonthsToMove() => Math.Max(0, G.moved + MOVE_REST - Month());
    /// <summary>Towns, cities and chief places of counties a ruler could rule from: in their own realm, not held by an enemy, the largest first.</summary>
    public static List<int> NewCapitals()
    {
        if (!Living || Me().title != 3) return []; int now = SeatOf(Me()), r = Me().tid;
        return Enumerable.Range(0, Sim.setts.Count).Where(s => s != now && (S(s).kind > 1 || V(S(s).prov).town == s) && S(s).pop > 0 && V(S(s).prov).realm == r && V(S(s).prov).occup == 255).OrderByDescending(s => S(s).pop).ToList();
    }
    /// <summary>Rule from another town. The count of the new capital makes room for the crown and gets the old one in exchange.</summary>
    public static string MoveCapital(int s)
    {
        if (!Living || G.pending != null || !NewCapitals().Contains(s)) return T("That is no longer possible."); if (MonthsToMove() > 0) return T("The court has only just unpacked. It will not move again so soon.");
        if (G.acts < 1) return T("You have no time left this month."); if (!PayFor(MoveCost())) return T($"It would cost {Coin(MoveCost())}.");
        G.acts--; G.moved = Month(); int realm = Me().tid; var r = R(realm); int old = r.capital, v = S(s).prov, count = V(v).lord;
        V(v).town = (ushort)s; r.capital = v; Sim.GiveProv(v, G.id);
        if (old != v)
        {
            int next = count != G.id && Alive(count) ? count : NONE; Sim.GiveProv(old, next); if (next != NONE) Bond(next, -8);
            V(old).unrest = Math.Min(1, V(old).unrest + 0.25f); V(v).unrest = Math.Max(0, V(v).unrest - 0.25f);
        }
        r.stability = Math.Max(0, r.stability - 0.06f); Fame(6); Deed(T($"moved the capital to {SNAME[s]}"));
        Say(T($"Forty carts, two bishops and the throne set out for {SNAME[s]}. From today it is the capital of your realm."), "big"); Sim.Event(E_CAPITAL, 1, realm, v); G.lastEv++; TakeSeat(); return "";
    }

    // ---- the name and the colour of a realm
    public static readonly uint[] REALMINKS = [0xc2312b, 0xe0662f, 0xf0a030, 0xf2d04a, 0xa8b83a, 0x4f9a3c, 0x1f7a5c, 0x2aa7a0, 0x58b4e0, 0x2f6fd0, 0x2a3f9a, 0x6a4bc0, 0xa04cc0, 0xd0488f, 0x8a2a4a, 0x8a5a34, 0x6f7680, 0x2b2b33];
    /// <summary>The colour a ruler has given to a realm, or null. A new realm in the same place has another number of its own.</summary>
    public static uint? InkOf(int r) => inks.TryGetValue(r, out uint c) && r < Sim.realms.Count && R(r).color == c ? c : null;
    /// <summary>A name goes to the end of the list of names, so that old battles and wars keep the name the realm had then.</summary>
    public static string RenameRealm(string t)
    {
        if (!Living || Me().title != 3) return T("That is not possible now."); t = System.Text.RegularExpressions.Regex.Replace(System.Text.RegularExpressions.Regex.Replace(t, @"[<>{}|]", ""), @"\s+", " ").Trim(); if (t.Length > 24) t = t[..24].Trim();
        int k = Me().tid; string old = RealmShort(k); if (t.Length < 2) return T("A realm needs a longer name than that."); if (t == old) return T("That is its name already.");
        if (Sim.realms.Any(r => r.alive && r.id != k && RealmShort(r.id).Equals(t, StringComparison.OrdinalIgnoreCase))) return T("Another realm already has that name.");
        VNAME = [.. VNAME, t]; R(k).name = (ushort)(VNAME.Length - 1); Deed(T($"gave the realm a new name: {t}")); return T($"From today {old} is called {t}. The heralds shout it, and the mapmakers send you their bills.");
    }
    public static string PaintRealm(uint c)
    {
        if (!Living || Me().title != 3 || !REALMINKS.Contains(c)) return T("That is not possible now."); inks[Me().tid] = c; R(Me().tid).color = c; return T("New banners go up on every tower. The dyers have never been so happy.");
    }

    // ---- new places
    public static readonly Dictionary<string, WorkKind> WORKS = new()
    {
        ["village"] = new("Found a village", "Families from crowded villages clear the land and build. It pays you dues for ever.", 70, 5, true), ["town"] = new("Found a town", "Streets, a market and a wall, laid out with string on an empty field.", 420, 16, true),
        ["keep"] = new("Build a castle in the wild", "A stronghold on high ground. The whole province becomes harder to take.", 300, 18, true), ["charter"] = new("Grant a town charter", "A large village gets a market, a wall and the right to call itself a town.", 180, 5, false),
        ["city"] = new("Raise a town to a city", "Guilds, a great market, and people who say that they are from the city.", 650, 14, false), ["castle"] = new("Build a castle there", "Towers over a place that already stands.", 240, 14, false),
    };
    public static bool FitsWork(string k, Sett z) => k switch { "charter" => z.kind < 2 && z.pop >= 350, "city" => z.kind == 2 && z.pop >= 2200, "castle" => (z.bld & B_CASTLE) == 0, _ => false };
    public static bool MayWork(int v) { if (!Living) return false; var p = Me(); return V(v).occup == 255 && (p.title == 3 ? V(v).realm == p.tid : p.title == 2 && v == p.tid); }
    public static double WorkCost(string k) => WORKS[k].Cost * Scale();
    public static bool CanPay(double c) => Money() >= c || Me().title == 3 && R(Me().tid).treasury > c;
    /// <summary>The treasury of a ruler pays, if it can, or else the purse.</summary>
    static bool PayFor(double c)
    {
        if (Me().title == 3 && R(Me().tid) is var r && r.treasury > c) { r.treasury -= (float)c; return true; }
        if (Money() < c) return false; Gain(-c); return true;
    }
    static double CellsApart(int cell, int s) { int y = S(s).cell; return Hypot(cell % Geo.MW - y % Geo.MW, cell / Geo.MW - y / Geo.MW); }
    public static List<Spot> SpotsIn(int v, bool castle) => Sim.Sites(v, castle).Where(c => !G.works.Exists(w => w.cell == c)).Take(5).Select(c =>
    {
        int n = Sim.PlacesOf(v).MinBy(s => CellsApart(c, s)); return new Spot(c, BIOME[Sim.geo.biome[c]], Sim.geo.SeaBeside(c, false) ? T("by the water") : Sim.geo.river[c] > 0 ? T("by a river") : "", SNAME[n], Math.Max(1, Round(CellsApart(c, n))));
    }).ToList();
    public static string WorkName(Work w) => T($"{T(WORKS[w.k].Name)}: {(w.s != NONE ? SNAME[w.s] : w.name != "" ? w.name : VNAME[w.v])}");
    public static string StartWork(string k, int v, int at, string name = "")
    {
        var w = WORKS[k]; if (!MayWork(v)) return T("You have no right to build there."); if (G.acts < 1) return T("You have no time left this month."); if (G.works.Count >= 6) return T("Your masons are already at work in six places. Let them finish something first.");
        if (w.Wild ? !Sim.Sites(v, k == "keep").Contains(at) : S(at).prov != v || !FitsWork(k, S(at))) return T("That is no longer possible."); if (!PayFor(WorkCost(k))) return T($"It would cost {Coin(WorkCost(k))}.");
        G.acts--; name = name.Trim(); if (name.Length > 24) name = name[..24]; G.works.Add(new Work { k = k, v = v, cell = w.Wild ? at : NONE, s = w.Wild ? NONE : at, name = name, done = Month() + w.Months }); Fame(3);
        return w.Wild ? T($"You ride out with a priest, a surveyor and a bundle of stakes. The work will take {w.Months} months.") : T($"The masons of {SNAME[at]} spit on their hands. The work will take {w.Months} months.");
    }
    /// <summary>Settlements founded since the world began get a name that sounds like their people.</summary>
    static void NamePlaces()
    {
        if (SNAME.Length >= Sim.setts.Count) return; var l = SNAME.ToList(); var used = new HashSet<string>(l);
        for (int s = l.Count; s < Sim.setts.Count; s++) l.Add(PlaceNames([S(s).culture], (int)Sim.seed + s * 977, used)[0]);
        SNAME = l.ToArray();
    }
    static void WorksMonth()
    {
        foreach (var w in G.works.ToArray())
        {
            if (V(w.v).occup != 255 && Chance(0.4)) { w.done++; continue; }
            if (Month() < w.done)
            {
                if (Chance(0.03)) { w.done += 2; Say(Pick(T($"The masons at {(w.s != NONE ? SNAME[w.s] : VNAME[w.v])} have found a spring where the wall should go. It will take two months more."), T($"Somebody has been stealing the timber in {VNAME[w.v]}. The work is two months behind."))); }
                continue;
            }
            G.works.Remove(w);
            if (w.s != NONE)
            {
                if (w.k == "castle") Sim.RaiseCastle(w.s, G.id); else Sim.Charter(w.s, G.id); G.lastEv = Sim.eventCount; Fame(8); var at = SNAME[w.s];
                Deed(w.k == "castle" ? T($"built a castle at {at}") : w.k == "city" ? T($"made {at} a city") : T($"made {at} a town"));
                Say(w.k == "castle" ? T($"The castle of {at} is finished. A flag goes up, and somebody at once complains about the shade.") : w.k == "city" ? T($"{at} is a city from today. The bells ring until the ringers fall over.") : T($"You read the charter aloud in {at}. The market opens the same afternoon, just in case you change your mind."), "big");
                continue;
            }
            if (Sim.PlacesOf(w.v).Any(z => CellsApart(w.cell, z) < 1.5)) { Gain(WorkCost(w.k) * 0.5); Say(T($"Somebody else has settled on the spot you chose in {VNAME[w.v]}. Half of the money comes back.")); continue; }
            int s = Sim.FoundPlace(w.cell, w.k == "town" ? 2 : w.k == "keep" ? 0 : 1, w.k == "keep", G.id); NamePlaces(); if (w.name != "") SNAME[s] = w.name; G.lastEv = Sim.eventCount; Fame(w.k == "town" ? 14 : 9); var n = SNAME[s];
            Deed(w.k == "town" ? T($"founded the town of {n}") : w.k == "keep" ? T($"built the castle of {n}") : T($"founded the village of {n}"));
            Say(w.k == "keep" ? T($"The castle of {n} stands. {S(s).pop} people live under its walls, and the crows have already chosen a tower.") : w.k == "town" ? T($"{n} has a gate, a market and {S(s).pop} people. The first child born there is named after you, and the second after the ox.") : T($"Smoke rises over {n} for the first time. {S(s).pop} people have come, with goats, grandmothers and one bell."), "big");
        }
    }

    // ---- soldiers for pay
    public static readonly Troop[] TROOPS =
    [
        new("foot", "Spearmen", "A wall that walks. They stop riders.", 3, 0.7, 1.3), new("bow", "Archers", "They wear down shields from far away.", 4, 0.8, 1.5), new("cross", "Crossbowmen", "Slower than archers, and nobody’s armour likes them.", 6, 1, 2),
        new("light", "Light riders", "Quick, cheap for riders, and gone before you count them.", 9, 1.5, 2.4), new("heavy", "Armoured riders", "Every one of them costs as much as a farm.", 22, 2.8, 4.8), new("siege", "Siege engineers", "They bring down walls, and talk of nothing else.", 14, 1.6, 0.9),
        new("risen", "The risen", "They ask for no pay. They ask for nothing.", 0, 0, 1.6),
    ];
    static Troop TroopOf(string k) => TROOPS.FirstOrDefault(t => t.Id == k, TROOPS[0]);
    static int Hosted(string k) => G.host.GetValueOrDefault(k);
    static void AddHost(string k, int n) { int now = Hosted(k) + n; if (now > 0) G.host[k] = now; else G.host.Remove(k); }
    public static int HostMen() => G.host.Values.Sum();
    static double HostWorth() => G.host.Sum(h => h.Value * TroopOf(h.Key).Worth);
    public static double HostPay() => G.host.Sum(h => h.Value * TroopOf(h.Key).Pay) * Scale();
    public static int HostRoom() { var p = Me(); return p.title switch { 3 => 100 + Round(R(p.tid).pop * 0.03), 2 => 60 + Round(V(p.tid).pop * 0.05), 1 => 40, _ => 0 }; }
    /// <summary>Where the soldiers stand: with the army of the realm, or at home round their master.</summary>
    static void PushHost() { if (!Living) return; int n = HostMen(); if (n > 0 || Sim.Followers(G.id) != null) Sim.Follow(G.id, G.hostHome && Me().title < 3 ? 254 : 255, n, (float)HostWorth()); }
    /// <summary>After a month or a battle: those who fell are gone from every company alike. Returns how many.</summary>
    static int HostBack()
    {
        int n = HostMen(), left = Round(Sim.Followers(G.id)?.men ?? 0); if (left >= n) return 0;
        for (int gone = n - left; gone > 0; gone--) { double r = Rnd() * HostMen(); foreach (var k in G.host.Keys.ToArray()) if ((r -= G.host[k]) <= 0) { AddHost(k, -1); break; } }
        return n - left;
    }
    public static string Hire(string k, int n)
    {
        var t = TroopOf(k); if (t.Hire == 0 || Me().title == 0) return T("Nobody comes."); int room = HostRoom() - HostMen(); if (room < 1) return T("You cannot feed and house any more soldiers than this.");
        double c = t.Hire * Scale(), purse = Math.Max(Money(), Me().title == 3 ? R(Me().tid).treasury - 1 : 0); n = Math.Min(Math.Min(n, room), Floor(purse / c)); if (n < 1) return T($"One of them asks {Coin(c)} before he takes off his hat.");
        PayFor(n * c); AddHost(k, n); PushHost(); return T($"{n} men sign with a cross and a thumb. {T(t.Name)}: {Hosted(k)} in your pay.");
    }
    public static string Dismiss(string k, int n)
    {
        n = Math.Min(n, Hosted(k)); if (n < 1) return ""; AddHost(k, -n); PushHost(); if (k == "risen") return T("They lie down where they stand. It is very quiet afterwards.");
        if (n > 20) ProvOf(Me()).unrest += 0.02f; return T($"{n} men take their last pay and look for another war.");
    }
    public static string PostHost(bool home) { G.hostHome = home; PushHost(); return home ? T("Your soldiers stay round you, polish things, and eat.") : T($"Your soldiers march with the army of {RealmShort(RealmOf(Me()))} whenever it is at war."); }
    static void Stir(Prov v, double by) => v.unrest = (float)Limit(v.unrest + by, 0, 1);
    static void HostMonth()
    {
        int lost = G.hostLost; G.hostLost = 0; if (lost > 0) Say(T($"Soldiers in your pay who have fallen: {lost}."), "bad"); if (HostMen() == 0) return; var here = ProvOf(Me());
        if (!PayFor(HostPay()))
        {
            Gain(-Money()); int n = 0; foreach (var k in G.host.Keys.Where(k => k != "risen").ToArray()) { int go = (int)Math.Ceiling(G.host[k] * 0.4); n += go; AddHost(k, -go); }
            if (n > 0) { Stir(here, 0.05); Fame(-3); Say(T($"There is no money for the soldiers. {n} of them leave, and take what they can carry."), "bad"); }
        }
        int l = Leads(), sieges = Hosted("siege"); if (sieges > 0 && l != NONE && R(l).war != 0 && !G.hostHome) { var v = V(R(l).armyprov); if (AtWarWith(l, v.realm)) v.siege += (float)Math.Min(0.12, sieges * 0.004); }
        if (Chance(0.02) && HostMen() > 30 && !AtWar()) { Stir(here, 0.03); Say(Pick(T("Your soldiers have nobody to fight, so they fight the bakers."), T("Three of your soldiers have been found asleep in the abbot’s bed. The abbot was in it."), T("Your soldiers win everything there is to win at dice, and the town would like it back."))); }
    }
    /// <summary>How much hired companies add to an order in battle: riders, a wall of shields, arrows.</summary>
    static double HostHelp(int order) => G.hostHome && Me().title < 3 ? 0 : Math.Min(15, 0.12 * order switch { 0 => Hosted("light") * 2.4 + Hosted("heavy") * 4.8, 1 => Hosted("foot") * 1.3 + Hosted("risen") * 1.6, _ => Hosted("bow") * 1.5 + Hosted("cross") * 2.0 });
    static double StrongHand() => Math.Min(35, HostWorth() * 0.22);
    static double HostOdds(int beast) => Limit(1 - Math.Exp(-HostWorth() / new[] { 1, 260, 90, 50, 40, 45, 110, 60 }[beast]), 0.05, 0.97);
    static void RegisterEstate()
    {
        Action("hostbeast", "Arms", () => T($"Send your soldiers after the {BEAST[BeastNear(Me())!.menace]}"), "That is what they are paid for.", p => Fit(p) && HostMen() >= 10 && BeastNear(p) != null, _ =>
        {
            var z = BeastNear(Me())!; int k = z.menace, n = 0; bool good = Chance(HostOdds(k)); foreach (var t in G.host.Keys.ToArray()) { int d = Math.Min(G.host[t], Round(G.host[t] * (good ? 0.05 : 0.2) * Rnd() * 2)); n += d; AddHost(t, -d); } PushHost();
            if (!good) return T($"They come back without it, and without {n} of their friends."); z.menace = 0; Fame(10); Sim.Event(E_SLAIN, 1, G.id, k, z.id); G.lastEv++;
            return T($"It is done, with ropes, nets and a good deal of shouting. {n} men did not come back. {SNAME[z.id]} sends you a cheese the size of a wheel.");
        }, odds: p => HostOdds(BeastNear(p)!.menace));
        Action("quell", "Lordship", "Send your soldiers through the villages", "It quiets people. It does not make them like you.", p => Fit(p) && p.title > 0 && HostMen() >= 15, _ =>
        {
            int v = Me().title == 2 ? Me().tid : S(Me().sett).prov; Stir(V(v), -Math.Min(0.35, 0.06 + HostWorth() * 0.002)); Fame(-4); Ability(KIN, -1); return T($"They ride slowly through every village of {VNAME[v]}, and look at people. Nobody says anything for a month.");
        });
    }

    // ---- battles and wars, told afterwards
    /// <summary>The battles two realms fought against each other between two months, the first of them first.</summary>
    public static List<int> BattlesOf(int a, int d, int from, int to)
    {
        var l = new List<int>();
        for (int k = Sim.BattleCount - 1; k >= 0 && l.Count < 60; k--) { var b = Sim.BattleOf(k); if (b == null || b.month < from) break; if (b.month <= to && (b.won.realm == a && b.lost.realm == d || b.won.realm == d && b.lost.realm == a)) l.Add(k); }
        l.Reverse(); return l;
    }
    /// <summary>Whether the player has a stake in what an army does: as its ruler, a lord, an officer or a soldier.</summary>
    static bool AtStake() => Me().title > 0 || Me().army > 0 || Leads() != NONE || MyOffice() >= 0;
    /// <summary>Tell the player of battles their realm has fought and wars it has ended.</summary>
    static void WarNews()
    {
        int r = RealmOf(Me()), nb = Sim.BattleCount, nw = Sim.WarCount; if (G.toldBattles < 0) (G.toldBattles, G.toldWars) = (nb, nw);
        for (int k = Math.Max(G.toldBattles, nb - 40); k < nb; k++)
        {
            var b = Sim.BattleOf(k); if (b == null || b.won.realm != r && b.lost.realm != r) continue; bool good = b.won.realm == r; var (us, them) = good ? (b.won, b.lost) : (b.lost, b.won);
            Say(good ? T($"Battle in {VNAME[b.place]}: {VNAME[us.name]} beats {VNAME[them.name]}. Fallen: {Commas(us.dead)} of ours, {Commas(them.dead)} of theirs.") : T($"Battle in {VNAME[b.place]}: {VNAME[us.name]} is beaten by {VNAME[them.name]}. Fallen: {Commas(us.dead)} of ours, {Commas(them.dead)} of theirs."), good ? "good" : "bad"); G.log[^1].b = k;
        }
        for (int k = Math.Max(G.toldWars, nw - 20); k < nw; k++)
        {
            var w = Sim.WarOf(k); if (w == null || w.att != r && w.def != r) continue; string a = VNAME[w.atn], d = VNAME[w.den];
            var t = w.win == 2 ? T($"The war between {a} and {d} is over, and nobody has won it.") : w.win == (w.att == r ? 0 : 1) ? T($"The war between {a} and {d} is over. We have won.") : T($"The war between {a} and {d} is over. We have lost.");
            Say(t, "big"); G.log[^1].w = k; if (AtStake() && G.pending == null) { G.pending = Scene(T("The war is over"), t, Option(T("So be it"), () => "")); G.pending.id = "war-over"; G.pending.past = k; }
        }
        (G.toldBattles, G.toldWars) = (nb, nw);
    }
}
