// Prints how each war in a saved game went and why it ended: what moved the score, when and where. Arguments: the .life file, and if you like part of the name of a realm.
using Lives.Engine;
using Lives.Play;
using static Lives.Engine.Defs;

if (args.Length == 0) { Console.WriteLine("Which saved game? dotnet run --project tests/wars -- autosave.life [part of a realm's name]"); return 2; }
Saves.Load(args[0]); string only = args.ElementAtOrDefault(1) ?? ""; int shown = 0; static string signed(float f) => f.ToString("+0.0;-0.0;0.0", System.Globalization.CultureInfo.InvariantCulture);
void Tell(string att, string def, int start, string end, List<Mark> diary)
{
    if (!$"{att} {def}".Contains(only, StringComparison.OrdinalIgnoreCase)) return; shown++;
    Console.WriteLine($"\n{att} attacks {def}, {Game.DateOf(start)}. {end}");
    foreach (var m in diary) Console.WriteLine($"  {Game.DateOf(m.month) + (m.until > m.month ? " to " + Game.DateOf(m.until) : ""),-32} {m.why,-9} {signed(m.to - m.from),7} = {signed(m.to),7}  {(m.place == NONE ? "" : Game.VNAME[m.place])}");
}
for (int k = 0; k < Sim.WarCount; k++) if (Sim.WarOf(k) is { } w) Tell(Game.VNAME[w.atn], Game.VNAME[w.den], w.start, $"Ended {Game.DateOf(w.end)}: {w.why}, score {signed(w.score)}, {(w.win == 2 ? "nobody won" : (w.win == 0 ? "the attacker" : "the defender") + " won")}, provinces taken: {w.taken.Count}.", w.diary);
foreach (var w in Sim.wars.Where(w => w.active)) Tell(Game.VNAME[Sim.realms[w.att].name], Game.VNAME[Sim.realms[w.def].name], w.start, $"Still going on, score {signed(w.score)}.", w.diary);
Console.WriteLine($"\n{shown} wars. Above 0 the attacker is ahead."); return 0;
