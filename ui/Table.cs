namespace Lives.Ui;

using System.Text.Json.Nodes;
using Godot;
using Lives.Engine;
using Lives.Play;
using static Lives.Engine.Defs;
using static Lives.Play.Game;
using static Lives.Play.Words;
using L = Lives.Ui.Look;

// Several players at one table. The person at the screen has this window. Every other player has a window of their own, which is never shown:
// the same pages and the same buttons, read to them in words. Time is shared, and a month passes when everybody is ready for it.
public partial class Main
{
    /// <summary>The player whose window this is, when it is not the one on the screen; and the window on the screen.</summary>
    Hand? hand; Main? host;
    /// <summary>The windows of the other players, those who play from within the game, and their keys, which are never stored.</summary>
    readonly Dictionary<Hand, Main> booths = new(); readonly Dictionary<Hand, Guest> guests = new(); readonly Dictionary<Hand, string> keys = new();
    ulong lastCall; bool promised, hurry, keepGoing; (int Month, bool Pending, bool Dead, bool Polish, int Id) drawn; int heard; string waitingFor = "", askedOf = ""; int picked = NONE;
    bool Table => hand != null || Shared;

    // ---- windows for the others
    void ReadyBooth()
    {
        Build(); Sim.Renumbered += Renumber; start.Visible = map.Visible = false; map.SetProcess(false); made = true; tab = "life";
    }
    public override void _ExitTree() => Sim.Renumbered -= Renumber;
    Main BoothFor(Hand h)
    {
        if (booths.TryGetValue(h, out var b)) return b; b = new Main { hand = h, host = this, Name = "Booth" };
        var view = new SubViewport { Size = new Vector2I(1280, 800), RenderTargetUpdateMode = SubViewport.UpdateMode.Disabled, GuiDisableInput = true, Disable3D = true }; AddChild(view); Sim.For(h, () => view.AddChild(b)); return booths[h] = b;
    }
    void ClearTable() { foreach (var g in guests.Values) g.Stop(); guests.Clear(); keys.Clear(); foreach (var b in booths.Values) b.GetParent().QueueFree(); booths.Clear(); picked = NONE; hurry = keepGoing = false; }
    /// <summary>Everything is drawn without pictures for those who only read, and only when something has changed.</summary>
    void Redraw(bool always = false)
    {
        var now = (Sim.month, G?.pending != null, G?.dead != null, Polish, G?.id ?? NONE); if (!always && now == drawn) return;
        if (now.Item2 && !drawn.Pending || now.Item3 && !drawn.Dead) { stack.Clear(); tab = "life"; if (over.Visible) closeDialog?.Invoke(); } if (G == null && tab != "world" && stack.Count == 0) { tab = "find"; if (found.Total == 0) found = Search(new Query { ageMin = 14, ageMax = 40, max = 12 }); }
        Paint();
    }
    /// <summary>What a program asks for a certain seat; 0 is the window on the screen.</summary>
    Task<Reply> UseSeat(int number, string name, JsonObject a) => number == 0 ? UseTool(name, a) : booths.FirstOrDefault(b => At(b.Key).number == number).Value is { } w ? w.UseTool(name, a) : Task.FromResult(new Reply("Nobody has this seat any more. The player of the game can give out a new one.", null, true));

    // ---- shared time
    static new bool Ready(Hand h) { var s = At(h); return s.idle || s.life is not { } g || g.dead == null && g.pending == null && s.left > 0; }
    readonly Dictionary<Hand, (int Month, int Done)> began = [];
    /// <summary>A model that has made sixty moves in one month is going round in circles, and nobody has to wait for it.</summary>
    bool Dawdles(Hand h)
    {
        if (!guests.TryGetValue(h, out var g)) return false;
        if (!began.TryGetValue(h, out var b) || b.Month != Sim.month || b.Done > g.Done) began[h] = b = (Sim.month, g.Done);
        return g.Done - b.Done > 60;
    }
    static string NameFor(Hand h) => At(h).life is { } g ? NameOf(g.id) : T("somebody");
    /// <summary>Say that these months may pass, and wait until they have. `patience` is in milliseconds; whoever asks from another program is not left hanging.</summary>
    async Task<string?> WaitTurn(int months, ulong patience)
    {
        var s = Here; if (promised && s.left == 0) { promised = false; return null; } s.left = Math.Max(s.left, months); promised = true; if (hand == null) Head(); ulong from = Time.GetTicksMsec();
        while (s.left > 0) { lastCall = Time.GetTicksMsec(); if (lastCall - from > patience) return T("The others are not ready yet:") + " " + string.Join(", ", Sim.hands.Where(h => h != Sim.Mine && !Ready(h)).Select(NameFor)) + ". " + "Use `wait` again."; await ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame); }
        await Settled(); promised = false; return null;
    }
    public override void _Process(double delta)
    { if (L.Phone) WatchKeyboard();
        if (hand == null && !busy) music.Feel(MoodNow);
        if (hand != null || !made || start.Visible) return; if (busy) return;
        if (G is { dead: null }) { Fate(); if (G.dead != null) { Turn("life"); return; } }
        if (!Shared) { if (waitingFor != "") { waitingFor = ""; Head(); } return; }
        foreach (var (h, b) in booths) if (!guests.ContainsKey(h) && !At(h).idle && Time.GetTicksMsec() - b.lastCall > 300000) At(h).idle = true; // the other program has gone away
        if (G != null && G.log.Count != heard)
        {
            // somebody has said or done something to the person at the screen
            var l = G.log.LastOrDefault(); bool news = G.log.Count > heard; heard = G.log.Count; if (news && l != null) Tell(l.t, 1.6f);
            if (!over.Visible && GetViewport().GuiGetFocusOwner() is not LineEdit) { if (G.pending != null) Turn("life"); else Paint(true); }
        }
        var late = Here.left > 0 ? Sim.hands.Where(h => h != Sim.hands[0] && !Ready(h) && !Dawdles(h)).ToList() : []; var names = Here.left > 0 ? string.Join(", ", late.Select(NameFor)) : ""; if (Here.left > 0 && names == "") names = " ";
        if (names != waitingFor) { waitingFor = names; Head(); } if (Here.left < 1) { hurry = false; return; } if (late.Count > 0 && !hurry) return;
        if (G?.pending != null || G?.dead != null) { Here.left = 0; return; }
        bool more = Here.left > 1; running = true; Head();
        _ = Work(() => { StepAll(); if (more && G != null && G.log.TakeLast(6).Any(l => l.m == Sim.month && (l.tone is "big" or "word" || l.tone == "bad" && G.war != 0))) Here.left = 0; if (Living && G!.pending == null && Time.GetTicksMsec() - lastSave > 360000) Autosave(); return null; }, true);
    }
    /// <summary>What stands in the top bar while the others make up their minds.</summary>
    void Waiting(HBoxContainer time)
    {
        var l = L.Text(waitingFor.Trim() == "" ? "" : T("Waiting for") + " " + waitingFor, L.Mute, 16, null, false); l.VerticalAlignment = VerticalAlignment.Center; l.SizeFlagsVertical = SizeFlags.Fill; time.AddChild(l);
        time.AddChild(L.Button(T("Do not wait"), () => hurry = true)); time.AddChild(L.Strong(T("Stop"), () => { Here.left = 0; Head(); }));
    }

    // ---- who sits where
    static readonly (string Id, string Name)[] WHO = [("town", "Somebody from my town"), ("kin", "Somebody of my family"), ("ruler", "A ruler"), ("lord", "A lord or a lady"), ("any", "Anybody")]; string whom = "town";
    int FindSomeone(string kind)
    {
        var l = kind switch
        {
            "kin" when G != null => Children(G.id).Concat(Siblings(G.id)).Append(Me().spouse).Append(Me().mother).Append(Me().father), "town" when G != null => Sim.live.Where(i => P(i).sett == Me().sett),
            "ruler" => Sim.realms.Where(r => r.alive).Select(r => r.ruler), "lord" => Sim.provs.Select(v => v.lord), _ => Sim.live,
        };
        // somebody young and well, if there is one, has the most to live for
        var fit = l.Where(i => Alive(i) && Sim.HandOf(i) == null && i != G?.id && BodyAge(P(i)) is >= 16 and < 55).Distinct().ToList(); if (fit.Where(i => BodyAge(P(i)) < 32 && P(i).health > 45).ToList() is { Count: > 0 } best) fit = best;
        return fit.Count == 0 ? NONE : fit[dice.Next(fit.Count)];
    }
    async void Invite()
    {
        int i = picked != NONE ? picked : FindSomeone(whom); if (i == NONE || !Alive(i) || Sim.HandOf(i) != null) { Tell(T("There is nobody of that kind to play. Choose somebody else.")); return; } if (!Outside && guestName == "") { Tell(T("Give the name of the model first.")); return; }
        if (Sim.hands.Count > 6) { Tell(T("The table is full: six others can play at once.")); return; } KeepSettings(); Hand? h = null; await Work(() => { h = SitDown(i, Outside ? "" : guestAt, Outside ? "" : guestName, guestMoves); return null; }); picked = NONE; if (h == null) return;
        BoothFor(h); if (Outside) { At(h).idle = true; OpenDoor(true); KeepSettings(); } else { keys[h] = guestKey; Play(h); } heard = G?.log.Count ?? 0; Paint(true); Tell(T($"{NameFor(h)} is played by an AI from now on."));
    }
    bool Outside => guestAt == "door";
    /// <summary>Let the model of this seat play, or play on.</summary>
    async void Play(Hand h)
    {
        if (guests.ContainsKey(h)) return; var s = At(h); var b = BoothFor(h); s.idle = false; s.said = "";
        var g = guests[h] = new Guest((n, a) => b.UseTool(n, a, ulong.MaxValue), s.address, s.model, keys.GetValueOrDefault(h, guestKey), s.moves, t => Callable.From(() => s.said = t).CallDeferred()) { AtTable = true };
        string end; try { end = await Task.Run(g.Play); } catch (Exception x) { end = x.Message; }
        if (guests.GetValueOrDefault(h) != g) return; guests.Remove(h); s.idle = true; s.left = 0; s.said = end; Tell($"{NameFor(h)}: {end}"); if (stack.Count > 0 && stack[^1].Kind == "model" && !busy) Paint(true);
    }
    async void SendOff(Hand h)
    {
        if (!await Ask(T($"Take {NameFor(h)} away from the AI?"), T("They live on like everybody else in the world."), [(true, T("Yes"), "", "", true)], false)) return;
        if (guests.Remove(h, out var g)) g.Stop(); keys.Remove(h); if (booths.Remove(h, out var b)) b.GetParent().QueueFree(); while (busy) await ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame); StandUp(h); Paint(true);
    }
    void TableList(Adder add)
    {
        foreach (var h in Sim.hands.Skip(1).ToList())
        {
            var s = At(h); int i = s.life?.id ?? NONE; bool plays = guests.ContainsKey(h), outside = s.model == ""; var state = s.life?.dead != null ? T("dead, and choosing an heir") : plays ? T($"playing, moves so far: {guests[h].Done}") : outside && !s.idle ? T("playing") : outside ? T("waiting for the other program to come in") : T("lives by habit, because nobody plays");
            var words = L.Column(1, L.Text($"{(outside ? T("Another program") : s.model)}: {state}", L.Mute, 16), s.said != "" ? L.Text((plays ? "„" + (s.said.Length > 300 ? s.said[..300] + "…" : s.said) + "”" : s.said), null, 17) : null);
            add(L.Panel(L.Soft, L.Column(6, Row(i), words, outside ? AddressOf(h) : null, L.Flow(!outside ? plays ? L.Button(T("Pause"), () => { guests[h].Stop(); }) : L.Button(T("Let it play on"), () => { if (!keys.ContainsKey(h)) keys[h] = guestKey; Play(h); Paint(true); }) : null, L.Button(T("Take the AI away"), () => SendOff(h)))), 12, 12));
        }
    }
    Control? AddressOf(Hand h) => door is not { Open: true } ? L.Text(T("Programs may not come in. Allow it below."), L.Red, 17) : L.Column(4, Copied("MCP", $"{Door.Address}/{At(h).number}/mcp"), Copied("Claude Code", $"claude mcp add --transport http million-lives-{At(h).number} {Door.Address}/{At(h).number}/mcp"), Copied("HTTP", $"{Door.Address}/{At(h).number}/"));
    Control Copied(string name, string what) { var w = L.Text(what, null, 17, L.Medium); w.SizeFlagsHorizontal = SizeFlags.ExpandFill; w.SizeFlagsVertical = SizeFlags.ShrinkCenter; return L.Labelled(name, L.Row(6, w, L.Button(T("Copy"), () => { DisplayServer.ClipboardSet(what); Tell(T("Copied.")); }))); }

    // ---- the others, on the pages of a life
    /// <summary>Who else plays, with a line to speak to each of them.</summary>
    void OthersCard(Adder add)
    {
        var l = Sim.hands.Where(h => h != Sim.Mine && At(h).life is { dead: null }).ToList(); if (l.Count == 0 || !Living) return; add(L.Section(T("The other players")));
        foreach (var h in l) add(Row(At(h).life!.id, "", End(h == Sim.hands[0] ? T("a human") : T("an AI"), L.Lapis)), SpeakLine(h));
    }
    Control SpeakLine(Hand h)
    {
        var e = new LineEdit { PlaceholderText = T("Say something to them, wherever they are"), MaxLength = WordsMost, CustomMinimumSize = new Vector2(0, 40), SizeFlagsHorizontal = SizeFlags.ExpandFill };
        void say() { var words = e.Text; if (words.Trim() == "") return; e.ReleaseFocus(); Do(() => { var t = SpeakTo(h, words); return t; }); } e.TextSubmitted += _ => say(); return L.Row(6, e, L.Button(T("Say"), say));
    }
}
