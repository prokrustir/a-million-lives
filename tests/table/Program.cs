// Several players in one world, all playing at random and mostly with one another. Checks that every life keeps to itself what is its own,
// that both sides hear of what passes between them, and that a saved world brings everybody back. Arguments: seed, people, years.
using Lives.Engine;
using Lives.Play;
using static Lives.Engine.Defs;

int Number(int k, int otherwise) => args.Length > k && int.TryParse(args[k], out int v) ? v : otherwise;
int seed = Number(0, 1), size = Number(1, 9000), years = Number(2, 40); var dice = new Random(seed); Game.dice = new Random(seed + 1);
var faults = new SortedDictionary<string, int>(); var seen = new SortedDictionary<string, int>(); void Count(IDictionary<string, int> d, string k) => d[k] = d.TryGetValue(k, out int n) ? n + 1 : 1; void Must(bool good, string what) { if (!good) Count(faults, what); }
T Pick<T>(IReadOnlyList<T> l) => l[dice.Next(l.Count)];
Game.NewWorld((uint)seed, size, 3);
int king = Game.Search(new Query { title = 3, ageMin = 20, ageMax = 45, max = 3 }).Ids[0]; Game.NewLife(king);
int Fresh() { for (int k = 0; k < 200; k++) { int i = Pick(Game.Search(new Query { ageMin = 16, ageMax = 30, max = 60, title = dice.Next(3) == 0 ? 2 : 0 }).Ids); if (Sim.HandOf(i) == null) return i; } return NONE; }
var table = Enumerable.Range(0, 4).Select(_ => Game.SitDown(Fresh(), "", "", 0)).ToList();
// two of them are neighbours of an age and rank to marry
var a = table[0]; int s = Game.P(a.who).sett; Sim.people[table[1].who].sett = (ushort)s; Sim.people[table[1].who].cls = Sim.people[a.who].cls; Sim.people[table[1].who].folk = Sim.people[a.who].folk;
if (Sim.people[table[1].who].Female == Sim.people[a.who].Female) Sim.people[table[1].who].flags ^= FEMALE; foreach (var h in new[] { a, table[1] }) { ref var x = ref Sim.people[h.who]; if (x.spouse != NONE) Sim.people[x.spouse].spouse = NONE; x.spouse = NONE; x.flags &= unchecked((ushort)~VOW); }
Sim.For(a, () => Console.WriteLine(Game.DoPerson("propose", table[1].who))); Sim.For(table[1], () => { Must(Game.G.pending?.title.Contains("hand") == true, "no question came"); Console.WriteLine(Game.Answer(0)); });
Must(Game.P(a.who).spouse == table[1].who && Game.P(table[1].who).spouse == a.who, "not married");
Console.WriteLine(Sim.For(a, () => Game.SpeakTo(table[1], "Good morning"))); Must(Game.At(table[1]).life!.log[^1].t.Contains("Good morning"), "nothing heard");
void Act(Hand h) => Sim.For(h, () =>
{
    if (Game.G == null) return;
    if (Game.G.dead != null) { if (Game.G.heirs.Where(i => Game.Alive(i) && Sim.HandOf(i) == null).ToList() is { Count: > 0 } l) { Count(seen, "heir"); Game.NewLife(Pick(l), Game.G); } else { Count(seen, "line ended"); Game.Leave(); Game.NewLife(Fresh()); } }
    for (int k = 0; k < 9 && Game.G.pending != null; k++) { Count(seen, "answered"); Game.Answer(dice.Next(Game.G.pending.opts.Count), "Ada"); }
    if (Game.G.dead != null) return;
    if (dice.Next(3) < 2) { var o = Pick(Sim.hands); if (o != h && Game.At(o).life is { dead: null } g && Game.PersonActions(g.id) is { Count: > 0 } l) { var d = l.Find(x => x.id == "propose")?.id ?? Pick(l).id; int t = g.id, n = g.log.Count, m = Game.G.id; Game.DoPerson(d, t); Count(seen, "to player: " + d); if (g.log.Count == n && Game.Alive(t)) Count(seen, "  unheard: " + d); } }
    else if (Game.deeds.Values.Where(d => d.Need == "" && d.When(Game.Me())).ToList() is { Count: > 0 } l) Game.DoAction(Pick(l).Id, new Arg(dice.Next(5)));
});
void Check(string when)
{
    var who = Sim.hands.Where(h => Game.At(h).life is { dead: null }).Select(h => h.who).ToList(); Must(who.Distinct().Count() == who.Count, $"{when}: two players in one person");
    foreach (var h in Sim.hands) if (Game.At(h).life is { } g)
    {
        if (g.dead == null) { Must(g.id == h.who, $"{when}: the hand and the life are different people"); Must(Game.P(h.who).Has(PLAYER), $"{when}: not marked as a player"); Must(Game.Alive(h.who), $"{when}: dead without knowing it"); }
        if (h.realm != NONE) Must(Sim.hands.Count(o => o.realm == h.realm) == 1, $"{when}: two lead one army");
    }
    foreach (var r in Sim.realms) if (r.alive && r.ruler != NONE) Must(r.player == Game.P(r.ruler).Has(PLAYER), $"{when}: the realm does not know who plays");
}
try
{
    for (int m = 0; m < years * 12; m++)
    {
        // keep them near one another, so that more than letters pass between them
        foreach (var h in table) if (h.who != NONE && Game.Alive(h.who) && Game.P(h.who).title == 0 && dice.Next(4) == 0 && Pick(table) is { } o && o.who != NONE && Game.Alive(o.who)) Sim.people[h.who].sett = (ushort)Game.P(o.who).sett;
        foreach (var h in Sim.hands.ToList()) { Act(h); foreach (var o in Sim.hands) Sim.For(o, Game.Fate); } Check("after deeds");
        if (m == 30) Game.At(table[3]).idle = true; foreach (var h in Sim.hands) Game.At(h).left = 1; Game.StepAll(); Check("after a month");
        if (Sim.remap != null) Count(seen, "new numbers");
        if (m == years * 6)
        {
            var before = Sim.hands.Select(h => (h.who, h.realm, Game.At(h).life?.log.Count, Game.At(h).number)).ToList(); var f = Path.GetTempFileName(); Saves.Save(f); Saves.Load(f); File.Delete(f);
            Must(Sim.hands.Select(h => (h.who, h.realm, Game.At(h).life?.log.Count, Game.At(h).number)).SequenceEqual(before), "loading lost a player"); Must(Game.At(Sim.hands[^1]).idle, "a loaded player is not idle"); Check("after loading"); foreach (var h in Sim.hands) Game.At(h).idle = false;
        }
    }
    var gone = Sim.hands[^1]; int was = gone.who; Game.StandUp(gone); Must(was == NONE || !Game.P(was).Has(PLAYER), "still marked after leaving");
}
catch (Exception x) { Count(faults, x.ToString()); }
foreach (var (k, n) in seen) Console.Write($"{k} {n}, "); Console.WriteLine();
foreach (var h in Sim.hands) Sim.For(h, () => { if (Game.G != null) Console.WriteLine($"{Game.Titled(Game.G.id)}: " + string.Join(" | ", Game.G.log.TakeLast(4).Select(l => l.t))); });
foreach (var (k, n) in faults) Console.WriteLine($"FAULT {n} × {k}"); Console.WriteLine($"{faults.Count} kinds of faults"); return faults.Count;
