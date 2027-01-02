namespace Lives.Ui;

using Godot;
using Lives.Engine;
using Lives.Play;
using static Lives.Engine.Defs;
using static Lives.Play.Game;
using static Lives.Play.Words;
using L = Lives.Ui.Look;

/// <summary>What stands on each page. Pages are made anew whenever something changed.</summary>
public partial class Main
{
    static readonly (string Id, string Name)[] TABS = [("life", "Life"), ("deeds", "Deeds"), ("folk", "People|tab"), ("tree", "Family"), ("market", "Trade"), ("realm", "Realm"), ("world", "World"), ("find", "Search")];
    string sub = "chronicle"; bool lesser, moreAsked; Query query = new() { sort = Order.Highest, max = 80 }; int mostOf = -1; (int Total, List<int> Ids) found = (0, new());

    void Open(string kind, int id) { stack.Add((kind, id)); if (stack.Count > 40) stack.RemoveAt(0); Paint(); }
    void Back() { stack.RemoveAt(stack.Count - 1); if (L.Phone && stack.Count == 0 && view == View.Both) view = View.Map; Paint(); }
    void Turn(string t) { view = View.Page; tab = t; stack.Clear(); map.Marked = -1; Paint(); }

    void Paint(bool keep = false)
    {
        int at = keep ? scroll.ScrollVertical : 0; Portrait.Plain = hand != null && !pictures; drawn = (Sim.month, G?.pending != null, G?.dead != null, Polish, G?.id ?? NONE); Head();
        var shown = TABS.Where(t => G != null || t.Id is "world" or "find").ToList(); if (shown.All(t => t.Id != tab)) tab = shown[0].Id;
        foreach (var c in tabs.GetChildren()) { tabs.RemoveChild(c); c.QueueFree(); }
        if (L.Phone) { PhoneView(); tabs.AddChild(MapTab()); }
        foreach (var (id, name) in shown)
        {
            var b = L.Button(name, () => Turn(id)); b.CustomMinimumSize = new Vector2(0, 38); bool here = stack.Count == 0 && tab == id && view == View.Page;
            L.Tint(b, here ? L.Deep : L.Paper, here ? L.DeepHover : L.Soft, here ? L.Paper : L.Ink); foreach (var s in new[] { "normal", "hover", "pressed" }) { var box = (StyleBoxFlat)b.GetThemeStylebox(s).Duplicate(); box.ContentMarginLeft = box.ContentMarginRight = 9; b.AddThemeStyleboxOverride(s, box); }
            tabs.AddChild(b); if (L.Phone && here) ShowTab(b);
        }
        foreach (var c in page.GetChildren()) { page.RemoveChild(c); c.QueueFree(); }
        var body = L.Column(8); page.AddChild(body); void add(params Control?[] l) { foreach (var c in l) if (c != null) body.AddChild(c); }
        if (LessonNow > 0) { if (stack.Count == 0) { if (tab is "market" or "tree") Note(tab); } else if (stack[^1].Kind is "sett" or "prov") Note("sett"); else if (stack[^1].Kind == "person") Note(stack[^1].Id == G!.id ? "me" : "person"); add(LessonCard()); }
        try
        {
            if (stack.Count > 0)
            {
                var (kind, id) = stack[^1]; var back = L.Button(T("Back"), Back); back.SizeFlagsHorizontal = SizeFlags.ShrinkBegin; add(L.Phone ? PhoneBack(back, kind, id) : back);
                if (kind == "model") ModelPage(add); else if (kind == "music") MusicCredits(add); else if (kind == "person") PersonPage(id, add); else if (kind == "sett") SettlementPage(id, add); else if (kind == "prov") ProvincePage(id, add); else if (kind == "faith") FaithPage(id, add); else if (kind == "make") MakePage(add); else if (kind == "office") OfficePage(id, add); else if (kind == "mirror") MirrorPage(add); else if (kind == "journal") JournalPage(id, add); else if (kind == "capital") CapitalPage(add); else if (kind == "crest") CrestPage(add); else if (kind == "works") WorksPage(id, add); else if (kind == "troops") TroopsPage(add); else if (kind == "battle") BattlePage(id, add); else if (kind == "war") WarPage(id, add); else RealmPage(id, add);
            }
            else if (G?.dead != null && tab is "life" or "deeds" && G?.dead != null) EndingPage(add);
            else switch (tab)
            {
                case "life": LifePage(add); break; case "deeds": DeedsPage(add); break; case "folk": FolkPage(add); break; case "tree": TreePage(add); break;
                case "market": MarketPage(add); break; case "realm": RealmPage(RealmOf(Me()), add); break; case "world": WorldPage(add); break; default: FindPage(add); break;
            }
        }
        catch (Exception x) { GD.PushError(x.ToString()); add(L.Text(T("This page could not be written: ") + x.Message, L.Red)); }
        Portrait.Plain = false; if (hand != null && !pictures) return;
        if (L.Phone) Overflow(body); Fit(); map.Marked = stack.Count > 0 && stack[^1].Kind == "sett" ? stack[^1].Id : god.Visible && !godOne ? godAt : -1; map.Spots = SpotsShown(); map.QueueRedraw();
        scroll.ScrollVertical = at; if (at > 0) Callable.From(() => scroll.ScrollVertical = at).CallDeferred();
    }
    delegate void Adder(params Control?[] c);

    // ---- pieces shared by several pages
    static string Cap(string s) => Words.Cap(s); static string DiedOf(int cause) => Words.DiedOf(cause); static string[][] FAITH => Game.FAITH;
    static string Odd(double? o) => o == null ? "" : L.Percent(o.Value);
    static string Tenth(double v) { var t = v.ToString("0.0", System.Globalization.CultureInfo.InvariantCulture); return Polish ? t.Replace('.', ',') : t; }
    static string Number(double v) => Commas(v);
    Control? Row(int i, string tie = "", Control? end = null)
    {
        if (i < 0 || i >= Sim.peopleCount) return null;
        var p = P(i); bool alive = p.Has(ALIVE); using var _ = Speech.About(i);
        var words = L.Column(-2, L.Text(Titled(i), null, 18, L.Bold), L.Text((tie != "" ? T(tie) + ", " : "") + (alive ? T($"{AgeOf(p)}, {OCC[p.occ]} of {SNAME[p.sett]}") : T($"dead, {YearOf(p.birth)} to {YearOf(p.death)}")), L.Mute, 16)); words.Alignment = BoxContainer.AlignmentMode.Center;
        return new Card(L.Row(11, Portrait.Of(i, 46), words, end), () => Open("person", i));
    }
    static Label End(string t, Color? c = null) { var l = L.Text(t, c, 17, L.Bold, false); l.SizeFlagsHorizontal = SizeFlags.ShrinkEnd; return l; }
    /// <summary>Facts in two columns: a name and what it is, which may be a link.</summary>
    static Control Facts(params (string Name, object? What)[] f)
    {
        var g = L.Grid(2); g.AddThemeConstantOverride("v_separation", 4);
        foreach (var (n, w) in f) { if (w == null) continue; var a = L.Faint(n, 17); a.SizeFlagsStretchRatio = 0.55f; var b = w as Control ?? L.Text(w.ToString()!); foreach (var c in new[] { a, b }) { bool link = c is Button; g.AddChild(c); if (!link) c.SizeFlagsHorizontal = SizeFlags.ExpandFill; } }
        return g;
    }
    Button Place(int s) => L.Link(SNAME[s], () => Open("sett", s)); Button Land(int v) => L.Link(VNAME[v], () => Open("prov", v)); Button Crown(int r) => L.Link(RealmName(r), () => Open("realm", r));
    Control Journal(IEnumerable<Line> lines, bool latestFirst = true)
    {
        var box = L.Column(3); var months = lines.GroupBy(l => l.m); if (latestFirst) months = months.OrderByDescending(g => g.Key);
        foreach (var g in months)
        {
            box.AddChild(L.Margin(L.Text(DateOf(g.Key), L.Mute, 15, L.Bold), 0, 7, 0, 0));
            foreach (var l in g) box.AddChild(L.Text(l.t, l.tone switch { "bad" => L.Red, "good" => L.Good, "act" => L.Deep, _ => null }, 17, l.tone == "big" ? L.Bold : null));
            foreach (var l in g) { int b = l.b, w = l.w; if (b != NONE) box.AddChild(L.Link(T("How it went") + (Sim.BattleOf(b) is { } x ? ": " + VNAME[x.place] : ""), () => Open("battle", b))); else if (w != NONE) box.AddChild(L.Link(T("The whole war"), () => Open("war", w))); }
        }
        return box;
    }
    static Control Paragraphs(IEnumerable<string> l) => L.Column(8, l.Select(t => (Control)L.Text(t, null, 18)).ToArray());
    /// <summary>The largest few of a list of counts, as bars.</summary>
    static Control Shares(IEnumerable<(string Name, double N)> l, double total, int most = 12, int width = 160) { var top = l.Where(x => x.N > 0).OrderByDescending(x => x.N).Take(most).ToList(); return L.Column(1, top.Select(x => L.Bar(Cap(x.Name), x.N, null, Tenth(x.N / Math.Max(1, total) * 100) + "%", top[0].N, width)).ToArray()); }

    // ---- the tutorial
    /// <summary>The lesson being told, above whatever page is open, until it is finished or put away.</summary>
    Control LessonCard()
    {
        int n = LessonNow; var l = LESSONS[n - 1]; bool last = n == LESSONS.Length, tried = l.Done?.Invoke() ?? true; void to(int k) { Teach(k); if (k > 0 && k <= LESSONS.Length) Turn(LESSONS[k - 1].Tab); else Paint(); }
        var head = L.Row(8, L.Text(l.Title, null, 23, L.Bold), End(T($"Lesson {n} of {LESSONS.Length}"), L.Mute)); var go = L.Flow();
        if (stack.Count > 0 || tab != l.Tab) go.AddChild(L.Button(T("Take me to the page"), () => Turn(l.Tab)));
        if (n > 1) go.AddChild(L.Button(T("Previous"), () => to(n - 1)));
        go.AddChild(last ? L.Strong(T("Go on with this life"), () => to(0)) : tried ? L.Strong(T("Next lesson"), () => to(n + 1)) : L.Button(T("Skip"), () => to(n + 1)));
        if (!last) go.AddChild(L.Button(T("End the tutorial"), () => to(0)));
        return L.Margin(L.Panel(L.Soft, L.Column(8, head, L.Text(l.Text(), null, 18), l.Try == "" ? null : L.Text((tried ? T("Done.") + " " : "") + T(l.Try), tried ? L.Good : L.Deep, 18, L.Bold), go), 14, 16), 0, 0, 0, 10);
    }

    // ---- the player's life
    void LifePage(Adder add)
    {
        var p = Me(); double body = BodyAge(p);
        if (G.pending is { } e)
        {
            var box = L.Column(8, L.Title(e.title, 30, L.Paper), e.mine is { } ours && e.foe is { } theirs ? new BattlePicture { Ours = ours, Theirs = theirs, Ground = e.land } : null, L.Margin(L.Text(e.text, L.Paper, 19), 0, 0, 0, 6), e.past != NONE && Sim.WarOf(e.past) is { } over ? L.Margin(WarTable(over, L.Paper), 0, 0, 0, 8) : null);
            for (int k = 0; k < e.opts.Count; k++) { int n = k; var o = e.opts[k]; box.AddChild(Line(o.t, o.d, Odd(o.o), async () => { var said = o.ask != "" ? await AskWords(o.ask) : ""; await Work(() => { Answer(n, said); return null; }, false); if (Living && G!.sum != NONE && G.pending == null) Open("battle", G.sum); })); }
            add(L.Panel(L.Deep, box, 14, 18), L.Gap(4));
        }
        OthersCard(add);
        add(L.Grid(L.Two, L.Bar(T("Health"), p.health, p.health < 35 ? L.Red : L.Good), L.Bar(T("Spirits"), p.mood), L.Bar(T("Strain"), G.strain, G.strain > 65 ? L.Red : null), L.Bar(T("Renown"), (p.rep + 100) / 2)));
        var tags = L.Flow(); void tag(bool on, Func<string> t, bool warn = false) { if (on) tags.AddChild(L.Tag(t(), warn)); }
        tag(p.ill != 0, () => T($"Sick with {ILL[p.ill]}"), true); tag(G.preg != null, () => T($"With child, month {G.preg!.m}")); tag(p.army > 0, () => T($"With the army of {RealmShort(p.army - 1)}"), true); tag(G.jail > 0, () => T($"In gaol, {G.jail} months left"), true);
        tag(G.favour >= 1, () => T($"Favour at court {Math.Round(G.favour)}")); tag(G.secrets > 0, () => G.secrets == 1 ? T("One secret") : T($"{G.secrets} secrets")); tag(G.spells > 0, () => T($"Magic {Math.Round(G.spells)}")); tag(RankName() != "", () => Cap(RankName()));
        tag(G.council != null, () => T($"{(G.council!.rank > 1 ? T("Mayor") : T("Councillor"))} of {SNAME[G.council.s]}")); tag(G.council != null, () => T($"Town chest {Coin(G.council!.chest)}")); tag(G.council != null, () => T($"Approval {Math.Round(G.council!.liked)}"));
        tag(Alive(G.pupil), () => T($"Teaching {NameOf(G.pupil)}")); tag(G.ambition != null, () => T("Ambition: ") + AMBITIONS[G.ambition!].Text); if (tags.GetChildCount() > 0) add(tags);
        add(L.Flow(Fit(L.Faint(T("Home:"), 17)), Place(p.sett), Fit(L.Faint(Polish ? "·" : "in", 17)), Land(S(p.sett).prov), Fit(L.Faint(T("under the"), 17)), Crown(RealmOf(p))));
        var mirror = L.Button(T("Hair, clothes and headwear"), () => Open("mirror", 0)); mirror.SizeFlagsHorizontal = SizeFlags.ShrinkBegin; add(mirror);
        add(BondageCard(), AgeOf(p) >= 5 ? CareerCard() : null, CourtCard(), EstateCard(), CultCard());
        if (AgeOf(p) >= 5) add(L.Grid(L.Two,
            L.Labelled(T("Your days are spent on"), With(L.Choice(ROUTINES.Select(r => (r.Id, r.Name)), G.routine, v => { G.routine = v; Paint(true); }), ROUTINES.First(r => r.Id == G.routine).Why)),
            L.Labelled(T("You live"), L.Choice(LIVING.Select((l, k) => (k, l.Name)), G.living, v => { G.living = v; Paint(true); }))));
        if (G.ambition == null && body >= 12) add(L.Labelled(T("Choose an ambition"), L.Choice(AMBITIONS.Select(a => (a.Key, a.Value.Text)).Prepend(("", T("None yet"))), "", v => { G.ambition = v == "" ? null : v; Paint(true); })));
        var i = G.last ?? IncomeOf(); double cost = G.last != null ? i.cost : CostOf(), net = G.last != null ? i.net : i.work + i.land + i.rent + i.biz - cost;
        var from = new[] { (i.work, T("from work")), (i.rent, T("in dues")), (i.land, T("from land")), (i.biz, T("from business")) }.Where((x, k) => k == 0 || x.Item1 >= 0.5).Select(x => T($"{Coin(x.Item1)} {T(x.Item2)}"));
        add(L.Faint(T($"Each month: {string.Join(", ", from)}, less {(i.tax >= 0.5 ? T($"{Coin(i.tax)} tax and ") : "")}{Coin(cost)} to live.")), L.Text($"{(net < 0 ? T("You lose") : T("You keep"))} {Coin(Math.Abs(net))}.", net < 0 ? L.Red : L.Good, 17, L.Bold));
        add(L.Section(T("Your journal")), Journal(G.log.TakeLast(170)), WholeJournal(G.id));
    }
    /// <summary>The way to all that was written down in a life, for those the player lives or has lived.</summary>
    Control? WholeJournal(int i) { if (ChronicleOf(i) == null) return null; var b = L.Button(T("The whole journal"), () => Open("journal", i)); b.SizeFlagsHorizontal = SizeFlags.ShrinkBegin; return b; }
    void FollowedPage(Adder add)
    {
        if (followed.Count == 0) { add(L.Text(T("Open any person and choose Follow. You will read here when they marry, move, rise, fall or die."))); return; }
        foreach (var f in followed) add(Row(f.id)); if (news.Count > 0) add(L.Section(T("Their news")), Journal(news.TakeLast(120)));
    }
    /// <summary>Everybody the player has been in this world, with the way to their pages and journals.</summary>
    void LivesPage(Adder add)
    {
        var all = LivesPlayed(); if (all.Count == 0) { add(L.Text(T("You have not lived anybody's life in this world yet."))); return; }
        add(L.Faint(T($"Lives: {all.Count}"), 17));
        foreach (var c in all)
        {
            var when = G?.id == c.id && G.dead == null ? T($"You live this life, since {DateOf(c.log[0].m)}") : c.log.Count == 0 ? "" : $"{(c.ai ? T("An AI lived this life") : T("You lived this life"))}: {DateOf(c.log[0].m)} – {DateOf(c.log[^1].m)}";
            add(L.Column(4, Row(c.id) ?? L.Text(c.name, null, 18, L.Bold), when != "" ? L.Text(when, null, 17) : null, c.book != null ? Record(c.book) : null, WholeJournal(c.id), L.Gap(8)));
        }
    }
    int reading = NONE, leaf; const int LeafLines = 200;
    /// <summary>A whole life from its beginning, some years at a time.</summary>
    void JournalPage(int i, Adder add)
    {
        if (ChronicleOf(i) is not { } c || c.log.Count == 0) { add(L.Text(T("Nothing worth writing down has happened yet."))); return; }
        if (reading != i) (reading, leaf) = (i, 0); var leaves = c.log.Chunk(LeafLines).ToList(); leaf = Math.Clamp(leaf, 0, leaves.Count - 1); var now = leaves[leaf]; void to(int k) { leaf = k; Paint(); }
        Control? turn() => leaves.Count < 2 ? null : L.Flow(L.Button(T("The beginning"), () => to(0), leaf > 0), L.Button(T("Earlier"), () => to(leaf - 1), leaf > 0), L.Button(T("Later"), () => to(leaf + 1), leaf < leaves.Count - 1), L.Button(T("The end"), () => to(leaves.Count - 1), leaf < leaves.Count - 1));
        add(L.Title(T("The whole journal"), 31), Row(i) ?? L.Text(c.name, null, 18, L.Bold), L.Faint(leaves.Count < 2 ? DatesOf(now) : T($"{DatesOf(now)}. Part {leaf + 1} of {leaves.Count}."), 17), turn(), Journal(now, false), turn());
        if (c.deeds.Count > 0) add(L.Section(T("For the family book")), L.Column(1, c.deeds.Select(x => (Control)L.Text(x)).ToArray()));
    }
    static string DatesOf(Line[] l) => T($"From {DateOf(l[0].m)} to {DateOf(l[^1].m)}");
    static Label Fit(Label l) { l.AutowrapMode = TextServer.AutowrapMode.Off; l.SizeFlagsHorizontal = SizeFlags.ShrinkBegin; l.CustomMinimumSize = Vector2.Zero; return l; }
    static T With<T>(T c, string tip) where T : Control { c.TooltipText = Speech.T(tip); return c; }

    static Control Record(Forebear d) => L.Column(1, L.Text($"{d.name}, {T(d.title != "" ? d.title : d.occ)}", null, 18, L.Bold), L.Text(T($"{YearOf(d.birth)} to {YearOf(d.death)}. {Cap(d.how)} in {d.place}, leaving {(d.wealth < 1 ? "nothing" : Coin(d.wealth))}, with {d.kids} {(d.kids == 1 ? "child" : "children")} born."), L.Mute), L.Column(1, d.deeds.Select(x => (Control)L.Text(x)).ToArray()));
    void EndingPage(Adder add)
    {
        var d = G.dead!; var heirs = G.heirs.Where(i => Alive(i) && Sim.HandOf(i) == null).ToList(); var life = G;
        add(L.Panel(L.Deep, L.Column(6, L.Title(T($"{Titled(G.id)} is dead"), 32, L.Paper), L.Text(T($"{Cap(DiedOf(d.cause))}, at {d.age}."), L.Paper, 19)), 14, 18), Record(G.dynasty[^1]), L.Section(heirs.Count > 0 ? T("Go on as") : T("Your line ends here")));
        foreach (int h in heirs)
        {
            using var _ = Speech.About(h); var p = P(h); var words = L.Column(-2, L.Text(Titled(h), null, 18, L.Bold), L.Text(T($"{AgeOf(p)}, {OCC[p.occ]} of {SNAME[p.sett]}, {(p.wealth + p.land < 1 ? "penniless" : T($"worth {Coin(p.wealth + p.land)}"))}. {Cap(Describe(h))}."), L.Mute, 16));
            add(new Card(L.Row(12, Portrait.Of(h, 60), words, End(T("Live"), L.Lapis)), () => Live(h, life)));
        }
        if (heirs.Count == 0) add(L.Text(T("No child, brother, sister, niece or nephew is left alive.")));
        add(L.Gap(4), L.Flow(L.Button(T("Choose anyone in the world"), () => { Leave(); ChooseLife(); }), L.Button(T("A random life"), () => { int i = Search(new Query { max = 1 }).Ids.FirstOrDefault(NONE); if (i != NONE) { Leave(); Turn("find"); Open("person", i); } })), L.Section(T("The story of this life")));
        add(Journal(StoryOf(G.id).Select(m => new Line { m = m.Month, t = m.Text }), false), L.Section(T("The journal")), Journal(G.log.TakeLast(170)), WholeJournal(G.id));
    }

    void DeedsPage(Adder add)
    {
        var p = Me(); var can = deeds.Values.Where(a => a.When(p)).ToList(); bool free = G.pending == null;
        add(L.Title(T("What will you do?")), L.Faint(!free ? T("Something needs your answer first, under Life.") : G.acts > 1 ? T($"You have time for {G.acts} things this month.") : G.acts == 1 ? T("You have time for one more thing this month.") : T("You have no time left this month.")));
        string[] first = p.cls == THRALL ? [T("Bondage")] : p.title > 0 ? [T("Lordship"), T("Standing"), T("Arms")] : p.army > 0 ? [T("Arms")] : [];
        foreach (var g in can.GroupBy(a => a.Group).OrderBy(g => Array.IndexOf(first, g.Key) is var k && k >= 0 ? k : 9))
        {
            add(L.Section(g.Key));
            foreach (var a in g) add(Line(a.Label(), a.Desc, string.Join("\n", new[] { Odd(a.Odds?.Invoke(p)), a.Cost != null ? Coin(a.Cost(p)) : "" }.Where(t => t != "")), () => Act(a), free && (a.Free || G.acts > 0)));
        }
        var own = G.items.Where(x => x.Value > 0).Select(x => Cap(ITEMS[x.Key].n[(int)x.Value])).Concat(G.assets.Select(a => T($"{Cap(ASSETS[a.k].n)} in {SNAME[a.s]}"))).Concat(G.loans.Select(l => l.owe ? T($"You owe {Coin(l.sum)} by {DateOf(l.due)}") : T($"{NameOf(l.to)} owes you {Coin(l.sum)} by {DateOf(l.due)}"))).ToList();
        if (own.Count > 0) add(L.Section(T("What you own and owe")), L.Column(2, own.Select(t => (Control)L.Text(t)).ToArray()));
        if (p.title is 1 or 2) add(L.Gap(6), L.Labelled(T("Dues you take from your people"), L.Choice([(0, T("Light")), (1, T("Customary")), (2, T("Harsh"))], G.tax, v => G.tax = v)));
    }
    /// <summary>Do a deed, asking first for whatever it needs: a trade, a sum, a thing to buy.</summary>
    async void Act(DeedDef a)
    {
        Arg with = default; string why = "";
        switch (a.Need)
        {
            case "match":
                Dialog(L.Column(7, [L.Title(T("Who might marry you")), L.Faint(T("Unmarried people of a fitting age, nearby or of your rank. The number is the chance they would say yes today. Get to know them first and it grows.")), .. Matches(G.id).Where(Alive).Take(24).Select(i => Suitor(i)).DefaultIfEmpty(L.Text(T("There is nobody suitable at the moment."))), L.Button(T("Close"), Shut)]), Shut, 560); return;
            case "trade": Note("trade"); int o = await Ask(T("Take up a trade"), "", Trades().Select(t => (t.o, Cap(t.n), T($"about {Coin(t.pay)} a month{(t.note != "" ? ", " + t.note : "")}"), Odd(t.odds), true)), NONE); if (o == NONE) return; with = new(o); break;
            case "asset": why = await Ask(T("Buy a business"), "", ASSETS.Where(x => (!x.Value.port || (S(Me().sett).bld & B_PORT) != 0) && S(Me().sett).kind >= x.Value.town).Select(x => (x.Key, Cap(x.Value.n), T($"earns about {L.Percent(x.Value.yield)} a year{(x.Value.risk > 0 ? T(", but can be lost") : "")}"), Coin(x.Value.cost * Scale()), Money() >= x.Value.cost * Scale())), ""); break;
            case "item": why = await Ask(T("Buy something for yourself"), "", NextItems().Select(x => (x.k, Cap(x.n), x.why, Coin(x.c), Money() >= x.c)), ""); break;
            case "policy": why = await Ask(T("Spend from the town chest"), T($"There are {Coin(G.council!.chest)} in it."), Policies().Select(x => (x.Id, x.What.Name, x.What.Why, Coin(x.Cost), x.Can)), ""); break;
            case "edict": why = await Ask(T("Proclaim an edict"), "", EDICTS.Select(x => (x.Key, x.Value.Name, "", x.Value.Cost(Me()) is > 0 and var c ? Coin(c) : "free", true)), ""); break;
            case "build":
                var z = S(Me().title == 3 ? V(R(Me().tid).capital).town : Me().title == 2 ? V(Me().tid).town : Me().tid);
                int bit = await Ask(T($"Build in {SNAME[z.id]}"), "", BUILDINGS.Where(b => b.Bit != 0 ? (z.bld & b.Bit) == 0 : z.walls < 5).Select(b => (b.Bit, b.Name, "", Coin(BuildingCost(b.Bit)), Money() >= BuildingCost(b.Bit))), NONE); if (bit == NONE) return; with = new(bit); break;
            case "coven": int cult = await Ask(T("Whom will you serve?"), "", COVEN.Select((c, k) => (k, Cap(T(c.Name)), T(c.What) + " " + T(c.Gift), "", true)), NONE); if (cult == NONE) return; with = new(cult); break;
            case "sum":
                double all = a.Id == "sellland" ? Me().land : Money(), part = await Ask(a.Label(), T($"You have {Coin(all)} {(a.Id == "sellland" ? T("in land") : T("in coin"))}. How much of it?"), new[] { (1.0, T("All of it")), (0.5, T("Half")), (0.25, T("A quarter")), (0.1, T("A tenth")) }.Select(x => (x.Item1, x.Item2, "", Coin(all * x.Item1), true)), 0.0); if (part == 0) return; with = new(all * part); break;
        }
        if (a.Need is "asset" or "item" or "policy" or "edict") { if (why == "") return; with = new(0, why); }
        await Work(() => DoAction(a.Id, with));
    }
    Control Suitor(int i)
    {
        using var _ = Speech.About(i); var p = P(i); var words = L.Column(-2, L.Text(Titled(i), null, 18, L.Bold), L.Text(T($"{AgeOf(p)}, {OCC[p.occ]} of {SNAME[p.sett]}. {Cap(Describe(i))}."), L.Mute, 16));
        return new Card(L.Row(11, Portrait.Of(i, 48), words, End(Odd(ProposeOdds(i)), L.Lapis)), () => { Shut(); Open("person", i); });
    }
    void FolkPage(Adder add)
    {
        add(L.Title(T("People in your life")), L.Faint(T("Choose someone to see who they are and what you can do. The number is what they feel for you.")));
        var l = G.rel.Where(r => Alive(r.Key) && r.Key != G.id).OrderByDescending(r => Math.Abs(r.Value.v)).Take(80).ToList();
        foreach (var (i, r) in l) add(Row(i, KinWord(i), End(Math.Round(r.v).ToString(), r.v < -10 ? L.Red : r.v > 15 ? L.Good : L.Mute))); if (l.Count == 0) add(L.Text(T("You know nobody yet.")));
        var own = G.thralls.Where(Alive).ToList(); if (own.Count > 0) { add(L.Section(T("Your thralls")), L.Faint(T("They work for you, and you feed them. Open one to set them free or sell them."))); foreach (int i in own) add(Row(i)); }
    }
    void TreePage(Adder add)
    {
        int top = G.id; for (int k = 0; k < 2; k++) { int f = P(top).father != NONE ? P(top).father : P(top).mother; if (f == NONE) break; top = f; }
        add(L.Title(T("Your family")));
        void branch(int i, int deep)
        {
            add(L.Margin(Row(i, i == G.id ? "you" : "")!, deep * 24, 0, 0, 0));
            foreach (var (with, kids) in Households(i))
            {
                if (with != NONE && (kids.Count > 0 && deep < 4 || with == P(i).spouse)) add(L.Margin(Row(with, with == P(i).spouse ? T($"married to {NameOf(i)}") : kids.Count == 1 ? T($"a child with {NameOf(i)}") : T($"children with {NameOf(i)}"))!, deep * 24 + 12, 0, 0, 0));
                if (deep < 4) foreach (int c in kids) branch(c, deep + 1);
            }
        }
        branch(top, 0); if (G.dynasty.Count > 0) { add(L.Section(T("Lives you have lived"))); foreach (var d in G.dynasty.AsEnumerable().Reverse()) add(Record(d), WholeJournal(d.id), L.Gap(4)); }
    }
    void MarketPage(Adder add)
    {
        int here = S(Me().sett).prov; var v = V(here); static Label cell(string t, Color? c = null, Font? f = null) { var l = L.Text(t, c, 17, f, false); l.HorizontalAlignment = HorizontalAlignment.Right; return l; } static Label head(string t) => cell(t, L.Mute);
        add(L.Title(T($"The market of {VNAME[here]}")), L.Faint(T("Prices follow harvests, workshops, roads and war. Buy where a thing is cheap and settle where it is dear. Prices are in pence for one load.")));
        var g = L.Phone ? L.Grid(5, L.Faint(T("Goods")), head(T("Price")), head(T("Yours"))) : L.Grid(6, L.Faint(T("Goods")), head(T("Price")), head(T("Usual")), head(T("Yours"))); if (L.Phone) g.AddThemeConstantOverride("h_separation", 6); g.AddChild(new Control()); g.AddChild(new Control());
        for (int k = 0; k < 12; k++)
        {
            int i = k; double pr = v.price[k], usual = BASE[k]; g.AddChild(L.Text(GOODS[k], null, 17, L.Medium, false)); g.AddChild(cell(pr < 20 ? Tenth(pr) : Number(pr), pr > usual * 1.5 ? L.Red : pr < usual * 0.75 ? L.Good : null, L.Bold)); if (!L.Phone) g.AddChild(cell(Number(usual))); g.AddChild(cell(G.goods[k] > 0 ? Number(G.goods[k]) : ""));
            g.AddChild(L.Button(T("Buy"), () => Haggle(i, true))); g.AddChild(L.Button(T("Sell"), () => Haggle(i, false), G.goods[k] > 0));
        }
        var near = Sim.adj[here].Select(e => e.To).Distinct().Take(L.Phone ? 3 : 6).ToList(); var t = L.Grid(near.Count + 1, L.Faint(T("Goods"))); foreach (int q in near) { var b = L.Link(VNAME[q], () => Open("sett", V(q).town)); b.ClipText = true; b.Alignment = HorizontalAlignment.Right; b.TooltipText = VNAME[q]; t.AddChild(b); b.SizeFlagsHorizontal = SizeFlags.ExpandFill; }
        for (int k = 0; k < 12; k++) { t.AddChild(L.Text(GOODS[k], null, 17, null, false)); foreach (int q in near) t.AddChild(cell(Number(V(q).price[k]), V(q).price[k] > v.price[k] * 1.35 ? L.Good : null)); }
        add(g, L.Section(T("Prices next door")), t, L.Faint(T("Green means it sells there for much more than here.")));
    }
    async void Haggle(int g, bool buy)
    {
        double pr = ProvOf(Me()).price[g]; int have = (int)G.goods[g]; int most = buy ? (int)(Money() / pr / 1.05) : have;
        int n = await Ask(T($"{(buy ? T("Buy") : T("Sell"))} {GOODS[g].ToLowerInvariant()}"), buy ? T($"You have {Coin(Money())}.") : T($"You have {have}."), new[] { 1, 5, 20, 100, 500, most }.Where(x => x > 0 && x <= most).Distinct().Order().Select(x => (x, x == 1 ? T("1 load") : T($"{Number(x)} loads"), "", "about " + Coin(x * pr), true)), 0);
        if (n > 0) Do(() => BuySell(g, buy ? n : -n));
    }

    // ---- anybody
    static string Feeling(double v) => v > 70 ? T("is devoted to you") : v > 40 ? T("is close to you") : v > 15 ? T("is friendly to you") : v > -10 ? T("is cool towards you") : v > -40 ? T("is unfriendly to you") : T("hates you");
    void PersonPage(int i, Adder add)
    {
        using var _ = Speech.About(i); var p = P(i); bool alive = p.Has(ALIVE), me = G != null && i == G.id, playing = Living, known = playing && !me && G!.rel.ContainsKey(i);
        var head = L.Column(1, L.Title(Titled(i), 31), L.Text(alive ? $"{AgeOf(p)}, {T(OCC[p.occ])}, {T(CLASS[p.cls].ToLowerInvariant() + "|one")}{(known ? T($", your {KinWord(i)}") : me ? T(", you") : "")}" : T($"{Cap(DiedOf(p.cause))} in {DateOf(p.death)}, at {AgeOf(p)}"), null, 18));
        if (Holds(p) != "" && alive) head.AddChild(L.Text(T($"Holds {Holds(p)}"), null, 17, L.Medium)); if (known) head.AddChild(L.Text($"{NameOf(i)} {Feeling(G!.rel[i].v)} ({Math.Round(G.rel[i].v)})", G.rel[i].v < -10 ? L.Red : G.rel[i].v > 15 ? L.Good : L.Mute));
        add(L.Row(16, Portrait.Of(i, 108), head));
        var other = me ? null : Other(i); if (other != null) add(L.Tag(other == Sim.hands[0] ? T("A human plays this person") : T("An AI plays this person")), playing && alive ? SpeakLine(other) : null);
        else if (alive && !me && hand == null && !L.Phone && made && BodyAge(p) >= 6) add(Keep(Small(T("Let an AI play this person"), () => { picked = i; Open("model", 0); }), "never"));
        if (!playing && alive && other == null) { var b = L.Strong(T("Live this life"), () => { if (G != null) Leave(); Live(i); }); b.CustomMinimumSize = new Vector2(0, 48); add(b); }
        if (playing && !me) foreach (var a in PersonActions(i)) add(Line(a.t, a.d, Odd(a.o), () => Do(() => { var t = DoPerson(a.id, i); if (t != "" && G != null) Say(t, "act"); return t; }), G!.acts > 0 && G.pending == null));
        if (!me && alive) { bool on = followed.Any(f => f.id == i); var b = L.Button(on ? T("Stop following") : T("Follow this life"), () => { Tell(Follow(i)); Paint(true); }); b.SizeFlagsHorizontal = SizeFlags.ShrinkBegin; add(b); }
        if (god.Visible) add(Small(T("Lay a god’s hand on them"), () => PlayGod(i)));
        int look(int k) => p.looks >> k * 3 & 7;
        add(L.Text(T($"{Cap(HEIGHT[look(4)])} and {BUILDS[look(3)]}, with {(BodyAge(p) > 58 ? "grey" : HAIR[look(0)])} hair and {EYES[look(1)]} eyes. {FOLK[p.folk]}, of the {CULTURES[p.culture].Name} people, a follower of {FAITH[p.faith][0]}.")));
        var tags = L.Flow(); foreach (var t in TraitsOf(p)) tags.AddChild(L.Tag(t));
        foreach (var (flag, t) in new[] { (GIFTED, T("Has the gift")), (LITERATE, T("Can read")), (BASTARD, T("Born out of wedlock")), (LEVY, T("Under arms")), (VOW, T("Under vows")), (JAILED, T("In gaol")), (WANTED, T("Wanted")), (HERO, T("Hero")), (EXILE, T("Disowned")), (WIDOWED, T("Widowed")), (ORPHAN, T("Orphan")) }) if (p.Has(flag)) tags.AddChild(L.Tag(t));
        for (int k = 0; k < 8; k++) if ((p.cond >> k & 1) != 0) tags.AddChild(L.Tag(Cap(COND[k]), true)); if (p.ill != 0 && alive) tags.AddChild(L.Tag(T("Sick with ") + ILL[p.ill], true)); if (tags.GetChildCount() > 0) add(tags);
        var about = PortraitOf(i); if (about.Count > 0) add(L.Section(T($"Who {NameOf(i)} is")), Paragraphs(about));
        add(L.Section(alive ? T("The story so far") : T("The story")), Journal(StoryOf(i).Select(m => new Line { m = m.Month, t = m.Text }), false), WholeJournal(i));
        add(L.Section(T("Circumstances")), Facts((T("Lives in"), Place(p.sett)), (T("Realm"), Crown(RealmOf(p))), (T("Faith"), Creed(p.faith)), (T("Born"), $"{DateOf(p.birth)}, {SNAME[p.home]}"), (T("Coin"), Coin(p.wealth)), (T("Soldiers in their pay"), (me ? HostMen() : Sim.Followers(i)?.men ?? 0) is > 0 and var pay ? Number(pay) : null), ("Land|fields", p.land >= 1 ? Coin(p.land) : null)));
        add(L.Section(T("Character and abilities")), L.Grid(L.Two, [.. Enumerable.Range(0, 12).Select(k => L.Bar(ATTR[k], p.Attr(k), nameWidth: 106)), L.Bar(T("Skill"), p.skill, L.Good, nameWidth: 106), L.Bar(T("Arms"), p.arms, L.Good, nameWidth: 106), L.Bar(T("Learning"), p.learn, L.Good, nameWidth: 106), L.Bar(T("Renown"), (p.rep + 100) / 2, L.Good, nameWidth: 106), L.Bar(T("Health"), p.health, L.Good, nameWidth: 106), L.Bar(T("Spirits"), p.mood, L.Good, nameWidth: 106)]));
        add(L.Section(T("Family and ties")), Row(p.mother, "mother"), Row(p.father, "father"), Row(p.spouse, p.Has(FEMALE) ? "husband" : "wife"));
        foreach (int c in Children(i).Take(20)) add(Row(c, P(c).Has(FEMALE) ? "daughter" : "son")); foreach (int c in Siblings(i).Take(16)) add(Row(c, P(c).Has(FEMALE) ? "sister" : "brother"));
        add(Row(p.friend, "friend"), Row(p.rival, "rival"), me || !playing ? Row(p.lover, "beloved") : null);
    }

    void SettlementPage(int i, Adder add)
    {
        var s = S(i); var v = V(s.prov); string kind = s.kind > 1 || s.spec == 0 ? KIND[s.kind] : T($"{SPEC[s.spec]} {KIND[s.kind]}");
        add(L.Title(SNAME[i]), L.Text(T($"{Cap(A(kind))} of {Number(s.pop)} people."), null, 18));
        if (s.menace != 0) add(L.Text(T("Troubled by: ") + BEAST[s.menace], L.Red, 17, L.Bold)); var sick = Enumerable.Range(1, 7).Where(k => s.inf[k] > 0).Select(k => T($"{Number(s.inf[k])} with {ILL[k]}")).ToList(); if (sick.Count > 0) add(L.Text(T("Sick: ") + string.Join(", ", sick), L.Red)); if (s.dev > 0.2) add(L.Text(T("Lately sacked by soldiers."), L.Red));
        if (Living) { if (Me().sett == i) add(L.Text(T("You live here."), null, 17, L.Bold)); else add(L.Strong(T($"Move here ({Math.Round(Near(Me().sett, i))} leagues)"), () => Do(() => { var t = GoTo(i); return t == "" ? null : Say(t, "act"); }), G!.pending == null)); }
        var tags = L.Flow(); for (int k = 0; k < BUILD.Length; k++) if ((s.bld >> k & 1) != 0) tags.AddChild(L.Tag(Cap(BUILD[k]))); if (s.walls > 0) tags.AddChild(L.Tag(T($"Walls {s.walls} of 5"))); if (tags.GetChildCount() > 0) add(tags);
        add(Facts((T("Province"), Land(s.prov)), (T("Realm"), Crown(v.realm)), (T("Land"), Cap(BIOME[Sim.geo.biome[s.cell]])), ("People|folk", CULTURES[s.culture].Name), (T("Founded"), YearOf(s.founded))));
        if (Alive(s.lord)) add(L.Section(T("Lord")), Row(s.lord));
        var work = Enumerable.Range(1, OCC.Length - 1).Select(o => (o, s.occn[o])).Where(x => x.Item2 > 0).OrderByDescending(x => x.Item2).Take(9).ToList(); if (work.Count > 0) add(L.Section(T("Work")), L.Column(1, work.Select(x => L.Bar(Cap(OCC[x.o]), x.Item2, null, Number(x.Item2), work[0].Item2, 130)).ToArray()));
        add(L.Section(T("Faith")), Shares(s.faithn.Select((n, f) => (FAITH[f][0], (double)n)), s.faithn.Sum(), 4, 200), L.Section(T("Notable people"))); foreach (int p in Search(new Query { sett = i, sort = Order.Highest, max = 14 }).Ids) add(Row(p));
    }
    void ProvincePage(int i, Adder add)
    {
        var v = V(i); add(L.Title(VNAME[i]), L.Text(T($"A province of {Number(v.pop)} people."), null, 18)); if (v.occup < 255) add(L.Text(T($"Held by the soldiers of the {RealmName(v.occup)}"), L.Red, 17, L.Bold)); if (v.ration < 0.92) add(L.Text(T($"Food for only {L.Percent(v.ration)} of its people."), L.Red));
        add(Facts((T("Realm"), Crown(v.realm)), (T("Land"), Cap(BIOME[v.biome])), ("People|folk", CULTURES[v.culture].Name), (T("Faith"), Creed(v.faith)), (T("Unrest"), L.Percent(v.unrest)), (T("War damage"), L.Percent(v.dev)), (T("This year's weather"), v.weather > 1.08 ? "Mild" : v.weather < 0.85 ? "Rough" : "As ever"), (T("Ordinary wage"), T($"{Math.Round(v.wage)} pence a month")), (T("Food for one"), T($"{v.foodcost:0.0} pence a month")), (T("Tax"), L.Percent(v.tax))));
        if (Alive(v.lord)) add(L.Section(T("Lord")), Row(v.lord)); add(L.Section(T("Towns and villages"))); var g = L.Grid(3); foreach (var s in Sim.setts.Where(s => s.prov == i).OrderByDescending(s => s.pop)) { g.AddChild(Place(s.id)); g.AddChild(L.Faint(KIND[s.kind])); g.AddChild(L.Text(Number(s.pop))); } add(g);
    }
    void RealmPage(int k, Adder add)
    {
        var r = R(k); if (!r.alive) { add(L.Title(RealmName(k)), L.Text(T("This realm is no more."))); return; }
        bool mine = Living && Me().title == 3 && Me().tid == k; var lands = Sim.provs.Where(v => v.realm == k).OrderByDescending(v => v.pop).ToList(); void order(string id, double x = 0, int aim = NONE) => Do(() => { var t = RealmAct(id, x, aim); if (t != "" && G != null) Say(t, "act"); return t; });
        add(L.Title(RealmName(k)), L.Text(T($"{Number(r.pop)} people in {lands.Count} {(lands.Count == 1 ? "province" : "provinces")}, ruled from {VNAME[r.capital]} since {YearOf(r.founded)}."), null, 18), Row(r.ruler, "ruler"), Alive(r.ruler) && !Sim.Elective(k) ? Row(Sim.Heir(r.ruler, r.law), T("next in line")) : null);
        add(L.Grid(L.Two, L.Bar(T("Stability"), r.stability * 100), L.Bar(T("Legitimacy"), r.legit * 100)), Facts((T("Succession"), Cap(LAW[r.law])), (T("Faith"), Creed(r.faith)), ("People|folk", CULTURES[r.culture].Name), (T("Treasury"), r.treasury < 0 ? T("In debt") : Coin(r.treasury)), (T("Tax"), L.Percent(r.tax)), (T("Under arms"), Polish ? $"{Number(MenOf(r.id))} z {Number(r.manpower)}" : $"{Number(MenOf(r.id))} of {Number(r.manpower)}")));
        if (mine) add(L.Section(T("You rule")), L.Grid(2,
                L.Labelled(T("Tax on every hundred"), L.Choice(Enumerable.Range(0, 16).Select(x => (x * 2, $"{x * 2}")), (int)Math.Round(r.tax * 50) * 2, x => order("tax", x / 100.0))), L.Labelled(T("Other faiths"), L.Choice([(15, T("Persecute them")), (50, T("Suffer them")), (90, T("Welcome them"))], r.tol <= 35 ? 15 : r.tol <= 65 ? 50 : 90, x => order("tol", x))),
                L.Labelled(T("Succession"), L.Choice(LAW.Select((l, n) => (n, Cap(l))), r.law, x => order("law", x))), L.Labelled(T("Serfdom"), L.Choice([(60, T("Uphold it")), (25, T("Loosen it")), (0, T("Abolish it"))], r.serf > 35 ? 60 : r.serf > 10 ? 25 : 0, x => order("serf", x)))), L.Gap(2),
            L.Flow(L.Button(T("Call the levies"), () => order("muster")), L.Button(T("Give to the treasury"), () => order("fund")), L.Button(T("Take from the treasury"), () => order("draw")), L.Button(T("Abdicate"), async () => { if (await Ask(T("Lay down the crown?"), T("Your heir will rule in your place."), [(true, T("Abdicate"), "", "", true)], false)) order("abdicate"); })));
        RacePart(k, add); CourtPart(k, mine, add);
        add(L.Section(T("Neighbours and rivals")));
        foreach (var o in Sim.realms.Where(o => o.alive && o.id != k).OrderByDescending(o => AtWarWith(k, o.id)).ThenByDescending(o => AlliedWith(k, o.id)).ThenByDescending(o => Math.Abs(r.opin[o.id])).Take(mine ? 40 : 12))
        {
            bool war = AtWarWith(k, o.id), ally = AlliedWith(k, o.id); int op = r.opin[o.id], id = o.id; var state = L.Text(war ? T($"at war, {Number(MenOf(o.id))} men") : ally ? "ally" : r.truce[o.id] > Sim.month ? "truce" : op < -40 ? "hostile" : op > 15 ? "friendly" : "wary", war ? L.Red : ally ? L.Good : L.Mute, 16);
            Control end = !mine ? End(op.ToString()) : war ? L.Button(T("Peace"), () => order("peace", id)) : L.Row(5, L.Button(T("War"), () => Attack(id, order)), ally ? null : L.Button(T("Ally"), () => order("ally", id)), L.Button(T("Gift"), () => order("envoy", id))); end.SizeFlagsHorizontal = SizeFlags.ShrinkEnd;
            add(L.Phone && mine ? L.Column(4, L.Column(-3, Crown(o.id), state), end, L.Gap(6)) : L.Row(8, L.Column(-3, Crown(o.id), state), end)); if (L.Phone && mine) end.SizeFlagsHorizontal = SizeFlags.ShrinkBegin;
        }
        add(L.Section(T("Provinces"))); var g = L.Grid(3); foreach (var v in lands) { g.AddChild(Land(v.id)); g.AddChild(L.Text(v.occup < 255 ? "occupied" : "", L.Red)); g.AddChild(L.Text(Number(v.pop))); } add(g);
    }
    async void Attack(int foe, Action<string, double, int> order)
    {
        int mine = Me().tid; var border = Sim.provs.Where(v => v.realm == foe && Sim.adj[v.id].Any(e => V(e.To).realm == mine)).OrderByDescending(v => v.pop).Take(8).ToList(); if (border.Count == 0) { order("war", foe, NONE); return; }
        int aim = await Ask(T($"War on the {RealmName(foe)}"), T($"They have {Number(R(foe).manpower)} men to call on, and you {Number(R(mine).manpower)}. Which land is it for?"), border.Select(v => (v.id, VNAME[v.id], T($"{Number(v.pop)} people"), "", true)), NONE); if (aim != NONE) order("war", foe, aim);
    }

    // ---- the world
    void WorldPage(Adder add)
    {
        add(L.Flow(new[] { ("chronicle", T("Chronicle")), ("realms", T("Realms")), ("wars", T("Wars")), ("faiths", T("Faiths")), ("figures", T("Figures")), ("followed", T("Followed")), ("lives", T("Your lives")) }.Select(x => (Control)(x.Item1 == sub ? L.Chosen(x.Item2) : L.Button(x.Item2, () => { sub = x.Item1; Paint(); }))).ToArray()), L.Gap(2));
        switch (sub)
        {
            case "realms":
                if (L.Phone) { foreach (var r in Sim.realms.Where(r => r.alive).OrderByDescending(r => r.pop)) add(L.Column(-2, Crown(r.id), L.Text((r.war != 0 ? T("At war. ") : "") + (Alive(r.ruler) ? Titled(r.ruler) : T("No ruler")), r.war != 0 ? L.Red : L.Mute, 15), L.Faint(T($"People: {Number(r.pop)}. Lands: {r.provs}. Under arms: {Number(MenOf(r.id))}."), 15), L.Gap(6))); break; }
                var g = L.Grid(4, L.Faint(T("Realm")), L.Faint("People|many"), L.Faint(T("Lands")), L.Faint(T("Under arms"))); foreach (var r in Sim.realms.Where(r => r.alive).OrderByDescending(r => r.pop)) { var c = L.Column(-3, Crown(r.id), L.Text((r.war != 0 ? T("At war. ") : "") + (Alive(r.ruler) ? Titled(r.ruler) : T("No ruler")), r.war != 0 ? L.Red : L.Mute, 15)); g.AddChild(c); c.SizeFlagsStretchRatio = 3; g.AddChild(L.Text(Number(r.pop))); g.AddChild(L.Text(r.provs.ToString())); g.AddChild(L.Text(Number(MenOf(r.id)))); } add(g); break;
            case "wars":
                var wars = Sim.wars.Where(w => w != null && w.active).ToList(); if (wars.Count == 0) add(L.Text(T("The world is at peace, for the moment.")));
                foreach (var w in wars) add(L.Section(T($"{RealmName(w.att)} against {RealmName(w.def)}")), L.Text(T($"Over {WARCAUSE[w.cause]}, since {DateOf(w.start)}. {w.battles} {(w.battles == 1 ? "battle" : "battles")}, {Number(w.lossa + w.lossd)} dead. {(Math.Abs(w.score) < 8 ? T("Neither side has the upper hand.") : T($"The {RealmName(w.score > 0 ? w.att : w.def)} has the upper hand."))}")), L.Column(6, BattlesOf(w.att, w.def, w.start, Sim.month).Select(FightRow).ToArray()));
                PastWars(add); break;
            case "followed": FollowedPage(add); break;
            case "faiths": FaithsList(add); break;
            case "lives": LivesPage(add); break;
            case "figures": FiguresPage(add); break;
            default:
                var tick = new CheckBox { Text = T("Show lesser events too"), ButtonPressed = lesser }; tick.Toggled += on => { lesser = on; Paint(); }; add(tick); var lines = new List<Line>();
                for (int k = Sim.eventCount - 1; k >= Math.Max(0, Sim.eventCount - 8192) && lines.Count < 160; k--) { var e = Sim.events[k % 8192]; if (e.imp < (lesser ? 1 : 2)) continue; var t = EvText(e); if (t != "") lines.Add(new Line { m = e.month, t = t, tone = e.imp > 2 ? "big" : "" }); }
                add(lines.Count > 0 ? Journal(lines) : L.Text(T("Nothing worth writing down has happened yet."))); break;
        }
    }
    void FiguresPage(Adder add)
    {
        var y = Sim.years; if (y.Count < 2) { add(L.Text(T("Come back when a few years have passed."))); return; }
        void chart(string t, Func<Year, double> f, Color c, string form = "N0") => add(L.Section(t), new Chart { Values = y.Select(f).ToArray(), First = 1000 + y[0].year, Ink = c, Form = form });
        chart(T("People alive"), x => x.pop, L.Lapis); chart(T("Deaths a year in every thousand"), x => 1000.0 * x.deaths / x.pop, L.Red, "0.0"); chart(T("Births a year in every thousand"), x => 1000.0 * x.births / x.pop, L.Good, "0.0"); chart(T("Price of a load of grain, in pence"), x => x.grain, new Color("9a6f00"), "0.0"); chart(T("Ordinary monthly wage, in pence"), x => x.wage, L.Lapis, "0.0");
        var died = Enumerable.Range(0, CAUSE.Length).Select(k => (CAUSE[k], (double)y.TakeLast(10).Sum(x => x.cause[k]))).ToList(); var z = y[^1];
        add(L.Section(T("What people died of, last ten years")), Shares(died, died.Sum(d => d.Item2)), L.Section(T("Faiths")), Shares(z.faiths.Select((n, k) => (FAITH[k][0], (double)n)), z.pop, width: 220), L.Section(T("Ranks")), Shares(z.classes.Select((n, k) => (CLASS[k], (double)n)), z.pop), L.Section(T("Folks")), Shares(z.folks.Select((n, k) => (FOLK[k], (double)n)), z.pop));
        add(L.Gap(4), L.Faint(T($"{L.Percent(z.urban)} live in towns and cities. {L.Percent(z.lit)} of adults can read. Inequality of wealth (Gini) is {z.gini:0.00}.")));
    }

    // ---- searching
    void FindPage(Adder add)
    {
        var q = query; const int any = -99; LineEdit field(string text, Action<string> set, string hint = "") { var e = new LineEdit { Text = text, PlaceholderText = T(hint), CustomMinimumSize = new Vector2(0, 40), SizeFlagsHorizontal = SizeFlags.ExpandFill }; e.TextChanged += t => set(t); e.TextSubmitted += _ => Look(); return e; }
        static int whole(string t, int otherwise) => int.TryParse(t, out int v) ? v : otherwise;
        Control pick(string name, IEnumerable<string> l, HashSet<int> into, string all = "Any", bool sorted = false) { var o = l.Select((t, k) => (k, Cap(t))); if (sorted) o = o.OrderBy(x => x.Item2); return L.Labelled(name, L.Choice(o.Prepend((any, all)), into.Count > 0 ? into.First() : any, v => { into.Clear(); if (v != any) into.Add(v); })); }
        Control list(string name, (int, string)[] l, int now, Action<int> set) => L.Labelled(name, L.Choice(l, now, set)); Control yes(string name, string on, string off, bool? now, Action<bool?> set) => list(name, [(any, T("Any")), (1, on), (0, off)], now == null ? any : now.Value ? 1 : 0, v => set(v == any ? null : v == 1));
        add(L.Title(Living ? T("Search the world") : T("Whose life will you live?")), L.Faint(T($"Every one of {Number(Sim.live.Count)} people alive can be found here.")), Living ? null : L.Strong(T("Make your own person"), () => Open("make", 0)), L.Labelled(T("Name"), field(q.name, t => q.name = t, T("Given or family name"))));
        add(L.Grid(2, L.Labelled(T("Age from"), field(q.ageMin > 0 ? q.ageMin.ToString() : "", t => q.ageMin = whole(t, 0))), L.Labelled("to", field(q.ageMax < 999 ? q.ageMax.ToString() : "", t => q.ageMax = whole(t, 999))),
            yes(T("Sex"), T("Women and girls"), T("Men and boys"), q.female, v => q.female = v), pick(T("Rank"), CLASS, q.cls), pick(T("Work"), OCC, q.occ, sorted: true), list(T("Holds"), [(0, T("Anything or nothing")), (1, T("Any title")), (2, T("A county or a crown")), (3, T("A crown"))], q.title, v => q.title = v),
            pick(T("Folk"), FOLK, q.folk), pick("People|folk", CULTURES.Select(c => c.Name), q.culture), pick(T("Faith"), FAITH.Select(f => f[0]), q.faith), list(T("Realm"), [(NONE, T("Any")), .. Sim.realms.Where(r => r.alive).Select(r => (r.id, RealmName(r.id))).OrderBy(r => r.Item2)], q.realm, v => q.realm = v)));
        if (!moreAsked) add(L.Button(T("More ways to narrow it down"), () => { moreAsked = true; Paint(true); }));
        else
        {
            string crowns(double v) => v is > 0 and < 1e300 ? (v / 100).ToString("0") : ""; int trait = q.traits == 0 ? any : System.Numerics.BitOperations.Log2(q.traits);
            add(L.Grid(2, yes(T("Married"), T("Yes"), T("No"), q.married, v => q.married = v), list(T("Living children"), [(0, T("Any")), (1, T("At least one"))], q.livingChildren ? 1 : 0, v => q.livingChildren = v == 1), L.Labelled(T("Worth at least, in crowns"), field(crowns(q.wealthMin), t => q.wealthMin = whole(t, 0) * 100.0)), L.Labelled(T("at most"), field(crowns(q.wealthMax), t => q.wealthMax = whole(t, -1) is >= 0 and var v ? v * 100.0 : double.MaxValue)),
                list(T("Mark"), [(0, T("Any")), (GIFTED, T("Has the gift of magic")), (LITERATE, T("Can read")), (BASTARD, T("Born out of wedlock")), (LEVY, T("Under arms")), (WANTED, T("Wanted by the law")), (HERO, T("Hero")), (ORPHAN, T("Orphan"))], q.flags, v => q.flags = v), list(T("Condition"), [(0, T("Any")), (-1, T("Sick now")), (LEPER, T("Leprous")), (CONSUMPTIVE, T("Consumptive")), (BLIND, T("Blind")), (MAIMED, T("Maimed")), (MAD, T("Troubled in mind"))], q.ill ? -1 : q.cond, v => { q.ill = v == -1; q.cond = Math.Max(0, v); }),
                list(T("Character"), [(any, T("Any")), .. TRAIT.Select((t, k) => (k, t))], trait, v => q.traits = v == any ? 0 : 1u << v), list(T("Outstanding"), [(-1, T("In nothing particular")), .. ATTR.Select((t, k) => (k, t))], mostOf, v => { mostOf = v; q.attr = new int[12]; if (v >= 0) q.attr[v] = 80; })));
        }
        var go = L.Strong(T("Search"), Look); go.SizeFlagsVertical = SizeFlags.ShrinkEnd; add(L.Grid(2, L.Labelled(T("Show first"), L.Choice([(Order.Highest, T("Highest standing")), (Order.Richest, T("Richest")), (Order.Ablest, T("Most able")), (Order.MostRenowned, T("Most renowned")), (Order.Oldest, T("Oldest")), (Order.Youngest, T("Youngest")), (Order.MostChildren, T("Most children")), (Order.Chance, T("A random few"))], q.sort, v => q.sort = v)), go));
        add(L.Flow(L.Button(Living ? T("Show a random person") : T("Draw a random life"), () => { int i = Search(new Query { max = 1 }).Ids.FirstOrDefault(NONE); if (i != NONE) Open("person", i); }), L.Button(T("Clear the choices"), () => { query = new() { sort = Order.Highest, max = 80 }; mostOf = -1; Paint(true); })));
        if (found.Ids.Count > 0 || found.Total > 0) add(L.Section(found.Total == 0 ? "" : T($"{Number(found.Total)} {(found.Total == 1 ? "person" : "people")} found")), found.Total > found.Ids.Count ? L.Faint(T($"Showing {found.Ids.Count}.")) : null);
        else if (asked) add(L.Section(T("Nobody fits")), L.Text(T("Loosen one of the choices.")));
        foreach (int i in found.Ids) add(Row(i, CLASS[P(i).cls].ToLowerInvariant(), End(T($"{Number((P(i).wealth + P(i).land) / 100)} cr"), L.Mute)));
    }
    bool asked;
    void Look() { found = Search(query); asked = true; Paint(true); }
}
