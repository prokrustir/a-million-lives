// Founds places, hires soldiers, joins cults, plays a god and reads the record of wars, and reports what went wrong.
// Arguments: seed, people, and "pl" for Polish; say=file writes every text to a file.
using System.Text.RegularExpressions;
using Lives.Engine;
using Lives.Play;
using static Lives.Engine.Defs;

int Number(int k, int otherwise) => args.Length > k && int.TryParse(args[k], out int v) ? v : otherwise;
int seed = Number(0, 3), size = Number(1, 40000); var dice = new Random(seed); Game.dice = new Random(seed + 1); string data = Path.Combine(AppContext.BaseDirectory, "../../../../../data/");
var faults = new SortedDictionary<string, int>(); var seen = new SortedDictionary<string, int>(); var said = new HashSet<string>(); var bad = new Regex(@"NaN|∞|Lives\.|System\.|\bnull\b|  |\{|\}|someone unknown");
void Count(SortedDictionary<string, int> d, string k, int by = 1) => d[k] = d.GetValueOrDefault(k) + by;
string Check(string where, string? t) { t ??= ""; said.Add(t); if (bad.IsMatch(t)) Count(faults, $"{where}: {t}"); return t; }
string where = ""; void Run(string name, Func<string?> f)
{
    Count(seen, name); try { Check(name, f()); Clear(); }
    catch (Exception e) { Count(faults, $"{where} {name} rel {string.Join(' ', Game.G.rel.Keys.Where(k => k >= Sim.peopleCount || k < 0))} of {Sim.peopleCount}: {e.Message} {string.Join(" < ", (e.StackTrace ?? "").Split('\n').Take(3).Select(l => Regex.Replace(l.Trim(), @"^at Lives\.Play\.|in .*/", "")))}"); if (Game.G != null) Game.G.pending = null; }
}
void Clear() { for (int n = 0; n < 6 && Game.Living && Game.G.pending is { } e; n++) { Check("scene", e.title); Check("scene", e.text); foreach (var o in e.opts) Check("option", o.t); Check("answer", Game.Answer(dice.Next(e.opts.Count), "Testa")); } }
if (args.Contains("pl")) { Speech.ReadPolish(File.ReadAllText(data + "polish.txt")); Speech.Polish = true; Speech.Missed = new(); }
Game.ReadDetails(File.ReadAllText(data + "details.txt")); Game.ReadScenes(File.ReadAllText(data + "scenes.txt")); Game.NewWorld((uint)seed, size, 2);

Soul Me() => Game.Me(); Life G() => Game.G;
int Find(int title, int k) { var l = Game.Search(new Query { title = title, ageMin = 20, ageMax = 45 }).Ids; return l.Count == 0 ? NONE : l[k % l.Count]; }
bool Live(int i) { if (i == NONE || !Game.Alive(i)) return false; where = Sim.month + ""; Game.NewLife(i); Me().health = 90; return true; }
void Rich() { Me().wealth = 1e6; G().acts = 2; }
void Months(int n, Action? f = null) { for (int k = 0; k < n && Game.Living; k++) { Me().health = 90; Run("month", () => { Game.Step(); return ""; }); f?.Invoke(); } }
void Act(string id, Arg with = default)
{
    if (!Game.Living || G().pending != null) return; var a = Game.deeds[id]; if (!a.When(Me())) { Count(seen, "not now " + id); return; }
    Rich(); Check("label", a.Label()); if (a.Odds != null && a.Odds(Me()) is not (>= 0 and <= 1)) Count(faults, "odds " + id); Run(id, () => Game.DoAction(id, with));
}
void Log() { foreach (var l in G().log) Check("journal", l.t); }

// a lord who becomes a count moves to the chief town, and a count who is crowned to the capital
for (int k = 0; k < 12; k++)
{
    if (!Live(Find(1, k * 7))) continue; int v = Sim.setts[Me().sett].prov, was = Me().sett; if (Sim.realms[Sim.provs[v].realm].capital == v) continue; Sim.GiveProv(v, G().id); Game.TakeSeat(); int town = Sim.provs[v].town;
    if (Me().title != 2 || Me().sett != town || Sim.setts[town].lord != G().id) Count(faults, $"the seat of a count: {Me().title} {Me().sett} {town}"); else Count(seen, was == town ? "lived there" : "moved to the town");
}
// a ruler moves the capital, to another county and within the county
for (int k = 0; k < 6; k++)
{
    if (!Live(Find(3, k))) continue; Rich(); int id = G().id, r = Me().tid; var l = Game.NewCapitals(); if (l.Count == 0) { Count(seen, "no other town"); continue; }
    int to = l[k % l.Count], v = Sim.setts[to].prov, old = Sim.realms[r].capital, count = Sim.provs[v].lord; Run("move the capital", () => Game.MoveCapital(to));
    if (Sim.realms[r].capital != v || Sim.provs[v].town != to || Me().sett != to || Me().title != 3 || Me().tid != r || Sim.provs[v].lord != id || Sim.setts[to].lord != id) Count(faults, "the capital did not move whole");
    if (old != v && count != id && Game.Alive(count) && Sim.provs[old].lord != count) Count(faults, "the count got nothing"); if (Game.NewCapitals() is { Count: > 0 } m) { Rich(); Game.MoveCapital(m[0]); if (Me().sett != to) Count(faults, "moved twice"); }
    Months(12); Log(); if (Game.Living && Me().title == 3 && Me().tid == r && Sim.realms[r].capital != v) Count(seen, "the capital was lost");
}
// a ruler gives the realm a name and a colour, and both are kept
if (Live(Find(3, 1)))
{
    int r = Me().tid; string other = Game.RealmShort(Sim.realms.First(x => x.alive && x.id != r).id); Run("rename", () => Game.RenameRealm("  Nowa   {Korona} ")); if (Game.RealmShort(r) != "Nowa Korona") Count(faults, "the name of the realm: " + Game.RealmShort(r));
    Game.RenameRealm(other); Game.RenameRealm("x"); if (Game.RealmShort(r) != "Nowa Korona") Count(faults, "took a name it should not"); Run("paint", () => Game.PaintRealm(Game.REALMINKS[3])); var kept = Path.GetTempFileName(); Saves.Save(kept); Saves.Load(kept); File.Delete(kept);
    if (Game.RealmShort(r) != "Nowa Korona" || Game.InkOf(r) != Game.REALMINKS[3]) Count(faults, "name or colour lost in saving"); Months(3); Log();
}
// founding
for (int k = 0; k < 8; k++)
{
    if (!Live(Find(2 + k % 2, k))) continue; Rich(); int n0 = Sim.setts.Count;
    foreach (var (id, w) in Game.WORKS)
    {
        if (!Game.Living) break; Rich(); int v = Me().title == 2 ? Me().tid : Sim.realms[Me().tid].capital; if (!Game.MayWork(v)) { Count(seen, "may not"); break; }
        if (w.Wild) { var l = Game.SpotsIn(v, id == "keep"); if (l.Count > 0) Run("work " + id, () => Game.StartWork(id, v, l[^1].Cell, id == "town" ? "Nowigród" : "")); else Count(seen, "no site " + id); }
        else if (Sim.PlacesOf(v).Where(s => Game.FitsWork(id, Sim.setts[s])).ToList() is { Count: > 0 } p) Run("work " + id, () => Game.StartWork(id, v, p[0])); else Count(seen, "no place " + id);
    }
    Months(22, () => { if (Game.Living) foreach (var w in G().works) Check("work", Game.WorkName(w)); }); Log(); for (int n = n0; n < Sim.setts.Count; n++) Count(seen, "new places"); if (Game.SNAME.Length != Sim.setts.Count || Game.SNAME.Any(x => x == "")) Count(faults, "names of new places");
}
// hired soldiers
for (int k = 0; k < 6; k++)
{
    if (!Live(Find(1 + k % 3, k * 3))) continue; Rich(); foreach (var t in Game.TROOPS) Run("hire", () => Game.Hire(t.Id, 5)); if (Sim.Followers(G().id) is not { } b || (int)Math.Round(b.men) != Game.HostMen()) Count(faults, "men in the engine");
    Run("post", () => Game.PostHost(true)); Run("post", () => Game.PostHost(false)); Months(8); Act("quell"); if (!Game.Living) continue; Run("dismiss", () => Game.Dismiss("foot", 2)); int n = Game.HostMen();
    void Poor() { if (!Game.Living) return; Me().wealth = 0; if (Me().title == 3) Sim.realms[Me().tid].treasury = 0; } Poor(); Months(3, Poor); Count(seen, Game.HostMen() < n ? "unpaid men left" : "unpaid men stayed");
}
// cults
for (int k = 0; k < 14; k++)
{
    if (!Live(Find(k % 4 == 0 ? 1 : 0, k * 11))) continue; Sim.ActOfGod(15, 0, Me().sett, 2, k % 4); G().secrets = 40; for (int z = 0; z < 8 && Game.CultKnown() == null; z++) Act("whisper"); Act("cultjoin");
    foreach (var id in new[] { "cultrite", "cultword", "cultblood", "cultgift", "cultrite", "cultlead", "cultblood", "cultgift" }) Act(id);
    if (Game.Living && G().cult != null)
    {
        G().cult!.favour = 60; int foe = Sim.Neighbour(Me().sett); if (foe != G().id && foe != NONE) Game.G.rel[foe] = new Tie { v = -90 }; Act("cultcurse"); if (Game.Living && G().cult != null) G().cult!.favour = 90; for (int z = 0; z < 5; z++) Act("cultlead");
        if (Game.Living && Game.MyCult() is { } c) { c.power = 100; Act("culthour"); Months(4); if (k % 3 == 0) Act("cultleave"); else if (k % 3 == 1) Act("cultdenounce"); else if (Game.Living && Game.MyCult() is { } d) { d.heat = 100; Months(2); } }
    }
    Act("inquisit"); if (Game.Living) { Me().Set(GIFTED); G().spells = 20; Act("cultnew", new Arg(k % 4)); Act("graves"); Months(3); } Log();
}
foreach (var e in Game.chances.Where(e => e.Id.StartsWith("dk-")).ToArray()) for (int z = 0; z < 6; z++)
{
    if (!Live(Find(z % 2, z * 13))) continue; Sim.covens.Clear(); Sim.ActOfGod(15, 0, Me().sett, 2, z % 4); int v = Sim.setts[Me().sett].prov; var c = Sim.covens.Find(c => Sim.setts[c.s].prov == v); if (c != null) c.power = 60;
    if (c != null && (e.Id == "dk-ask" || z % 2 == 1) && e.Id is not ("dk-visit" or "dk-lordcult")) { G().knows = c.s + " " + c.god; Act("cultjoin"); } int f = Sim.Neighbour(Me().sett); if (f != G().id && f != NONE) Game.G.rel[f] = new Tie { v = 70 };
    Sim.setts[Me().sett].menace = (byte)(e.Id == "dk-risen" ? 6 : e.Id == "dk-vampire" ? 7 : 0); if (e.Id is "dk-flagel" or "dk-pit") Sim.ActOfGod(1, 0, Me().sett, 3, 1); if (e.Weight() > 0) Run(e.Id, () => { Game.G.pending = e.Make(); return ""; }); else Count(seen, "not now " + e.Id);
}
// the hand of a god
Live(Find(1, 5)); foreach (int act in Game.ACTS.Keys) for (int scope = 0; scope < (act is 4 or 7 or 1 or 15 ? 3 : 4); scope++) { int s = scope, x = act == 10 ? dice.Next(Sim.realms.Count) : act == 15 ? s : 1 + s; Run("god " + act, () => Game.Heaven(act, s, Me().sett, 1 + s % 3, x)); }
foreach (int who in new[] { G().id, Find(0, 3), Find(0, 9) }) foreach (var d in "coin poor troops ill heal bless young gift free love county crown kill wake".Split(' '))
{
    Run("god " + d, () => Game.Touch(d, who, 250, "heavy", 3, 7)); if (d == "troops" && (Sim.Followers(who)?.men ?? 0) < 250) Count(faults, "troops from a god"); if (d == "coin" && Sim.people[who].wealth < 25000) Count(faults, "coins from a god");
}
// the record of wars
for (int k = 0; k < 120; k++) Game.WatchMonth(); for (int k = 0; k < 6; k++) { Live(Find(1, k * 5)); Months(60); Log(); Count(seen, "wars told", G().log.Count(l => l.w != NONE)); Count(seen, "battles told", G().log.Count(l => l.b != NONE)); }
var told = Enumerable.Range(0, Sim.WarCount).Select(Sim.WarOf).Where(w => w != null).ToList(); Console.WriteLine($"battles {Sim.BattleCount}, wars over {told.Count}, new places {Sim.setts.Count - Sim.FirstPlaces}");
foreach (var w in told) { int n = Game.BattlesOf(w!.att, w.def, w.start, w.end).Count; if (n != w.battles) Count(seen, $"battles differ"); }
for (int k = Math.Max(0, Sim.eventCount - 3000); k < Sim.eventCount; k++) Check("chronicle", Game.EvText(Sim.events[k % 8192]));
var name = Path.GetTempFileName(); Saves.Save(name); Saves.Load(name); Months(3); Console.WriteLine("kept: " + (Game.SNAME.Length == Sim.setts.Count && G().log.Count > 0));
Console.WriteLine(string.Join(", ", seen.Select(x => $"{x.Key} {x.Value}"))); Console.WriteLine($"{faults.Count} kinds of faults"); foreach (var (k, v) in faults.Take(30)) Console.WriteLine($"  {v} x {k}");
if (args.FirstOrDefault(a => a.StartsWith("say=")) is { } file) { File.WriteAllLines(file[4..], said); if (Speech.Missed != null) File.WriteAllLines(file[4..] + ".missed", Speech.Missed); }
return faults.Count == 0 ? 0 : 1;
