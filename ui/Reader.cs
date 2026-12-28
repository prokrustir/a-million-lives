namespace Lives.Ui;

using System.Text.Json.Nodes;
using Godot;
using Lives.Engine;
using Lives.Play;
using static Lives.Engine.Defs;
using static Lives.Play.Game;
using static Lives.Play.Words;
using L = Lives.Ui.Look;

// For players that read instead of looking. Whatever stands on the screen is told in words, with a number for everything that can be pressed or
// set, so a language model can see and do all that a person can, on every page there is or will be. Buttons marked with Keep are left out until
// the player allows them: a god's powers, saved worlds, and always the switches for the model itself.
public partial class Main
{
    const int PageLines = 130; const string KEPT = "kept";
    Door? door; Guest? guest; bool mayGod, maySave, doorWanted; string doorTrouble = "", guestAt = Guest.Places[0].Address, guestName = "", guestKey = "", guestEnd = ""; int guestMoves = 200;
    readonly List<Control> handles = new(); List<string> screen = new(); readonly List<string> told = new(); Line? lastRead; string shotTrouble => DisplayServer.GetName() == "headless" ? "There is no picture without a window." : "";

    /// <summary>Mark something that a model may only see and use when the player allows it: "god", "save" or "never".</summary>
    static C Keep<C>(C c, string why) where C : Control { c.SetMeta(KEPT, why); return c; }
    bool Shown(Control c) => c.Visible && !c.IsQueuedForDeletion() && (!c.HasMeta(KEPT) || c.GetMeta(KEPT).AsString() switch { "god" => mayGod, "save" => maySave && hand == null, _ => false });

    // ---- the screen in words
    string Numbered(Control c) { handles.Add(c); return $"[{handles.Count}] "; }
    static string Off(BaseButton b) => (b.HasMeta("chosen") ? " (chosen)" : "") + (b.Disabled ? " (not now)" : "");
    static string Tidy(string s) => s.Replace('\n', ' ').Trim();
    /// <summary>What a control says, as lines from top to bottom. Things side by side come on one line.</summary>
    List<string> Read(Control c)
    {
        if (!Shown(c)) return [];
        switch (c)
        {
            case Card card: { var b = (Button)card.GetChild(0); var at = Numbered(b); return [at + string.Join(" · ", Read(card.Inner)) + (card.HasMeta("chosen") ? " (chosen)" : "") + Off(b)]; }
            case OptionButton o:
            {
                var l = Enumerable.Range(0, Math.Min(o.ItemCount, 60)).Select(k => o.GetItemText(k)).ToList();
                return [$"{Numbered(o)}list: {(o.Selected >= 0 ? o.GetItemText(o.Selected) : "-")} (of: {string.Join(" | ", l)}{(o.ItemCount > 60 ? $" | and {o.ItemCount - 60} more" : "")}){(o.TooltipText != "" ? $" ({o.TooltipText})" : "")}{Off(o)}"];
            }
            case CheckBox t: return [$"{Numbered(t)}box: {t.Text} = {(t.ButtonPressed ? "yes" : "no")}{Off(t)}"];
            case Button b: { bool words = Tidy(b.Text).Any(char.IsLetter); return [Numbered(b) + (words ? Tidy(b.Text) : b.TooltipText != "" ? b.TooltipText : b.Text) + (words && b.TooltipText != "" && b.TooltipText != b.Text ? $" ({b.TooltipText})" : "") + Off(b)]; }
            case LineEdit e: return [$"{Numbered(e)}field: “{e.Text}”{(e.PlaceholderText != "" ? $" ({e.PlaceholderText})" : "")}"];
            case Label w: return Tidy(w.Text) is { Length: > 0 } s ? [s + (w.TooltipText != "" && w.TooltipText != s ? $" ({w.TooltipText})" : "")] : [];
            case RichTextLabel r: return r.GetParsedText().Split('\n').Select(s => s.Trim()).Where(s => s != "").ToList();
            case Chart h: return [string.Join(", ", h.Values.Select((v, k) => (v, k)).Where(x => h.Values.Length <= 24 || x.k % (h.Values.Length / 24 + 1) == 0 || x.k == h.Values.Length - 1).Select(x => $"{h.First + x.k}: {x.v.ToString(h.Form, System.Globalization.CultureInfo.InvariantCulture)}"))];
            case BattlePicture p: return [Side(T("You"), p.Ours), Side(T("The enemy"), p.Theirs)];
        }
        var parts = c.GetChildren().OfType<Control>().Where(Shown).ToList();
        if (c is GridContainer g)
        {
            var cells = parts.Select(x => string.Join("; ", Read(x))).ToList(); bool table = g.Columns > 2;
            return cells.Chunk(g.Columns).Select(r => string.Join(" · ", table ? r.Select(s => s == "" ? "–" : s) : r.Where(s => s != ""))).Where(s => s != "").ToList();
        }
        if (c is HBoxContainer or HFlowContainer) { var l = parts.SelectMany(Read).ToList(); return l.Count == 0 ? [] : [string.Join(" · ", l)]; }
        return parts.SelectMany(Read).ToList();
    }
    static string Side(string who, Host h) => $"{who}: {T("Men")} {Number(h.Men)}, {T("Spirit")} {h.Spirit:0}";

    /// <summary>The whole screen anew, and the part of it from one line on. Tells first what has happened since the last time.</summary>
    string Recite(int from = 0)
    {
        var top = new List<string>();
        if (from <= 0 || screen.Count == 0)
        {
            handles.Clear(); from = 0;
            if (start.Visible) screen = maySave ? Read(start) : [T("No world is open yet. The player must open one first.")];
            else if (over.Visible) screen = Read(over);
            else
            {
                screen = Read(page); if (stack.Count == 0) screen.Insert(0, "== " + T(TABS.First(t => t.Id == tab).Name) + " ==");
                if (god.Visible && mayGod) { screen.Add("== " + T("The hand of a god") + " =="); screen.AddRange(Read(god)); }
            }
            if (!start.Visible) top.Add(string.Join(" · ", new[] { G != null ? Titled(G.id) + (G.dead == null ? ", " + T($"{AgeOf(Me())} years, {Coin(Money())}") : "") : T("A world without you"), DateOf(Sim.month), Living ? T("Things you may still do this month:") + " " + G!.acts : "" }.Where(s => s != "")));
            foreach (var t in told.Distinct()) top.Add("> " + t);
            if (G != null)
            {
                int k = lastRead == null ? -1 : G.log.LastIndexOf(lastRead); if (lastRead != null || tab != "life" || stack.Count > 0) top.AddRange(G.log.Skip(k >= 0 ? k + 1 : Math.Max(0, G.log.Count - 3)).TakeLast(25).Where(l => !told.Any(t => l.t.EndsWith(t))).Select(l => $"> {DateOf(l.m)}: {l.t}"));
                lastRead = G.log.LastOrDefault(); if (G.pending != null && (tab != "life" || stack.Count > 0) && !over.Visible) top.Add("! " + T("Something needs your answer first, under Life."));
            }
            if (Here.left > 0) top.Add("! " + T($"You are letting time pass. Months still to come: {Here.left}. Use `wait`."));
            told.Clear(); if (top.Count > 0) top.Add("");
        }
        top.AddRange(screen.Skip(from).Take(PageLines)); if (screen.Count > from + PageLines) top.Add($"({screen.Count - from - PageLines} more lines: look from {from + PageLines})"); return string.Join("\n", top);
    }

    // ---- what a model can do
    static string Word(JsonObject a, string key) => a[key]?.ToString().Trim() ?? "";
    static int Whole(JsonObject a, string key, int otherwise) => double.TryParse(Word(a, key).Trim('[', ']'), System.Globalization.CultureInfo.InvariantCulture, out double v) && Math.Abs(v) < 1e9 ? (int)v : otherwise;
    /// <summary>Called by the door from another thread: do it on the screen's own thread, once nothing else is going on.
    /// `patience` is how long, in milliseconds, it may take before a player who waits for the others gets an answer.</summary>
    Task<Reply> UseTool(string name, JsonObject a, ulong patience = 25000)
    {
        var done = new TaskCompletionSource<Reply>(TaskCreationOptions.RunContinuationsAsynchronously);
        Callable.From((Action)(async () =>
        {
            if (!IsInstanceValid(this) || !IsInsideTree()) { done.TrySetResult(new("Nobody has this seat any more.", null, true)); return; }
            try { if (hand != null) { Sim.As(hand); At(hand).idle = false; lastCall = Time.GetTicksMsec(); mayGod = host!.mayGod; } await Settled(); if (hand != null) { Fate(); Redraw(); } done.TrySetResult(await Obey(name, a, patience)); }
            catch (Exception x) { GD.PushError(x.ToString()); done.TrySetResult(new("That went wrong inside the game: " + x.Message, null, true)); }
        })).CallDeferred(); return done.Task;
    }
    async Task Settled() { int calm = 0; while (calm < 3) { await ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame); calm = busy || running ? 0 : calm + 1; } }
    bool pictures;
    async Task<Reply> Obey(string name, JsonObject a, ulong patience)
    {
        if (over.Visible && over.HasMeta(KEPT) && !Shown(over)) closeDialog?.Invoke(); if (stack.Count > 0 && stack[^1].Kind == "model" && name != "screenshot") { stack.Clear(); Paint(); }
        string? no = null; bool world = !start.Visible;
        switch (name)
        {
            case "look": return new(Recite(Whole(a, "from", 0)));
            case "open": no = world ? OpenPage(Word(a, "page").ToLowerInvariant(), Word(a, "name")) : ""; break;
            case "press": no = await Press(Whole(a, "control", 0), Word(a, "text")); break;
            case "set": no = Set(Whole(a, "control", 0), Word(a, "value")); break;
            case "wait":
                if (!world) { no = ""; break; }
                if (over.Visible) { no = "A window is open. Answer it first."; break; } if (G?.dead != null) { no = "This life is over. Go on as somebody from the page life."; break; }
                if (G?.pending == null) { stack.Clear(); if (G != null) tab = "life"; int n = Math.Clamp(Whole(a, "months", 1), 1, G == null ? 120 : 12); if (Table) { if (await WaitTurn(n, patience) is { } late) return new(late); if (hand != null) Redraw(true); } else Pass(n); } else no = T("Something needs your answer first."); break;
            case "map": return world ? new(MapWords()) : new(Recite());
            case "screenshot": if (shotTrouble != "") return new(shotTrouble, null, true); if (hand != null) return await BoothPicture(); for (int k = 0; k < 90 && (k < 3 || map.Painting); k++) { map.QueueRedraw(); await ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame); } 
                var shot = GetViewport().GetTexture().GetImage(); if (shot.GetWidth() > 1280) shot.Resize(1280, shot.GetHeight() * 1280 / shot.GetWidth(), Image.Interpolation.Lanczos); return new(T(TABS.First(t => t.Id == tab).Name), shot.SavePngToBuffer());
        }
        await Settled(); return new((string.IsNullOrEmpty(no) ? "" : no + "\n\n") + Recite(), null, !string.IsNullOrEmpty(no));
    }
    string? OpenPage(string p, string name)
    {
        if (over.Visible) { if (p is not ("back" or "menu")) return "A window is open. Answer it first, or go back."; closeDialog?.Invoke(); if (p == "back") return null; }
        p = p switch { "people" => "folk", "family" => "tree", "trade" => "market", "search" => "find", "settlement" or "city" or "village" => "town", "country" or "kingdom" => "realm", _ => p };
        if (p == "back") { if (stack.Count > 0) Back(); else if (god.Visible && mayGod) CloseGod(); return null; } if (p == "menu") { Menu(); return null; }
        if (p == "god") { if (!mayGod) return "The player has not allowed a god's powers."; PlayGod(); return null; }
        bool named(string s) => s.Equals(name, StringComparison.OrdinalIgnoreCase) || name.Length > 2 && s.Contains(name, StringComparison.OrdinalIgnoreCase); int find(IEnumerable<int> l, Func<int, string> word) => l.Where(i => named(word(i))).OrderByDescending(i => word(i).Equals(name, StringComparison.OrdinalIgnoreCase)).FirstOrDefault(NONE);
        if (name != "" || p is "person" or "town" or "province" or "faith")
        {
            if (name == "") return "Say which one, with `name`.";
            int at = p switch
            {
                "town" => find(Sim.setts.OrderBy(s => G == null ? -s.pop : Near(Me().sett, s.id)).Select(s => s.id), i => SNAME[i]), "province" => find(Enumerable.Range(0, Sim.provs.Count), i => VNAME[i]), "realm" => find(Sim.realms.Where(r => r.alive).Select(r => r.id), RealmName), "faith" => find(Enumerable.Range(0, FAITH.Length), f => FAITH[f][0]),
                "person" => G != null && find(G.rel.Keys.Append(G.id).Where(Alive).ToList(), FullName) is var k && k != NONE ? k : Search(new Query { name = name, sort = Order.Highest, max = 1 }).Ids.FirstOrDefault(NONE), _ => NONE,
            };
            if (p is "person" or "town" or "province" or "realm" or "faith") { if (at == NONE) return $"Nothing was found under the name “{name}”."; Open(p switch { "town" => "sett", "province" => "prov", _ => p }, at); return null; }
        }
        if (TABS.All(t => t.Id != p)) return "There is no such page."; if (G == null && p is not ("world" or "find")) return "Nobody's life is being lived. Choose somebody first, on the page find."; Turn(p); return null;
    }
    async Task<string?> Press(int n, string text)
    {
        if (n < 1 || n > handles.Count) return "There is no such number on the screen."; var c = handles[n - 1]; if (!IsInstanceValid(c) || c.IsQueuedForDeletion() || !c.IsVisibleInTree()) return "The screen has changed. These are the numbers now.";
        if (c is OptionButton or LineEdit) return "Use `set` for this one."; if (c is not BaseButton b) return "That cannot be pressed."; if (b.Disabled) return "That cannot be done now.";
        if (b is CheckBox t) { t.ButtonPressed = !t.ButtonPressed; return null; }
        b.EmitSignal(BaseButton.SignalName.Pressed); await ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame);
        if (text != "" && over.Visible && over.FindChildren("*", "LineEdit", true, false).OfType<LineEdit>().FirstOrDefault() is { } field) { field.Text = text.Length > 40 ? text[..40] : text; field.EmitSignal(LineEdit.SignalName.TextSubmitted, field.Text); }
        return null;
    }
    string? Set(int n, string value)
    {
        if (n < 1 || n > handles.Count) return "There is no such number on the screen."; var c = handles[n - 1]; if (!IsInstanceValid(c) || c.IsQueuedForDeletion() || !c.IsVisibleInTree()) return "The screen has changed. These are the numbers now.";
        switch (c)
        {
            case OptionButton o:
                if (o.Disabled) return "That cannot be done now."; var l = Enumerable.Range(0, o.ItemCount).ToList(); int k = l.FindIndex(i => o.GetItemText(i).Equals(value, StringComparison.OrdinalIgnoreCase)); if (k < 0) k = l.FindIndex(i => value != "" && o.GetItemText(i).StartsWith(value, StringComparison.OrdinalIgnoreCase));
                if (k < 0) return $"“{value}” is not in the list."; o.Selected = k; o.EmitSignal(OptionButton.SignalName.ItemSelected, k); return null;
            case CheckBox t: t.ButtonPressed = value.ToLowerInvariant() is "yes" or "true" or "1" or "on" or "tak"; return null;
            case LineEdit e: if (e.MaxLength > 0 && value.Length > e.MaxLength) value = value[..e.MaxLength]; e.Text = value; e.EmitSignal(LineEdit.SignalName.TextChanged, value); return null;
            default: return "That is a button. Use `press`.";
        }
    }

    // ---- the map in words
    static string Toward(double dx, double dy) { string[] w = ["east", "south-east", "south", "south-west", "west", "north-west", "north", "north-east"]; return T(w[(int)Math.Round((Math.Atan2(dy, dx) + Math.Tau) / (Math.PI / 4)) % 8]); }
    string MapWords()
    {
        var l = new List<string>(); int here = Living ? Me().sett : V(Sim.realms.Where(r => r.alive).MaxBy(r => r.pop)!.capital).town; static (double X, double Y) at(int s) => (S(s).cell % Geo.MW, S(s).cell / Geo.MW); var (x0, y0) = at(here);
        string off(double x, double y) => Math.Abs(x - x0) + Math.Abs(y - y0) < 1 ? T("here") : T($"{Math.Round(Math.Sqrt((x - x0) * (x - x0) + (y - y0) * (y - y0)))} leagues, {Toward(x - x0, y - y0)}"); string from(int s) { var (x, y) = at(s); return off(x, y); } int close(double x, double y) => Sim.setts.Where(s => s.pop > 0).MinBy(s => { var (a, b) = at(s.id); return (a - x) * (a - x) + (b - y) * (b - y); })!.id;
        l.Add($"{SNAME[here]}: {T(BIOME[Sim.geo.biome[S(here).cell]])}, {VNAME[S(here).prov]}, {RealmName(V(S(here).prov).realm)}."); l.Add("== " + T("Nearest towns and villages") + " ==");
        foreach (var s in Sim.setts.Where(s => s.id != here && s.pop > 0).OrderBy(s => { var (x, y) = at(s.id); return (x - x0) * (x - x0) + (y - y0) * (y - y0); }).Take(18)) l.Add($"{SNAME[s.id]}: {from(s.id)}, {T(KIND[s.kind])}, {Number(s.pop)}, {VNAME[s.prov]}, {RealmShort(V(s.prov).realm)}{(s.menace != 0 ? ", " + T("Troubled by: ") + T(BEAST[s.menace]) : "")}");
        l.Add("== " + T("Neighbouring provinces") + " =="); foreach (int q in Sim.adj[S(here).prov].Select(e => e.To).Distinct()) { var v = V(q); l.Add($"{VNAME[q]}: {T(BIOME[v.biome])}, {Number(v.pop)}, {RealmShort(v.realm)}, {T("Unrest")} {L.Percent(v.unrest)}{(v.occup < 255 ? ", " + T("occupied") : "")}"); }
        l.Add("== " + T("Realms") + " =="); foreach (var r in Sim.realms.Where(r => r.alive).OrderByDescending(r => r.pop)) { int c = V(r.capital).town; l.Add($"{RealmName(r.id)}: {SNAME[c]}, {from(c)}, {Number(r.pop)}{(r.war != 0 ? ", " + T("at war with") + " " + string.Join(", ", Sim.realms.Where(o => o.alive && AtWarWith(r.id, o.id)).Select(o => RealmShort(o.id))) : "")}"); }
        var now = Snapshot.Take(); if (now.armies.Count > 0) { l.Add("== " + T("Armies") + " =="); foreach (var a in now.armies) l.Add($"{RealmShort(a.Realm)}: {Number(a.Men)}, {SNAME[close(a.X, a.Y)]}, {off(a.X, a.Y)}"); }
        if (now.beasts.Count > 0) { l.Add("== " + T("Beasts") + " =="); foreach (var (s, k) in now.beasts.OrderBy(b => { var (x, y) = at(b.Sett); return (x - x0) * (x - x0) + (y - y0) * (y - y0); }).Take(15)) l.Add($"{T(BEAST[k])}: {SNAME[s]}, {from(s)}"); }
        handles.Clear(); screen = l; l.Add("== " + T("What the colours show") + " =="); l.AddRange(Read(tools)); return string.Join("\n", l);
    }

    // ---- the player's side: letting a model in
    void OpenDoor(bool on)
    {
        doorTrouble = ""; doorWanted = on; if (!on) { door?.Dispose(); door = null; return; } if (door is { Open: true }) return;
        door = new Door(UseSeat); try { door.Start(); } catch (Exception x) { doorTrouble = T($"Programs cannot connect. Another one may be using port {Door.Port}.") + " " + x.Message; door = null; }
    }
    async void InviteGuest()
    {
        if (guest != null) return; guestEnd = ""; 
        guest = new Guest((n, a) => UseTool(n, a, ulong.MaxValue), guestAt, guestName, guestKey, guestMoves, s => Callable.From(() => Say(s)).CallDeferred()); stack.Clear(); if (G != null) tab = "life"; Paint(); string end; try { end = await Task.Run(guest.Play); } catch (Exception x) { end = x.Message; }
        guest = null; guestEnd = end; Tell(end); if (!start.Visible) Paint(true);
        void Say(string s) { if (guest != null) Tell("„" + (s.Length > 260 ? s[..260] + "…" : s) + "”", 3); }
    }
    void ModelPage(Adder add)
    {
        CheckBox box(string t, bool on, Action<bool> set) { var b = new CheckBox { Text = t, ButtonPressed = on }; b.Toggled += v => { set(v); KeepSettings(); Paint(true); }; return b; }
        LineEdit field(string text, string hint, Action<string> set, bool secret = false) { var e = new LineEdit { Text = text, PlaceholderText = hint, Secret = secret, CustomMinimumSize = new Vector2(0, 40), SizeFlagsHorizontal = SizeFlags.ExpandFill }; e.TextChanged += t => set(t.Trim()); return e; }
        add(L.Title(T("Play together with AI")), L.Text(T("Models such as Claude, GPT, Gemini or Llama can live other people’s lives in your world while you live yours. Each sees the pages of its own person in words, and may do whatever you may. You can talk to them, marry them, or go to war with them."), null, 18));
        if (Shared) { add(L.Section(T("Who plays with you"))); TableList(add); }
        // one form for both ways to play
        bool known = picked != NONE && Alive(picked) && Sim.HandOf(picked) == null; if (!known) picked = NONE; add(L.Section(Shared ? T("Add another person") : T("Whose life the AI will live")));
        if (known) add(Row(picked), Small(T("Choose somebody else"), () => { picked = NONE; Paint(true); })); else add(L.Choice(WHO.Where(w => G != null || w.Id is not ("town" or "kin")).Select(w => (w.Id, T(w.Name))), G == null && whom is "town" or "kin" && G == null ? whom = "any" : whom, v => whom = v), L.Faint(T("Or open anybody’s page and press “Let an AI play this person”.")));
        add(L.Section(T("Which AI"))); int place = Outside ? -2 : Array.FindIndex(Guest.Places, p => p.Address == guestAt);
        var service = L.Labelled(T("Service"), L.Choice(Guest.Places.Select((p, k) => (k, p.Name)).Append((-1, T("Another service"))).Append((-2, T("Another program on this computer"))), place, k => { guestAt = k >= 0 ? Guest.Places[k].Address : k == -2 ? "door" : "https://"; Paint(true); }));
        if (Outside) add(service, L.Text(T("For programs that know the Model Context Protocol (MCP), such as Claude Code, and for your own scripts. Each person gets an address of its own.")));
        else add(L.Grid(2, service, L.Labelled(T("Its address"), field(guestAt, "https://…/v1", v => guestAt = v)), L.Labelled(T("Name of the model"), field(guestName, T("as the service calls it"), v => guestName = v)), L.Labelled(T("Key"), field(guestKey, T("not needed for a model on this computer"), v => guestKey = v, true)),
            L.Labelled(T("Stop after"), L.Choice(new[] { 50, 200, 1000, 0 }.Select(n => (n, n == 0 ? T("no limit") : T($"{n} moves"))), guestMoves, v => guestMoves = v))),
            L.Faint(T("The model must be able to use tools. The key is not stored: you give it again next time. A model on the internet costs money for every move, and is sent what stands on its pages of the game.")));
        var go = L.Strong(T("Let it live this life beside mine"), Invite); go.SizeFlagsHorizontal = SizeFlags.ShrinkBegin; add(L.Gap(2), go, L.Faint(T("A month passes when everybody is ready for it. If somebody thinks for too long, press “Do not wait”.")));
        if (guest != null) add(L.Section(T("In your place")), L.Text(T($"A model is playing now. Moves so far: {guest.Done}."), L.Good, 18, L.Bold), Small(T("Stop the model"), guest.Stop));
        else if (!Outside) { add(L.Section(T("In your place")), L.Text(T("The same model can also take over your own person, and you watch.")), Small(T("Let it play for me"), () => { KeepSettings(); if (guestName == "") Tell(T("Give the name of the model first.")); else InviteGuest(); })); if (guestEnd != "") add(L.Text(guestEnd, null, 17, L.Medium)); }
        add(L.Section(T("Extra permissions")), box(T("Use a god’s powers"), mayGod, v => mayGod = v), box(T("Save, open and make worlds, when it plays for you"), maySave, v => maySave = v), box(T("Let programs on this computer play"), doorWanted, OpenDoor));
        if (doorTrouble != "") add(L.Text(doorTrouble, L.Red)); if (door is { Open: true }) add(L.Faint(T("These addresses play your own person. No other computer can connect.")), Copied("MCP", Door.Address + "/mcp"), Copied("Claude Code", $"claude mcp add --transport http million-lives {Door.Address}/mcp"), Copied("HTTP", Door.Address + "/"));
    }
    /// <summary>A picture of a window that is never shown: it is drawn once, with everything in it.</summary>
    async Task<Reply> BoothPicture()
    {
        var view = (SubViewport)GetParent(); bool drawing = RenderingServer.RenderLoopEnabled; RenderingServer.RenderLoopEnabled = true; pictures = true; map.Visible = true; map.SetProcess(true); map.Painted(map.Paint()); map.Show(Snapshot.Take()); map.Home = Living ? Me().sett : -1; if (Living) map.FlyTo(Me().sett, 5); Paint(true); view.RenderTargetUpdateMode = SubViewport.UpdateMode.Always;
        for (int k = 0; k < 90 && (k < 6 || map.Painting); k++) { map.QueueRedraw(); await ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame); }
        await ToSignal(RenderingServer.Singleton, RenderingServer.SignalName.FramePostDraw); var png = view.GetTexture().GetImage().SavePngToBuffer(); view.RenderTargetUpdateMode = SubViewport.UpdateMode.Disabled; RenderingServer.RenderLoopEnabled = drawing; map.SetProcess(false); map.Visible = false; pictures = false; handles.Clear(); return new(T(TABS.First(t => t.Id == tab).Name), png);
    }
    /// <summary>For trying the table without a person: a life of one's own, and two others who are played through the door and by the service at port 7799. The files named stop, shot and month in the folder tell it what to do.</summary>
    async Task TourTable(string folder, Func<string, Task> shot, Func<Task> rest)
    {
        bool told(string what) { if (!System.IO.File.Exists(folder + "/" + what)) return false; System.IO.File.Delete(folder + "/" + what); return true; }
        await LiveNow(Search(new Query { title = 2, ageMin = 20, ageMax = 40, max = 3 }).Ids[0], null); await rest(); Open("model", 0); await shot("80-form"); guestMoves = 0; guestAt = "door"; Paint(); await shot("81-outside"); Invite(); await rest();
        guestAt = "http://localhost:7799/v1"; guestName = "test-model"; whom = "any"; Invite(); await rest(); Open("model", 0); await shot("82-list"); GD.Print("table laid"); RenderingServer.RenderLoopEnabled = false; int n = 0;
        while (!System.IO.File.Exists(folder + "/stop"))
        {
            await ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame);
            if (told("month")) { for (int k = 0; k < 9 && G?.pending != null; k++) await Work(() => { Answer(0); return null; }); if (G?.dead == null) Pass(1); } if (told("hurry")) hurry = true; if (told("life")) Turn("life"); if (told("list")) { stack.Clear(); Open("model", 0); }
            if (told("save")) { Saves.Save(folder + "/table.life"); Begin(() => Saves.Load(folder + "/table.life"), ""); await rest(); await rest(); Open("model", 0); }
            if (told("shot")) { await shot($"83-{n++}"); RenderingServer.RenderLoopEnabled = false; }
        }
        RenderingServer.RenderLoopEnabled = true; ClearTable(); OpenDoor(false);
    }
    /// <summary>For trying the door without a person: opens it and waits until a file named stop appears in the folder.</summary>
    async Task TourDoor(string folder, Func<string, Task> shot, Func<Task> rest, bool all)
    {
        mayGod = maySave = all; Open("model", 0); await shot("90-model"); OpenDoor(true); Paint(); await shot("91-door"); GD.Print("door open"); RenderingServer.RenderLoopEnabled = false;
        while (!System.IO.File.Exists(folder + "/stop")) { await ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame); if (System.IO.File.Exists(folder + "/guest")) { System.IO.File.Delete(folder + "/guest"); guestAt = "http://localhost:7799/v1"; guestName = "test"; guestMoves = 25; InviteGuest(); } if (System.IO.File.Exists(folder + "/shot")) { System.IO.File.Delete(folder + "/shot"); await rest(); await shot("92-now"); RenderingServer.RenderLoopEnabled = false; } }
        RenderingServer.RenderLoopEnabled = true; OpenDoor(false);
    }
}
