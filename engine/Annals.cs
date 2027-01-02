namespace Lives.Engine;

using static Defs;

/// <summary>One side of a battle: the realm, the province it was named after, its men, how many of them fell, who led them, and the best known of the fallen.</summary>
public sealed class Side { public int realm, name, men, dead, lead = Defs.NONE; public List<int> fallen = new(); }
/// <summary>A battle that is over.</summary>
public sealed class Battle { public int month, place; public Side won = new(), lost = new(); }
/// <summary>What moves the balance of a war.</summary>
public enum Turn { Battle, Siege, Relief, Fading, AllTaken, God, Reached }
/// <summary>Why a war ended. Wars from before this was kept say Unknown.</summary>
public enum Ending { Unknown, AllTaken, Decided, Tired, TooLong, NoFront, Asked, God, Fell, Reached }
/// <summary>One line in the diary of a war: from which month to which, what happened, where, and the score before and after it. Above 0 the attacker is ahead.</summary>
public sealed class Mark { public int month, until, place = Defs.NONE; public Turn why; public float from, to; }
/// <summary>A war that is over. `win` is 0 if the attacker came out on top, 1 if the defender did, 2 if nothing was decided. `taken` are the provinces that changed hands.</summary>
public sealed class Past { public int start, end, att, def, atn, den, cause, win, lossa, lossd, battles, sieges, gold; public List<int> taken = new(); public Ending why; public float score; public List<Mark> diary = new(); }

// The record of battles and wars, kept so that they can be told afterwards.
public static partial class Sim
{
    static readonly List<Battle> battles = new(); static readonly List<Past> pastWars = new();
    /// <summary>Battles and wars too old to be kept, so that the numbers of the others stay the same.</summary>
    static int goneBattles, goneWars;
    public static int BattleCount => goneBattles + battles.Count;
    public static int WarCount => goneWars + pastWars.Count;
    public static Battle? BattleOf(int k) => k >= goneBattles && k < BattleCount ? battles[k - goneBattles] : null;
    public static Past? WarOf(int k) => k >= goneWars && k < WarCount ? pastWars[k - goneWars] : null;

    static (Side, List<int>) Ready(int r) => (new Side { realm = r, name = realms[r].name, men = armies[r].Count + HiredMen(r), lead = LeaderOf(r)?.who ?? Captain(r) },
        armies[r].Where(i => P(i).Alive && (P(i).cls >= GENTRY || P(i).title > 0 || P(i).rep > 40)).ToList());
    /// <summary>Two armies meet. The shares tell how many of the winners and of the losers fall. Returns the dead of both.</summary>
    static (int Won, int Lost) Clash(int win, int los, int place, float shareWon, float shareLost)
    {
        var (a, ka) = Ready(win); var (b, kb) = Ready(los); a.dead = Lose(win, shareWon, C_BATTLE); b.dead = Lose(los, shareLost, C_BATTLE);
        foreach (var (s, known, chance) in new[] { (a, ka, 0.006f), (b, kb, 0.02f) })
        {
            int i = realms[s.realm].ruler; if (i != NONE && !P(i).IsPlayer && !P(i).Female && P(i).Body < 55f && rng.Chance(chance)) { Kill(i, C_BATTLE); s.fallen.Add(i); }
            s.fallen.AddRange(known.Where(k => !P(k).Alive && k != i).OrderByDescending(k => P(k).title * 200 + P(k).rep).Take(4));
        }
        Event(E_BATTLE, 2, win, los, place, a.dead + b.dead); battles.Add(new Battle { month = month, place = place, won = a, lost = b });
        if (battles.Count > 700) { battles.RemoveRange(0, 200); goneBattles += 200; }
        return (a.dead, b.dead);
    }
    static void Remember(Past x) { pastWars.Add(x); if (pastWars.Count > 300) { pastWars.RemoveRange(0, 100); goneWars += 100; } }
    /// <summary>Move the balance of a war, and write down why. Months of slow fading share one line, and only the last 120 lines are kept.</summary>
    static void Weigh(War x, float to, Turn why, int place = NONE)
    {
        if (to != x.score)
        {
            if (why == Turn.Fading && x.diary.Count > 0 && x.diary[^1] is { why: Turn.Fading } m) (m.until, m.to) = (month, to);
            else x.diary.Add(new Mark { month = month, until = month, place = place, why = why, from = x.score, to = to });
            if (x.diary.Count > 120) x.diary.RemoveAt(0);
        }
        x.score = to;
    }
    /// <summary>A war is over: put it into the record, and call off the battle that still waits in it. Its place in `wars` goes to the next war anywhere.</summary>
    static void Close(War x, Ending why, int win, int gold, List<int> taken, int atn, int den)
    {
        x.active = false; foreach (var h in hands) if (h.war != NONE && wars[h.war] == x) h.war = NONE;
        Remember(new Past { start = x.start, end = month, att = x.att, def = x.def, atn = atn, den = den, cause = x.cause, win = win, lossa = x.lossa, lossd = x.lossd, battles = x.battles, sieges = x.sieges, gold = gold, taken = taken, why = why, score = x.score, diary = x.diary });
    }
    /// <summary>People have new numbers after the long dead were dropped.</summary>
    static void RenumberAnnals(Func<int, int> to)
    {
        foreach (var b in battles) foreach (var s in new[] { b.won, b.lost }) { s.lead = to(s.lead); for (int k = 0; k < s.fallen.Count; k++) s.fallen[k] = to(s.fallen[k]); s.fallen.RemoveAll(i => i == NONE); }
    }
}
