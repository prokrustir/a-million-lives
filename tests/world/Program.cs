using Lives.Engine;
using static Lives.Engine.Defs;
int Arg(int i, int d) => args.Length > i ? int.Parse(args[i]) : d;
int seed = Arg(0, 1), yrs = Arg(1, 30), pop = Arg(2, 1_000_000), every = Arg(3, 5);
var t = System.Diagnostics.Stopwatch.StartNew();
Sim.Create((uint)seed, pop, new(Arg(4, 768), Arg(5, 46) / 100f, Arg(6, 24), Arg(7, 31)));
Console.WriteLine($"created {Sim.live.Count} people in {t.Elapsed.TotalSeconds:F1}s; {Sim.setts.Count} settlements {Sim.provs.Count} provinces {Sim.realms.Count} realms; person {System.Runtime.CompilerServices.Unsafe.SizeOf<Person>()} bytes");
Console.WriteLine("year   pop births deaths  wed | infant hunger battle sack plague pox measl flux typh flu | grain wage gini urb lit wealth moves | realms wars");
Console.WriteLine($"map {Geo.MW} by {Geo.MH}; folks " + string.Join(" ", Enumerable.Range(0, 5).Select(k => Sim.live.Count(i => Sim.people[i].folk == k))));
t.Restart();
for (int y = 0; y < yrs; y++)
{
    for (int m = 0; m < 12; m++) Sim.Tick();
    var x = Sim.years[^1]; if (x.year % every != 0) continue;
    float f = 1000f / x.pop; var c = x.cause;
    Console.WriteLine($"{x.year,4} {x.pop,7} {x.births * f,5:F1} {x.deaths * f,5:F1} {x.weds * f,5:F1} | {c[C_INFANT],5} {c[C_HUNGER],5} {c[C_BATTLE],4} {c[C_SACK],4} {c[1],6} {c[2],5} {c[3],5} {c[4],5} {c[5],5} {c[6],4} grey {c[7],4} mur {c[C_MURDER],3} birth {c[C_BIRTH],4} | {x.grain,5:F1} {x.wage,4:F1} {x.gini:F2} {x.urban:F2} {x.lit:F2} {x.wealth,6:F0} {x.moves,6} | {x.realms,2} {x.wars,2}");
}
Console.WriteLine($"{t.Elapsed.TotalSeconds / Math.Max(yrs, 1):F2}s per year");
for (int f = 0; f < NFAITH; f++) if (Sim.heads[f] != NONE) Console.WriteLine($"faith {f}: head {Sim.heads[f]} age {Sim.P(Sim.heads[f]).Age} occ {Sim.P(Sim.heads[f]).occ} alive {Sim.P(Sim.heads[f]).Alive}, {CREED[f]}");
