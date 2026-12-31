namespace Lives.Ui;

using Godot;
using Lives.Engine;
using Lives.Play;
using static Lives.Play.Game;
using L = Lives.Ui.Look;

// The same window on a phone. Upright: who you are above, the page below it, then the buttons for time and the tabs. The map is a tab of its own,
// and whatever is pressed on it opens in the lower half. On its side: the page at the right and the map at the left, or the map alone.
public partial class Main
{
    enum View { Page, Map, Both }
    View view = View.Page; bool called, forced, turned, saveSoon; float keyboard; ulong lastBack; Rect2 Sheet; event Action? Refit;
    readonly PanelContainer clock = new(), nav = new(); readonly Control picker = new() { Visible = false }; Control? artHold, startText; ScrollContainer? strip; float typed; bool stood = true; Button? turner;
    const int HeadRoom = 66, ClockRoom = 56, NavRoom = 54;
    bool Tall => Size.Y >= Size.X;

    // ---- setting up
    /// <summary>How many points of the screen make one unit: as many as Android itself counts, since Godot's own scale is far too small there. Large text must still leave room for a page.</summary>
    static float PhoneScale(float text)
    {
        var w = DisplayServer.WindowGetSize(); float.TryParse(OS.GetEnvironment("LIVES_PHONE"), System.Globalization.CultureInfo.InvariantCulture, out float asked);
        return Math.Max(0.5f, Math.Min((asked > 0 ? asked : DisplayServer.ScreenGetDpi() / 160f) * text, Math.Min(w.X, w.Y) / 340f));
    }
    void ReadyPhone()
    {
        OnPhone = true; GetTree().QuitOnGoBack = false; DisplayServer.ScreenSetKeepOn(false); L.Pick = PickFrom; GetTree().NodeAdded += Soften;
        GetWindow().SizeChanged += () => { SetText(textSize); KeepDrawing(); };
    }
    int drawing;
    /// <summary>The game draws only when something changes, but Android throws away the first pictures after the screen turns or the game comes back. So it draws without a pause for a moment.</summary>
    async void KeepDrawing()
    {
        if (OS.GetCmdlineUserArgs().Length > 0) return;
        int mine = ++drawing; ulong until = Time.GetTicksMsec() + 2000; OS.LowProcessorUsageMode = false;
        for (int n = 0; n < 20 || Time.GetTicksMsec() < until; n++) { await ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame); if (mine != drawing || !IsInsideTree()) return; }
        OS.LowProcessorUsageMode = true;
    }
    /// <summary>A finger that starts on a button must still be able to move the page, so controls let through what they do not use.</summary>
    static void Soften(Node n) { if (n is Control { MouseFilter: MouseFilterEnum.Stop } c and not (WorldMap or ScrollContainer or Godot.Range)) c.MouseFilter = MouseFilterEnum.Pass; }
    void BuildPhone()
    {
        scroll.ScrollDeadzone = 10; scroll.FollowFocus = false; page.AddThemeConstantOverride("margin_left", 14); page.AddThemeConstantOverride("margin_right", 14); page.AddThemeConstantOverride("margin_top", 10); panel.AddChild(scroll);
        clock.AddThemeStyleboxOverride("panel", L.Box(L.Paper, 0, 10, 7)); nav.AddThemeStyleboxOverride("panel", L.Box(L.Soft, 0, 6, 6)); var strip = new ScrollContainer { VerticalScrollMode = ScrollContainer.ScrollMode.Disabled, HorizontalScrollMode = ScrollContainer.ScrollMode.ShowNever, ScrollDeadzone = 10 }; this.strip = strip;
        strip.AddChild(tabs); nav.AddChild(strip); AddChild(nav); tools.MouseFilter = MouseFilterEnum.Ignore; tools.MinimumSizeChanged += () => Callable.From(Fit).CallDeferred(); // its height is known only once its buttons have been laid out
        Callable.From(() => { AddChild(clock); Put(picker, 0, 0, 1, 1); MoveChild(clock, shield.GetIndex() + 1); clock.Visible = false; Fit(); }).CallDeferred(); // the button that stops time stands above the shield
    }
    /// <summary>Worlds that fit into this phone. A million people take about 2 GB.</summary>
    static IEnumerable<(int, string)> PhoneSizes()
    {
        long gb = MemoryOf() >> 20; yield return (60000, T("About 60,000, the quickest")); yield return (150000, T("About 150,000"));
        if (gb >= 5) yield return (400000, T("About 400,000, for strong phones")); if (gb >= 10) yield return (1000000, T("About 1,000,000, and long waits"));
    }

    /// <summary>The memory of the phone in kilobytes, or 0 when it will not say. Godot does not know it on Android.</summary>
    static long MemoryOf() { try { return long.Parse(File.ReadLines("/proc/meminfo").First().Split(' ', StringSplitOptions.RemoveEmptyEntries)[1]); } catch (Exception) { return 0; } }

    // ---- where things stand
    static void Seat(Control c, Rect2 r) { c.Position = r.Position; c.Size = r.Size; }
    void FitPhone()
    {
        if (stood != Tall) { stood = Tall; if (!start.Visible) Callable.From(Head).CallDeferred(); }
        FitStart(); var room = FitBars(); FitPage(room); toast.ResetSize(); toast.Position = new Vector2((Size.X - toast.Size.X) / 2, Math.Max(8, room.End.Y - toast.Size.Y - 14)); shield.OffsetTop = 0; Refit?.Invoke();
    }
    bool Typing => keyboard > 0;
    /// <summary>Does the map take the whole room?</summary>
    bool MapAlone => view == View.Map || god.Visible;
    /// <summary>The start screen: the faces above the text, or at the left of it.</summary>
    void FitStart()
    {
        if (!IsInstanceValid(artHold) || !IsInstanceValid(startText)) return; bool tall = Tall;
        artHold!.AnchorRight = tall ? 1 : 0.3f; artHold.AnchorBottom = tall ? 0 : 1; artHold.OffsetBottom = tall ? 128 : 0; artHold.Visible = !Typing || !tall;
        startText!.AnchorLeft = tall ? 0 : 0.3f; startText.OffsetTop = tall && !Typing ? 128 : 0; startText.OffsetBottom = -keyboard;
    }
    /// <summary>The bars above and below, and the room they leave. While somebody types, the page gets all there is.</summary>
    Rect2 FitBars()
    {
        float w = Size.X, h = Size.Y - keyboard; bool foot = !start.Visible && !Typing; nav.Visible = foot; clock.Visible = foot && Tall; bar.Visible = foot && (Tall || !MapAlone || running);
        float top = bar.Visible ? HeadRoom : 0, low = h - (foot ? NavRoom : 0) - (clock.Visible ? ClockRoom : 0);
        Seat(bar, new(0, 0, w, HeadRoom)); Seat(nav, new(0, h - NavRoom, w, NavRoom)); Seat(clock, new(0, low, w, ClockRoom)); return new(0, top, w, low - top);
    }
    /// <summary>The page and the map in the room between the bars: one of them alone, or both side by side.</summary>
    void FitPage(Rect2 all)
    {
        Rect2 first, second; if (Tall) { float half = MathF.Round(all.Size.Y * 0.42f); first = new(all.Position, all.Size.X, half); second = new(0, all.Position.Y + half, all.Size.X, all.Size.Y - half); }
        else { float half = MathF.Round(all.Size.X * 0.46f); first = new(all.Position, half, all.Size.Y); second = new(half, all.Position.Y, all.Size.X - half, all.Size.Y); }
        bool playing = !start.Visible, split = god.Visible || view == View.Both || !Tall && view == View.Page; Sheet = Typing ? new(0, 0, Size.X, Size.Y - keyboard) : second;
        panel.Visible = playing && !MapAlone; Seat(panel, Typing || !split ? all : second); map.Visible = playing && !Typing && (MapAlone || split); FitMap(split ? first : all); if (god.Visible) FitGod();
    }
    void FitMap(Rect2 seen)
    {
        map.OffsetLeft = seen.Position.X; map.OffsetTop = seen.Position.Y; map.OffsetRight = seen.End.X - Size.X; map.OffsetBottom = seen.End.Y - Size.Y; tools.Visible = map.Visible && (!Tall || MapAlone);
        if (IsInstanceValid(turner)) { turner!.Visible = turned || Tall; turner.Text = turned ? T("Turn back") : T("Turn the map"); }
        tools.Size = new Vector2(seen.Size.X - 20, 0); float deep = tools.GetCombinedMinimumSize().Y; Seat(tools, new(10, seen.End.Y - deep - 10, seen.Size.X - 20, deep));
    }
    void HeadPhone(Control who, Control date, HBoxContainer time)
    {
        find.Visible = Living; who.SizeFlagsHorizontal = SizeFlags.ExpandFill; dateLabel.AddThemeFontSizeOverride("font_size", 17); foreach (var c in clock.GetChildren()) { clock.RemoveChild(c); c.QueueFree(); }
        foreach (var l in who.FindChildren("*", "Label", true, false).Cast<Label>()) { l.ClipText = true; l.TextOverrunBehavior = TextServer.OverrunBehavior.TrimEllipsis; }
        if (Tall && G == null && !running && time.GetChildCount() > 3) { var c = time.GetChild(1); time.RemoveChild(c); c.QueueFree(); }
        foreach (var b in time.GetChildren().Cast<Control>()) { if (Tall) b.SizeFlagsHorizontal = SizeFlags.ExpandFill; }
        if (Tall) { bar.AddChild(L.Row(10, who, date)); time.SizeFlagsHorizontal = SizeFlags.ExpandFill; clock.AddChild(time); } else bar.AddChild(L.Row(12, who, date, time));
        foreach (var b in time.GetChildren()) if (b is Button k) Narrow(k, 8);
    }
    /// <summary>The tab that is open must be in sight in the row of tabs.</summary>
    void ShowTab(Control b) => Callable.From(() => { if (IsInstanceValid(b) && b.IsInsideTree()) strip!.EnsureControlVisible(b); }).CallDeferred();
    static void Narrow(Button b, int margin) { foreach (var s in new[] { "normal", "hover", "pressed", "disabled" }) { if (b.GetThemeStylebox(s).Duplicate() is not StyleBoxFlat box) continue; box.ContentMarginLeft = box.ContentMarginRight = margin; b.AddThemeStyleboxOverride(s, box); } }

    // ---- the page and the map
    /// <summary>Before a page is written: something that needs an answer, or places numbered on the map, decide what must be seen.</summary>
    void PhoneView()
    {
        bool call = G?.pending != null || G?.dead != null; if (call && !called) view = View.Page; called = call;
        bool spots = SpotsShown().Count > 0; if (spots && view == View.Page) { view = View.Both; forced = true; } else if (!spots && forced) { forced = false; if (view == View.Both) view = View.Page; }
        if (view == View.Both && stack.Count == 0) view = View.Page;
    }
    Button MapTab()
    {
        bool here = view == View.Map; var b = L.Button(T("Map"), () => { if (god.Visible) return; stack.Clear(); view = View.Map; Paint(); }); b.CustomMinimumSize = new Vector2(0, 38);
        L.Tint(b, here ? L.Deep : L.Soft, here ? L.DeepHover : L.SoftHover, here ? L.Paper : L.Ink); Narrow(b, 11); if (here) ShowTab(b); return b;
    }
    Control PhoneBack(Button back, string kind, int id)
    {
        Button? other = null; if (view == View.Both && Tall) other = L.Button(T("Whole page"), () => { view = View.Page; forced = false; Paint(true); });
        else if (view == View.Page && kind is "sett" or "prov" && view == View.Page) other = L.Button(T("Show on the map"), () => { view = View.Both; Paint(); map.FlyTo(kind == "sett" ? id : V(id).town, 9); });
        return L.Flow(back, other);
    }
    /// <summary>From the map a press opens a page beside it.</summary>
    void Beside() { if (L.Phone && view == View.Map) view = View.Both; }
    /// <summary>For those who keep their phone from turning by itself.</summary>
    Button Turner() { var b = L.Button(T("Turn the map"), () => TurnScreen(!turned)); return turner = b; }
    void TurnScreen(bool side) { turned = side; DisplayServer.ScreenSetOrientation(side ? DisplayServer.ScreenOrientation.SensorLandscape : Tall ? DisplayServer.ScreenOrientation.Sensor : DisplayServer.ScreenOrientation.SensorPortrait); if (!side) GetTree().CreateTimer(1.5).Timeout += () => { if (!turned) DisplayServer.ScreenSetOrientation(DisplayServer.ScreenOrientation.Sensor); }; }

    // ---- fingers and keys
    void PickFrom(OptionButton o)
    {
        void shut() { picker.Visible = false; foreach (var c in picker.GetChildren()) { picker.RemoveChild(c); c.QueueFree(); } }
        shut(); var box = L.Column(5); Card? now = null;
        for (int k = 0; k < o.ItemCount; k++) { int n = k; bool on = o.Selected == k; var c = Line(o.GetItemText(k), "", on ? "✓" : "", () => { shut(); if (!IsInstanceValid(o)) return; o.Selected = n; o.EmitSignal(OptionButton.SignalName.ItemSelected, n); }); if (on) now = c; box.AddChild(c); }
        box.AddChild(L.Button(T("Cancel"), shut)); Frame(picker, box, shut, 440); picker.MoveToFront();
        if (now != null) GetTree().CreateTimer(0.05).Timeout += () => { if (IsInstanceValid(now) && now.IsInsideTree()) { Node p = now; while (p is not (null or ScrollContainer)) p = p.GetParent(); (p as ScrollContainer)?.EnsureControlVisible(now); } };
    }
    /// <summary>The keyboard covers the lower part of the screen, so everything moves up while it is there.</summary>
    void WatchKeyboard()
    {
        float k = DisplayServer.HasFeature(DisplayServer.Feature.VirtualKeyboard) ? DisplayServer.VirtualKeyboardGetHeight() / GetWindow().ContentScaleFactor : 0; if (typed > 0) k = typed; if (Math.Abs(k - keyboard) < 1) return; keyboard = k; Fit();
        if (k > 0) Callable.From(() => { if (GetViewport().GuiGetFocusOwner() is LineEdit e) { Node p = e; while (p is not (null or ScrollContainer)) p = p.GetParent(); (p as ScrollContainer)?.EnsureControlVisible(e); } }).CallDeferred();
    }
    /// <summary>The back button closes what is on top, then goes back page by page. Twice at the end leaves the game, saved.</summary>
    void GoBack()
    {
        if (picker.Visible) { picker.Visible = false; foreach (var c in picker.GetChildren()) { picker.RemoveChild(c); c.QueueFree(); } return; }
        if (closeDialog != null) { closeDialog(); return; } if (running) { halt = true; return; } if (busy) return;
        if (!start.Visible) { if (god.Visible) { CloseGod(); return; } if (turned) { TurnScreen(false); return; } if (stack.Count > 0) { Back(); return; } if (view != View.Page) { view = View.Page; Paint(); return; } if (G != null && tab != "life") { Turn("life"); return; } }
        if (!start.Visible && Time.GetTicksMsec() - lastBack > 3000) { lastBack = Time.GetTicksMsec(); Tell(T("Press back once more to leave. Your life will be saved.")); return; }
        if (!start.Visible && Living) { saving?.Wait(); Autosave(); saving?.Wait(); } GetTree().Quit();
    }
    public override void _Notification(int what)
    {
        if (what == NotificationApplicationResumed && L.Phone && IsNodeReady()) KeepDrawing();
        if (!L.Phone || hand != null) return; if (what == NotificationWMGoBackRequest) GoBack();
        // the system may end the game at any time once it is out of sight
        else if (what == NotificationApplicationPaused) { halt = true; if (busy) saveSoon = true; else if (made && Living) Autosave(); }
    }
    /// <summary>For testing: says which page is too wide for the phone.</summary>
    void Overflow(Control body) { if (OS.GetCmdlineUserArgs().Length == 0) return; float room = Math.Min(Size.X, Size.Y) - 28, need = body.GetCombinedMinimumSize().X; if (need > room + 0.5f) { GD.Print($"TOO WIDE {need:0} of {room:0}: {tab} {(stack.Count > 0 ? stack[^1].Kind : sub)}"); foreach (var c in body.GetChildren().Cast<Control>()) if (c.GetCombinedMinimumSize().X > room) GD.Print($"   {c.GetType().Name} {c.GetCombinedMinimumSize().X:0}: {string.Join(" | ", c.FindChildren("*", "Label", true, false).Cast<Label>().Take(8).Select(l => l.Text.Length > 20 ? l.Text[..20] : l.Text))}"); } }

    /// <summary>For testing: the pages upright and on their side.</summary>
    async Task TourPhone(Func<string, Task> shot, Func<Task> rest) { await TourStart(shot, rest); await TourLife(shot, rest); await TourCrown(shot, rest); }
    async Task Frames(int n) { for (int k = 0; k < n; k++) await ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame); }
    async Task Both(Func<string, Task> shot, string n) { var up = GetWindow().Size; await shot(n); GetWindow().Size = new Vector2I(up.Y, up.X); await Frames(6); await shot(n + "-side"); GetWindow().Size = up; await Frames(6); }
    async Task Low(Func<string, Task> shot, string n) { await shot(n); int h = (int)scroll.Size.Y - 40; for (int k = 1; k < 4 && scroll.ScrollVertical + 1 >= (k - 1) * h; k++) { scroll.ScrollVertical = k * h; await shot($"{n}-{k}"); } }
    static void Calm() { while (G?.pending != null) Answer(G.pending.opts.Count - 1); }
    async Task Finger(Vector2 a, bool on) { Input.ParseInputEvent(new InputEventScreenTouch { Position = a, Pressed = on }); await Frames(3); }
    async Task Tap(Vector2 a) { await Finger(a, true); await Finger(a, false); }
    async Task Fling(Vector2 a, Vector2 b) { await Finger(a, true); for (int k = 1; k <= 6; k++) { Input.ParseInputEvent(new InputEventScreenDrag { Position = a.Lerp(b, k / 6f), Relative = (b - a) / 6 }); await Frames(1); } await Finger(b, false); }
    Vector2 Spot(Control c) => c.GetGlobalRect().GetCenter() * GetWindow().ContentScaleFactor;
    async Task TourStart(Func<string, Task> shot, Func<Task> rest)
    {
        StartScreen(); busy = true; Progress(T("Making a world.")); (startText as ScrollContainer)!.ScrollVertical = 0; await Frames(4); (startText as ScrollContainer)!.EnsureControlVisible(phase!); await shot("p00-making"); busy = false; made = true; start.Visible = false; panel.Visible = true; ChooseLife();
        await Low(shot, "p01-find"); Open("make", 0); await Low(shot, "p02-make"); stack.Clear();
        int i = Search(new Query { ageMin = 20, ageMax = 45, married = true, max = 5 }).Ids[0]; Open("person", i); await Low(shot, "p03-person"); await LiveNow(i, null); await rest(); Turn("life");
        // fingers: a drag that starts on a button moves the page and presses nothing; a tap presses
        RenderingServer.RenderLoopEnabled = true; int before = stack.Count; var some = page.FindChildren("*", "Button", true, false).Cast<Button>().First(b => b.Text == T("Hair, clothes and headwear")); await Fling(Spot(some), Spot(some) - new Vector2(0, 300)); GD.Print($"drag from a button: scrolled {scroll.ScrollVertical}, opened {stack.Count - before} (want more than 0, and 0)");
        await Frames(90); scroll.ScrollVertical = 0; await Frames(5); await Tap(Spot(some)); GD.Print($"tap: opened {stack.Count - before} (want 1)");
        await Low(shot, "p04-mirror"); stack.Clear(); Paint(); var pick = page.FindChildren("*", "OptionButton", true, false).Cast<OptionButton>().First(); scroll.EnsureControlVisible(pick); await shot("p04-before"); RenderingServer.RenderLoopEnabled = true; await Tap(Spot(pick)); GD.Print($"list open: {picker.Visible} (want True)"); await shot("p05-list"); GoBack();
    }
    async Task TourLife(Func<string, Task> shot, Func<Task> rest)
    {
        for (int k = 0; k < 40 && Living && G!.pending == null; k++) { Pass(1); await rest(); } await Both(shot, "p06-event"); Calm(); Teach(2); Turn("life"); await Low(shot, "p07-lesson"); Teach(0);
        foreach (var t in new[] { "life", "deeds", "folk", "tree", "market", "realm", "world" }) { Turn(t); if (t is "life" or "market") await Low(shot, "p1-" + t); else await shot("p1-" + t); } foreach (var s in new[] { "realms", "wars", "faiths", "figures" }) { sub = s; Paint(); await shot("p1-world-" + s); }
        view = View.Map; Paint(); map.FlyTo(Me().sett, 5); await Both(shot, "p2-map"); RenderingServer.RenderLoopEnabled = true; var mid = map.GetGlobalRect().GetCenter() * GetWindow().ContentScaleFactor; await Tap(mid); GD.Print($"tap on the map: opened {stack.Count} (want 1), {view}"); await Both(shot, "p2-place");
        view = View.Map; stack.Clear(); Paint(); PlayGod(); await Both(shot, "p2-god"); PlayGod(G!.id); await shot("p2-god-me"); CloseGod(); view = View.Page; Menu(); await Both(shot, "p3-menu"); Shut(); Calm(); G!.acts = 2; Act(deeds["trade"]); await shot("p3-trades"); Shut(); typed = 300; Turn("find"); await shot("p3-typing"); typed = 0; Turn("life"); await Both(shot, "p3-side");
        Tell(T("The computer refused to store the world: ") + "test"); await shot("p3-toast"); running = true; Head(); Fit(); await shot("p3-running"); running = false; Leave();
    }
    async Task TourCrown(Func<string, Task> shot, Func<Task> rest)
    {
        int king = Search(new Query { title = 3, ageMin = 30, livingChildren = true, max = 5 }).Ids[0]; await LiveNow(king, null); await rest(); Calm(); Me().wealth = 1e6; Turn("realm"); await Low(shot, "p4-crown"); scroll.ScrollVertical = 2600; await shot("p4-rivals"); Turn("deeds"); await shot("p4-deeds");
        Attack(Sim.realms.First(r => r.alive && Sim.provs.Any(v => v.realm == r.id && Sim.adj[v.id].Any(e => V(e.To).realm == Me().tid))).id, (id, x, aim) => Do(() => RealmAct(id, x, aim))); await shot("p4-war"); Shut(); foreach (var k in new[] { "capital", "crest", "troops", "works", "office" }) { stack.Clear(); Open(k, k == "works" ? -1 : 0); await Low(shot, "p5-" + k); } stack.Clear(); Turn("life");
        G!.pending = new SceneData { title = T("Battle"), text = "…", mine = new(Me().tid, 1200, 70), foe = new(Sim.realms.First(r => r.alive && r.id != Me().tid).id, 1100, 40), opts = [new Opt { t = T("So be it"), f = _ => "" }] }; Paint(); await shot("p6-battle"); G.pending = null; Open("faith", Me().faith); await shot("p6-faith"); stack.Clear();
        await Work(() => { Me().health = 1; for (int k = 0; k < 2400 && Living; k++) { if (G!.pending != null) Answer(G.pending.opts.Count - 1); if (Living) { Me().health = 1; Step(); } } return null; }); await Both(shot, "p7-ending");
        if (Sim.BattleCount > 0) { Open("battle", 0); await shot("p7-battle"); } if (Sim.WarCount > 0) { stack.Clear(); Open("war", 0); await shot("p7-war"); }
    }
}
