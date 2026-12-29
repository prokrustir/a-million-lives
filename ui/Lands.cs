namespace Lives.Ui;

using Godot;
using Lives.Engine;
using Lives.Play;
using static Lives.Engine.Defs;
using static Lives.Play.Game;
using static Lives.Play.Words;
using L = Lives.Ui.Look;

// Pages for those who hold land and for those who would rather be a god: founding places, hired soldiers, the record of battles and wars, the cult, and the god window.
public partial class Main
{
    static Button White(string t, Action act) => L.Tint(L.Button(t, act), L.Paper, L.SoftHover, L.Ink);
    static Button Small(string t, Action act, bool can = true) { var b = L.Button(t, act, can); b.SizeFlagsHorizontal = SizeFlags.ShrinkBegin; return b; }
    Control? EstateCard()
    {
        var p = Me(); int men = HostMen(), seat = SeatOf(p); if (p.title < 1 && men == 0) return null;
        return L.Panel(L.Soft, L.Column(6, L.Text(p.title > 0 ? T("Your lands") : T("Your soldiers"), null, 21, L.Bold), seat != NONE ? L.Text(T("Your seat:") + " " + SNAME[seat] + ".") : null, L.Text(T("Soldiers in your pay") + ": " + Number(men) + (men > 0 ? T($" for {Coin(HostPay())} a month") : "") + "."),
            L.Flow(p.title > 1 ? White(T("Found and build") + (G!.works.Count > 0 ? $" ({G.works.Count})" : ""), () => Open("works", -1)) : null, White(T("Hire soldiers"), () => Open("troops", 0)))), 12, 14);
    }
    Control? CultCard()
    {
        static Control dark(params Control?[] c) => L.Panel(new Color("2a1a35"), L.Column(6, c), 12, 14); static Label words(string t) => L.Text(t, L.Paper);
        if (MyCult() is not { } c) { if (CultKnown() is not { } k) return null; var a = COVEN[k.god]; return dark(L.Text(Cap(T(a.Name)), L.Paper, 21, L.Bold), words(T(a.What)), words(T($"You know of a cellar in {SNAME[k.s]}. Join them or denounce them under Deeds."))); }
        var g = COVEN[c.god]; bool leads = c.lead == G!.id; Control bar(string n, double v, Color ink) { var b = L.Bar(n, v, ink); foreach (var l in b.FindChildren("*", "Label", true, false)) ((Label)l).AddThemeColorOverride("font_color", L.Paper); return b; }
        return dark(L.Row(8, L.Text(Cap(T(g.Name)), L.Paper, 21, L.Bold), leads ? End(T("You hold the knife"), L.Gold) : null), words(T(g.What) + " " + T(g.Gift)), bar(T("Power"), c.power, L.Gold), bar(T("Rumours"), c.heat, new Color("e8553f")), bar(T("Favour|cult"), G.cult!.favour, new Color("8fb0ff")),
            words(T("Followers") + ": " + Number(Sim.Members(c).Count) + ". " + T("Meets in") + ": " + SNAME[c.s] + "."), c.lead != NONE && !leads ? Row(c.lead, T("leads them")) : null, Small(T("To the deeds"), () => Turn("deeds")));
    }

    // ---- founding
    string kindOfWork = "village"; LineEdit? placeName;
    /// <summary>The numbered spots to show on the map while the founding page is open.</summary>
    List<int> SpotsShown() => stack.Count > 0 && stack[^1].Kind == "works" && Living && WORKS[kindOfWork].Wild && Province(stack[^1].Id) is var v && v != NONE ? SpotsIn(v, kindOfWork == "keep").Select(s => s.Cell).ToList() : [];
    static int Province(int v) { if (v < 0 || !MayWork(v)) v = Me().title == 2 ? Me().tid : Me().title == 3 ? R(Me().tid).capital : NONE; return v != NONE && MayWork(v) ? v : NONE; }
    void WorksPage(int id, Adder add)
    {
        add(L.Title(T("Found and build"))); int v = Living ? Province(id) : NONE; if (Living && G!.works.Count > 0) { add(L.Section(T("Being built"))); foreach (var w in G.works) add(L.Text(WorkName(w) + " " + T($"(months left: {Math.Max(1, w.done - Month())})"))); }
        if (v == NONE) { add(L.Text(T("Only a count in their own county, or a ruler in their realm, may found places. Land held by an enemy does not count."))); return; }
        var lands = Sim.provs.Where(q => MayWork(q.id)).Select(q => (q.id, VNAME[q.id])).ToList(); if (lands.Count > 1) add(L.Labelled(T("Province"), L.Choice(lands, v, q => { stack[^1] = ("works", q); map.FlyTo(V(q).town, 9); Paint(true); })));
        var kinds = L.Flow(); foreach (var (key, w) in WORKS) kinds.AddChild(key == kindOfWork ? L.Chosen(T(w.Name)) : L.Button(T(w.Name), () => { kindOfWork = key; Paint(true); })); add(L.Gap(2), kinds);
        var k = WORKS[kindOfWork]; double cost = WorkCost(kindOfWork); bool pays = CanPay(cost), can = pays && G!.acts > 0 && G.pending == null; add(L.Text(T(k.Why), null, 18), L.Text(Coin(cost) + ", " + T($"months of work: {k.Months}") + "." + (Me().title == 3 ? " " + T("The treasury pays, if it can.") : ""), pays ? null : L.Red, 17, L.Bold));
        void line(string name, string note, Button go, Action look) { go.SizeFlagsHorizontal = SizeFlags.ShrinkEnd; go.SizeFlagsVertical = SizeFlags.ShrinkCenter; add(L.Row(8, L.Column(-2, L.Link(name, look), L.Faint(note)), go)); }
        if (k.Wild)
        {
            placeName = new LineEdit { MaxLength = 24, CustomMinimumSize = new Vector2(0, 40), SizeFlagsHorizontal = SizeFlags.ExpandFill }; add(L.Labelled(T("Its name (leave it empty, and the people will find one)"), placeName), L.Section(T($"Good places in {VNAME[v]}")), L.Faint(T("The numbers are on the map.")));
            var l = SpotsIn(v, kindOfWork == "keep"); int n = 0; if (l.Count == 0) add(L.Text(T("There is no empty land left here that could feed a village.")));
            foreach (var s in l) line($"{++n}. {Cap(T(s.Land))}{(s.By != "" ? ", " + s.By : "")}", T("Nearest") + ": " + s.Near + ", " + T($"leagues away: {s.Far}"), L.Strong(T("Build here"), () => { var name = placeName.Text; Do(() => StartWork(kindOfWork, v, s.Cell, name)); }, can), () => map.LookAt(s.Cell, 14));
            return;
        }
        add(L.Section(T($"Places in {VNAME[v]}"))); var here = Sim.PlacesOf(v).Where(s => FitsWork(kindOfWork, S(s)) && !G!.works.Exists(w => w.s == s)).OrderByDescending(s => S(s).pop).Take(8).ToList(); if (here.Count == 0) add(L.Text(T("No place here is ready for that yet. A charter needs a village of 350 people, a city a town of 2,200.")));
        foreach (int s in here) line(SNAME[s], $"{Cap(T(KIND[S(s).kind]))}, {Number(S(s).pop)}", L.Strong(T(k.Name), () => Do(() => StartWork(kindOfWork, v, s)), can), () => Open("sett", s));
    }

    // ---- the capital
    void CapitalPage(Adder add)
    {
        add(L.Title(T("Move the capital"))); if (!Living || Me().title != 3) { add(L.Text(T("Only a ruler can do that."))); return; }
        int now = SeatOf(Me()), wait = MonthsToMove(); double cost = MoveCost(); bool pays = CanPay(cost), can = pays && wait == 0 && G!.acts > 0 && G.pending == null;
        add(L.Text(T("Your capital") + ": " + SNAME[now] + ", " + Number(S(now).pop) + "."), L.Text(T("You, your court and the crown lands move with it. The count of the new capital gets the old one in exchange. The old capital will be angry for a while.")),
            L.Text(Coin(cost) + ". " + T("The treasury pays, if it can."), pays ? null : L.Red, 17, L.Bold), wait > 0 ? L.Text(T($"The court has only just moved. Months until it can move again: {wait}."), L.Red) : null, L.Section(T("Towns of your realm")));
        var l = NewCapitals(); if (l.Count == 0) add(L.Text(T("There is no other town in your realm. Found one first.")));
        foreach (int s in l.Take(30))
        {
            var go = L.Strong(T("Move here"), () => { stack.Clear(); tab = "life"; Do(() => MoveCapital(s)); }, can); go.SizeFlagsHorizontal = SizeFlags.ShrinkEnd; go.SizeFlagsVertical = SizeFlags.ShrinkCenter;
            add(L.Row(8, L.Column(-2, L.Link(SNAME[s], () => Open("sett", s)), L.Faint($"{Cap(T(KIND[S(s).kind]))}, {Number(S(s).pop)}. {VNAME[S(s).prov]}")), go));
        }
    }

    // ---- the name and the colour of a realm
    void CrestPage(Adder add)
    {
        add(L.Title(T("Name and colour of the realm"))); if (!Living || Me().title != 3) { add(L.Text(T("Only a ruler can do that."))); return; }
        int k = Me().tid; var name = new LineEdit { Text = RealmShort(k), MaxLength = 24, CustomMinimumSize = new Vector2(0, 40), SizeFlagsHorizontal = SizeFlags.ExpandFill }; void call() => Do(() => RenameRealm(name.Text)); name.TextSubmitted += _ => call();
        add(L.Text(T("Today it is") + ": " + RealmName(k) + "."), L.Labelled(T("New name (only the name, without “Kingdom”)"), name), Small(T("Rename"), call), L.Section(T("Colour on the map and the banners"))); var row = L.Flow(); var mine = InkOf(k);
        foreach (uint c in REALMINKS)
        {
            var b = new Button { CustomMinimumSize = new Vector2(46, 46), TooltipText = "#" + c.ToString("x6") }; var ink = Color.Color8((byte)(c >> 16), (byte)(c >> 8), (byte)c);
            foreach (var look in new[] { "normal", "hover", "pressed", "focus" }) { var s = new StyleBoxFlat { BgColor = look == "hover" ? ink.Lightened(0.15f) : ink, BorderColor = c == mine ? L.Ink : look == "hover" ? L.Gold : ink }; s.SetCornerRadiusAll(10); s.SetBorderWidthAll(4); b.AddThemeStyleboxOverride(look, s); }
            b.Pressed += () => Do(() => PaintRealm(c)); row.AddChild(L.Mark(b, c == mine));
        }
        add(row);
    }

    // ---- soldiers
    void TroopsPage(Adder add)
    {
        add(L.Title(T("Hired soldiers"))); if (!Living || Me().title == 0 && HostMen() == 0) { add(L.Text(T("Only those who hold land may keep soldiers."))); return; } var p = Me(); int men = HostMen(), room = HostRoom(); bool rules = p.title == 3;
        add(L.Text(T("They fight for pay, all year round, and never have to go home for the harvest."), null, 18), Facts((T("In your pay"), $"{Number(men)} / {Number(room)}"), (T("Pay for a month"), Coin(HostPay())), (T("Your purse"), Coin(Money())), (T("Treasury"), rules ? Coin(Math.Max(0, R(p.tid).treasury)) : null)));
        if (!rules && men > 0) { Button post(string t, bool home) => G!.hostHome == home ? L.Chosen(t) : L.Button(t, () => Ordered(PostHost(home))); add(L.Flow(post(T($"March with {RealmShort(RealmOf(p))}"), false), post(T("Stay with you"), true))); }
        foreach (var t in TROOPS)
        {
            int have = G!.host.GetValueOrDefault(t.Id); if (t.Hire == 0 && have == 0) continue; var go = L.Flow(); if (t.Hire > 0) foreach (int n in new[] { 5, 20, 100, 500 }.Where(n => n <= Math.Max(5, room))) go.AddChild(L.Button($"+{n}", () => Ordered(Hire(t.Id, n)), men < room));
            if (have > 0) { int few = Math.Min(20, have); go.AddChild(L.Button($"−{few}", () => Ordered(Dismiss(t.Id, few)))); if (have > few) go.AddChild(L.Button(T("Dismiss all"), () => Ordered(Dismiss(t.Id, have)))); }
            add(L.Gap(4), L.Row(8, L.Text(T(t.Name), null, 19, L.Bold), End(Number(have))), L.Faint(T(t.Why) + (t.Hire > 0 ? " " + T($"One costs {Coin(t.Hire * Scale())}, and then {Coin(t.Pay * Scale())} a month.") : "")), go);
        }
        add(L.Gap(4), L.Faint(T("In battle, riders strengthen a charge, spearmen a wall of shields, archers and crossbowmen the arrows. Engineers bring towns down sooner. Soldiers without pay leave, and they are not polite about it.")));
    }

    // ---- battles and wars
    static Label Cell(string t, Color? c = null, Font? f = null) { var l = L.Text(t, c, 17, f); l.HorizontalAlignment = HorizontalAlignment.Right; return l; }
    static Control SumTable((string Name, string Note, Color Ink) a, (string Name, string Note, Color Ink) b, Color? ink, params (string What, string A, string B)[] lines)
    {
        static Control head((string Name, string Note, Color Ink) h, Color? ink) { var n = Cell(h.Name, ink, L.Bold); var t = Cell(h.Note, h.Ink); return L.Column(-3, n, t); }
        var g = L.Grid(3, new Control(), head(a, ink), head(b, ink)); foreach (var (what, x, y) in lines) { foreach (var c in new[] { L.Text(what, ink), Cell(x, ink, L.Bold), Cell(y, ink, L.Bold) }) g.AddChild(c); } return g;
    }
    void BattlePage(int k, Adder add)
    {
        if (Sim.BattleOf(k) is not { } b) { add(L.Text(T("Nobody remembers that battle any more."))); return; } string won = VNAME[b.won.name], lost = VNAME[b.lost.name]; static string share(Lives.Engine.Side s) => s.men > 0 ? L.Percent((double)s.dead / s.men) : "";
        add(L.Title(T($"Battle in {VNAME[b.place]}")), L.Text($"{DateOf(b.month)}. {T("Winner")}: {won}. {T("Beaten")}: {lost}.", null, 18), new BattlePicture { Ours = new Host(b.won.realm, Math.Max(0, b.won.men - b.won.dead), 70), Theirs = new Host(b.lost.realm, Math.Max(0, b.lost.men - b.lost.dead), 12), Ground = V(b.place).biome },
            SumTable((won, T("won|side"), L.Good), (lost, T("lost|side"), L.Red), null, (T("Men in the field"), Number(b.won.men), Number(b.lost.men)), (T("Fallen"), Number(b.won.dead), Number(b.lost.dead)), (T("Share lost"), share(b.won), share(b.lost)), (T("Left standing"), Number(Math.Max(0, b.won.men - b.won.dead)), Number(Math.Max(0, b.lost.men - b.lost.dead)))));
        if (b.won.lead != NONE || b.lost.lead != NONE) add(L.Section(T("Who led them")), Row(b.won.lead, won), Row(b.lost.lead, lost)); if (b.won.fallen.Count + b.lost.fallen.Count > 0) add(L.Section(T("The best known of the fallen")));
        foreach (var (s, n) in new[] { (b.won, won), (b.lost, lost) }) foreach (int i in s.fallen) add(Row(i, n)); add(L.Gap(2), Small(T("To the province"), () => Open("prov", b.place)));
    }
    static string Outcome(Past w) => w.win == 2 ? T("Nobody won.") : T($"Winner: {VNAME[w.win == 1 ? w.den : w.atn]}.");
    Control WarTable(Past w, Color? ink = null)
    {
        var fights = BattlesOf(w.att, w.def, w.start, w.end).Select(k => Sim.BattleOf(k)!).ToList(); string many(int r) => fights.Count(b => b.won.realm == r).ToString(); var mute = ink == null ? L.Mute : new Color(ink.Value, 0.8f); Control lands;
        if (ink != null || w.taken.Count == 0) lands = L.Text(T("Lands that changed hands") + ": " + (w.taken.Count > 0 ? string.Join(", ", w.taken.Select(v => VNAME[v])) : T("none")) + ".", ink, 17, L.Medium); else { lands = L.Flow(Fit(L.Text(T("Lands that changed hands") + ":", null, 17, L.Medium))); foreach (int v in w.taken) lands.AddChild(Land(v)); }
        return L.Column(6, SumTable((VNAME[w.atn], T("attacked"), mute), (VNAME[w.den], T("defended"), mute), ink, (T("Fallen"), Number(w.lossa), Number(w.lossd)), (T("Battles won"), many(w.att), many(w.def))), L.Text($"{T("Battles")}: {w.battles}. {T("Towns taken by siege")}: {w.sieges}.", ink), lands, w.gold > 99 ? L.Text(T($"Paid by the losing side: {Coin(w.gold)}."), ink) : null);
    }
    void WarPage(int k, Adder add)
    {
        if (Sim.WarOf(k) is not { } w) { add(L.Text(T("Nobody remembers that war any more."))); return; }
        add(L.Title(T($"{VNAME[w.atn]} against {VNAME[w.den]}")), L.Text($"{T("Cause")}: {T(WARCAUSE[w.cause])}. {DateOf(w.start)} – {DateOf(w.end)}, {T($"months: {Math.Max(1, w.end - w.start)}")}.", null, 18), L.Text(Outcome(w), null, 18, L.Bold), WarTable(w));
        var l = BattlesOf(w.att, w.def, w.start, w.end); if (l.Count > 0) add(L.Section(T("Its battles"))); foreach (int b in l) add(FightRow(b));
    }
    Control? FightRow(int k) => Sim.BattleOf(k) is { } b ? Line(VNAME[b.place], $"{DateOf(b.month)}. {T("Winner")}: {VNAME[b.won.name]}", T("fallen|count") + " " + Number(b.won.dead + b.lost.dead), () => Open("battle", k)) : null;
    void PastWars(Adder add)
    {
        var l = Enumerable.Range(0, Sim.WarCount).Reverse().Take(40).Where(k => Sim.WarOf(k) != null).ToList(); if (l.Count == 0) return; add(L.Section(T("Wars that are over")));
        foreach (int k in l) { var w = Sim.WarOf(k)!; add(Line($"{VNAME[w.atn]} – {VNAME[w.den]}", $"{DateOf(w.start)} – {DateOf(w.end)}. {Outcome(w)}", T("fallen|count") + " " + Number(w.lossa + w.lossd), () => Open("war", k))); }
    }

    // ---- the god window
    readonly PanelContainer god = new() { Visible = false }; readonly ScrollContainer godRoll = new() { HorizontalScrollMode = ScrollContainer.ScrollMode.Disabled };
    bool godOne; int godAct = 1, godScope = 1, godForce = 2, godX = 1, godIll = 1, godWho = NONE, godAt = NONE, godCoin = 1000, godMen = 100; string godTroop = "foot", godName = "";
    void MakeGod() { god.AddThemeStyleboxOverride("panel", L.Box(L.Paper, 14, 0, 0, L.Gold)); god.AddChild(godRoll); AddChild(god); }
    void FitGod() { if (L.Phone) { Seat(god, Sheet); godRoll.CustomMinimumSize = Vector2.Zero; return; } float w = 370, h = Math.Min(Size.Y - BarHeight - 84, 700); god.Position = new Vector2(12, BarHeight + 12); godRoll.CustomMinimumSize = new Vector2(w, h); god.Size = new Vector2(w, h); }
    /// <summary>Open the window, on one person if `who` is given.</summary>
    void PlayGod(int who = NONE) { god.Visible = true; if (L.Phone) view = View.Map; if (who != NONE) { godOne = true; godWho = who; godName = ""; } GodPaint(); }
    void CloseGod() { god.Visible = false; map.Marked = -1; Paint(true); }
    /// <summary>The map was pressed while the god window is open: that is where the hand comes down. False when the window does not ask for a place.</summary>
    bool GodPoint(int sett, int prov) { if (!god.Visible || godOne) return false; if (sett != NONE) { godAt = sett; if (godScope > 1) godScope = 1; } else godAt = V(prov).town; GodPaint(); return true; }
    async Task GodDone(Func<string> act) { await Work(act); if (god.Visible) GodPaint(); }
    void GodPaint()
    {
        int at = godRoll.ScrollVertical; foreach (var c in godRoll.GetChildren()) { godRoll.RemoveChild(c); c.QueueFree(); } if (!god.Visible) return; if (godAt < 0 || godAt >= Sim.setts.Count) godAt = Living ? Me().sett : V(0).town;
        if (godWho < 0 || godWho >= Sim.peopleCount) godWho = Living ? G!.id : NONE; var body = L.Column(8); godRoll.AddChild(L.Margin(body, 16, 12, 18, 18)); void add(params Control?[] l) { foreach (var c in l) if (c != null) body.AddChild(c); }
        Control press<T>(IEnumerable<(T Value, string Name)> l, T now, Action<T> pick) => L.Flow(l.Select(x => (Control)(EqualityComparer<T>.Default.Equals(x.Value, now) ? L.Chosen(x.Name) : L.Button(x.Name, () => { pick(x.Value); GodPaint(); }))).ToArray());
        var shut = L.Button("×", CloseGod); shut.SizeFlagsHorizontal = SizeFlags.ShrinkEnd; shut.TooltipText = T("Close"); add(L.Row(8, L.Title(T("The hand of a god"), 28), shut), press([(false, T("The world")), (true, T("One person"))], godOne, v => godOne = v));
        if (godOne) GodPerson(add); else GodWorld(add, press); FitGod(); Callable.From(() => godRoll.ScrollVertical = at).CallDeferred(); if (!godOne) { map.Marked = godAt; map.QueueRedraw(); }
    }
    Control RealmAndProvince()
    {
        int v = S(godAt).prov, r = V(v).realm; return L.Grid(2, L.Labelled(T("Realm"), L.Choice(Sim.realms.Where(x => x.alive).Select(x => (x.id, RealmName(x.id))).OrderBy(x => x.Item2), r, x => { godAt = V(R(x).capital).town; GodPaint(); })),
            L.Labelled(T("Province"), L.Choice(Sim.provs.Where(q => q.realm == r).Select(q => (q.id, VNAME[q.id])).OrderBy(x => x.Item2), v, q => { godAt = V(q).town; GodPaint(); })));
    }
    delegate Control Presses<T>(IEnumerable<(T Value, string Name)> l, T now, Action<T> pick);
    void GodWorld(Adder add, Presses<int> press)
    {
        add(L.Labelled(T("What happens"), L.Choice(ACTS.Select(a => (a.Key, T(a.Value.Name))), godAct, k => { godAct = k; GodPaint(); })), L.Text(T(ACTS[godAct].Why))); int here = V(S(godAt).prov).realm;
        static IEnumerable<(int, string)> named(IEnumerable<string> l, int from) => l.Select((t, k) => (k + from, Cap(T(t)))); var (ask, what) = godAct switch
        {
            1 => (T("Which sickness"), named(ILL.Skip(1).Take(7), 1)), 5 => (T("Which monster"), named(BEAST.Skip(1), 1)), 10 => (T("Against whom"), Sim.realms.Where(r => r.alive && r.id != here).Select(r => (r.id, RealmName(r.id))).OrderBy(r => r.Item2)), 12 => (T("Which faith"), named(FAITH.Take(12).Select(f => f[0]), 0)), 15 => (T("Whom they serve"), named(COVEN.Select(c => c.Name), 0)), _ => ("", []),
        };
        var l = what.ToList(); if (l.Count > 0) { if (l.All(x => x.Item1 != godX)) godX = l[0].Item1; add(L.Labelled(ask, L.Choice(l, godX, x => godX = x))); }
        bool one = godAct is 9 or 10 or 15, all = godAct == 11 || !one && godScope == 3; if (godAct != 11)
        {
            add(L.Section(T("Where"))); if (!one) add(press([(0, T("One place")), (1, T("A province")), (2, T("A realm")), (3, T("The whole world"))], godScope, v => godScope = v));
            if (!all) add(L.Faint(T("Press the map, or choose here.")), RealmAndProvince(), L.Labelled(T("Place"), L.Choice(Sim.PlacesOf(S(godAt).prov).OrderByDescending(s => S(s).pop).Select(s => (s, SNAME[s])), godAt, s => { godAt = s; GodPaint(); })));
        }
        if (godAct is not (9 or 10 or 16)) add(L.Section(T("How hard")), press([(1, T("Gently")), (2, T("Firmly")), (3, T("Without mercy"))], godForce, v => godForce = v));
        add(L.Gap(4), L.Strong(T(ACTS[godAct].Name), () => _ = GodDone(() => Heaven(godAct, one ? 0 : godAct == 11 ? 3 : godScope, godAt, godForce, godX))));
    }
    void GodPerson(Adder add)
    {
        static LineEdit number(int v, Action<int> set, int most) { var e = new LineEdit { Text = v.ToString(), CustomMinimumSize = new Vector2(100, 40), SizeFlagsHorizontal = SizeFlags.ExpandFill }; e.TextChanged += t => set(int.TryParse(t, out int n) ? Math.Clamp(n, 0, most) : 0); return e; }
        int i = godWho; bool me = G != null && i == G.id, alive = i != NONE && Alive(i); Button act(string id, string t) => L.Button(t, () => _ = GodDone(() => Touch(id, i, id == "coin" ? godCoin : godMen, godTroop, godIll, S(godAt).prov)));
        if (i != NONE) add(Row(i), L.Text(T("Money") + ": " + Coin(P(i).wealth) + ". " + T("Soldiers") + ": " + Number(me ? HostMen() : Sim.Followers(i)?.men ?? 0) + ".", null, 17, L.Bold));
        var name = new LineEdit { Text = godName, PlaceholderText = T("Find anybody by name"), CustomMinimumSize = new Vector2(100, 40), SizeFlagsHorizontal = SizeFlags.ExpandFill }; void find() { godName = name.Text.Trim(); GodPaint(); } name.TextSubmitted += _ => find(); var go = L.Button(T("Search"), find); go.SizeFlagsHorizontal = SizeFlags.ShrinkEnd; add(L.Row(6, name, go));
        if (godName != "") { var l = Search(new Query { name = godName, sort = Order.Highest, max = 8 }).Ids; if (l.Count == 0) add(L.Text(T("Nobody of that name."))); foreach (int f in l) add(Line(Titled(f), $"{AgeOf(P(f))}, {T(OCC[P(f).occ])}, {SNAME[P(f).sett]}", "", () => { godWho = f; godName = ""; GodPaint(); })); }
        if (Living && !me) add(L.Link(T("Back to me"), () => { godWho = G!.id; godName = ""; GodPaint(); })); if (i == NONE) return; if (!alive) { add(L.Strong(T("Raise them from the dead"), () => _ = GodDone(() => Touch("wake", i)))); return; }
        var give = act("coin", T("Give crowns")); give.SizeFlagsHorizontal = SizeFlags.ShrinkEnd; add(L.Section(T("Give money")), L.Row(6, number(godCoin, v => godCoin = v, 1000000), give));
        add(L.Section(T("Give soldiers")), L.Row(6, L.Choice(TROOPS.Select(t => (t.Id, T(t.Name))), godTroop, v => godTroop = v), number(godMen, v => godMen = v, 100000)), act("troops", T("Give soldiers")));
        add(L.Section(T("Bless")), L.Flow(act("heal", T("Heal")), act("bless", T("Better in every way")), act("young", T("Give back their youth")), act("gift", T("Give them magic")), act("free", T("Set free")), Living && !me ? act("love", T("Make them love you")) : null));
        add(L.Section(T("Raise")), RealmAndProvince(), L.Flow(act("crown", T("Crown them there")), act("county", T("Give them the province"))));
        var ill = act("ill", T("Make them ill")); ill.SizeFlagsHorizontal = SizeFlags.ShrinkEnd; var kill = L.Tint(L.Button(T("Strike them dead"), async () => { if (me && !await Ask(T("Strike yourself dead?"), "", [(true, T("Yes"), T("You can go on as your heir."), "", true)], false)) return; await GodDone(() => Touch("kill", i)); }), L.Red, L.RedHover, L.Paper);
        add(L.Section(T("Curse")), L.Row(6, L.Choice(ILL.Skip(1).Take(7).Select((t, k) => (k + 1, Cap(T(t)))), godIll, v => godIll = v), ill), L.Flow(act("poor", T("Take all their money")), kill));
    }

    /// <summary>For testing: a county and its works, hired soldiers, a cult, the god window, and the end of a war.</summary>
    async Task TourLands(Func<string, Task> shot, Func<Task> rest)
    {
        void calm() { while (G?.pending != null) Answer(G.pending.opts.Count - 1); }
        int c = Search(new Query { title = 2, ageMin = 20, ageMax = 40, sort = Order.Highest, max = 20 }).Ids.First(i => P(i).title == 2); await LiveNow(c, null); await rest(); calm(); Me().wealth = 1e6; Me().health = 95; G!.acts = 2; Turn("life"); await shot("a1-count");
        Open("works", -1); map.FlyTo(Me().sett, 9); await shot("a2-works"); int v = Me().tid; if (SpotsIn(v, false) is { Count: > 0 } l) StartWork("village", v, l[0].Cell, "Nowa Wola"); Paint(); await shot("a2-begun"); kindOfWork = "castle"; Paint(); await shot("a2-castle"); kindOfWork = "village"; stack.Clear();
        foreach (var t in new[] { "foot", "bow", "heavy", "siege" }) Hire(t, 15); Open("troops", 0); await shot("a3-troops"); Sim.ActOfGod(15, 0, Me().sett, 2, 0); G.knows = Sim.covens[^1].s + " " + Sim.covens[^1].god; DoAction("cultjoin"); Turn("life"); await shot("a4-cult");
        PlayGod(); await shot("b1-god"); godAct = 5; godScope = 2; GodPaint(); await shot("b1-monster"); PlayGod(G.id); await shot("b2-me"); await GodDone(() => Touch("troops", G!.id, 250, "heavy")); await shot("b2-given"); godRoll.ScrollVertical = 900; await shot("b2-below"); CloseGod();
        for (int k = 0; k < 7 && Living; k++) { calm(); Me().health = 95; await Work(() => { Step(); return null; }); } calm(); map.FlyTo(Sim.setts.Count - 1, 26); Turn("life"); await shot("a5-founded"); map.FlyTo(Sim.setts.Count - 1, 12); await shot("a5-near");
        int king = Search(new Query { title = 3, ageMin = 20, ageMax = 40, max = 20 }).Ids.FirstOrDefault(i => P(i).title == 3, NONE);
        if (king != NONE) { await LiveNow(king, null); await rest(); calm(); Me().wealth = 1e6; Me().health = 95; G!.acts = 2; Open("capital", 0); await shot("d1-capital"); stack.Clear(); if (NewCapitals() is { Count: > 0 } to) await Work(() => MoveCapital(to[0])); Turn("life"); map.FlyTo(Me().sett, 9); await shot("d2-moved"); RenameRealm("Wielka Gwiazda"); PaintRealm(REALMINKS[0]); Open("crest", 0); map.Show(Snapshot.Take()); map.FlyTo(Me().sett, 4); await shot("d3-crest"); stack.Clear(); }
        Leave(); for (int k = 0; k < 700 && (Sim.WarCount < 3 || Sim.BattleCount == 0); k++) WatchMonth(); if (Sim.BattleCount > 0) { stack.Clear(); Open("battle", Sim.BattleCount - 1); await shot("c1-battle"); } int most = Enumerable.Range(0, Sim.WarCount).MaxBy(k => Sim.WarOf(k)?.battles ?? 0); stack.Clear(); Open("war", most); await shot("c2-war"); tab = "world"; sub = "wars"; stack.Clear(); Paint(); await shot("c3-wars"); sub = "chronicle";
        await LiveNow(Search(new Query { title = 1, ageMin = 20, max = 3 }).Ids[0], null); await rest(); if (Living) { G!.pending = new SceneData { title = T("The war is over"), text = "…", past = most, opts = [new Opt { t = T("So be it"), f = _ => "" }] }; Turn("life"); await shot("c4-over"); }
    }
}
