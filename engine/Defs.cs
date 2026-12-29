namespace Lives.Engine;

using System.Runtime.CompilerServices;

/// <summary>All the numbers that give the world its shape: kinds of people, goods, illnesses, peoples and faiths.</summary>
public static class Defs
{
    /// <summary>Nobody. People, settlements and so on are named by their index in an array.</summary>
    public const int NONE = -1;
    /// <summary>"No holding" in the small title field of a person.</summary>
    public const int NOTID = 0xFFFF;

    // What a person remembers: six entries, oldest first, each packed as kind (5 bits), month (13 bits) and a detail (14 bits).
    public const int M_MOVE = 1, M_WORK = 2, M_WED = 3, M_WIDOW = 4, M_CHILD = 5, M_ILL = 6, M_LOVE = 7, M_HEART = 8, M_FRIEND = 9, M_ENEMY = 10;
    public const int M_RISE = 11, M_FALL = 12, M_BATTLE = 13, M_SACK = 14, M_HUNGER = 15, M_PARENT = 16, M_TITLE = 17, M_HURT = 18, M_READ = 19, M_BEAST = 20, M_KILL = 21, M_ORPHAN = 22, M_COURT = 23, M_FAITH = 24, M_STILL = 25, M_THEFT = 26, M_GRIEF = 27, M_LEVY = 28;

    // person flags
    public const int ALIVE = 1, FEMALE = 2, GIFTED = 4, LITERATE = 8;
    public const int BASTARD = 16, WIDOWED = 32, LEVY = 64, PINNED = 128;
    public const int PLAYER = 256, VOW = 512, JAILED = 1024, WANTED = 2048;
    public const int HERO = 4096, EXILE = 8192, ORPHAN = 16384;
    /// <summary>Sworn in secret to one of the gods nobody names.</summary>
    public const int CULTIST = 32768;

    // lasting conditions
    public const int MAIMED = 1, BLIND = 2, LAME = 4, LEPER = 8;
    public const int CONSUMPTIVE = 16, BARREN = 32, MAD = 64, SCARRED = 128;

    // attributes
    public const int STR = 0, CON = 1, AGI = 2, INT = 3, CHA = 4, BRA = 5;
    public const int PIE = 6, AMB = 7, HON = 8, KIN = 9, TEM = 10, DIL = 11;

    // classes
    public const int THRALL = 0, SERF = 1, FREE = 2, TOWN = 3, PATRICIAN = 4, CLERGY = 5, GENTRY = 6, NOBLE = 7;

    // occupations
    public const int CHILD = 0, FARMER = 1, HERDER = 2, FISHER = 3, WOODCUTTER = 4, MINER = 5, HUNTER = 6;
    public const int MILLER = 7, BAKER = 8, BREWER = 9, SMITH = 10, CARPENTER = 11, MASON = 12, WEAVER = 13;
    public const int TAILOR = 14, TANNER = 15, POTTER = 16, BUTCHER = 17, MERCHANT = 18, PEDLAR = 19, INNKEEPER = 20;
    public const int SAILOR = 21, SERVANT = 22, LABOURER = 23, SOLDIER = 24, KNIGHT = 25, GUARD = 26, PRIEST = 27;
    public const int MONK = 28, BISHOP = 29, SCHOLAR = 30, SCRIBE = 31, PHYSICIAN = 32, MIDWIFE = 33, MAGE = 34;
    public const int HEDGE = 35, MINSTREL = 36, THIEF = 37, BEGGAR = 38, STEWARD = 39, LORD = 40, RULER = 41;
    public const int COURTIER = 42, HOMEMAKER = 43, THRALLW = 44, JEWELLER = 45, ARMOURER = 46, BANKER = 47, ADVENTURER = 48;
    public const int GRAVEDIGGER = 49, EXECUTIONER = 50, SHIPWRIGHT = 51, SALTER = 52, APOTHECARY = 53, RETIRED = 54, OUTLAW = 55, SQUIRE = 56;
    public const int NOCC = 57;

    // goods
    public const int GRAIN = 0, MEAT = 1, FISH = 2, SALT = 3, TIMBER = 4, WOOL = 5, IRON = 6;
    public const int CLOTH = 7, TOOLS = 8, ARMS = 9, ALE = 10, LUX = 11;

    // illnesses: 1-7 spread from person to person, the rest do not
    public const int PLAGUE = 1, SMALLPOX = 2, MEASLES = 3, FLUX = 4, TYPHUS = 5, FLU = 6, GREY = 7;
    public const int AGUE = 8, WOUND = 9, FEVER = 10;

    // causes of death; 1-10 are the illnesses above
    public const int C_AGE = 11, C_INFANT = 12, C_BIRTH = 13, C_HUNGER = 14, C_BATTLE = 15, C_SACK = 16, C_MURDER = 17;
    public const int C_ACCIDENT = 18, C_EXEC = 19, C_BEAST = 20, C_CONSUMP = 21, C_LEPER = 22, C_ILL = 23, C_DUEL = 24, C_WITCH = 25;
    public const int C_MAGIC = 26, C_DROWN = 27, C_GRIEF = 28, C_RITE = 29, C_WRATH = 30;

    // buildings
    public const int B_CHURCH = 1, B_MARKET = 2, B_SCHOOL = 4, B_HOSPITAL = 8, B_CASTLE = 16, B_PORT = 32, B_MINE = 64;
    public const int B_ABBEY = 128, B_CATHEDRAL = 256, B_TOWER = 512, B_MILL = 1024, B_GUILD = 2048, B_ARENA = 4096;

    // events
    public const int E_FOUND = 1, E_WAR = 2, E_PEACE = 3, E_BATTLE = 4, E_SIEGE = 5, E_RULER = 6, E_REVOLT = 7, E_FALL = 8;
    public const int E_EPIDEMIC = 9, E_FAMINE = 10, E_BEAST = 11, E_SLAIN = 12, E_WED = 13, E_ALLY = 14, E_HERESY = 15, E_CONVERT = 16;
    public const int E_WITCH = 17, E_BUILD = 18, E_LORD = 19, E_DEATH = 20, E_VOLCANO = 21, E_MURDER = 22, E_SACK = 23, E_ENNOBLE = 24, E_UNION = 25, E_MIRACLE = 26, E_CAPITAL = 27, E_RAIN = 28, E_HEAD = 29, E_REFORM = 30, E_SEAT = 31;
    public const int E_PLACE = 32, E_CULT = 33, E_DOOM = 34, E_ACT = 35;
    public const int NFAITH = 12;
    public const int MAXR = 48;
    /// <summary>Set on a town whose gates are closed against the pestilence.</summary>
    public const int B_SHUT = 1 << 20;
    public const int B_CLEAN = 1 << 21;

    /// <summary>How long each kind of memory lasts against newer ones.</summary>
    public static readonly byte[] MemoryWeight = { 0, 2, 3, 6, 7, 5, 3, 3, 4, 2, 4, 6, 6, 6, 7, 5, 3, 9, 6, 3, 9, 8, 7, 7, 4, 4, 3, 3, 4, 0, 0, 0 };

    /// <summary>Ordinary price of each good.</summary>
    public static readonly float[] BASE = { 10, 17, 14, 3, 7, 12, 15, 42, 45, 120, 4, 220 };
    /// <summary>What one person uses in a month.</summary>
    public static readonly float[] NEED = { 0.75f, 0.15f, 0.10f, 0.15f, 0.20f, 0, 0, 0.05f, 0.02f, 0.0008f, 0.5f, 0.0025f };
    /// <summary>What one worker makes in a month.</summary>
    public static readonly float[] YIELD = { 2.1f, 2.4f, 5.2f, 16, 9, 2.0f, 4.0f, 1.5f, 1.4f, 0.55f, 26, 0.35f };

    /// <summary>
    /// How each culture lives: folk, home from coldest to hottest, dryness liked, favourite biome, serfdom, women's work,
    /// marrying age of women, faith, government and law of succession.
    /// Government: 0 kingdom, 1 elective kingdom, 2 merchant republic, 3 holy see, 4 clan chiefdom or khanate, 5 empire.
    /// Law: 0 eldest son first, 1 eldest child, 2 election, 3 eldest of the house, 4 eldest daughter first.
    /// </summary>
    public sealed record Culture(byte Folk, float Warm, float Dry, byte Like, float Serf, float Women, float Wed, byte Faith, byte Gov, byte Law);
    public static readonly Culture[] CULT =
    {
        new(0, 0.12f, 0.3f, 4, 0.15f, 0.6f, 20.0f, 0, 4, 1), // Hrafnar, northern seafarers
        new(0, 0.25f, 0.4f, 5, 0.65f, 0.4f, 18.0f, 1, 1, 0), // Velichi, forest river folk
        new(0, 0.38f, 0.4f, 6, 0.50f, 0.4f, 21.0f, 1, 0, 0), // Aldmark, central lowlands
        new(0, 0.36f, 0.2f, 5, 0.25f, 0.5f, 20.0f, 2, 4, 3), // Cairnech, wet western hills
        new(0, 0.50f, 0.4f, 6, 0.55f, 0.35f, 20.0f, 1, 0, 0), // Montrevin, chivalric heartland
        new(0, 0.66f, 0.5f, 8, 0.25f, 0.3f, 18.0f, 1, 2, 0), // Serravi, southern city folk
        new(0, 0.74f, 0.55f, 8, 0.35f, 0.3f, 17.0f, 3, 5, 0), // Kallithean, old empire
        new(0, 0.70f, 0.7f, 8, 0.35f, 0.3f, 17.0f, 1, 0, 0), // Castrel, dry highlands
        new(0, 0.88f, 0.95f, 9, 0.15f, 0.15f, 16.0f, 4, 0, 3), // Qasirah, desert and oasis
        new(0, 0.48f, 0.85f, 7, 0.10f, 0.5f, 17.0f, 5, 4, 2), // Tumen, steppe riders
        new(0, 0.92f, 0.4f, 6, 0.30f, 0.45f, 16.0f, 6, 0, 4), // Imbasa, hot south
        new(1, 0.35f, 0.4f, 12, 0.05f, 0.6f, 32.0f, 7, 0, 1), // Khazgrim dwarves
        new(1, 0.65f, 0.5f, 11, 0.10f, 0.6f, 32.0f, 7, 1, 2), // Durnholt dwarves
        new(2, 0.50f, 0.2f, 13, 0.00f, 0.9f, 45.0f, 2, 1, 4), // Sylvaren elves
        new(3, 0.55f, 0.8f, 14, 0.20f, 0.7f, 16.0f, 8, 4, 2), // Gorrakh orcs
        new(4, 0.48f, 0.3f, 11, 0.00f, 0.6f, 24.0f, 6, 2, 1), // Bramblefoot halflings
    };

    /// <summary>Ageing speed after 18, in years of human ageing per year. Humans, dwarves, elves, orcs, halflings.</summary>
    public static readonly float[] AGEING = { 1.0f, 0.62f, 0.42f, 1.2f, 0.88f };
    public static readonly float[] FOLKFERT = { 1.0f, 0.62f, 0.42f, 1.25f, 0.95f };
    /// <summary>How each folk differs from the human average in the twelve abilities.</summary>
    public static readonly int[][] FOLKATTR =
    {
        new[] { 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0 },
        new[] { 8, 15, -8, 3, -5, 6, 0, 4, 6, -4, 2, 12 },
        new[] { -6, 4, 14, 10, 10, 0, 0, -8, 3, 3, -8, 2 },
        new[] { 16, 10, 2, -8, -8, 14, -5, 8, -6, -8, 16, -4 },
        new[] { -12, 6, 10, 2, 8, -8, 0, -12, 6, 12, -10, 4 },
    };

    /// <summary>What a faith asks: tolerance, celibate clergy, zeal for holy war, witch hunting, women priests, charity.</summary>
    public sealed record Creed(float Tol, bool Celib, float Zeal, float Witch, bool Women, float Charity);
    /// <summary>The faiths as they are when a world begins.</summary>
    public static readonly Creed[] FirstCreeds =
    {
        new(0.8f, false, 0.3f, 0.1f, true, 0.3f), // 0 the Old Hearth (many gods of the north)
        new(0.35f, true, 0.8f, 1.0f, false, 0.8f), // 1 the Radiant Throne (one sun god, strong church)
        new(0.9f, false, 0.1f, 0.0f, true, 0.5f), // 2 the Green Rite (groves and seasons)
        new(0.5f, false, 0.5f, 0.6f, false, 0.7f), // 3 the Sevenfold Mystery (icons, old empire)
        new(0.55f, false, 0.7f, 0.4f, false, 0.9f), // 4 the Path of the Lantern (law and pilgrimage)
        new(0.95f, false, 0.2f, 0.1f, true, 0.2f), // 5 the Endless Sky (steppe heaven)
        new(0.85f, false, 0.2f, 0.2f, true, 0.6f), // 6 the Ancestors' Table
        new(0.7f, false, 0.3f, 0.2f, true, 0.4f), // 7 the Deep Forge
        new(0.3f, false, 0.9f, 0.0f, true, 0.1f), // 8 the Red Maw
        new(0.6f, false, 0.6f, 0.7f, true, 0.9f), // 9.. reform movements that may arise
        new(0.4f, false, 0.9f, 0.9f, true, 0.8f),
        new(0.9f, false, 0.1f, 0.0f, true, 1.0f),
    };
    /// <summary>The faiths as they are now. Reforms change them.</summary>
    public static readonly Creed[] CREED = [.. FirstCreeds];
}

[InlineArray(12)] public struct Bytes12 { private byte _0; }
[InlineArray(6)] public struct Memories { private uint _0; }

/// <summary>One inhabitant. A million of these are kept in one array, so every field is as small as it can be.</summary>
public struct Person
{
    public int mother, father, spouse;
    /// <summary>Youngest child; older ones follow through sibf (same father) or sibm (same mother).</summary>
    public int child, sibf, sibm;
    public int friend, rival, lover;
    public float wealth, land;
    public uint traits;
    /// <summary>Months since the world began; people of the founding generation were born before month 0.</summary>
    public short birth, death;
    public ushort sett, home, name, surname, flags, looks;
    public Bytes12 attr;
    public byte occ, cls, faith, culture, cond, immune, ill, illm;
    public byte health, mood;
    public sbyte rep;
    public byte skill, arms, learn, preg, kids;
    /// <summary>Title: 0 none, 1 lord of a village, 2 of a province, 3 ruler. tid says which.</summary>
    public byte cause, title;
    public ushort tid;
    public short lastb;
    public byte army, folk;
    public Memories mem;

    public readonly bool Alive => (flags & Defs.ALIVE) != 0;
    public readonly bool Female => (flags & Defs.FEMALE) != 0;
    public readonly bool IsPlayer => (flags & Defs.PLAYER) != 0;
    public readonly bool Has(int flag) => (flags & flag) != 0;
    public void Set(int flag) => flags |= (ushort)flag;
    public void Clear(int flag) => flags &= (ushort)~flag;
    public readonly int Age => (Sim.month - birth) / 12;
    /// <summary>Age in the years of a human body: elves and dwarves age slowly once grown.</summary>
    public readonly float Body
    {
        get { float a = (Sim.month - birth) / 12f; return a < 18f ? a : 18f + (a - 18f) * Defs.AGEING[folk]; }
    }
    public void AddMood(int d) => mood = (byte)Math.Clamp(mood + d, 0, 100);
}

/// <summary>A village, town or city.</summary>
public sealed class Sett
{
    /// <summary>Its own place in the list; the same for provinces and realms.</summary>
    public int id;
    public int cell, lord = Defs.NONE, pop, bld;
    public float cap, unrest, dev, wealth;
    public float[] risk = new float[8];
    public int[] inf = new int[8];
    public int[] occn = new int[64];
    public float[] work = new float[64];
    public int[] faithn = new int[12];
    public int prov, name, founded, link;
    /// <summary>kind: 0 hamlet, 1 village, 2 town, 3 city. spec: 0 farming 1 fishing 2 mining 3 forest 4 pasture 5 salt 6 vineyard.</summary>
    public int kind, spec, walls, faith, culture, menace, menm;
    public bool anyrisk;
}

/// <summary>A province: the unit of harvests, prices, rule and war.</summary>
public sealed class Prov
{
    public int id;
    public int lord = Defs.NONE, pop;
    public float x, y, land, weather = 1, ration = 1, siege, fort, unrest, dev, tax = 0.1f, foodcost, wage, trade, harvest, farmlab;
    public float[] stock = new float[12], price = new float[12], prod = new float[12], cons = new float[12], endow = new float[12], inc = new float[64];
    public int town, s0, s1, name, realm, core, occup = 255, faith, culture, port, biome, monthsheld;
}

public sealed class Realm
{
    public int id;
    public int ruler = Defs.NONE;
    public uint color;
    public float treasury, tax, income, upkeep, prestige, stability, exhaust, menlost, legit;
    /// <summary>One bit for each realm at war with, or allied to, this one.</summary>
    public ulong war, ally;
    public int[] truce = new int[Defs.MAXR];
    public int[] opin = new int[Defs.MAXR];
    public int capital, name, founded, armyprov, armymen, manpower, pop, provs;
    public bool alive, player;
    public int gov, law, culture, faith, policy, moved, serf, tol;
}

public sealed class War
{
    public int start, goal;
    public float score;
    public int lossa, lossd, att, def, cause, battles, sieges;
    public bool active;
    /// <summary>What moved the score, and when. Sim.Weigh writes it.</summary>
    public List<Mark> diary = new();
}

/// <summary>Something for the chronicle. The meaning of a to d depends on the kind.</summary>
public struct Ev { public int month, kind, imp, a, b, c, d; }

/// <summary>The figures of one year.</summary>
public sealed class Year
{
    public int year, realms, wars, plague, pop, births, deaths, weds, kids, moves;
    public int[] cause = new int[32];
    public float grain, wage, gini, urban, lit, wealth, temp, output, trade;
    public int[] faiths = new int[12], classes = new int[8], folks = new int[5];
}
