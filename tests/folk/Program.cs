// Looks at the parts that ordinary play reaches slowly: the life stories of many people, every happening put before somebody
// it can happen to, and a saved world that must go on exactly as the original does.
// Arguments: seed, people, "pl" for Polish, "say=file" to keep every sentence.
using System.Text.RegularExpressions;
using Lives.Engine;
using Lives.Play;
using static Lives.Engine.Defs;

int Number(int k, int otherwise) => args.Length > k && int.TryParse(args[k], out int v) ? v : otherwise;
int seed = Number(0, 3), size = Number(1, 60000); var all = new HashSet<string>(); var dice = new Random(seed); Game.dice = new Random(seed + 1);
var faults = new SortedDictionary<string, int>(); var bad = new Regex(@"NaN|∞|Lives\.|System\.|\bnull\b|  |\{|\}|\.\.(?!\.)|" + (args.Contains("pl") ? "" : @"\ba [aeio]\w+(?<!one|once)|") + @"someone unknown" + (args.Contains("pl") ? @"|\b([Tt]he|[Yy]ou|[Yy]our|and|of|with|is|are|were|that|from|her|his|she|has|have|not|but|they|it)\b" : ""));
void Fault(string s) => faults[s] = faults.GetValueOrDefault(s) + 1;
void Check(string where, string? t) { if (t != null) { var m = Speech.Missed; Speech.Missed = null; t = Speech.T(t); Speech.Missed = m; } if (t != null) lock (all) all.Add(t); if (t != null && bad.IsMatch(t)) Fault($"{where}: {bad.Match(t).Value} in “{(t.Length > 170 ? t[..170] : t)}”"); }

if (args.Contains("pl")) { Speech.ReadPolish(File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "../../../../../data/polish.txt"))); Speech.Polish = true; Speech.Missed = new(); }
AppDomain.CurrentDomain.ProcessExit += (_, _) => { if (args.FirstOrDefault(a => a.StartsWith("say=")) is { } f) { File.WriteAllLines(f[4..], all); if (Speech.Missed != null) File.WriteAllLines(f[4..] + ".missed", Speech.Missed); } };
Game.ReadDetails(File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "../../../../../data/details.txt")));
Game.ReadScenes(File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "../../../../../data/scenes.txt")));
var began = System.Diagnostics.Stopwatch.StartNew(); long first = 0; Game.NewWorld((uint)seed, size, 14, y => { if (y == 0) first = began.ElapsedMilliseconds; });
Console.WriteLine($"world made in {first} ms, then {(began.ElapsedMilliseconds - first) / 168} ms a month");
int Someone() => Sim.live[dice.Next(Sim.live.Count)];

// ---- stories
for (int n = 0; n < 6000; n++)
{
    int i = n % 5 == 0 ? dice.Next(Sim.peopleCount) : Someone(); var story = Game.StoryOf(i); var looks = Game.PortraitOf(i);
    foreach (var m in story) Check("story", m.Text); foreach (var t in looks) Check("portrait", t);
    if (n % 1000 == 1) Console.WriteLine($"{Game.FullName(i)}, {Game.AgeOf(Game.P(i))}, {Words.OCC[Game.P(i).occ]}\n  {string.Join("\n  ", looks)}\n  {string.Join("\n  ", story.Select(m => $"{Game.DateOf(m.Month)}: {m.Text}"))}\n");
}

// ---- the newer paths: made people, love out of wedlock, bondage, and the heads of the faiths
var tried = new Dictionary<string, int>();
void Chains(string when)
{
    foreach (int i in Sim.live.Where(_ => dice.Next(20) == 0).Append(Game.G?.id ?? 0))
    {
        var l = Sim.Children(i); if (l.Distinct().Count() != l.Count) Fault($"{when}: a child twice"); bool f = Sim.people[i].Female;
        if (l.Any(c => (f ? Sim.people[c].mother : Sim.people[c].father) != i)) Fault($"{when}: a stranger among the children");
    }
}
T? Do<T>(string where, Func<T> f) { try { tried[where] = tried.GetValueOrDefault(where) + 1; var r = f(); if (r is string s) Check(where, s); return r; } catch (Exception x) { Fault($"{where}: {x.GetType().Name} {x.Message} {(x.StackTrace ?? "").Split('\n')[0].Trim()}"); return default; } }
void Reply(string where) { for (int t = 0; t < 4 && Game.Living && Game.G.pending is { } e; t++) { Check(where, e.title); Check(where, e.text); foreach (var o in e.opts) { Check(where, o.t); Check(where, o.d); } Do(where + " answer", () => Game.Answer(dice.Next(e.opts.Count), "Testa")); } }
Chains("start");
for (int n = 0; n < 160; n++)
{
    var d = Game.DrawDraft(); d.age = dice.Next(17, 40); if (n % 4 == 0) { d.cls = CLERGY; d.occ = BISHOP; d.female = false; d.age = 40; d.attr[CHA] = d.attr[PIE] = 80; } else if (n % 4 == 1) { d.cls = THRALL; d.occ = THRALLW; } else if (n % 4 == 2) { d.cls = NOBLE; d.occ = COURTIER; d.title = dice.Next(1, 4); }
    Do("make", () => { Game.LiveAs(d); return 0; }); var G = Game.G; var p = Game.P(G.id); if (p.Attr(CHA) != d.attr[CHA] || Game.AgeOf(p) < d.age - 1 && p.folk == 0) Fault("the draft was not followed"); if (d.title != p.title) Fault($"title {d.title} became {p.title}");
    p.rep = 60; p.wealth += 200000; p.skill = 90; G.favour = 30; Chains("make");
    int mate = Sim.live.Where(i => Game.P(i) is var q && q.folk == p.folk && q.Has(FEMALE) != p.Has(FEMALE) && i != G.id && Game.BodyAge(q) is > 18 and < 40 && !Sim.Kin(i, G.id)).Skip(dice.Next(50)).FirstOrDefault(-1); if (mate < 0) continue;
    if (n % 3 == 0 && Game.Alive(Game.P(mate).spouse)) { } Game.P(mate).sett = p.sett; p.lover = mate; Game.P(mate).lover = G.id; Game.BondWith(mate).v = 70;
    for (int m = 0; m < 34 && Game.Living; m++)
    {
        Reply("scene"); if (!Game.Living) break; G.acts = 9; G.strain = 10; if (m % 6 == 0 && p.health < 60) p.health = 80;
        if (Game.Alive(mate)) { p.lover = mate; for (int k = 0; k < 3 && G.pending == null; k++) if (Game.PersonActions(mate).Any(a => a.id == "tryst")) Do("tryst", () => Game.DoPerson("tryst", mate)); if (G.pending == null && dice.Next(6) == 0) foreach (var w in new[] { "verses", "elope" }) if (Game.PersonActions(mate).Any(a => a.id == w)) Do(w, () => Game.DoPerson(w, mate)); }
        Reply("scene"); foreach (int c in G.rel.Keys.Concat(G.secret).Concat(G.thralls).Concat(Sim.Children(G.id)).Distinct().Where(Game.Alive).ToList()) foreach (var a in Game.PersonActions(c)) if (a.id is "claim" or "own" or "legit" or "raise" or "buykin" or "recognise" or "manumit" or "sellthrall" && dice.Next(4) == 0 && G.pending == null && Game.Living) { Check("label", a.t); Check("label", a.d); Do(a.id, () => Game.DoPerson(a.id, c)); }
        foreach (var w in new[] { "serveowner", "askfreedom", "rising", "buythrall", "backers", "depose", "synod" }) if (Game.Living && G.pending == null && Game.deeds[w].When(p) && dice.Next(w is "rising" or "depose" ? 12 : 3) == 0) { G.acts = 5; Do(w, () => Game.DoAction(w)); Reply(w); }
        if (Game.Living && G.pending == null && n % 4 == 0 && m == 10) { int f = p.faith; if (Sim.heads[f] >= 0 && Sim.heads[f] != G.id) Sim.Kill(Sim.heads[f], C_AGE); }
        if (Game.Living && G.pending == null && Game.MayReform(p.faith)) { G.acts = 5; G.seen["reform"] = -99; var k = (Sim.Reform)dice.Next(11); Do("reform", () => Game.DoReform(p.faith, k)); if (dice.Next(20) == 0) { Do("breakaway", Game.DoBreakAway); Reply("breakaway"); } }
        if (Game.Living && G.pending == null) Do("step", () => { Game.Step(); return 0; });
    }
    if (n % 8 == 0) Chains("play"); if (G.id >= 0) foreach (var l in G.log) Check("journal", l.t); Game.Leave();
}
Console.WriteLine("newer paths: " + string.Join(", ", tried.Select(x => $"{x.Key} {x.Value}")));

// ---- every happening at least a few times, in lives bent a little so that rare things can happen
var seen = new Dictionary<string, int>(); var clock = System.Diagnostics.Stopwatch.StartNew();
for (int n = 0; n < 6000 && clock.Elapsed.TotalSeconds < 100; n++)
{
    int i = n % 4 == 0 ? Game.Search(new Query { title = 1 + dice.Next(3), max = 40 }).Ids is var titled ? titled[dice.Next(titled.Count)] : 0 : n % 4 == 1 ? Game.Search(new Query { occ = [dice.Next(1, 57)], ageMin = 15, max = 30 }).Ids.FirstOrDefault(Someone()) : Someone();
    if (!Game.Alive(i)) continue;
    Game.NewLife(i); var p = Game.P(i); var g = Game.G;
    if (dice.Next(3) == 0) g.council = new Council { s = p.sett, rank = 1 + dice.Next(2), since = Sim.month, chest = 4000 * dice.NextDouble(), liked = dice.Next(100) };
    if (dice.Next(4) == 0) { p.ill = 1 + dice.Next(10); p.illm = 3; }
    if (dice.Next(4) == 0) p.skill = 80; if (dice.Next(4) == 0) p.rep = 60; if (dice.Next(5) == 0) p.wealth = 40000; if (dice.Next(6) == 0) { p.Set(JAILED); g.jail = 1; }
    if (dice.Next(3) == 0) foreach (var k in Game.ITEMS.Keys) g.items[k] = 1;
    if (dice.Next(4) == 0) { g.secrets = 3; g.crime = 2; g.spells = 30; g.favour = 40; } if (dice.Next(6) == 0) Game.S(p.sett).inf[PLAGUE] = 60;
    if (n % 500 == 499) Sim.Tick(); if (dice.Next(4) == 0) { g.flags["dog"] = 1; g.flags["shut"] = 1; g.strain = 90; if (g.council != null) g.council.skim = 2; g.pupil = Someone(); g.career = new Career { k = "service", r = 2 }; p.occ = STEWARD; }
    if (dice.Next(9) == 0) p.occ = FARMER;
    foreach (var k in Game.AMBITIONS.Keys.Take(1)) g.ambition = k; for (int k = 0; k < 3; k++) Game.BondWith(Sim.Neighbour(p.sett) is var o && o != NONE && o != i ? o : i == 0 ? 1 : 0).v = dice.Next(-90, 90);
    foreach (var c in Game.chances.OrderBy(_ => dice.Next()).ToList())
    {
        if (!Game.Living || seen.GetValueOrDefault(c.Id) > 12) continue;
        try
        {
            if (!(c.Weight() > 0) || c.Make() is not { } e) continue;
            seen[c.Id] = seen.GetValueOrDefault(c.Id) + 1; Check(c.Id, e.title); Check(c.Id, e.text);
            foreach (var o in e.opts) { Check(c.Id, o.t); Check(c.Id, o.d); if (o.o is { } odds && !(odds >= 0 && odds <= 1)) Fault($"{c.Id}: odds {odds}"); }
            if (e.opts.Count == 0) { Fault($"{c.Id}: no answers"); continue; }
            g.pending = e; Check(c.Id, Game.Answer(dice.Next(e.opts.Count), "Testa")); g.pending = null; g.story = null;
        }
        catch (Exception x) { Fault($"{c.Id}: {x.GetType().Name} {x.Message} {(x.StackTrace ?? "").Split('\n')[0].Trim()}"); g.pending = null; }
    }
    Game.Leave();
}
Console.WriteLine($"{seen.Count} of {Game.chances.Count} happenings seen. Never: {string.Join(' ', Game.chances.Select(c => c.Id).Where(c => !seen.ContainsKey(c)))}");

// ---- the scenes that belong to one person: every one of them, with every answer
foreach (var f in Game.SceneFaults()) Fault("scenes.txt: " + f);
var own = Game.chances.First(c => c.Id == "own"); var scenes = new Dictionary<string, HashSet<int>>(); clock.Restart();
for (int n = 0; n < 400000 && clock.Elapsed.TotalSeconds < 45; n++)
{
    int i = Someone(); if (!Game.Alive(i) || Game.P(i).Has(JAILED)) continue; Game.NewLife(i); if (own.Weight() == 0) { Game.Leave(); continue; }
    var m = own.Make(); if (m == null) { Game.Leave(); continue; }
    var done = scenes.TryGetValue(m.title, out var h) ? h : scenes[m.title] = new(); int k = Enumerable.Range(0, m.opts.Count).FirstOrDefault(x => !done.Contains(x), dice.Next(m.opts.Count)); done.Add(k);
    Check("own", m.title); Check("own", m.text); foreach (var o in m.opts) Check("own answer", o.t); Game.G.pending = m; Check("own end", Game.Answer(k)); Game.Leave();
}
Console.WriteLine($"{scenes.Count} of {Game.SceneCount} scenes of one's own seen, {scenes.Values.Sum(h => h.Count)} answers. Never: {string.Join(", ", Game.SceneTitles.Where(t => !scenes.ContainsKey(t)))}");
// ---- a child has the father it was conceived by, also when he is dead or gone before the birth, and it stands beside him in the family
{
    int late = 0, left = 0, w = NONE, man = NONE; int now(int i) => i == NONE ? NONE : Sim.remap![i]; void renumber() { w = now(w); man = now(man); } Sim.Renumbered += renumber; // people get new numbers when the dead are cleared away
    foreach (bool wed in new[] { true, false }) foreach (bool dies in new[] { true, false }) for (int n = 0; n < 12; n++)
    {
        if (wed && !dies) break; // nobody parts from a husband
        man = NONE; w = Sim.live.Where(i => Sim.people[i] is { Female: true, preg: 0, title: 0, Body: > 18f and < 40f } x && (wed ? x.spouse != NONE && Sim.people[x.spouse].folk == x.folk && Sim.people[x.spouse].title == 0 : x.spouse == NONE && x.lover == NONE)).Take(60).ToArray() is { Length: > 0 } some ? some[dice.Next(some.Length)] : NONE; if (w == NONE) break;
        man = wed ? Sim.people[w].spouse : Sim.live.Where(i => Sim.people[i] is { Female: false, spouse: NONE, lover: NONE, title: 0, Body: > 18f and < 50f } x && x.folk == Sim.people[w].folk && !Sim.Kin(i, w)).Take(60).ToArray() is { Length: > 0 } men ? men[dice.Next(men.Length)] : NONE; if (man == NONE) break;
        if (!wed) { Sim.people[w].lover = man; Sim.people[man].lover = w; }
        int since = Sim.month, c = NONE; bool played = n % 3 == 0; Sim.Conceive(w, man); if (played) Game.NewLife(w);
        if (dies) Sim.Kill(man, C_AGE); else Sim.people[w].lover = Sim.people[man].lover = NONE;
        if (n % 3 == 1) { using var file = new MemoryStream(); Sim.Save(new BinaryWriter(file)); file.Position = 0; Sim.Load(new BinaryReader(file)); }
        for (int m = 0; m < 11 && c == NONE && Game.Alive(w); m++) { Sim.people[w].health = 90; Sim.people[w].ill = 0; if (!played) { Sim.people[w].spouse = NONE; Sim.Tick(); } else { Game.G.pending = null; Game.Step(); } if (w != NONE) c = Sim.Children(w).FirstOrDefault(k => Sim.people[k].birth > since, NONE); }
        if (played) Game.Leave(); if (c == NONE) continue; if (dies) late++; else left++;
        if (Sim.people[c].father != man) Fault($"father forgotten: wed {wed}, dead {dies}, played {played}"); if (Sim.people[c].Has(BASTARD) == wed) Fault($"lawful or not: wed {wed}, dead {dies}, played {played}");
        if (!Game.Households(w).Exists(h => h.With == man && h.Kids.Contains(c)) || !Game.Households(man).Exists(h => h.With == w && h.Kids.Contains(c))) Fault("a parent is missing from the family");
    }
    Sim.Renumbered -= renumber;
    int unknown(int i) => Game.Households(i).Where(h => h.With == NONE).Sum(h => h.Kids.Count);
    // the dead of the player's family are not cleared away with the others
    int me = Sim.live.First(i => Sim.people[i] is { spouse: not NONE, mother: not NONE, father: not NONE } x && Game.Alive(x.mother) && Sim.Children(i).Count > 1); Game.NewLife(me);
    Sim.Kill(Sim.live.Last(i => Game.Alive(i) && !Sim.people[i].Has(PINNED)), C_AGE); Sim.Kill(Sim.people[me].mother, C_AGE); Sim.Kill(Sim.people[me].spouse, C_AGE); int before = Sim.peopleCount, had = Game.Households(me).Sum(h => h.Kids.Count), lost = unknown(me);
    void engine(string name, params object[] with) => typeof(Sim).GetMethod(name, System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.Static)!.Invoke(null, with); engine("Reindex"); engine("Compact", 0); me = Sim.player;
    if (Sim.peopleCount >= before) Fault("nobody was cleared away"); if (Sim.people[me].mother == NONE) Fault("the player's dead mother is gone"); if (Game.Households(me).Sum(h => h.Kids.Count) != had || unknown(me) != lost) Fault("the player's dead husband or wife is gone");
    Game.Leave();
    Chains("late births"); Console.WriteLine($"{late} children born after their father’s death, {left} after their parents parted"); if (late < 10 || left < 4) Fault("too few births to judge by");
}
// ---- whoever was born out of wedlock inherits neither money, land nor title until made lawful
{
    ref Person who(int i) => ref Sim.people[i]; int son(int mo, int fa, bool wed, int born) { int i = Sim.Birth(mo, fa, wed); who(i).Clear(FEMALE); who(i).birth = (short)(Sim.month - born); who(i).wealth = who(i).land = 0; return i; }
    int estates = 0; int another(int w) => Sim.live.FindIndex(i => i != w && Sim.people[i] is { Female: true, title: 0 } x && x.folk == Sim.people[w].folk && x.spouse != Sim.people[w].spouse); // a rare folk may have no other woman
    foreach (int w in Sim.live.Where(i => Sim.people[i] is { Female: true, child: NONE, title: 0, spouse: not NONE } x && Sim.people[x.spouse] is { child: NONE, title: 0, IsPlayer: false } && another(i) >= 0).Take(4).ToArray())
    {
        int h = who(w).spouse, other = Sim.live[another(w)];
        int natural = son(other, h, false, 300), eldest = son(w, h, true, 290), second = son(w, h, true, 280), grandchild = son(other, eldest, true, 1);
        for (int law = 0; law < 5; law++)
        {
            if (Sim.Heir(h, law) == natural) Fault($"a natural child stands to inherit a title, law {law}"); if (Sim.Heir(second, law) == natural) Fault($"a natural brother stands to inherit a title, law {law}");
            if (Sim.Heir(grandchild, law) == natural) Fault($"a natural uncle stands to inherit a title, law {law}");
        }
        // the estate of a gentleman, and the purse of somebody who leaves only a natural child
        who(h).cls = GENTRY; who(h).wealth = 1000; who(h).land = 600; Sim.Kill(h, C_AGE); if (who(natural).wealth + who(natural).land > 0 || who(eldest).land != 600 || who(second).wealth <= 0) Fault("a natural son took from an estate");
        int late = son(other, second, false, 1); who(second).wealth = 100; who(grandchild).Set(BASTARD); Sim.Kill(eldest, C_AGE); who(second).wealth = 100; who(second).land = 0; Sim.Kill(second, C_AGE); if (who(late).wealth > 0) Fault("an only natural child inherited");
        int made = son(other, natural, false, 1); who(made).Clear(BASTARD); who(natural).spouse = NONE; who(natural).wealth = 100; Sim.Kill(natural, C_AGE); if (who(made).wealth != 100) Fault("a child made lawful did not inherit"); estates++;
    }
    Sim.Reindex(); Console.WriteLine($"{estates} estates left with a natural child in the family"); if (estates < 2) Fault("too few estates to judge by");
}
// ---- the journal of every life that was played is kept whole: past nine hundred lines, for an heir, after leaving and coming back, for a player who gets up, and in a save
{
    Game.lived.Clear(); int one = Sim.live.First(i => Sim.people[i] is { title: 0, Body: > 20f and < 40f } && Sim.HandOf(i) == null), two = Sim.live.First(i => i != one && Sim.people[i].Body is > 20f and < 40f && Sim.HandOf(i) == null), three = Sim.live.First(i => i != one && i != two && Sim.people[i].Body is > 20f and < 40f && Sim.HandOf(i) == null);
    int lines(int i) => Game.ChronicleOf(i)?.log.Count(l => l.t.StartsWith("line ")) ?? 0; void write(int n) { for (int k = 0; k < n; k++) Game.Say("line " + k); }
    Game.NewLife(one); write(2500); if (lines(one) != 2500) Fault("a journal was cut"); Game.Leave(); if (lines(one) != 2500) Fault("a journal was lost when its life was left");
    Game.NewLife(one); write(10); if (lines(one) != 2510 || Game.lived.Count != 0) Fault("a journal does not go on when its life is taken up again");
    Sim.Kill(one, C_AGE); Game.Fate(); var from = Game.G; Game.NewLife(two, from); write(5); if (lines(one) != 2510 || lines(two) != 5) Fault("the journal of the dead was lost to the heir");
    var guest = Game.SitDown(three, "", "", 0); Sim.For(guest, () => write(7)); if (lines(three) != 0) Fault("a player reads the journal of another"); Game.StandUp(guest); if (lines(three) != 7) Fault("the journal of a player who got up was lost");
    var played = Game.LivesPlayed(); if (played.Count != 3 || played[0].id != two || played.Single(c => c.id == one).book?.death != Sim.month || !played.Single(c => c.id == three).ai || played.Count(c => c.ai) != 1) Fault("the list of the lives that were played is wrong");
    var file = Path.GetTempFileName(); Saves.Save(file); Game.lived.Clear(); Saves.Load(file); File.Delete(file); if (lines(one) != 2510 || lines(two) != 5 || lines(three) != 7) Fault("a journal was lost in the save"); if (Game.LivesPlayed().Count != 3) Fault("a life that was played was lost in the save"); Game.Leave(); Game.lived.Clear();
}
// ---- a great fair brings trade and no damage, and a sacked town pays its council less
{
    var town = Sim.setts.MaxBy(z => z.pop)!; var v = Sim.ProvOf(town.id); Game.NewLife(Sim.live.First(i => Sim.people[i] is { title: 0, Body: > 20f } x && x.sett == town.id));
    Game.G.council = new Council { s = town.id, rank = 2, since = Sim.month, chest = 9999, liked = 50 }; float dev = town.dev, trade = v.trade, pay = v.inc[PEDLAR] = v.wage * 0.8f;
    Game.POLICY["fair"].Run(); if (town.dev != dev) Fault("a fair damaged the town"); if (v.trade <= trade || v.inc[PEDLAR] <= pay) Fault("a fair brought no trade");
    for (int k = 0; k < 50; k++) Game.POLICY["fair"].Run(); if (v.inc[PEDLAR] > v.wage * 1.21f || v.inc[MERCHANT] > Math.Max(v.wage * 14.01f, 1)) Fault("many fairs make trade pay without end");
    town.dev = 0; double whole = Game.TownDues(town); town.dev = 1; if (Game.TownDues(town) >= whole) Fault("a sacked town pays as much as a whole one"); town.dev = dev; Game.Leave();
}
// ---- a crown must pass to the heir whom the player goes on as
int kings = 0, crowned = 0;
for (int t = 0; t < 40; t++)
{
    int k = Game.Search(new Query { title = 3, livingChildren = true, max = 1 }).Ids.FirstOrDefault(NONE); if (k == NONE) break;
    var r = Game.R(Game.P(k).tid); int heir = r.gov is 2 or 3 ? NONE : Sim.Heir(k, r.law); if (heir == NONE || !Game.Children(k).Contains(heir)) continue;
    Game.NewLife(k); Game.Me().health = 1; for (int n = 0; n < 900 && Game.Living; n++) { if (Game.G.pending != null) Game.Answer(0, "Testa"); if (Game.Living) { Game.Me().health = 1; Game.Me().ill = 0; Game.Step(); } }
    if (Game.G.dead == null || Game.G.dynasty[^1].title == "" || !Game.G.heirs.Contains(heir)) { Game.Leave(); continue; }
    if (Sim.realms[r.id].ruler != k && Sim.realms[r.id].ruler != NONE && Sim.realms[r.id].ruler != heir) { Game.Leave(); continue; }
    kings++; Game.NewLife(heir, Game.G); Game.Step(); if (Game.P(Game.G.id).title == 3) crowned++; else Console.WriteLine($"  {Game.FullName(k)} of the {Game.RealmName(r.id)}, {Words.LAW[r.law]}: {(r.ruler == NONE ? "nobody" : Game.Titled(r.ruler))} rules now{(r.alive ? "" : ", for the realm has fallen")}"); Game.Leave();
}
Console.WriteLine($"{crowned} of {kings} heirs were crowned");
// ---- saving
Game.NewLife(Someone()); Game.Follow(Someone()); Game.G.log.Add(new Line { m = 3, t = "a “line” with ü" });
string path = Path.Combine(Path.GetTempPath(), "lives-test.save"); clock.Restart(); Saves.Save(path); Console.WriteLine($"saved {Sim.live.Count} people in {clock.ElapsedMilliseconds} ms, {new FileInfo(path).Length / 1048576.0:0.0} MB");
var head = Saves.Peek(path)!; if (head.Who != Game.FullName(Game.G.id)) Fault("heading " + head);
ulong State() { ulong h = 14695981039346656037; void Mix(double v) { h ^= (ulong)BitConverter.DoubleToInt64Bits(v); h *= 1099511628211; } foreach (int i in Sim.live) { ref var x = ref Sim.people[i]; Mix(i); Mix(x.wealth); Mix(x.health); Mix(x.spouse); Mix(x.sett); Mix(x.mem[2]); } foreach (var v in Sim.provs) { Mix(v.price[0]); Mix(v.realm); Mix(v.unrest); } foreach (var r in Sim.realms) { Mix(r.treasury); Mix(r.war); } return h; }
ulong OnFrom() { for (int k = 0; k < 30; k++) Sim.Tick(); return State(); }
var was = State(); int log = Game.G.log.Count, id = Game.G.id; var goes = OnFrom(); clock.Restart(); Saves.Load(path); Console.WriteLine($"opened in {clock.ElapsedMilliseconds} ms");
if (State() != was) Fault("the opened world is not the saved one"); if (Game.G.log.Count != log || Game.G.id != id || Game.followed.Count != 1) Fault("the opened life is not the saved one");
if (OnFrom() != goes) Fault("the opened world goes on differently"); File.Delete(path);

Console.WriteLine($"\n{faults.Count} kinds of faults"); foreach (var (k, v) in faults) Console.WriteLine($"  {v} x {k}");
return faults.Count == 0 ? 0 : 1;
