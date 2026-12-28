// Plays many lives by itself: random answers and random deeds, then the heirs, and reports what happened and what went wrong.
// Arguments: seed, lives, people, seconds, and "wise" to choose the safer answers.
using System.Diagnostics;
using System.Text.RegularExpressions;
using Lives.Engine;
using Lives.Play;
using static Lives.Engine.Defs;

int Number(int k, int otherwise) => args.Length > k && int.TryParse(args[k], out int v) ? v : otherwise;
int seed = Number(0, 1), lives = Number(1, 40), size = Number(2, 100000), seconds = Number(3, 60); bool wise = args.Contains("wise");
var all = new HashSet<string>(); var dice = new Random(seed); Game.dice = new Random(seed + 1);
var errors = new SortedDictionary<string, int>(); var events = new Dictionary<string, int>(); var used = new Dictionary<string, int>(); var causes = new SortedDictionary<string, int>(); var callings = new SortedDictionary<string, int>();
var ranks = new SortedDictionary<string, int>(); var titles = new SortedDictionary<string, int>(); var ages = new List<int>(); var worth = new List<double>(); int inherited = 0, unfinished = 0;
var bad = new Regex(@"NaN|∞|Lives\.|System\.|\bnull\b|  |\{|\}|\.\.(?!\.)|" + (args.Contains("pl") ? "" : @"\ba [aeio]\w+(?<!one|once)|") + @"someone unknown" + (args.Contains("pl") ? @"|\b([Tt]he|[Yy]ou|[Yy]our|and|of|with|is|are|were|that|from|her|his|she|has|have|not|but|they|it)\b" : ""));
void Count(IDictionary<string, int> d, string k) => d[k] = d.TryGetValue(k, out int n) ? n + 1 : 1;
void Check(string where, string? t) { if (t != null) { var m = Speech.Missed; Speech.Missed = null; t = Speech.T(t); Speech.Missed = m; } if (t != null) lock (all) all.Add(t); if (t != null && bad.IsMatch(t)) Count(errors, $"{where}: {bad.Match(t).Value} in “{(t.Length > 150 ? t[..150] : t)}”"); }
T? Guard<T>(string where, Func<T> f)
{
    try { var r = f(); if (r is string s) Check(where, s); return r; }
    catch (Exception e)
    {
        var at = (e.StackTrace ?? "").Split('\n').Take(3).Select(l => Regex.Replace(l.Trim(), @"^at Lives\.Play\.|in .*/", "")); Count(errors, $"{where}: {e.GetType().Name} {e.Message} {string.Join(" < ", at)}"); if (Game.G != null) Game.G.pending = null;
        return default;
    }
}
T Pick<T>(IReadOnlyList<T> l) => l[dice.Next(l.Count)];

var kinds = new Query[]
{
    new() { ageMax = 1 }, new() { ageMin = 14, ageMax = 20 }, new() { title = 3 }, new() { title = 2 }, new() { flags = GIFTED, ageMin = 8 }, new() { cls = [THRALL, SERF], ageMin = 12, ageMax = 25 },
    new() { occ = [SOLDIER, KNIGHT, SQUIRE] }, new() { cls = [PATRICIAN] }, new() { occ = [PRIEST, MONK] }, new() { female = true, ageMin = 16, ageMax = 22 }, new() { cls = [GENTRY], ageMin = 14, ageMax = 30 }, new() { occ = [MERCHANT] }, new(),
};
if (args.Contains("pl")) { Speech.ReadPolish(File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "../../../../../data/polish.txt"))); Speech.Polish = true; Speech.Missed = new(); }
AppDomain.CurrentDomain.ProcessExit += (_, _) => { if (args.FirstOrDefault(a => a.StartsWith("say=")) is { } f) { File.WriteAllLines(f[4..], all); if (Speech.Missed != null) File.WriteAllLines(f[4..] + ".missed", Speech.Missed); } };
Game.ReadDetails(File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "../../../../../data/details.txt")));
Game.ReadScenes(File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "../../../../../data/scenes.txt")));
var clock = Stopwatch.StartNew(); Game.NewWorld((uint)seed, size, 1); Console.WriteLine($"world made in {clock.ElapsedMilliseconds} ms"); clock.Restart();
string[] orders = ["tax", "tol", "law", "serf", "war", "peace", "ally", "envoy", "muster", "draw", "fund"];
for (int n = 0; n < lives && clock.Elapsed.TotalSeconds < seconds;)
{
    var found = Game.Search(kinds[n % kinds.Length]); if (found.Ids.Count == 0) { n++; continue; }
    if (n % 3 == 2) { var d = Game.DrawDraft(); d.title = dice.Next(5) == 0 ? dice.Next(1, 4) : 0; if (d.title > 0) d.cls = NOBLE; d.occ = Pick(Game.CallingsOf(d.cls)); if (dice.Next(3) == 0) { d.given = "Testa"; d.family = "of Tests"; } Guard("draft", () => { Game.LiveAs(d); return 0; }); } else Game.NewLife(Pick(found.Ids));
    for (int generation = 0; ; generation++)
    {
        for (int m = 0; Game.Living && m < 1600; m++) Month();
        n++; var G = Game.G; foreach (var l in G.log) Check("journal", l.t);
        if (G.dead == null) { unfinished++; break; }
        if (G.career != null) Count(ranks, $"{G.career.k}{G.career.r}"); ages.Add(G.dead.age); Count(causes, Words.CAUSE[G.dead.cause]); Count(callings, G.dynasty[^1].occ); if (G.topTitle != "") Count(titles, G.topTitle.Split(' ')[0]); worth.Add(G.dynasty[^1].wealth);
        var heirs = G.heirs.Where(Game.Alive).ToList(); if (heirs.Count == 0 || generation > 3 || n >= lives) break;
        inherited++; Game.NewLife(Pick(heirs), G);
    }
}
void Month()
{
    var G = Game.G; Guard("month", () => { Game.Step(); return 0; }); Answers();
    if (Free() && dice.NextDouble() < 0.3)
    {
        var can = Game.deeds.Values.Where(a => Guard("when " + a.Id, () => a.When(Game.Me()))).ToList();
        if (wise) can = can.Where(a => a.Group != "Shadows" && !(a.Odds != null && a.Odds(Game.Me()) < 0.5) && a.Id is not ("beg" or "adventure" or "war" or "revolt")).ToList();
        if (can.Count > 0)
        {
            var a = Pick(can); Guard("label", a.Label); Guard("cost", () => a.Cost == null ? "" : Game.Coin(a.Cost(Game.Me())));
            if (a.Odds != null) { double o = Guard("odds", () => a.Odds(Game.Me())); if (!(o >= 0 && o <= 1)) Count(errors, $"odds {a.Id} {o}"); }
            var trades = Game.Trades();
            Arg with = a.Need switch
            {
                "trade" => new(trades.Count > 0 ? Pick(trades).o : 1), "sum" => new(Game.Money() / 2), "build" => new(Pick(Game.BUILDINGS).Bit), "item" => new(0, Pick(Game.ITEMS.Keys.ToList())),
                "policy" => new(0, Pick(Game.POLICY.Keys.ToList())), "edict" => new(0, Pick(Game.EDICTS.Keys.ToList())), "asset" => new(0, Pick(Game.ASSETS.Keys.ToList())), _ => default,
            };
            if (a.Id != "revolt" || dice.NextDouble() < 0.2) { Count(used, a.Id); Guard("deed " + a.Id, () => Game.DoAction(a.Id, with)); }
        }
        Answers();
    }
    if (Free() && G.rel.Count > 0 && dice.NextDouble() < 0.3)
    {
        int i = Pick(G.rel.Keys.ToList());
        if (Game.Alive(i))
        {
            var can = (Guard("person", () => Game.PersonActions(i)) ?? []).Where(a => a.id != "murder" || !wise && dice.NextDouble() < 0.1).Where(a => !(wise && a.id is "rob" or "duel" or "insult" or "disown")).ToList();
            if (can.Count > 0) { var a = Pick(can); Count(used, "p-" + a.id); var t = Guard("person " + a.id, () => Game.DoPerson(a.id, i)); if (!string.IsNullOrEmpty(t)) Game.Say(t); }
        }
        Answers();
    }
    if (Free() && dice.NextDouble() < 0.03 && Game.MayReform(Game.Me().faith)) { var k = Pick(Enum.GetValues<Sim.Reform>()); Count(used, "reform"); Guard("reform", () => Game.DoReform(Game.Me().faith, k)); }
    if (Free() && Game.Me().title == 3 && dice.NextDouble() < 0.002) { Count(used, "breakaway"); Guard("breakaway", Game.DoBreakAway); }
    if (Free() && dice.NextDouble() < 0.02) Guard("way", () => Game.Way() == null ? "" : Game.CareerLacks());
    if (Free() && Game.Me().title == 3 && dice.NextDouble() < 0.2)
    {
        var w = Pick(orders); int other = dice.Next(Sim.realms.Count); Count(used, "r-" + w);
        Guard("order " + w, () => Game.RealmAct(w, w switch { "tax" => 0.12, "tol" => 50, "law" => 1, "serf" => 20, _ => other }));
    }
    if (Free() && dice.NextDouble() < 0.01) Guard("go", () => Game.GoTo(dice.Next(Sim.setts.Count)));
    if (Free() && dice.NextDouble() < 0.05) Guard("trade", () => Game.BuySell(dice.Next(12), dice.Next(2) * 40 - 20));
    if (dice.NextDouble() < 0.02) Game.G.routine = Pick(Game.ROUTINES).Id;
}
bool Free() => Game.Living && Game.G.pending == null;
void Answers()
{
    for (int t = 0; t < 6 && Game.Living && Game.G.pending is { } e; t++)
    {
        Check("scene " + e.id, e.title); Check("scene " + e.id, e.text); foreach (var o in e.opts) Check("scene " + e.id, o.t);
        if (e.id != "") Count(events, e.id);
        int k = wise ? Enumerable.Range(0, e.opts.Count).MaxBy(j => (e.opts[j].o ?? 0.62) + dice.NextDouble() * 0.25) : dice.Next(e.opts.Count);
        Guard("answer " + e.id, () => Game.Answer(k, "Testa"));
    }
}
static string Table(IDictionary<string, int> d) => string.Join(", ", d.OrderByDescending(x => x.Value).Select(x => $"{x.Key} {x.Value}"));
Console.WriteLine($"{ages.Count} lives in {clock.Elapsed.TotalSeconds:0.0} s, {inherited} inherited, {unfinished} unfinished, year {Game.YearOf(Sim.month)}, {Sim.live.Count} people");
Console.WriteLine($"ages at death: {string.Join(' ', ages.Order())}\nwealth at death: {string.Join(' ', worth.Order().Select(w => Math.Round(w)))}");
Console.WriteLine($"causes: {Table(causes)}\ncallings: {Table(callings)}\ntitles: {Table(titles)}\nranks at death: {Table(ranks)}");
Console.WriteLine($"happenings never seen: {string.Join(' ', Game.chances.Select(c => c.Id).Where(c => !events.ContainsKey(c)))}\ndeeds never done: {string.Join(' ', Game.deeds.Keys.Where(c => !used.ContainsKey(c)))}");
Console.WriteLine($"\n{errors.Count} kinds of faults"); foreach (var (k, v) in errors) Console.WriteLine($"  {v} x {k}");
return errors.Count == 0 ? 0 : 1;
