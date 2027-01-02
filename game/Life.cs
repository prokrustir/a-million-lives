namespace Lives.Play;

using Lives.Engine;

/// <summary>Numbers by name. A name that was never set counts as 0.</summary>
public sealed class Bag : Dictionary<string, double>
{
    public new double this[string k] { get => TryGetValue(k, out double v) ? v : 0; set => base[k] = value; }
    public double Get(string k, double otherwise) => TryGetValue(k, out double v) ? v : otherwise;
}

/// <summary>What the player and somebody else are to each other: from -100, hatred, to 100, devotion.</summary>
public sealed class Tie { public double v; public int since; public string tag = ""; }
public sealed class Line { public int m; public string t = "", tone = ""; /** <summary>The battle or the war this line tells of, by its number.</summary> */ public int b = Defs.NONE, w = Defs.NONE; }
/// <summary>Everything written down in a life that the player no longer lives, from its first line to its last.</summary>
public sealed class Chronicle
{
    public int id; public string name = ""; public List<Line> log = new(); public List<string> deeds = new();
    /// <summary>What the family book says of it, if it was lived to its end; and whether only an AI lived it.</summary>
    public Forebear? book; public bool ai;
}
public sealed class Death { public int cause, age, when; }
/// <summary>Months gone, the father, and whether he was the husband then.</summary>
public sealed class Pregnancy { public int m, fa; public bool wed; }
public sealed class Asset { public string k = ""; public int s; public double price, run = 1; }
public sealed class Loan { public double sum; public int due, to = Defs.NONE; public bool owe; }
/// <summary>A seat on the town council: rank 1 councillor, 2 mayor.</summary>
public sealed class Council { public int s, rank, since; public double chest, liked, skim; }
/// <summary>Rank r in calling k since month `at`. `p` is how far the way to the next rank is walked, from 0 to 100.</summary>
public sealed class Career { public string k = ""; public int r, at; public double p, pace; }
/// <summary>The year's money by where it comes from and goes.</summary>
public sealed class Income { public double work, land, rent, biz, tax, cost, net; }

public readonly record struct YearWorth(int Year, double Worth);

/// <summary>The facts a story carries from one step to the next.</summary>
public sealed class StoryData { public int who = Defs.NONE; public Bag flags { get; set; } = new(); public double this[string k] { get => flags[k]; set => flags[k] = value; } }
public sealed class Tale { public string id = ""; public int k, due; public StoryData d = new(); }

/// <summary>One earlier life of the player's line, as the family book tells it.</summary>
public sealed class Forebear
{
    public int id, birth, death, kids;
    public string name = "", cause = "", how = "", occ = "", place = "", title = "", life = "";
    public double wealth; public List<string> deeds = new();
}

/// <summary>Everything the game knows about the player's present life beyond what the engine keeps for every person.</summary>
public sealed class Life
{
    public int id, start, generation = 1;
    public List<Line> log = new();
    public Dictionary<int, Tie> rel = new();
    /// <summary>Names the player has given to children.</summary>
    public Dictionary<int, string> names = new();
    public List<Forebear> dynasty = new();
    public string house = "", routine = "steady", topTitle = "";
    public string? ambition;
    /// <summary>Way of living, 0 frugal to 3 lavish; the tax a lord asks, 0 to 2.</summary>
    public int living = 1, tax = 1;
    /// <summary>Things the player may still do this month.</summary>
    public int acts = 2;
    public double strain = 10, secrets, spells, crime, favour, suspect, dark, care;
    public double[] goods = new double[12];
    public List<Asset> assets = new();
    public List<Loan> loans = new();
    public Bag flags = new(), items = new(), done = new();
    /// <summary>When each happening last came, and how often.</summary>
    public Bag seen = new(), count = new();
    public Pregnancy? preg;
    public List<int> kinAlive = new(), visited = new(), heirs = new();
    public List<string> deeds = new();
    public Death? dead;
    public Council? council; public Career? career; public Tale? story;
    public Income? last;
    /// <summary>What the player was worth at each new year.</summary>
    public List<YearWorth> wealthLog = new();
    /// <summary>Months to pass at once, for a journey.</summary>
    public int away;
    public int lastEv, war, jail, broke, occ, goodsAt;
    /// <summary>Who owns the player, when the player is a thrall; and the thralls the player owns.</summary>
    public int owner = Defs.NONE; public List<int> thralls = new();
    /// <summary>A child born out of wedlock about whom the player has not yet decided, and children who carry another man's name.</summary>
    public int natural = Defs.NONE; public List<int> secret = new();
    /// <summary>Married women who carry the player's child, and the month it began.</summary>
    public Dictionary<int, int> hidden = new();
    /// <summary>What the player has told the army they lead, and the battle being fought.</summary>
    public Orders orders = new(); public Fight? fight; public Canvass? bid;
    public int newborn = Defs.NONE, pupil = Defs.NONE, exSpouse = Defs.NONE;

    /// <summary>What is being founded and built, the soldiers in the player's pay by kind, whether they stay at home, and how many fell lately.</summary>
    public List<Work> works = new(); public Dictionary<string, int> host = new(); public bool hostHome; public int moved = -999; public int hostLost;
    /// <summary>The town the player rules from, the cult they serve, and one they know of: its place and god.</summary>
    public int seat = Defs.NONE; public Cult? cult; public string knows = "";
    /// <summary>How many battles and wars the player has been told of; -1 before the first month.</summary>
    public int toldBattles = -1, toldWars = -1;
    /// <summary>The battle the player has just fought, until they do something else.</summary>
    [System.Text.Json.Serialization.JsonIgnore] public int sum = Defs.NONE;

    /// <summary>The happening that waits for an answer. It is not saved.</summary>
    [System.Text.Json.Serialization.JsonIgnore] public SceneData? pending;
}

/// <summary>One answer to a happening. o is the chance of success, where there is one; ask is a question to be answered in words.</summary>
public sealed class Opt { public string t = "", d = ""; public Func<string, string?> f = _ => null; public double? o; public string ask = ""; }
/// <summary>A happening put before the player.</summary>
public sealed class SceneData
{
    public string title = "", text = "", id = ""; public List<Opt> opts = new();
    /// <summary>The child that is to be named, when that is what the scene is for.</summary>
    public int name = Defs.NONE;
    /// <summary>The two hosts, when the scene is a battle, and the kind of land they fight on.</summary>
    public Host? mine, foe; public int land;
    /// <summary>The war whose end the scene tells, by its number.</summary>
    public int past = Defs.NONE;
}
/// <summary>Something that may happen: how likely it is now, and the scene it makes. It comes again after `once` months at the earliest.</summary>
public sealed record Chance(string Id, Func<double> Weight, Func<SceneData?> Make, int Once);

/// <summary>What the player picked together with a deed: a trade, a sum of money, a building and so on.</summary>
public readonly record struct Arg(double Amount = 0, string Word = "") { public int Number => (int)Amount; }
/// <summary>Something the player can choose to do.</summary>
public sealed record DeedDef(string Id, string Group, Func<string> Label, string Desc, Func<Soul, bool> When, Func<Arg, string?> Run, string Need, bool Free, Func<Soul, double>? Cost, Func<Soul, double>? Odds);

public sealed class PersonDeed { public string id = "", t = "", d = ""; public double? o; }
public sealed class TradeOffer { public int o; public string n = "", note = ""; public double odds, pay; }
public sealed record AssetKind(string n, double cost, double yield, double risk = 0, bool port = false, int town = 0);
public sealed record ItemKind(string[] n, double[] cost, string why);
public sealed record NextItem(string k, int l, string n, double c, string why);
public sealed record Ladder(int[] occ, string[] ranks, string n);
public sealed record Policy(string Name, double Cost, string Why, Func<string> Run);
public sealed record Edict(string Name, Func<Soul, double> Cost, Func<string> Run);
/// <summary>Who somebody is in a sentence: he, him, his, He.</summary>
public sealed record Pronouns(string s, string o, string p, string S);
