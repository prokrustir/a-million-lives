namespace Lives.Ui;

using Godot;
using Lives.Engine;
using Lives.Play;
using static Lives.Play.Game;
using L = Lives.Ui.Look;

/// <summary>
/// The window: map on the left, pages on the right, the clock on top. The world is changed only inside Work(), away from the
/// screen, and nothing on the screen can be pressed until it is done. The pages themselves are in Pages.cs.
/// </summary>
public partial class Main : Control
{
    const int BarHeight = 66;
    readonly WorldMap map = new();
    readonly PanelContainer bar = new(), panel = new();
    readonly Container tabs = L.Phone ? new HBoxContainer() : new HFlowContainer();
    readonly ScrollContainer scroll = new() { HorizontalScrollMode = ScrollContainer.ScrollMode.Disabled, FollowFocus = true };
    readonly MarginContainer page = new() { SizeFlagsHorizontal = SizeFlags.ExpandFill, SizeFlagsVertical = SizeFlags.ExpandFill };
    readonly Control tools = L.Phone ? new HFlowContainer() : new HBoxContainer(), shield = new() { Visible = false, MouseDefaultCursorShape = CursorShape.Busy }, over = new() { Visible = false }, start = new();
    readonly PanelContainer toast = new() { Visible = false, MouseFilter = MouseFilterEnum.Ignore };
    Label dateLabel = new(), peopleLabel = new(); Button find = new();
    Tween? fading; Action? closeDialog;

    /// <summary>The page shown: a tab, or the last of the pages opened on top of it.</summary>
    string tab = "find"; readonly List<(string Kind, int Id)> stack = new();
    static bool busy; bool running, made; volatile bool halt; ulong lastSave; Task? saving;
    float textSize = 1; string Folder => ProjectSettings.GlobalizePath("user://saves"); static string SettingsFile => "user://settings.cfg";

    public override void _Ready()
    {
        if (hand != null) { ReadyBooth(); return; }
        float screen = DisplayServer.ScreenGetScale(); var settings = new ConfigFile(); if (settings.Load(SettingsFile) == Error.Ok) textSize = (float)settings.GetValue("look", "text", 1f);
        ReadPolish(Godot.FileAccess.GetFileAsString("res://data/polish.txt")); Polish = settings.GetValue("look", "language", OS.GetLocaleLanguage()).AsString() == "pl";
        T kept<[MustBeVariant] T>(string k, T v) => settings.GetValue("model", k, Variant.From(v)).As<T>(); mayGod = kept("god", false); maySave = kept("save", false); guestAt = kept("at", guestAt); guestName = kept("name", ""); guestMoves = kept("moves", 200);
        var w = GetWindow(); var room = DisplayServer.ScreenGetUsableRect(); if (L.Phone) ReadyPhone(); else w.MinSize = (Vector2I)(new Vector2(900, 600) * screen);
        if (screen > 1 && !L.Phone) { w.Size = new Vector2I(Math.Min((int)(1360 * screen), room.Size.X), Math.Min((int)(860 * screen), room.Size.Y - (int)(30 * screen))); w.Position = room.Position + (room.Size - w.Size) / 2; }
        SetText(textSize); Directory.CreateDirectory(Folder); music.On = settings.GetValue("music", "on", true).AsBool(); music.Loud = (float)settings.GetValue("music", "loud", 0.5f); AddChild(music);
        ReadDetails(Godot.FileAccess.GetFileAsString("res://data/details.txt")); ReadScenes(Godot.FileAccess.GetFileAsString("res://data/scenes.txt")); Sim.Renumbered += Renumber;
        Build(); Fit(); StartScreen(); if (OS.GetCmdlineUserArgs().Length == 0 && kept("door", false)) OpenDoor(true);
        OS.LowProcessorUsageMode = OS.GetCmdlineUserArgs().Length == 0 || OS.HasFeature("mobile"); // draw only when something has changed; a tour draws all the time, but in an emulator of a phone that would leave no time for the world
        if (OS.GetCmdlineUserArgs().Length > 0) _ = Tour(OS.GetCmdlineUserArgs()).ContinueWith(t => { if (t.Exception != null) { GD.PrintErr(t.Exception.ToString()); GetTree().CallDeferred(SceneTree.MethodName.Quit); } });
    }
    /// <summary>The parts of the window, before anything stands in them.</summary>
    void Build()
    {
        SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect); Theme = L.MakeTheme();

        Put(map, 0, 0, 1, 1); map.SettlementPicked += s => { if (!busy && !GodPoint(s, Defs.NONE)) { Beside(); Open("sett", s); } }; map.ProvincePicked += v => { if (!busy && !GodPoint(Defs.NONE, v)) { Beside(); Open("prov", v); } };
        bar.AddThemeStyleboxOverride("panel", L.Box(L.Paper, 0, 14, 6)); AddChild(bar);
        AddChild(tools); Tools(); MakeGod();
        var box = L.Box(L.Paper, 0, 0, 0); box.ShadowColor = new Color(0, 0, 0, 0.18f); box.ShadowSize = 8; panel.AddThemeStyleboxOverride("panel", box); AddChild(panel);
        tabs.AddThemeConstantOverride("h_separation", 2); tabs.AddThemeConstantOverride("v_separation", 2);
        foreach (var (side, n) in new[] { ("margin_left", 18), ("margin_right", 20), ("margin_top", 4), ("margin_bottom", 30) }) page.AddThemeConstantOverride(side, n);
        scroll.AddChild(page); scroll.SizeFlagsVertical = SizeFlags.ExpandFill; if (L.Phone) BuildPhone(); else panel.AddChild(L.Column(0, L.Margin(tabs, 12, 10, 12, 6), scroll));
        Put(shield, 0, 0, 1, 1); Put(over, 0, 0, 1, 1); Put(start, 0, 0, 1, 1);
        toast.AddThemeStyleboxOverride("panel", L.Box(L.Ink, 10, 18, 11)); AddChild(toast); Resized += Fit;
    }
    void Put(Control c, float left, float top, float right, float bottom) { AddChild(c); c.AnchorLeft = left; c.AnchorTop = top; c.AnchorRight = right; c.AnchorBottom = bottom; }
    void KeepSettings() { if (OS.GetCmdlineUserArgs().Length > 0) return; /* a tour leaves the settings of whoever runs it alone */ var c = new ConfigFile(); c.SetValue("look", "text", textSize); c.SetValue("look", "language", Polish ? "pl" : "en"); c.SetValue("music", "on", music.On); c.SetValue("music", "loud", music.Loud); foreach (var (k, v) in new (string, Variant)[] { ("door", doorWanted), ("god", mayGod), ("save", maySave), ("at", guestAt), ("name", guestName), ("moves", guestMoves) }) c.SetValue("model", k, v); c.Save(SettingsFile); }
    /// <summary>Change the language, and write everything on the screen anew in it. What the journal already says stays as it was written.</summary>
    void Speak(bool polish) { Polish = polish; KeepSettings(); foreach (var c in tools.GetChildren()) { tools.RemoveChild(c); c.QueueFree(); } Tools(); if (start.Visible) StartScreen(); else Paint(); }
    Control Languages() => Keep(L.Labelled(Polish ? "Język" : "Language", L.Choice([(false, "English"), (true, "Polski")], Polish, v => Callable.From(() => { Shut(); Speak(v); }).CallDeferred())), "never");
    void SetText(float text) { textSize = text; float s = L.Phone ? PhoneScale(text) : DisplayServer.ScreenGetScale() * text; GetWindow().ContentScaleFactor = s; Portrait.Detail = Math.Max(2, s); }
    bool Wide => stack.Count > 0 || tab is "find" or "tree" or "market" or "world";
    void Fit()
    {
        if (L.Phone) { FitPhone(); return; }
        float w = Math.Min(Wide ? 620 : 540, Size.X * 0.62f);
        bar.Position = Vector2.Zero; bar.Size = new Vector2(Size.X, BarHeight); panel.Position = new Vector2(Size.X - w, BarHeight); panel.Size = new Vector2(w, Size.Y - BarHeight);
        map.OffsetTop = BarHeight; map.OffsetRight = -w; tools.Position = new Vector2(12, Size.Y - 54);
        if (god.Visible) FitGod(); toast.ResetSize(); toast.Position = new Vector2((Size.X - w - toast.Size.X) / 2, Size.Y - toast.Size.Y - 74);
    }

    // ---- changing the world
    /// <summary>Do something to the world away from the screen, then draw everything anew. The answer, if any, is shown for a moment.</summary>
    async Task Work(Func<string?> act, bool keep = true)
    {
        if (hand != null)
        {
            // for a player without a screen everything is done on the spot
            string? word; try { word = act(); Fate(); } catch (Exception x) { GD.PushError(x.ToString()); word = T("Something went wrong there."); }
            if (!string.IsNullOrEmpty(word)) Tell(word); if (G != null && (G.pending != null || G.dead != null)) { stack.Clear(); tab = "life"; } Paint(keep); if (god.Visible) GodPaint(); return;
        }
        if (busy) return;
        busy = true; shield.Visible = true; string? told = null;
        try { told = await Task.Run(act); }
        catch (Exception x) { GD.PushError(x.ToString()); told = T("Something went wrong there. Save under a new name if you go on."); }
        busy = running = false; shield.Visible = false; if (saveSoon) { saveSoon = false; if (Living) Autosave(); }
        if (!string.IsNullOrEmpty(told)) Tell(told); heard = G?.log.Count ?? 0;
        if (G != null && (G.pending != null || G.dead != null)) { stack.Clear(); tab = "life"; }
        Refresh(keep); if (god.Visible) GodPaint();
    }
    void Do(Func<string?> act) => _ = Work(act);
    void Refresh(bool keep = false) { if (hand != null) { Paint(keep); return; } map.Show(Snapshot.Take()); map.Home = Living ? Me().sett : -1; Paint(keep); }

    /// <summary>Let months pass, until something calls for the player.</summary>
    void Pass(int months)
    {
        if (busy) return;
        if (G?.pending != null) { stack.Clear(); tab = "life"; Paint(); Tell(T("Something needs your answer first.")); return; }
        if (G?.dead != null) return;
        if (Shared) { Here.left = months; Head(); return; } // the others have a say in it
        halt = false; running = true; Head();
        _ = Work(() =>
        {
            for (int k = 1; k <= months && !halt; k++)
            {
                if (G != null) { if (!Living || G.pending != null) break; Step(); } else WatchMonth();
                var (date, people) = (DateOf(Sim.month), Sim.live.Count); var shot = k % 3 == 0 && months > 3 ? Snapshot.Take() : null;
                Callable.From(() => { dateLabel.Text = date; peopleLabel.Text = T($"{Commas(people)} alive"); if (shot != null) map.Show(shot); }).CallDeferred();
                if (G != null && months > 1 && G.log.TakeLast(6).Any(l => l.m == Sim.month && (l.tone == "big" || l.tone == "bad" && G.war != 0))) break;
            }
            if (Living && G!.pending == null && Time.GetTicksMsec() - lastSave > 360000) Autosave();
            return null;
        }, tab != "life");
        if (Living && tab is not ("market" or "world")) { stack.Clear(); if (months > 1) tab = "life"; }
    }
    /// <summary>Numbers of people change when the long dead are dropped, so the open pages must follow.</summary>
    void Renumber()
    {
        int To(int i) => i >= 0 && i < Sim.remap!.Length ? Sim.remap[i] : -1;
        for (int k = stack.Count - 1; k >= 0; k--) if (stack[k].Kind is "person" or "journal") { int j = To(stack[k].Id); if (j < 0) stack.RemoveAt(k); else stack[k] = (stack[k].Kind, j); }
        reading = To(reading);
        godWho = To(godWho); found = (found.Total, found.Ids.Select(To).Where(i => i >= 0).ToList());
    }

    // ---- saving
    string SlotFile(int n) => Path.Combine(Folder, n == 0 ? "autosave.life" : $"slot{n}.life");
    static string SlotName(int n) => n == 0 ? T("Saved by itself") : T($"Place {n}");
    void Autosave()
    {
        if (saving is { IsCompleted: false }) return;
        lastSave = Time.GetTicksMsec(); var all = Saves.Copy(); var file = SlotFile(0); saving = Task.Run(() => { try { Saves.Write(file, all); } catch (IOException x) { GD.PushError(x.Message); } });
    }
    async void SaveMenu()
    {
        int n = await Ask(T("Save this world"), T("Choose a place. What was there before is replaced."), Enumerable.Range(1, 6).Select(k => (k, SlotName(k), Saves.Peek(SlotFile(k)) is { } h ? T($"{h.Who}, {h.Date}. Saved {h.When:d MMM yyyy, HH:mm}.") : T("Empty"), "", true)), -1); if (n < 0) return;
        await Work(() => { if (saving is { IsCompleted: false }) saving.Wait(); lastSave = Time.GetTicksMsec(); try { Saves.Save(SlotFile(n)); return T($"Saved in place {n}."); } catch (Exception x) when (x is IOException or UnauthorizedAccessException) { return T("The computer refused to store the world: ") + x.Message; } });
    }
    IEnumerable<(int, string, string, string, bool)> SavedWorlds() => Enumerable.Range(0, 7).Select(k => (k, Saves.Peek(SlotFile(k)))).Where(x => x.Item2 != null).OrderByDescending(x => x.Item2!.When).Select(x => (x.k, x.Item2!.Who, T($"{x.Item2.Date}, {Commas(x.Item2.People)} people. {SlotName(x.k)}, {x.Item2.When:d MMM yyyy, HH:mm}."), "", true));
    async void LoadMenu() { int n = await Ask(T("Open a saved world"), "", SavedWorlds(), -1); if (n >= 0) Begin(() => Saves.Load(SlotFile(n)), T("Opening the saved world.")); }

    // ---- the start
    void StartScreen()
    {
        ClearTable(); made = false; foreach (var c in start.GetChildren()) c.QueueFree(); start.Visible = true; god.Visible = false; tools.Visible = panel.Visible = bar.Visible = false;
        var back = new ColorRect { Color = L.Paper }; start.AddChild(back); back.SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);
        var art = new GridContainer { Columns = 5 }; art.AddThemeConstantOverride("h_separation", 0); art.AddThemeConstantOverride("v_separation", 0);
        for (int i = 0; i < 40; i++)
        {
            int id = i * 7919 + 13, cls = new[] { 2, 1, 7, 3, 6, 2, 4, 5, 3, 7 }[i % 10];
            var t = Portrait.Of(new Portrait.Sitter(id, id * 48271 >> 4 & 0x7eff, new[] { 34, 24, 52, 19, 41, 67, 30, 46, 11, 28 }[i * 3 % 10], i % 2 == 1, true, (i % 20) switch { 7 => 1, 11 => 2, 14 => 3, 18 => 4, _ => 0 }, i * 5 % 16, cls, new[] { 1, 23, 40, 13, 25, 2, 18, 27, 10, 42 }[i % 10], cls == 7 && i < 10 ? 3 : 0, 0, false), 128, false); art.AddChild(t);
        }
        var hold = new Control { ClipContents = true }; hold.AddChild(art); start.AddChild(hold); hold.AnchorBottom = 1; hold.AnchorRight = 0.44f; artHold = hold;
        var text = new ScrollContainer { HorizontalScrollMode = ScrollContainer.ScrollMode.Disabled, AnchorLeft = 0.44f, AnchorRight = 1, AnchorBottom = 1 }; start.AddChild(text); startText = text;
        var seed = new LineEdit { Text = new Random().Next(1, 9999).ToString(), CustomMinimumSize = new Vector2(0, 42) }; int size = L.Phone ? 150000 : 1000000, years = 5; var progress = L.Column(6); var saved = SavedWorlds().ToList();
        void world() => NewWorld(uint.TryParse(seed.Text, out uint v) ? Math.Max(1, v) : (uint)seed.Text.GetHashCode() | 1, size, years, y => Callable.From(() => Progress(years == 0 ? "" : T($"History begins. Year {y} of {years}, and {Commas(Sim.live.Count)} people are alive."))).CallDeferred(), ThePlan());
        var raising = T("Raising mountains, filling seas, founding towns, and bringing everyone into the world."); var make = L.Strong(T("Create the world"), () => Begin(world, raising));
        var own = L.Button(T("Make your own person"), () => Begin(world, raising, () => { draft = null; Open("make", 0); }));
        var learn = L.Button(T("Learn to play"), () => Begin(() => { world(); NewLife(Beginner()); Teach(1); }, raising));
        var form = L.Column(14, L.Title(T("A million lives"), L.Phone ? 46 : 68, L.Deep),
            L.Text(T("A medieval world with its own lands, crowns, faiths, markets, wars and plagues. Every person in it is born, works, loves, quarrels and dies on their own account. Pick any one of them and live their life. When it ends, go on as one of their children."), null, 20),
            L.Gap(4), saved.Count > 0 ? L.Row(10, L.Strong(T($"Continue: {saved[0].Item2}"), () => Begin(() => Saves.Load(SlotFile(saved[0].Item1)), T("Opening the saved world."))), saved.Count > 1 ? L.Button(T("Other saved worlds"), LoadMenu) : null) : null,
            PlanForm(L.Labelled(T("World number"), seed), L.Labelled(T("People"), L.Choice(L.Phone ? PhoneSizes() : [(1000000, T("About 1,000,000")), (400000, T("About 400,000")), (150000, T("About 150,000, for older computers"))], size, v => size = v)),
                L.Labelled(T("History before you arrive"), L.Choice([(0, T("Begin at once")), (5, T("5 years")), (25, T("25 years")), (100, T("100 years, and a long wait"))], years, v => years = v))),
            L.Flow(make, own, learn), L.Faint(T("“Learn to play” makes the same world and gives you a young person in it. A dozen short lessons show you how things work, and then the life is yours to go on with.")), progress, L.Gap(4), Languages(), MusicControls());
        make.SizeFlagsHorizontal = own.SizeFlagsHorizontal = learn.SizeFlagsHorizontal = SizeFlags.ShrinkBegin; if (saved.Count > 0) make.Text = T("Create a new world");
        text.AddChild(L.Phone ? L.Margin(form, 18, 16, 18, 30) : L.Margin(form, 56, 70, 60, 40)); if (L.Phone) FitPhone(); phase = L.Text("", null, 18); progress.AddChild(phase);
    }
    Label? phase;
    void Progress(string t) { if (t != "" && phase != null && IsInstanceValid(phase)) phase.Text = t; }

    /// <summary>Make or open a world, then show it.</summary>
    async void Begin(Action make, string word, Action? then = null)
    {
        if (busy) return;
        busy = true; if (!start.Visible) StartScreen(); ClearTable(); foreach (var b in start.FindChildren("*", "Button", true, false)) ((Button)b).Disabled = true; Progress(word); if (L.Phone) GetTree().CreateTimer(0.1).Timeout += () => { if (busy && phase != null && IsInstanceValid(phase)) (startText as ScrollContainer)?.EnsureControlVisible(phase); };
        try
        {
            byte[] land = []; await Task.Run(() => { if (saving is { IsCompleted: false }) saving.Wait(); make(); land = map.Paint(); });
            busy = false; made = true; map.Painted(land); start.Visible = false; tools.Visible = panel.Visible = bar.Visible = true; view = View.Page; stack.Clear(); godWho = godAt = Defs.NONE; found = (0, []); lastSave = Time.GetTicksMsec(); map.Marked = -1;
            foreach (var h in Sim.hands.Skip(1)) BoothFor(h); heard = G?.log.Count ?? 0; if (door is { Open: false } or null && doorWanted) OpenDoor(true);
            if (G != null) { tab = "life"; Refresh(); map.FlyTo(Me().sett, 5); } else ChooseLife(); then?.Invoke(); if (Shared) Tell(T("The AI players are resting. Wake them under Menu, Play together with AI."));
        }
        catch (Exception x)
        {
            GD.PushError(x.ToString()); busy = false; foreach (var b in start.FindChildren("*", "Button", true, false)) ((Button)b).Disabled = false;
            Progress(x is OutOfMemoryException ? L.Phone ? T("The phone ran out of memory. Choose a smaller number of people.") : T("This computer ran out of memory. Choose a smaller number of people.") : T("That did not work: ") + x.Message);
        }
    }
    void ChooseLife() { stack.Clear(); tab = "find"; found = Search(new Query { ageMin = 6, ageMax = 40, max = 12 }); Refresh(); }
    void Live(int i, Life? from = null) { stack.Clear(); tab = "life"; map.Marked = -1; _ = LiveNow(i, from); }
    async Task LiveNow(int i, Life? from) { await Work(() => { NewLife(i, from); return null; }, false); map.FlyTo(Me().sett, 5); }

    // ---- top bar and map tools
    void Head()
    {
        foreach (var c in bar.GetChildren()) { bar.RemoveChild(c); c.QueueFree(); }
        dateLabel = L.Text(DateOf(Sim.month), null, 22, L.Bold, false); peopleLabel = L.Text(T($"{Commas(Sim.live.Count)} alive"), L.Mute, 15, null, false); foreach (var l in new[] { dateLabel, peopleLabel }) l.HorizontalAlignment = HorizontalAlignment.Right;
        Control who;
        if (G != null)
        {
            var words = L.Column(-2, L.Text(Titled(G.id), null, 20, L.Bold, false), L.Text(G.dead == null ? T($"{AgeOf(Me())} years, {Coin(Money())}") : T($"{YearOf(Me().birth)} to {YearOf(G.dead.when)}"), L.Mute, 15, null, false)); words.Alignment = BoxContainer.AlignmentMode.Center;
            var card = new Card(L.Row(10, Portrait.Of(G.id, 46), words), () => Open("person", G!.id)) { Flat = true, SizeFlagsVertical = SizeFlags.Fill }; card.Inner.AddThemeConstantOverride("margin_top", 3); card.Inner.AddThemeConstantOverride("margin_left", 2); who = card;
        }
        else { var words = L.Column(-2, L.Text(T("A world without you"), null, 20, L.Bold, false), L.Text(T("Search for anyone and live their life"), L.Mute, 15, null, false)); words.Alignment = BoxContainer.AlignmentMode.Center; who = words; }
        var date = L.Column(-2, dateLabel, peopleLabel); date.Alignment = BoxContainer.AlignmentMode.Center; date.SizeFlagsHorizontal = SizeFlags.ShrinkEnd;
        var time = L.Row(6); time.SizeFlagsHorizontal = SizeFlags.ShrinkEnd; time.SizeFlagsVertical = SizeFlags.ShrinkCenter;
        if (running) { var stop = L.Strong(T("Stop"), () => halt = true); stop.CustomMinimumSize = new Vector2(120, 42); time.AddChild(stop); }
        else if (Shared && Here.left > 0) Waiting(time);
        else
        {
            bool can = G?.dead == null; time.AddChild(L.Strong(T("Month"), () => Pass(1), can)); time.AddChild(L.Button(T("Season"), () => Pass(3), can)); time.AddChild(L.Button(T("Year"), () => Pass(12), can));
            if (G == null) time.AddChild(L.Button(T("10 years"), () => Pass(120))); time.AddChild(L.Button(T("Menu"), Menu));
            if (guest != null) time.AddChild(L.Tint(L.Button(T("Stop the model"), guest.Stop), L.Red, L.Red, L.Paper));
        }
        if (L.Phone) { HeadPhone(who, date, time); return; }
        // while time passes the shield covers everything except this bar
        bar.AddChild(L.Row(18, who, date, time)); find.Visible = Living; shield.OffsetTop = running ? BarHeight : 0;
    }
    void Tools()
    {
        var pick = L.Choice(Enum.GetValues<MapMode>().Select(m => (m, ModeName(m))), MapMode.Realms, m => map.Mode = m); pick.CustomMinimumSize = new Vector2(190, 42); pick.TooltipText = T("What the colours show");
        find = L.Button(T("Find me"), () => { if (Living) map.FlyTo(Me().sett, 5); }); var row = new Control[] { pick, L.Button("+", () => map.ZoomMiddle(1.5f)), L.Button("−", () => map.ZoomMiddle(0.66f)), find, Keep(L.Button(T("Play god"), () => { if (!busy) { if (god.Visible) CloseGod(); else PlayGod(); } }), "god") };
        if (L.Phone) { pick.CustomMinimumSize = new Vector2(150, 42); pick.SizeFlagsHorizontal = SizeFlags.ShrinkBegin; row = [pick, find, row[4], Turner()]; }
        foreach (var c in row) { if (c is Button b) L.Tint(b, L.Paper, L.SoftHover, L.Ink); tools.AddChild(c); } if (L.Phone) return; row[1].TooltipText = T("Closer"); row[2].TooltipText = T("Farther"); tools.AddThemeConstantOverride("separation", 7);
    }
    static string ModeName(MapMode m) => m switch { MapMode.Land => T("Land"), MapMode.Crowding => T("How crowded it is"), MapMode.Bread => T("Price of grain"), MapMode.Pestilence => T("Plague"), _ => m.ToString() };

    // ---- telling and asking
    void Tell(string t, float longer = 1)
    {
        if (longer == 1) { told.Add(t); if (told.Count > 8) told.RemoveAt(0); }
        if (hand != null) return; fading?.Kill(); foreach (var c in toast.GetChildren()) { toast.RemoveChild(c); c.QueueFree(); }
        var l = L.Text(t, L.Paper, 18, L.Medium); l.CustomMinimumSize = new Vector2(Math.Min(Math.Min(460, Size.X - 60), 40 + L.Medium.GetStringSize(t, HorizontalAlignment.Left, -1, 18).X), 0); toast.AddChild(l);
        toast.Modulate = Colors.White; toast.Visible = true; Fit(); Callable.From(Fit).CallDeferred();
        fading = CreateTween(); fading.TweenInterval((2.4 + t.Length * 0.035) * longer); fading.TweenProperty(toast, "modulate:a", 0, 0.5); fading.TweenCallback(Callable.From(() => toast.Visible = false));
    }
    /// <summary>Put something in the middle of the window that must be dealt with first. Escape and "Cancel" call `shut`.</summary>
    void Dialog(Control content, Action shut, float width = 520) { Shut(); closeDialog = shut; Frame(over, content, () => closeDialog?.Invoke(), width); }
    void Frame(Control over, Control content, Action shut, float wide)
    {
        over.Visible = true; float width = wide; var dim = new ColorRect { Color = new Color(L.Ink, 0.55f) }; over.AddChild(dim); dim.SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);
        dim.GuiInput += e => { if (e is InputEventMouseButton { Pressed: true }) shut(); };
        var body = L.Phone ? L.Margin(content, 16, 16, 16, 18) : L.Margin(content, 24, 20, 24, 22); var roll = new ScrollContainer { HorizontalScrollMode = ScrollContainer.ScrollMode.Disabled, ScrollDeadzone = L.Phone ? 10 : 0 }; roll.AddChild(body);
        var frame = new PanelContainer(); frame.AddThemeStyleboxOverride("panel", L.Box(L.Paper, 16, 0, 0)); frame.AddChild(roll); over.AddChild(frame);
        void Place() { if (!IsInstanceValid(body)) return; float room = Size.Y - keyboard; width = Math.Min(wide, Size.X - 16); body.CustomMinimumSize = new Vector2(width, 0); float h = Math.Min(body.GetCombinedMinimumSize().Y, room - (L.Phone ? 24 : 60)); roll.CustomMinimumSize = new Vector2(width, h); frame.Size = new Vector2(width, h); frame.Position = (new Vector2(Size.X, room) - frame.Size) / 2; }
        body.MinimumSizeChanged += () => Callable.From(Place).CallDeferred(); Place(); Callable.From(Place).CallDeferred(); if (L.Phone) { Refit += Place; frame.TreeExiting += () => Refit -= Place; }
    }
    void Shut() { over.Visible = false; closeDialog = null; foreach (var c in over.GetChildren()) { over.RemoveChild(c); c.QueueFree(); } }
    /// <summary>Let the player choose from a list; `none` when they choose nothing.</summary>
    Task<T> Ask<T>(string title, string why, IEnumerable<(T Value, string Name, string Note, string Right, bool Can)> list, T none)
    {
        var done = new TaskCompletionSource<T>(); void end(T v) { Shut(); done.TrySetResult(v); } var all = list.ToList();
        var box = L.Column(7, L.Title(title), why != "" ? L.Faint(why) : null); foreach (var x in all) box.AddChild(Line(x.Name, x.Note, x.Right, () => end(x.Value), x.Can));
        if (all.Count == 0) box.AddChild(L.Text(Speech.T("There is nothing to choose from here."))); box.AddChild(L.Button(Speech.T("Cancel"), () => end(none))); Dialog(box, () => end(none)); return done.Task;
    }
    Task<string> AskWords(string title)
    {
        var done = new TaskCompletionSource<string>(); var word = new LineEdit { MaxLength = 40, CustomMinimumSize = new Vector2(0, 42) }; void end() { var t = word.Text; Shut(); done.TrySetResult(t); }
        word.TextSubmitted += _ => end(); Dialog(L.Column(12, L.Title(title), word, L.Strong(T("That is it"), end)), end, 420); word.GrabFocus(); return done.Task;
    }
    /// <summary>A line that can be pressed: what it is, a note below, and something at the right such as odds or a price.</summary>
    static Card Line(string name, string note, string right, Action act, bool can = true, bool strong = false)
    {
        var r = L.Text(right, strong ? L.Paper : L.Lapis, 17, L.Bold, false); r.SizeFlagsHorizontal = SizeFlags.ShrinkEnd; r.HorizontalAlignment = HorizontalAlignment.Right;
        var c = new Card(L.Row(12, L.Column(-1, L.Text(name, strong ? L.Paper : null, 18, L.Bold), note != "" ? L.Text(note, strong ? new Color(L.Paper, 0.85f) : L.Mute, 16) : null), right != "" ? r : null), act) { Disabled = !can };
        return c;
    }
    async void Menu()
    {
        if (busy) return;
        var size = L.Labelled(T("Size of the text"), L.Choice([(0.85f, T("Small")), (1f, T("Ordinary")), (1.15f, T("Large")), (1.35f, T("Very large"))], textSize, v => { SetText(v); KeepSettings(); }));
        var done = new TaskCompletionSource<string>(); void end(string s) { Shut(); done.TrySetResult(s); }
        Dialog(L.Column(9, L.Title(T("Menu")), L.Faint(T($"World {Sim.seed}. {Commas(Sim.live.Count)} people alive, and {Sim.years.Sum(y => y.births):N0} born since it began.")),
            L.Strong(T("Go on"), () => end("")), Keep(L.Button(T("Save this world"), () => end("save")), "save"), SavedWorlds().Any() ? Keep(L.Button(T("Open a saved world"), () => end("load")), "save") : null, Living && hand == null ? L.Button(T("Leave this life, and choose another"), () => end("leave")) : null,
            Living && LessonNow == 0 && BodyAge(Me()) >= 8 ? L.Button(T("Show me how to play"), () => end("teach")) : null, Keep(L.Button(T("New world"), () => end("new")), "save"), L.Phone ? null : Keep(L.Button(T("Play together with AI"), () => end("model")), "never"), L.Grid(L.Two, Keep(size, "never"), Languages()), L.Flow(MusicControls(), Keep(L.Link(T("Who made the music"), () => end("music")), "never")), L.Section(T("How it works")),
            L.Text(T("Time moves by the month. In each month you have time for two deeds, and your daily routine carries on besides. Choose deeds under Deeds, or open anyone under People to talk, court, trade blows or worse.")),
            L.Text(T("The number beside a choice is its chance of success, from your abilities, skills, renown and health.")),
            L.Text(T("Everyone else follows the same rules. They take trades by what pays, marry whom they like and can afford, move away from hunger, catch what is going round, and inherit. Rulers go to war for land, faith and lost claims, and the soldiers who die are real people from your villages.")),
            L.Text(T("When you die, you go on as one of your living children, or else a grandchild, niece, nephew, brother or sister.")),
            L.Text(L.Phone ? T("One finger moves the map, two bring it closer. Turn the phone on its side to see more of it. The back button takes you back. The game saves itself every few minutes, and whenever you leave it.") : T("Keys: M or space for a month, S for a season, Y for a year, Escape to go back, plus and minus for the map. The game saves itself every few minutes while you live a life."))), () => end(""), 560);
        switch (await done.Task)
        {
            case "model": Open("model", 0); break; case "music": Open("music", 0); break; case "save": SaveMenu(); break;
            case "load": LoadMenu(); break;
            case "leave": Leave(); ChooseLife(); break;
            case "teach": Teach(1); Turn("life"); break;
            case "new": if (await Ask(T("Leave this world?"), T("Anything since you last saved will be lost."), [(true, T("Start again with a new world"), "", "", true)], false)) StartScreen(); break;
        }
    }
    public override void _UnhandledKeyInput(InputEvent e)
    {
        if (hand != null || e is not InputEventKey { Pressed: true, Echo: false } k || !made || start.Visible || k.CtrlPressed || k.MetaPressed) return;
        if (k.Keycode == Key.Escape) { if (L.Phone) GoBack(); else if (closeDialog != null) closeDialog(); else if (running) halt = true; else if (!busy && god.Visible) CloseGod(); else if (!busy && stack.Count > 0) Back(); GetViewport().SetInputAsHandled(); return; }
        if (busy || over.Visible) return;
        switch (k.Keycode) { case Key.M or Key.Space: Pass(1); break; case Key.S: Pass(3); break; case Key.Y: Pass(12); break; case Key.Equal or Key.Plus or Key.KpAdd: map.ZoomMiddle(1.4f); break; case Key.Minus or Key.KpSubtract: map.ZoomMiddle(0.7f); break; default: return; }
        GetViewport().SetInputAsHandled();
    }

    /// <summary>For testing: walk through the screens and keep a picture of each. Arguments after "--": folder, seed, people.</summary>
    async Task Tour(string[] a)
    {
        var folder = a[0]; Directory.CreateDirectory(folder); dice = new Random(5);
        async Task Shot(string name) { RenderingServer.RenderLoopEnabled = false; for (int k = 0; k < 4; k++) { await ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame); if (map.Visible && map.Painting && map.IsVisibleInTree()) k = 0; } RenderingServer.RenderLoopEnabled = true; await ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame); QueueRedraw(); await ToSignal(RenderingServer.Singleton, RenderingServer.SignalName.FramePostDraw); GetViewport().GetTexture().GetImage().SavePng(Path.Combine(folder, name + ".png")); GD.Print(name); }
        async Task Rest() { RenderingServer.RenderLoopEnabled = false; do await ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame); while (busy); RenderingServer.RenderLoopEnabled = true; }
        Speak(a.ElementAtOrDefault(3) == "pl"); await Shot("00-start"); Begin(() => NewWorld(uint.Parse(a.ElementAtOrDefault(1) ?? "7"), int.Parse(a.ElementAtOrDefault(2) ?? "150000"), 3), T("Making a world.")); await Rest(); await Shot("01-choose");
        if (a.ElementAtOrDefault(4) == "map") { foreach (var m in new[] { MapMode.Realms, MapMode.Land }) { map.Mode = m; await Shot("5-" + m); } map.Mode = MapMode.Realms; await map.Tour(Shot); GetTree().Quit(); return; }
        if (a.ElementAtOrDefault(4) == "music") { await TourMusic(folder, Shot, Rest); GetTree().Quit(); return; }
        if (a.ElementAtOrDefault(4) == "phone") { await TourPhone(Shot, Rest); GetTree().Quit(); return; }
        if (a.ElementAtOrDefault(4) == "look") { await TourLook(Shot, Rest); GetTree().Quit(); return; }
        if (a.ElementAtOrDefault(4) == "lands") { await TourLands(Shot, Rest); GetTree().Quit(); return; }
        if (a.ElementAtOrDefault(4) == "table") { await TourTable(folder, Shot, Rest); GetTree().Quit(); return; }
        if (a.ElementAtOrDefault(4) is "door" or "gods") { await TourDoor(folder, Shot, Rest, a[4] == "gods"); GetTree().Quit(); return; }
        if (a.ElementAtOrDefault(4) == "new") { await TourNew(Shot, Rest); GetTree().Quit(); return; }
        // the tutorial, doing what each lesson asks
        await LiveNow(Beginner(), null); Teach(1); Turn("life");
        for (int n = 1; LessonNow > 0; n++)
        {
            await Shot($"0-lesson{n:00}");
            switch (n) { case 1: Open("person", G!.id); break; case 2: Pass(1); await Rest(); break; case 3: await Work(() => Answer(0)); break; case 4: G!.routine = "study"; break; case 5: await Work(() => DoAction("meet", default)); break; case 6: Open("person", G!.rel.Keys.First(Alive)); break; case 7: Act(deeds["trade"]); Shut(); break; case 9: Open("sett", Me().sett); break; }
            Paint(); if (n is 1 or 6 or 9) await Shot($"0-lesson{n:00}-tried"); if (LESSONS[n - 1].Done?.Invoke() == false) GD.PushError($"lesson {n} was not seen to be done"); Teach(n + 1); if (LessonNow > 0) Turn(LESSONS[LessonNow - 1].Tab);
        }
        Turn("life"); await Shot("0-lesson-over"); Leave();
        int i = Search(new Query { ageMin = 24, ageMax = 34, cls = [Defs.TOWN], married = true, livingChildren = true, max = 5 }).Ids[0]; Open("person", i); await Shot("02-person"); scroll.ScrollVertical = 700; await Shot("03-person-below");
        Live(i); await Rest(); await Shot("04-life"); for (int k = 0; k < 40 && Living && G!.pending == null; k++) { Pass(3); await Rest(); } await Shot("05-event");
        for (int k = 0; k < 30 && Living; k++) { if (G!.pending != null) { G.pending.opts[0].ask = ""; await Work(() => Answer(0)); } Pass(3); await Rest(); } if (G!.pending != null) await Work(() => Answer(0));
        foreach (var t in new[] { "life", "deeds", "folk", "tree", "market", "realm", "world", "find" }) { stack.Clear(); tab = t; Paint(); await Shot("1-" + t); }
        tab = "world"; foreach (var s in new[] { "realms", "wars", "figures", "followed" }) { sub = s; Paint(); await Shot("2-" + s); }
        if (Living) { Open("sett", Me().sett); await Shot("3-town"); Open("prov", S(Me().sett).prov); await Shot("3-land"); map.FlyTo(Me().sett, 14); await Shot("4-near"); map.FlyTo(Me().sett); }
        foreach (var m in Enum.GetValues<MapMode>()) { map.Mode = m; map.ZoomMiddle(0.05f); await Shot("5-" + m); } map.Mode = MapMode.Realms;
        await map.Tour(Shot);
        Menu(); await Shot("6-menu"); Shut(); Act(deeds["trade"]); await Shot("6-trades"); Shut();
        var file = Path.Combine(folder, "tour.life"); await Work(() => { Saves.Save(file); Step(); return null; }); Begin(() => Saves.Load(file), T("Opening the saved world.")); await Rest(); await Shot("6-opened");
        async Task End() { await Work(() => { Me().health = 1; for (int k = 0; k < 2400 && Living; k++) { if (G!.pending != null) Answer(G.pending.opts.Count - 1); if (Living) { Me().health = 1; Step(); } } return null; }); }
        if (Living) await End(); await Shot("7-ending");
        // a ruler, and then the heir
        if (G != null) Leave(); int king = Search(new Query { title = 3, ageMin = 30, livingChildren = true, max = 5 }).Ids[0]; Live(king); await Rest(); Turn("realm"); await Shot("8-crown"); Turn("deeds"); await Shot("8-deeds");
        Attack(Sim.realms.First(r => r.alive && Sim.provs.Any(v => v.realm == r.id && Sim.adj[v.id].Any(e => V(e.To).realm == Me().tid))).id, (id, x, aim) => Do(() => RealmAct(id, x, aim))); await Shot("8-war"); Shut();
        Act(deeds["buildx"]); await Shot("8-build"); Shut(); Act(deeds["edict"]); await Shot("8-edict"); Shut(); if (deeds["court"].When(Me())) { Act(deeds["court"]); await Shot("8-match"); Shut(); }
        await End(); if (G!.heirs.Count > 0) { Live(G.heirs[0], G); await Rest(); await Shot("9-heir"); Turn("tree"); scroll.ScrollVertical = 0; await Shot("9-family"); }
        GetTree().Quit();
    }
}
