namespace Lives.Engine;

using static Defs;

/// <summary>What one player has in hand: whom they are, the army they lead, a battle that waits for them, and whom they support for a crown.</summary>
public class Hand
{
    public int who = NONE;
    /// <summary>What the game keeps for this player. The engine never looks at it.</summary>
    public object? seat;
    /// <summary>The army they lead: whose it is (NONE for nobody's), where it should press, and how: 0 keep back, 1 besiege, 2 seek battle, 3 plunder.</summary>
    public int realm = NONE, aim = NONE, how = 1;
    /// <summary>A battle that waits for them: its war, or NONE, and the province.</summary>
    public int war = NONE, place;
    /// <summary>Whom they support for the crown they live under: themselves, somebody else, or NONE.</summary>
    public int back = NONE;
    /// <summary>What they have told the electors: how much more a voter likes somebody.</summary>
    public readonly List<(int Voter, int Who, float Much)> sway = new();
    /// <summary>The last vote they took part in.</summary>
    public Sim.Count ballot = new(NONE, NONE, 0, 0, 0, -99);
}

// Several people can play in one world. Each has a hand, and whatever is asked of the world is asked for the one whose turn it is on this path of work.
public static partial class Sim
{
    static readonly AsyncLocal<Hand?> turn = new();
    /// <summary>Everybody who plays. The first is the person at the screen, and is always there.</summary>
    public static readonly List<Hand> hands = [new()];
    /// <summary>The hand of whoever is acting now: the first, unless For() says otherwise.</summary>
    public static Hand Mine => turn.Value ?? hands[0];
    /// <summary>Do something in the name of another player.</summary>
    public static T For<T>(Hand h, Func<T> act) { var was = turn.Value; turn.Value = h; try { return act(); } finally { turn.Value = was; } }
    public static void For(Hand h, Action act) => For(h, () => { act(); return 0; });
    /// <summary>From here to the end of the present asynchronous method, act as this player.</summary>
    public static void As(Hand h) => turn.Value = h;

    public static int player { get => Mine.who; set => Mine.who = value; }
    public static int fightWar => Mine.war;
    public static int fightPlace => Mine.place;
    public static Count ballot => Mine.ballot;
    public static bool FightWaits => Waits(Mine);
    /// <summary>Whether a battle waits for this player, in a war that still goes on and is that of the army they lead.</summary>
    static bool Waits(Hand h) => h.war != NONE && wars[h.war] is { active: true } x && (x.att == h.realm || x.def == h.realm);
    public static void Lead(int realm, int aim, int how) { var h = Mine; (h.realm, h.aim, h.how) = (realm, aim, how); if (realm == NONE) h.war = NONE; }
    /// <summary>The player who leads the army of realm r, if one does.</summary>
    static Hand? LeaderOf(int r) { foreach (var h in hands) if (h.realm == r && h.who != NONE) return h; return null; }
    /// <summary>Whether another player already leads this army.</summary>
    public static bool Taken(int r) => LeaderOf(r) is { } h && h != Mine;
    /// <summary>The other player who lives as person i, or null.</summary>
    public static Hand? HandOf(int i) => i == NONE ? null : hands.Find(h => h.who == i);
}
