// Plays rulers, councillors, commanders and candidates, with their battles and elections, and reports what went wrong. Arguments: seed, people, "wise", "pl", "say=file".
using System.Text.RegularExpressions;
using Lives.Engine;
using Lives.Play;
using static Lives.Engine.Defs;

int seed = args.Length > 0 ? int.Parse(args[0]) : 3, size = args.Length > 1 ? int.Parse(args[1]) : 100000; bool wise = args.Contains("wise"), pl = args.Contains("pl"); var dice = new Random(seed); Game.dice = new Random(seed + 1);
string data = Path.Combine(AppContext.BaseDirectory, "../../../../../data/"); if (pl) { Speech.ReadPolish(File.ReadAllText(data + "polish.txt")); Speech.Polish = true; Speech.Missed = new(); }
Game.ReadDetails(File.ReadAllText(data + "details.txt")); Game.ReadScenes(File.ReadAllText(data + "scenes.txt"));
var tally = new SortedDictionary<string, int>(); var errors = new SortedDictionary<string, int>(); var said = new HashSet<string>(); var bad = new Regex(@"NaN|∞|Lives\.|System\.|  |\{|\}");
void Count(string k) => tally[k] = tally.GetValueOrDefault(k) + 1; void Fault(string k) => errors[k] = errors.GetValueOrDefault(k) + 1;
void Check(string where, string? t) { if (t == null) return; said.Add(t); if (bad.IsMatch(t)) Fault(where + ": " + t); }
void Run(string name, Func<string?> f) { try { Count(name); Check(name, f()); Clear(); } catch (Exception e) { Fault($"{name}: {e.Message} {string.Join(" ", (e.StackTrace ?? "").Split('\n').Take(2)).Trim()}"); if (Game.G != null) Game.G.pending = null; } }
void Clear()
{
    for (int n = 0; Game.G is { pending: { } e, dead: null } && n < 14; n++)
    {
        Check("event", e.title + ". " + e.text); foreach (var o in e.opts) Check("option", o.t + ". " + o.d); var f = Game.G.fight; int k = f is { over: 0, turn: > 0 } && wise ? new[] { 1, 2, 0 }[f.plan] : dice.Next(e.opts.Count); if (e.mine != null) Count("battle scenes"); Check("answer", Game.Answer(k, "Name"));
    }
}
T Pick<T>(IReadOnlyList<T> l) => l[dice.Next(l.Count)]; void Live(int i) { Game.NewLife(i, null); Game.Me().health = 90; } void Rich() { Game.Me().wealth = 1e6; Game.G!.acts = 2; }
Game.NewWorld((uint)seed, size, 1); for (int k = 0; k < 14; k++) Game.WatchMonth(); int seats = Sim.realms.Where(r => r.alive).Sum(r => Sim.council[r.id].Count(i => i != NONE)); Console.WriteLine($"seats filled {seats} of {Sim.realms.Count(r => r.alive) * 6}");
int wars = 0, won = 0, months = 0;
for (int k = 0; k < 10; k++)
{
    var l = Game.Search(new Query { title = 3, ageMin = 18, ageMax = 50, max = 5 }).Ids; if (l.Count == 0) break; Live(l[0]); int r = Game.Me().tid; for (int s = 0; s < 6; s++) { int o = s; var n = Sim.Nominees(r, s, 12); if (n.Count > 0) Run("seat", () => Game.GiveSeat(o, n[0])); }
    int foe = Sim.realms.FindIndex(o => o.alive && o.id != r && Sim.provs.Any(v => v.realm == o.id && Sim.adj[v.id].Any(e => Sim.provs[e.To].realm == r))); if (foe < 0) continue; Sim.realms[r].treasury = 90000; Run("war", () => Game.RealmAct("war", 0, foe)); Run("manner", () => Game.OrderManner(2)); wars++;
    for (int m = 0; m < 60 && Game.Living && Sim.realms[r].war != 0; m++) { Game.Me().health = 90; months++; Run("month", () => { Game.Step(); return null; }); if (Game.Fronts(r) is { Count: > 0 } f && m % 9 == 0 && Game.Leads() == r) Run("aim", () => Game.OrderAim(f[0])); } won += (int)Game.G!.flags["won"]; if (!Game.Living) { Count("died at war"); continue; }
    if (Game.Me().title == 3) { Sim.council[r].ToList(); foreach (var c in Game.chances.Where(c => c.Id.StartsWith("ct-"))) if (c.Weight() > 0) Run(c.Id, () => { Game.G.pending = c.Make(); return null; }); else Count("not now " + c.Id); if (Game.Living) { Rich(); Run("callcouncil", () => Game.DoAction("callcouncil")); } }
}
Console.WriteLine($"wars {wars}, months {months}, battles won {won}");
for (int k = 0; k < 24; k++)
{
    var l = Game.Search(new Query { cls = [GENTRY, NOBLE], ageMin = 25, ageMax = 50, max = 24 }).Ids; if (l.Count == 0) break; Live(Pick(l)); if (Game.Me().title == 3) continue; Game.G!.favour = 40; Game.Me().rep = 60;
    for (int z = 0; z < 8 && Game.Living && Game.MyOffice() < 0; z++) { Rich(); Run("askoffice", () => Game.DoAction("askoffice")); } if (!Game.Living || Game.MyOffice() < 0) continue; Count("office " + Game.MyOffice());
    for (int z = 0; z < 4; z++) { Rich(); Run("duty", () => Game.DoAction("duty")); } for (int z = 0; z < 8 && Game.Living; z++) Run("month in office", () => { Game.Step(); return null; }); if (Game.Living && Game.MyOffice() >= 0) { Rich(); Run("skim", () => Game.DoAction("skim")); } if (Game.Living && Game.MyOffice() >= 0) Run("resign", () => Game.DoAction("resign"));
}
int held = 0, mine = 0, side = 0;
for (int k = 0; k < 40; k++)
{
    var rs = Sim.realms.Where(r => r.alive && r.ruler != NONE && Sim.Elective(r.id) && Sim.Race(r.id).Votes.Count > 2).ToList(); if (rs.Count == 0) break; int r = Pick(rs).id; var l = k % 3 == 2 ? Game.Search(new Query { realm = r, cls = [GENTRY, NOBLE], ageMin = 20, ageMax = 50, max = 20 }).Ids : Sim.Race(r).Votes.Select(e => e.Voter).ToList(); if (l.Count == 0) continue;
    Live(Pick(l)); if (Game.RealmOf(Game.Me()) != r || Game.Me().title == 3) { Count("elsewhere"); continue; } foreach (var c in Game.chances.Where(c => c.Id.StartsWith("el-"))) if (Game.Living && c.Weight() > 0) Run(c.Id, () => { Game.G!.pending = c.Make(); return null; }); if (!Game.Living) continue;
    if (Game.deeds["stand"].When(Game.Me())) Run("stand", () => Game.DoAction("stand")); if (k % 4 == 1) { int c = Sim.Race(r).Standing.Find(i => i != Game.G!.id && Game.PersonActions(i).Any(a => a.id == "vt-back")); if (c > 0) { Rich(); Run("vt-back", () => Game.DoPerson("vt-back", c)); } }
    for (int z = 0; z < 24; z++) { var e = Pick(Sim.Race(r).Votes); if (e.Voter == Game.G!.id) continue; Rich(); Game.G.secrets = 2; var can = Game.PersonActions(e.Voter).Where(a => a.id is "vt-talk" or "vt-gift" or "vt-seat" or "vt-dare").ToList(); if (can.Count > 0) { var a = Pick(can); Check("offer", a.t + ". " + a.d); Run(a.id, () => Game.DoPerson(a.id, e.Voter)); } }
    int s = Game.MySide(), last = Sim.ballot.Month; Sim.Kill(Sim.realms[r].ruler, 3); for (int z = 0; z < 5 && Game.Living && Sim.ballot.Month == last; z++) { Game.Me().health = 90; Run("month", () => { Game.Step(); if (Sim.vacant != NONE && Game.G!.pending != null) Count("empty throne"); return null; }); }
    if (Sim.ballot.Month == last) { Count("no vote"); continue; } held++; if (Sim.ballot.Winner == Game.G!.id) mine++; else if (Sim.ballot.Winner == s) side++;
}
Console.WriteLine($"votes {held}, won {mine}, side won {side}"); Console.WriteLine(string.Join(", ", tally.Select(x => $"{x.Key} {x.Value}"))); Console.WriteLine($"{errors.Count} kinds of faults"); foreach (var (k, n) in errors.Take(25)) Console.WriteLine($"  {n} × {k}");
if (args.FirstOrDefault(a => a.StartsWith("say=")) is { } path) { File.WriteAllLines(path[4..], said); if (Speech.Missed != null) File.WriteAllLines(path[4..] + ".missed", Speech.Missed); }
