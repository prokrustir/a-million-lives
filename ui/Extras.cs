namespace Lives.Ui;

using Godot;
using Lives.Engine;
using Lives.Play;
using static Lives.Engine.Defs;
using static Lives.Play.Game;
using static Lives.Play.Words;
using L = Lives.Ui.Look;

// The choices before a world is made, a person of the player's own making, the way up in a calling, bondage, and the faiths.
public partial class Main
{
    // ---- what the world shall be like
    int planWidth = 768, planRealms = 24, planFolks = 31; float planLand = 0.46f;
    Sim.Plan ThePlan() => new(planWidth, planLand, planRealms, planFolks == 0 ? 31 : planFolks);
    Control PlanForm(Control seed, Control people, Control history)
    {
        var folks = L.Flow(); var boxes = new List<CheckBox>();
        for (int k = 0; k < FOLK.Length; k++)
        {
            int bit = 1 << k; var c = new CheckBox { Text = T(new[] { "Humans", "Dwarves", "Elves", "Orcs", "Halflings" }[k]), ButtonPressed = (planFolks & bit) != 0 }; boxes.Add(c); folks.AddChild(L.Margin(c, 0, 0, 14, 0)); folks.GetChild<Control>(k).SizeFlagsHorizontal = SizeFlags.ShrinkBegin;
            c.Toggled += on => { if (!on && planFolks == bit) { c.SetPressedNoSignal(true); return; } planFolks = on ? planFolks | bit : planFolks & ~bit; };
        }
        var g = L.Grid(2, seed, people, history,
            L.Labelled(T("Size of the world"), L.Choice([(576, T("Small")), (768, T("Ordinary|size")), (960, T("Large|size"))], planWidth, v => planWidth = v)),
            L.Labelled(T("Land and sea"), L.Choice([(0.3f, T("Islands and wide seas")), (0.46f, T("As much land as sea")), (0.6f, T("Great continents"))], planLand, v => planLand = v)),
            L.Labelled(T("Realms at the beginning"), L.Choice(new[] { 2, 4, 8, 12, 18, 24, 32, 40 }.Select(n => (n, n.ToString())), planRealms, v => planRealms = v))); g.AddThemeConstantOverride("v_separation", 14);
        return L.Column(12, g, L.Labelled(T("Who lives there"), folks));
    }

    // ---- a person of your own
    Draft? draft;
    void MakePage(Adder add)
    {
        var d = draft ??= DrawDraft(); void again() => Paint(true); int folk = CULT[d.culture].Folk; bool grown = d.age >= 14;
        LineEdit field(string text, Action<string> set, string hint) { var e = new LineEdit { Text = text, MaxLength = 24, PlaceholderText = T(hint), CustomMinimumSize = new Vector2(0, 40), SizeFlagsHorizontal = SizeFlags.ExpandFill }; e.TextChanged += t => set(t); return e; }
        Control pick<V>(string name, IEnumerable<(V, string)> l, V now, Action<V> set) => L.Labelled(name, L.Choice(l, now, v => { set(v); again(); }));
        var sitter = new Portrait.Sitter(Sim.peopleCount, d.Looks, d.age, d.female, true, folk, d.culture, d.cls, grown ? d.occ : CHILD, grown ? d.title : 0, 0, false, d.style); var face = Portrait.Of(sitter, L.Phone ? 116 : 150);
        Control swatches(string name, string[] colours, string[] words, int at)
        {
            var f = L.Flow(); f.AddThemeConstantOverride("h_separation", 3);
            for (int k = 0; k < 8; k++)
            {
                int v = k; var b = new Button { CustomMinimumSize = new Vector2(27, 30), TooltipText = T(words[k]) }; bool on = d.look[at] == k;
                foreach (var s in new[] { "normal", "hover", "pressed" }) { var box = L.Box(new Color(colours[k]), 7, 0, 0, on ? L.Gold : s == "hover" ? L.Mute : L.LineC); box.SetBorderWidthAll(on ? 4 : 1); b.AddThemeStyleboxOverride(s, box); }
                b.Pressed += () => { d.look[at] = v; again(); }; f.AddChild(L.Mark(b, on));
            }
            return L.Labelled(name, f);
        }
        add(L.Title(T("Make your own person")), L.Row(18, face, L.Column(8, L.Labelled(T("Name"), field(d.given, t => d.given = t, "Leave empty for a name of their people")), L.Labelled(T("Family name"), field(d.family, t => d.family = t, "Leave empty for the parents’ name")),
            L.Flow(L.Button(T("Draw everything by lot"), () => { draft = DrawDraft(); again(); })))));

        var here = Sim.setts.Where(s => s.pop > 0).Select(s => s.culture).Distinct().Order().ToList(); var rank = Enumerable.Range(0, CLASS.Length).Select(k => (k, CLASS[k]));
        add(L.Section(T("Who they are")), L.Grid(L.Two,
            pick(T("Sex"), [(true, T("Woman or girl")), (false, T("Man or boy"))], d.female, v => d.female = v),
            L.Labelled(folk == 0 ? T("Age") : T("Age, as a human would look"), Stepper(d.age, 0, 70, d.age < 20 ? 1 : 2, v => { d.age = v; again(); })),
            pick("People|folk", here.Select(c => (c, $"{CULTURES[c].Name}, {T(FOLK[CULT[c].Folk]).ToLowerInvariant()}")), d.culture, v => { d.culture = v; d.look[2] = SkinOf(v); }),
            pick(T("Faith"), FAITH.Select((f, k) => (k, Cap(f[0]))).Where(f => Followers(f.k) > 0).Prepend((NONE, T("The faith of their home"))), d.faith, v => d.faith = v),
            pick(T("Rank"), rank, d.cls, v => { d.cls = v; if (!CallingsOf(v).Contains(d.occ)) d.occ = CallingsOf(v)[0]; if (v != NOBLE) d.title = 0; }),
            grown ? pick(T("Work"), CallingsOf(d.cls).Select(o => (o, Cap(OCC[o]))).OrderBy(x => x.Item2), d.occ, v => d.occ = v) : L.Labelled(T("Work"), L.Text(T("Still a child"))),
            d.cls == NOBLE && grown ? pick(T("Holds"), [(0, T("No land")), (1, T("A village")), (2, T("A province")), (3, T("A crown"))], d.title, v => d.title = v) : null,
            pick(T("Parents"), [(true, T("Alive and well")), (false, T("Unknown"))], d.parents, v => d.parents = v),
            pick(T("Realm"), Sim.realms.Where(r => r.alive).Select(r => (r.id, RealmName(r.id))).OrderBy(r => r.Item2).Prepend((NONE, T("Any"))), d.realm, v => d.realm = v),
            pick(T("Home"), KIND.Select((k, n) => (n, Cap(k))).Prepend((-1, T("Any"))), d.kind, v => d.kind = v)));

        add(L.Section(T("Looks")), L.Grid(L.Two, swatches(T("Hair"), Portrait.HAIR, HAIR, 0), swatches(T("Eyes"), Portrait.EYES, EYES, 1), folk == 3 ? null : swatches(T("Skin"), Portrait.SKIN, SKINS, 2),
            pick(T("Build"), BUILDS.Select((b, k) => (k, Cap(b))), d.look[3], v => d.look[3] = v), pick(T("Height"), HEIGHT.Select((h, k) => (k, Cap(h))).Where(h => h.k != 4), d.look[4] == 4 ? 3 : d.look[4], v => d.look[4] = v)));

        Wardrobe(sitter, v => { d.style = v; again(); }, add);
        add(L.Section(T("Abilities")), L.Text(T($"{d.Left} points left to give."), d.Left == 0 ? L.Mute : L.Deep, 17, L.Bold)); var g = L.Grid(L.Two);
        for (int k = 0; k < 12; k++)
        {
            int n = k; var name = L.Text(ATTR[k], null, 16, wrap: false); name.SizeFlagsHorizontal = SizeFlags.Fill; name.CustomMinimumSize = new Vector2(92, 0); name.ClipText = true;
            var less = L.Button("−", () => { d.attr[n] -= 5; again(); }, d.attr[k] - 5 >= Draft.Least); var more = L.Button("+", () => { d.attr[n] += 5; again(); }, d.attr[k] + 5 <= Draft.Most && d.Left >= 5); foreach (var b in new[] { less, more }) { b.CustomMinimumSize = L.Phone ? new Vector2(46, 40) : new Vector2(34, 32); b.SizeFlagsHorizontal = SizeFlags.ShrinkEnd; }
            var v = L.Text(d.attr[k].ToString(), null, 16, L.Bold, false); v.SizeFlagsHorizontal = SizeFlags.ShrinkEnd; v.CustomMinimumSize = new Vector2(26, 0); v.HorizontalAlignment = HorizontalAlignment.Center;
            g.AddChild(L.Row(4, name, new Meter { Share = d.attr[k] / 100f, Fill = L.Lapis, SizeFlagsHorizontal = SizeFlags.ExpandFill, CustomMinimumSize = new Vector2(24, 22) }, less, v, more)); g.GetChild<Control>(k).SizeFlagsHorizontal = SizeFlags.ExpandFill;
        }
        add(g, L.Section(T("Character")), L.Faint(T($"Choose up to three. You have {d.traits.Count}."))); var tags = L.Flow();
        for (int k = 0; k < TRAIT.Length; k++)
        {
            int n = k; bool on = d.traits.Contains(k), can = on || d.traits.Count < 3 && !d.traits.Contains(k ^ 1); var b = L.Button(TRAIT[k], () => { if (!d.traits.Remove(n)) d.traits.Add(n); again(); }, can); b.CustomMinimumSize = new Vector2(0, 34); if (on) L.Tint(b, L.Deep, L.DeepHover, L.Paper); tags.AddChild(b);
        }
        var live = L.Strong(T("Live this life"), () => { var who = d; draft = null; stack.Clear(); tab = "life"; map.Marked = -1; _ = LiveMade(who); }); live.CustomMinimumSize = new Vector2(0, 50); add(tags, L.Gap(8), live);
    }
    async Task LiveMade(Draft d) { await Work(() => { LiveAs(d); return null; }, false); if (Living) map.FlyTo(Me().sett, 5); }
    static Control Stepper(int now, int least, int most, int step, Action<int> set)
    {
        var v = L.Text(now.ToString(), null, 20, L.Bold, false); v.HorizontalAlignment = HorizontalAlignment.Center; var row = L.Row(5);
        foreach (int s in new[] { -10, -step }) { var b = L.Button(s == -10 ? "−10" : "−", () => set(Math.Max(least, now + s)), now > least); b.SizeFlagsHorizontal = SizeFlags.Fill; b.CustomMinimumSize = new Vector2(42, 40); row.AddChild(b); } row.AddChild(v);
        foreach (int s in new[] { step, 10 }) { var b = L.Button(s == 10 ? "+10" : "+", () => set(Math.Min(most, now + s)), now < most); b.SizeFlagsHorizontal = SizeFlags.Fill; b.CustomMinimumSize = new Vector2(42, 40); row.AddChild(b); } return row;
    }

    // ---- the way up in a calling
    Control? CareerCard()
    {
        if (Way() is not { } w) return null; bool top = w.Pace <= 0; int next = Math.Min(w.Rank + 1, w.Ranks.Length - 1);
        var steps = L.Flow(); steps.AddThemeConstantOverride("h_separation", 5);
        for (int k = 0; k < w.Ranks.Length; k++) { if (k > 0) steps.AddChild(Fit(L.Faint("›", 17))); steps.AddChild(Fit(L.Text(Cap(T(w.Ranks[k])), k < w.Rank ? L.Good : k == w.Rank ? L.Deep : L.Mute, 17, k == w.Rank ? L.Heavy : k < w.Rank ? L.Medium : null))); }
        var box = L.Column(5, L.Row(8, L.Text(T("Your career"), null, 21, L.Bold), End(top ? T("The highest rank") : L.Percent(w.Way / 100), top ? L.Mute : L.Deep)), steps);
        if (!top)
        {
            string lacks = CareerLacks(); int months = (int)Math.Ceiling(Math.Max(0, (lacks == "" ? 100 : 95) - w.Way) / w.Pace);
            box.AddChild(new Meter { Share = (float)w.Way / 100, Fill = L.Good, SizeFlagsHorizontal = SizeFlags.ExpandFill, CustomMinimumSize = new Vector2(30, 24), Thick = 14 });
            box.AddChild(L.Text((months > 0 ? T($"You become {A(w.Ranks[next])} in about {months} {(months == 1 ? "month" : "months")}, if you go on like this.") : T($"The rank of {T(w.Ranks[next])} is within reach.")) + (lacks == "" ? "" : " " + lacks), null, 16));
            box.AddChild(L.Faint(G.routine == "work" ? T("You work hard, and it shows.") : T("Spend your days on hard work, and it goes faster.")));
            if (deeds["promote"].When(Me()) && G.pending == null) { var b = L.Button(deeds["promote"].Label(), () => Act(deeds["promote"]), G.acts > 0); b.SizeFlagsHorizontal = SizeFlags.ShrinkBegin; box.AddChild(b); }
        }
        else if (CareerKind() == "church") box.AddChild(L.Text(heads[Me().faith] == G.id ? T("Nobody in your faith stands above you.") : T($"Only the {HeadName(Me().faith, false)} stands above you. When that seat falls empty, you may be chosen."), null, 16));
        if (CareerKind() == "church") box.AddChild(L.Link(T("Your faith and its head"), () => Open("faith", Me().faith)));
        return L.Panel(L.Soft, box, 12, 14);
    }

    // ---- bondage
    Control? BondageCard()
    {
        if (Me().cls != THRALL) return null; int o = Owner(); double price = deeds["freedom"].Cost?.Invoke(Me()) ?? 0;
        return L.Panel(L.Soft, L.Column(6, L.Text(T("You are a thrall"), null, 21, L.Bold), Row(o, "your owner"), price > 0 ? L.Bar(T("Towards freedom"), Math.Min(price, Money()), L.Good, L.Percent(Math.Min(1, Money() / price)), price, 130) : null,
            L.Text(T($"Your freedom costs {Coin(price)}, and you have {Coin(Money())}. You can also earn it, ask for it, run from it, or rise against it: look under Deeds.")), L.Link(T("To the deeds"), () => Turn("deeds"))), 12, 14);
    }

    // ---- the faiths
    static int[] heads => Sim.heads;
    Button Creed(int f) => L.Link(FAITH[f][0], () => Open("faith", f));
    void FaithPage(int f, Adder add)
    {
        var c = CREED[f]; int h = heads[f]; double n = Followers(f), all = Math.Max(1, Sim.setts.Sum(s => (double)s.faithn.Sum()));
        add(L.Title(Cap(FAITH[f][0])), L.Text(n > 0 ? T($"{Number(n)} followers, {Tenth(n / all * 100)}% of everyone.") : T("Its first followers are being counted."), null, 17, L.Bold), L.Section(T("Head of the faith")));
        add(h != NONE ? Row(h, T(HeadName(f, P(h).Has(FEMALE)))) : L.Text(T("The seat is empty. The great of the faith are choosing."))); var realms = Sim.realms.Where(r => r.alive && r.faith == f).OrderByDescending(r => r.pop).ToList();
        static string often(float v, string low, string mid, string high) => v < 0.3f ? low : v < 0.6f ? mid : high;
        add(L.Section(T("What it teaches")), Facts((T("Clergy and marriage"), c.Celib ? T("They may not marry") : T("They may marry")), (T("Women at the altar"), c.Women ? T("Yes") : T("No")), (T("Other faiths"), often(c.Tol, T("Shunned"), T("Suffered"), T("Welcome"))), (T("War for the faith"), often(c.Zeal, T("Frowned on"), T("Allowed"), T("Holy"))),
            (T("Witches"), often(c.Witch * 1.4f, T("Left alone"), T("Mistrusted"), T("Burned"))), (T("The poor"), often(c.Charity, T("Prayed for"), T("Helped"), T("Fed and housed")))));
        if (Living && Me().faith == f)
        {
            add(L.Section(T("Change the faith")));
            if (!MayReform(f)) add(L.Text(T("Only its head, or a ruler who follows it, can change what it teaches. The way there leads through the clergy: priest, dean, provost, bishop, high prelate."))); 
            else
            {
                double odds = ReformOdds(f); int wait = ReformWait(); bool can = wait == 0 && G!.acts > 0 && G.pending == null;
                add(L.Faint(wait > 0 ? T($"The last change is still being read out. You can order another in {wait} {(wait == 1 ? "month" : "months")}.") : h == G!.id ? T("You speak for the whole faith. The number is the chance that the council follows you.") : T("As a ruler you can press the council. It goes better when the head of the faith is your friend.")));
                foreach (var (k, r) in REFORMS) if (Sim.Open(f, k)) { var it = k; add(Line(T(r.Name), T(r.Why), Odd(odds), () => Do(() => { var t = DoReform(f, it); if (t != "" && G != null) Say(t, "act"); return t; }), can)); }
            }
            if (Me().title == 3 && h != G!.id) add(L.Gap(4), Line(T("Break away and found a church of the realm"), T("You become the head of a faith of your own. The old one will not forgive it, and nor will some of your people."), "", async () => { if (await Ask(T("Break with the old faith?"), T("This cannot be undone."), [(true, T("Found a church of the realm"), "", "", true)], false)) Do(() => { var t = DoBreakAway(); if (t != "" && G != null) Say(t, "act"); return t; }); }, G.acts > 0 && G.pending == null));
        }
        if (realms.Count > 0) { add(L.Section(T("Realms that follow it"))); var g = L.Grid(2); foreach (var r in realms.Take(16)) { g.AddChild(Crown(r.id)); g.AddChild(L.Text(Number(r.pop))); } add(g); }
    }
    void FaithsList(Adder add)
    {
        add(L.Faint(T("Every faith has a head, chosen from its clergy. Open one to see who leads it and what it teaches.")));
        foreach (int f in Enumerable.Range(0, NFAITH).Where(f => Followers(f) > 0).OrderByDescending(Followers))
        {
            int h = heads[f], id = f; add(new Card(L.Row(11, h != NONE ? Portrait.Of(h, 46) : null, L.Column(-2, L.Text(Cap(FAITH[f][0]), null, 18, L.Bold), L.Text(h != NONE ? $"{Titled(h)}" : T("The seat is empty."), L.Mute, 16)), End(Number(Followers(f)), L.Lapis)), () => Open("faith", id)));
        }
    }

    /// <summary>For testing: the newer pages only, and the map from near and far.</summary>
    async Task TourNew(Func<string, Task> shot, Func<Task> rest)
    {
        Open("make", 0); await shot("n1-make"); scroll.ScrollVertical = 640; await shot("n1-make-below"); var d = draft!; d.cls = CLERGY; d.occ = PRIEST; d.age = 34; d.female = false; d.given = "Testa"; d.family = "of Tests"; await LiveMade(d); await rest();
        void quiet() { if (G!.pending != null) Answer(G.pending.opts.Count - 1); } for (int k = 0; k < 8 && Living; k++) { quiet(); await Work(() => { Step(); return null; }); } if (Living) quiet(); Turn("life"); await shot("n2-career"); Open("faith", Me().faith); await shot("n2-faith");
        if (Living) { G!.pending = null; Sim.Raise(Me().faith, G.id); } Paint(); await shot("n3-head"); stack.Clear(); tab = "world"; sub = "faiths"; Paint(); await shot("n3-faiths"); Leave();
        int t = Search(new Query { cls = [THRALL], ageMin = 18, ageMax = 30, max = 3 }).Ids[0]; await LiveNow(t, null); await rest(); Turn("life"); await shot("n4-thrall"); Turn("deeds"); await shot("n4-deeds");
        foreach (var (name, kind) in new[] { ("city", 3), ("town", 2), ("village", 1), ("hamlet", 0) }) { var z = Sim.setts.Where(z => z.kind == kind).MaxBy(z => z.pop + (z.bld & B_PORT) * 50); if (z == null) continue; foreach (float zoom in new[] { 12f, 26, 55 }) { map.FlyTo(z.id); map.ZoomMiddle(0.001f); map.FlyTo(z.id, zoom); for (int k = 0; k < 10; k++) await ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame); await shot($"m-{name}{zoom:00}"); } }
        map.ZoomMiddle(0.001f); await shot("m-world"); map.ZoomMiddle(3); await shot("m-mid"); map.ZoomMiddle(2.2f); await shot("m-mid2");
    }
}
