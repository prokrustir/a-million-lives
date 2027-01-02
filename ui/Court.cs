namespace Lives.Ui;

using Godot;
using Lives.Engine;
using Lives.Play;
using static Lives.Engine.Defs;
using static Lives.Play.Game;
using static Lives.Play.Words;
using L = Lives.Ui.Look;

// The great offices, the army and who commands it, and the race for a crown that is given by vote.
public partial class Main
{
    Control? CourtCard()
    {
        int office = MyOffice(), leads = Leads(); bool rules = Me().title == 3; if (office < 0 && leads == NONE && !rules) return null; int home = RealmOf(Me());
        string text = leads != NONE ? R(leads).war != 0 ? T($"The army of {RealmShort(leads)} is at war, and you lead it.") : T($"If war comes, you will lead the army of {RealmShort(leads)}.") : office >= 0 ? T(SEAT[office].Why) : T("Your grand marshal leads the army.");
        var go = White(rules ? T("Council and army") : T("To the council and the army"), () => Open("realm", home)); go.SizeFlagsHorizontal = SizeFlags.ShrinkBegin;
        return L.Panel(L.Soft, L.Column(6, L.Text(rules ? T("Your crown") : office >= 0 ? Cap(T(SEAT[office].Name)) : T("Marshal"), null, 21, L.Bold), L.Text(text), L.Flow(go, rules ? White(T("Move the capital"), () => Open("capital", 0)) : null, rules ? White(T("Name and colour"), () => Open("crest", 0)) : null)), 12, 14);
    }
    /// <summary>An order that takes no time: do it, say what came of it, and draw the page again.</summary>
    void Ordered(string said) { if (said != "") Tell(said); Paint(true); }
    void CourtPart(int k, bool mine, Adder add)
    {
        var r = R(k); bool lead = Living && Leads() == k;
        if (mine || lead)
        {
            add(L.Section(T("The army")));
            if (mine) add(L.Labelled(T("Who leads it"), L.Choice([(true, T("I lead it myself")), (false, T("My grand marshal leads it"))], G!.orders.self, v => Ordered(LeadMyself(v)))));
            if (lead)
            {
                var foes = Sim.realms.Where(o => o.alive && AtWarWith(k, o.id)).Select(o => $"{RealmName(o.id)} ({Number(MenOf(o.id))})").ToList(); int won = (int)G!.flags["won"];
                add(L.Text(T($"{Number(MenOf(k))} men near {VNAME[r.armyprov]}.") + " " + (foes.Count > 0 ? T($"Against you: {string.Join(", ", foes)}.") : T("There is no war to fight just now.")) + (won > 0 ? " " + T($"Battles won by you: {won}.") : "")));
                var how = L.Flow(); for (int n = 0; n < MANNERS.Length; n++) { int h = n; var b = n == G.orders.how ? L.Chosen(T(MANNERS[n].Name)) : L.Button(T(MANNERS[n].Name), () => Ordered(OrderManner(h))); b.TooltipText = T(MANNERS[n].Why); how.AddChild(b); }
                add(how, L.Faint(T(MANNERS[G.orders.how].Why) + " " + T("When the armies meet, you give the orders.")));
                var fronts = Fronts(k); if (fronts.Count > 0) add(L.Labelled(T("March on"), L.Choice(fronts.Select(q => (q, T($"{VNAME[q]}, {RealmShort(V(q).realm)}") + (V(q).siege > 0 ? $" ({L.Percent(SiegeShare(q) / 100)})" : ""))).Prepend((NONE, T("Let the captains choose"))), fronts.Contains(G.orders.aim) ? G.orders.aim : NONE, v => Ordered(OrderAim(v)))));
            }
        }
        add(L.Section(T("The great offices"))); var c = Sim.council[k];
        for (int n = 0; n < Sim.SEATS; n++)
        {
            int s = n; Control? change = mine ? L.Button(c[n] == NONE ? T("Choose somebody") : T("Change"), () => Open("office", s)) : null; if (change != null) change.SizeFlagsHorizontal = SizeFlags.ShrinkEnd;
            add(L.Row(8, L.Column(-2, L.Text(Cap(T(SEAT[n].Name)) + (c[n] == NONE ? "" : ": " + WorthWord(k, n)), null, 18, L.Bold), L.Faint(T(SEAT[n].Why))), change), c[n] == NONE ? L.Text(T("Nobody holds this office."), L.Red) : Row(c[n]), L.Gap(4));
        }
    }
    void OfficePage(int k, Adder add)
    {
        if (!Living || Me().title != 3) { add(L.Text(T("You do not rule."))); return; }
        int r = Me().tid, now = Sim.council[r][k]; void give(int i) { stack.RemoveAt(stack.Count - 1); Ordered(GiveSeat(k, i)); }
        Control button(string t, int i) { var b = L.Button(t, () => give(i)); b.SizeFlagsHorizontal = SizeFlags.ShrinkBegin; return b; }
        add(L.Title(Cap(T(SEAT[k].Name))), L.Text(T(SEAT[k].Why), null, 18)); if (now != NONE) add(L.Section(T("In office now")), Row(now), button(T("Dismiss"), NONE));
        add(L.Section(T("Best suited"))); var l = Sim.Nominees(r, k, 12); if (l.Count == 0) add(L.Text(T("Nobody in the realm is fit for it.")));
        foreach (int i in l) add(Row(i, T($"suited {Math.Round(Sim.Fitness(i, k))}, thinks of you {Math.Round(BondWith(i).v)}")), button(T("Appoint"), i), L.Gap(4));
    }
    /// <summary>Who would be chosen today, and what each great lord thinks.</summary>
    void RacePart(int k, Adder add)
    {
        if (!Sim.Elective(k)) return; var q = Sim.Race(k); if (q.Standing.Count == 0) return; bool here = Living && RealmOf(Me()) == k && Me().title < 3; int side = here ? MySide() : NONE, me = Living ? G!.id : NONE;
        add(L.Section(Sim.vacant == k ? T("The throne is empty") : T("Who comes next")), L.Text(T("This crown is given by vote: one voice for the lord of each province.") + (here ? " " + T("Open a lord to win them over.") : "")));
        foreach (var (i, votes) in Tally(q))
        {
            var bar = new Meter { Share = votes / (float)Math.Max(1, q.Votes.Count), Fill = i == side ? L.Good : L.Lapis, CustomMinimumSize = new Vector2(90, 22), Thick = 14, MouseFilter = MouseFilterEnum.Ignore }; var n = End(votes.ToString()); n.CustomMinimumSize = new Vector2(24, 0); n.HorizontalAlignment = HorizontalAlignment.Right;
            add(Row(i, i == me ? T("you") : i == side ? T("your candidate") : "", L.Row(6, bar, n)));
        }
        if (here && MayBeChosen() && side != me) add(L.Strong(T("Stand for the crown"), () => Act(deeds["stand"])));
        if (lordsOpen != k) { add(L.Link(T("The lords, one by one"), () => { lordsOpen = k; Paint(true); })); return; }
        add(L.Gap(4), L.Text(T("The lords, one by one"), null, 19, L.Bold));
        foreach (var e in q.Votes) { bool sure = e.By > 9; add(Row(e.Voter, e.Voter == me ? T("you") : e.For == me ? sure ? T("for you") : T("wavers, but for you") : sure ? T($"for {FullName(e.For)}") : T($"wavers, but for {FullName(e.For)}"))); }
    }
    int lordsOpen = -1;

    /// <summary>For testing: the creator, the mirror, the council, a battle and a race for a crown.</summary>
    async Task TourLook(Func<string, Task> shot, Func<Task> rest)
    {
        async Task at(string name, float y) { scroll.ScrollVertical = (int)y; await shot(name); }
        Open("make", 0); draft!.female = false; draft.age = 30; draft.cls = TOWN; draft.occ = CARPENTER; Paint(); await at("l1-hair", 1000); await at("l1-clothes", 1900); await LiveMade(draft); await rest(); for (int k = 0; k < 5 && G?.pending != null; k++) Answer(G.pending.opts.Count - 1);
        Dress(3 | 8 << 4 | 9 << 8 | 7 << 12 | 2 << 16); Turn("life"); await shot("l2-life"); Open("mirror", 0); await shot("l2-mirror"); Open("journal", G!.id); await shot("l2-journal"); Leave();
        int r = Sim.realms.FindIndex(o => o.alive && o.ruler != NONE && Sim.provs.Any(v => v.realm == o.id && Sim.adj[v.id].Any(e => V(e.To).realm != o.id))); await LiveNow(R(r).ruler, null); await rest(); while (G!.pending != null) Answer(0);
        int foe = Sim.provs.Where(v => v.realm == r).SelectMany(v => Sim.adj[v.id]).Select(e => V(e.To).realm).First(o => o != r); RealmAct("war", 0, foe); OrderManner(2); sub = "lives"; Turn("world"); await shot("l3-lives"); sub = "chronicle"; Turn("life"); await shot("l3-crown"); Turn("realm"); await at("l3-army", 620); await at("l3-council", 1000); Open("office", 0); await shot("l3-office"); stack.Clear();
        for (int k = 0; k < 40 && Living && G!.fight == null; k++) { while (G?.pending != null && G.fight == null) Answer(G.pending.opts.Count - 1); await Work(() => { Step(); return null; }); }
        if (Living && G!.fight != null) { Turn("life"); await shot("l4-eve"); Answer(3); Paint(); await shot("l4-battle"); Answer(0); Paint(); await shot("l4-battle2"); }
        if (G != null) Leave(); int c = Sim.realms.FindIndex(o => o.alive && Sim.Elective(o.id) && Sim.Race(o.id).Votes.Count > 3); if (c < 0) return; await LiveNow(Sim.Race(c).Votes[1].Voter, null); await rest(); while (G!.pending != null) Answer(0);
        lordsOpen = c; Turn("realm"); await at("l5-race", 400); Open("person", Sim.Race(c).Votes[0].Voter); await shot("l5-lord"); Sim.Kill(R(c).ruler, 3); for (int k = 0; k < 2 && G!.pending == null; k++) await Work(() => { Step(); return null; }); Turn("life"); await shot("l5-empty");
    }
}

/// <summary>The two hosts of a battle as they stand, drawn from the same figures as on the map.</summary>
public partial class BattlePicture : Control
{
    public Host Ours, Theirs; public int Ground;
    const float W = 440, H = 152;
    public override void _Ready() { CustomMinimumSize = new Vector2(200, 130); SizeFlagsHorizontal = SizeFlags.ExpandFill; ClipContents = true; MouseFilter = MouseFilterEnum.Ignore; Resized += () => { CustomMinimumSize = new Vector2(200, Math.Min(Size.X, 560) * H / W); QueueRedraw(); }; }
    public override void _Draw()
    {
        float k = Size.X / W; if (k * H > Size.Y) k = Size.Y / H; float left = (Size.X - W * k) / 2; Vector2 at(float x, float y) => new(left + x * k, y * k);
        Color field = new(Ground switch { 3 => "eef3f7", 4 => "6d9474", 5 => "7fa565", 7 => "c8c276", 8 => "bfb265", 9 => "dcc07c", 10 => "7f9a78", 11 => "a9a86c", 12 => "a7a29c", 13 => "4f8a66", 14 => "7d7377", _ => "a8c063" }), sky = new(Ground switch { 3 => "cfdcec", 9 => "e9d9b0", 12 => "c3cedb", 14 => "a59aa0", _ => "bcd6ea" });
        DrawRect(new Rect2(Vector2.Zero, Size), field); DrawRect(new Rect2(0, 0, Size.X, 47 * k), sky);
        if (Ground is 11 or 12) foreach (var l in new[] { new[] { (0f, 48f), (50, 14), (90, 44), (130, 22), (180, 48) }, [(250, 48), (310, 12), (350, 40), (390, 20), (440, 48)] }) DrawColoredPolygon(l.Select(p => at(p.Item1, p.Item2)).ToArray(), new Color("8d8a8c"));
        if (Ground is 4 or 5 or 13) for (int n = 0; n < 15; n++) DrawCircle(at(n * 31 + 6, 42 + n % 3 * 3), 16 * k, new Color(n % 2 == 1 ? "3f7d44" : "4d8b49"), true, -1, true);
        Side(Ours, false, k, at); Side(Theirs, true, k, at); Spirit(Ours, 14, k, at); Spirit(Theirs, 256, k, at);
    }
    void Side(Host s, bool back, float k, Func<float, float, Vector2> at)
    {
        int n = Math.Clamp((int)Math.Round(Math.Sqrt(Math.Max(0, s.Men)) * 0.75), 3, 18); float cx = back ? 336 : 104, d = back ? -1 : 1; var l = new List<(string Name, float X, float Y)>();
        for (int j = 0; j < n; j++) { int row = j % 3, col = j / 3; l.Add((row == 0 ? "archer" : col == 0 && n > 6 ? "rider" : "foot", cx + d * (62 - col * 23 - row * 7), 92 + row * 19)); }
        Figure("banner", s.Realm, at(cx - d * 74, 106), 74 * k, false); foreach (var (name, x, y) in l.OrderBy(v => v.Y)) Figure(name, s.Realm, at(x, y), (name == "rider" ? 46 : 36) * k, back);
    }
    void Figure(string name, int realm, Vector2 foot, float h, bool back) { var t = WorldMap.Figure(name, realm, h, out float w); DrawTextureRect(t, new Rect2(foot.X - w / 2, foot.Y - h, back ? -w : w, h), false); }
    void Spirit(Host s, float x, float k, Func<float, float, Vector2> at)
    {
        var box = at(x, 139); DrawRect(new Rect2(box, 170 * k, 8 * k), new Color(1, 1, 1, 0.5f)); DrawRect(new Rect2(box, 1.7f * Math.Max(2, (float)s.Spirit) * k, 8 * k), new Color(s.Spirit < 35 ? "d5341f" : "2f7d46"));
        int size = (int)Math.Clamp(12 * k, 13, 19); DrawString(Look.Bold, at(x, 134), Commas(s.Men), HorizontalAlignment.Left, -1, size, Look.Ink);
    }
}
