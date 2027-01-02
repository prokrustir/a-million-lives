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
// a battle waits, peace comes, and the next war anywhere gets the same place in Sim.wars: nobody may be called to it
void Slots()
{
    int k = Array.FindIndex(Sim.wars, w => w.active); for (int m = 0; k < 0 && m < 240; m++) { Game.WatchMonth(); k = Array.FindIndex(Sim.wars, w => w.active); } if (k < 0) { Fault("no war to try the slots with"); return; }
    var h = Sim.hands[0]; int a = Sim.wars[k].att, d = Sim.wars[k].def; Sim.Lead(a, NONE, 1); h.war = k; if (!Sim.FightWaits) Fault("a battle in one's own war does not wait"); Sim.Peace(k, Ending.Asked); if (h.war != NONE) Fault("a battle still waits after the peace");
    var o = Sim.realms.Where(r => r.alive && r.id != a && r.id != d).Take(2).ToList(); Sim.wars[k] = new War { att = o[0].id, def = o[1].id, active = true }; h.war = k; if (Sim.FightWaits) Fault("a battle in the war of others waits"); Sim.wars[k].active = false; Sim.Lead(NONE, NONE, 1); Count("slots tried");
}
// whoever holds all the land in reach gets some of it at the peace, and a war in which nobody can reach the other does not drag on
void Reach()
{
    bool meet(int a, int d) => Sim.provs.Any(v => v.realm == a && Sim.adj[v.id].Any(e => Sim.provs[e.To].realm == d)); int landed = 0, tried = 0; List<Realm> calm() => Sim.realms.Where(x => x.alive && x.war == 0 && x.provs > 0).OrderByDescending(x => x.pop).ToList();
    War? open(Realm a, Realm d, int cause) { a.ally = d.ally = 0; Sim.Declare(a.id, d.id, cause, d.capital); return Sim.wars.FirstOrDefault(w => w.active && w.att == a.id && w.def == d.id); }
    for (int n = 0; n < 6; n++)
    {
        var l = calm(); var (a, d) = l.SelectMany((x, k) => l.Skip(k + 1).Where(y => meet(x.id, y.id)).Select(y => (x, y))).ElementAtOrDefault(n); if (a == null) break;
        var far = Sim.provs.FirstOrDefault(v => v.realm != a.id && v.realm != d.id && Sim.realms[v.realm] is { provs: > 2 } o && o.capital != v.id && v.occup == 255 && !Sim.adj[v.id].Any(e => Sim.provs[e.To].realm == a.id || Sim.provs[e.To].realm == d.id)); if (far == null) continue;
        if (open(a, d, 0) is not { } w) continue; foreach (var v in Sim.provs) if (v.realm == d.id) v.occup = a.id; far.realm = d.id; w.score = 11; tried++; int had = Sim.WarCount;
        for (int m = 0; m < 30 && w.active; m++) Game.WatchMonth(); for (int k = had; k < Sim.WarCount; k++) if (Sim.WarOf(k) is { } p && p.start == w.start && p.att == w.att && p.def == w.def) { Count("all in reach held: " + p.why); if (p.why == Ending.Reached) { landed++; if (p.taken.Count == 0) Fault("all the land in reach was held, and none was kept"); } }
    }
    if (tried > 2 && landed == 0) Fault("nobody who held all the land in reach got a peace for it");
    var c = calm(); var (e, f) = c.SelectMany(x => c.Where(y => y != x && !meet(x.id, y.id)).Select(y => (x, y))).FirstOrDefault(); if (e == null || open(e, f, 3) is not { } far2) return;
    for (int m = 0; m < 9 && far2.active; m++) Game.WatchMonth(); if (far2.active && !meet(e.id, f.id) && !Sim.provs.Any(v => v.realm == e.id && v.occup == f.id || v.realm == f.id && v.occup == e.id)) Fault("a war drags on in which nobody can reach the other"); Count("wars out of reach");
}
// every war that is over says why, and its diary adds up to its score, also after saving and loading
void Diaries()
{
    void look(string when)
    {
        for (int k = 0; k < Sim.WarCount; k++) if (Sim.WarOf(k) is { } w)
        {
            Count($"war ended: {w.why}{when}"); if (w.why == Ending.Unknown) Fault("a war ended without a reason" + when); if ((w.diary.Count > 0 ? w.diary[^1].to : 0) != w.score) Fault("a diary does not end at the score" + when);
            for (int n = 1; n < w.diary.Count; n++) if (w.diary[n].from != w.diary[n - 1].to) Fault("a diary has a gap" + when);
        }
    }
    look(""); int had = Sim.WarCount; var file = Path.GetTempFileName(); Saves.Save(file); Saves.Load(file); File.Delete(file); if (Sim.WarCount != had) Fault("wars were lost in the save"); look(", loaded");
}
T Pick<T>(IReadOnlyList<T> l) => l[dice.Next(l.Count)]; void Live(int i) { Game.NewLife(i, null); Game.Me().health = 90; } void Rich() { Game.Me().wealth = 1e6; Game.G!.acts = 2; }
Game.NewWorld((uint)seed, size, 1); for (int k = 0; k < 14; k++) Game.WatchMonth(); int seats = Sim.realms.Where(r => r.alive).Sum(r => Sim.council[r.id].Count(i => i != NONE)); Console.WriteLine($"seats filled {seats} of {Sim.realms.Count(r => r.alive) * 6}");
int wars = 0, won = 0, months = 0;
for (int k = 0; k < 10; k++)
{
    var l = Game.Search(new Query { title = 3, ageMin = 18, ageMax = 50, max = 5 }).Ids; if (l.Count == 0) break; Live(l[0]); int r = Game.Me().tid; for (int s = 0; s < 6; s++) { int o = s; var n = Sim.Nominees(r, s, 12); if (n.Count > 0) Run("seat", () => Game.GiveSeat(o, n[0])); }
    int foe = Sim.realms.FindIndex(o => o.alive && o.id != r && Sim.provs.Any(v => v.realm == o.id && Sim.adj[v.id].Any(e => Sim.provs[e.To].realm == r))); if (foe < 0) continue; Sim.realms[r].treasury = 90000; Run("war", () => Game.RealmAct("war", 0, foe)); Run("manner", () => Game.OrderManner(2)); wars++;
    for (int m = 0; m < 60 && Game.Living && Sim.realms[r].war != 0; m++) { Game.Me().health = 90; months++; Run("month", () => { Game.Step(); if (Game.G!.fight is { } b && !Game.AtWarWith(r, b.foe)) Fault("a battle in the war of others"); return null; }); if (Game.Fronts(r) is { Count: > 0 } f && m % 9 == 0 && Game.Leads() == r) Run("aim", () => Game.OrderAim(f[0])); } won += (int)Game.G!.flags["won"]; if (!Game.Living) { Count("died at war"); continue; }
    if (Game.Me().title == 3) { Sim.council[r].ToList(); foreach (var c in Game.chances.Where(c => c.Id.StartsWith("ct-"))) if (c.Weight() > 0) Run(c.Id, () => { Game.G.pending = c.Make(); return null; }); else Count("not now " + c.Id); if (Game.Living) { Rich(); Run("callcouncil", () => Game.DoAction("callcouncil")); } }
}
if (Game.G != null) Game.Leave(); Slots(); Reach(); Diaries(); Console.WriteLine($"wars {wars}, months {months}, battles won {won}");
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
