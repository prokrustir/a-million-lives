namespace Lives.Play;

using System.Globalization;
using static Lives.Engine.Defs;
using static Lives.Play.Words;
using Lives.Engine;

/// <summary>
/// The game of living one life in the world. Like the world itself there is one at a time, so everything is static.
/// This file holds the small words the rest is written in; the other files of the class hold the months, deeds and happenings.
/// </summary>
public static partial class Game
{
    public static bool Living => G != null && G.dead == null;
    public static Random dice = new();
    public static string[] SNAME = [], VNAME = [];
    /// <summary>Faiths founded in this world, and their names.</summary>
    public static Dictionary<int, string> newFaiths = new();
    /// <summary>Colours that rulers have given to their realms.</summary>
    public static Dictionary<int, uint> inks = new();
    public static string[][] FAITH = [];

    static Game()
    {
        RegisterDeeds(); RegisterHappenings(); RegisterCareers(); RegisterFortunes(); RegisterTowns(); RegisterAges(); RegisterBonds(); RegisterBondage(); RegisterFaiths(); RegisterCourt(); RegisterVotes(); RegisterEstate(); RegisterDark();
    }

    // ---- the world by number
    public static Soul P(int i) => new(i);
    public static Sett S(int i) => Sim.setts[i];
    public static Prov V(int i) => Sim.provs[i];
    public static Realm R(int i) => Sim.realms[i];
    public static War W(int i) => Sim.wars[i];
    public static int Month() => Sim.month;
    public static Soul Me() => P(G.id);
    public static Prov ProvOf(Soul p) => V(S(p.sett).prov);
    public static int RealmOf(Soul p) => ProvOf(p).realm;
    public static bool Alive(int i) => i >= 0 && i < Sim.peopleCount && Sim.people[i].Alive;
    public static List<int> Children(int i) => Sim.Children(i);
    /// <summary>The children by their other parent: first those of whom no other parent is known, then those of the husband or wife, who is there also without any, then the rest.</summary>
    public static List<(int With, List<int> Kids)> Households(int i)
    {
        bool f = P(i).Has(Defs.FEMALE); int mate = P(i).spouse; var by = Children(i).Take(14).GroupBy(c => f ? P(c).father : P(c).mother).Select(g => (g.Key, g.ToList())).ToList();
        if (mate != Defs.NONE && !by.Exists(h => h.Key == mate)) by.Add((mate, new()));
        return by.OrderBy(h => h.Key == Defs.NONE ? 0 : h.Key == mate ? 1 : 2).ToList();
    }
    public static List<int> Siblings(int i) => Sim.Siblings(i);
    static List<int> Roads(int q) => Sim.adj[q].Select(e => e.To).ToList();
    static bool RealmStands(int r) => r >= 0 && r < Sim.realms.Count && R(r).alive;
    public static bool AtWarWith(int a, int b) => (R(a).war >> b & 1) != 0;
    public static bool AlliedWith(int a, int b) => (R(a).ally >> b & 1) != 0;
    static void Ally(int a, int b) { R(a).ally |= 1UL << b; R(b).ally |= 1UL << a; }
    /// <summary>One of the realms at war with the player's, or NONE.</summary>
    static int FightingRealm() => Sim.realms.FindIndex(r => AtWarWith(RealmOf(Me()), r.id));
    static List<int> CrownLands() => Sim.provs.Where(v => v.realm == Me().tid).Select(v => v.id).ToList();
    static List<int> PeopleWhere(Func<Soul, bool> test) => Sim.live.Where(i => Alive(i) && test(P(i))).ToList();
    static int Command(int win, int los, double shareWon, double shareLost) => Sim.Command(win, los, (float)shareWon, (float)shareLost);
    static void Muster(int r, double zeal) => Sim.Muster(r, (float)zeal);

    /// <summary>How far apart two settlements are, in cells of the map.</summary>
    public static double Near(int a, int b)
    {
        int x = S(a).cell, y = S(b).cell;
        return Hypot(x % Geo.MW - y % Geo.MW, x / Geo.MW - y / Geo.MW);
    }

    // ---- chance and numbers
    static double Rnd() => dice.NextDouble();
    static bool Chance(double p) => Rnd() < p;
    static int Between(int a, int b) => a + (int)(Rnd() * (b - a + 1));
    static T PickOf<T>(IReadOnlyList<T> l) => l[(int)(Rnd() * l.Count)];
    static string Pick(params string[] l) => PickOf(l);
    static int Pick(params int[] l) => l.Length == 0 ? NONE : PickOf(l);
    static int Pick(IEnumerable<int> l) => Pick(l.ToArray());
    static int First(IEnumerable<int> l) { foreach (int i in l) return i; return NONE; }
    static double Limit(double v, double a = 0, double b = 100) => Math.Max(a, Math.Min(b, v));
    static int Floor(double v) => (int)Math.Floor(v);
    static int Round(double v) => (int)Math.Floor(v + 0.5);
    static double Hypot(double x, double y) => Math.Sqrt(x * x + y * y);
    /// <summary>The chance that an ability of `val` is enough for a task of `diff`.</summary>
    static double Odds(double val, double diff = 50) => Limit(1 / (1 + Math.Exp((diff - val) / 11)), 0.03, 0.97);
    static bool Try(double val, double diff) => Chance(Odds(val, diff));
    static double YearlyRisk(double body) => body < 1 ? 0.10 : body < 5 ? 0.02 : body < 15 ? 0.004 : 0.0042 + 0.00085 * Math.Exp((body - 20) * 0.086);

    // ---- words
    static string Fixed(double v, int places) => v.ToString("N" + places, CultureInfo.InvariantCulture);
    public static string Commas(double v) => Polish ? Fixed(Math.Round(v), 0).Replace(',', '\u00a0') : Fixed(Math.Round(v), 0);
    public static string Coin(double v) => Round(v) == 1 ? T("1 penny") : v < 100 ? T($"{Round(v)} pence") : v < 1000 ? T($"{Fixed(v / 100, 1)} crowns") : T($"{Commas(v / 100)} crowns");
    public const int Year0 = 1000;
    static readonly string[] MONTHS = CultureInfo.InvariantCulture.DateTimeFormat.MonthNames;
    public static int YearOf(int m) => Year0 + Floor(m / 12.0);
    public static string DateOf(int m) => T($"{T(MONTHS[(m % 12 + 12) % 12])} {YearOf(m)}");
    public static string Ordinal(int n) => n + (n % 100 is > 10 and < 14 ? "th" : (n % 10) switch { 1 => "st", 2 => "nd", 3 => "rd", _ => "th" });
    public static string A(string s) => ("aeiouAEIOU".Contains(s[0]) ? "an " : "a ") + s;
    static string Given(int name, int culture, bool female) => Words.Given(name, culture, female);
    /// <summary>Family names the player has made up, by number.</summary>
    public static Dictionary<int, string> clans = new();
    /// <summary>How people the player has lived as wear their hair and what they put on, by person: four bits each for hair, beard, clothes, headwear and dye. What is missing or 0 follows from who they are.</summary>
    public static Dictionary<int, int> styles = new();
    public static void Dress(int style) { if (Living) styles[G.id] = style; }
    static string Surname(int id) => clans.TryGetValue(id, out var made) ? made : Words.Surname(id);
    public static string Cap(string s) => Words.Cap(s);
    public static string DiedOf(int cause) => Words.DiedOf(cause);

    // ---- names of people
    public static string NameOf(int i)
    {
        if (i < 0 || i >= Sim.peopleCount) return T("someone unknown");
        foreach (var h in Sim.hands) if (h.seat is Seat { life: { } g } && g.names.TryGetValue(i, out var chosen)) return chosen;
        ref var p = ref Sim.people[i];
        return Words.Given(p.name, p.culture, p.Female);
    }
    public static string FullName(int i) { if (i < 0) return T("nobody"); var s = $"{NameOf(i)} {Surname(P(i).surname)}"; return Polish ? s.Replace(" of ", " z ") : s; }
    static readonly (string He, string She)[] Styles = [("King", "Queen"), ("King", "Queen"), ("Doge", "Dogaressa"), ("High Patriarch", "High Matriarch"), ("High Chief", "High Chieftain"), ("Emperor", "Empress")];
    public static string Titled(int i)
    {
        var p = P(i); bool f = p.Has(FEMALE);
        string before = p.title switch
        {
            3 when p.tid < Sim.realms.Count => T(f ? Styles[R(p.tid).gov].She : Styles[R(p.tid).gov].He),
            2 => f ? T("Countess") : T("Count"),
            1 => f ? T("Lady") : T("Lord"),
            _ => p.Has(ALIVE) && Sim.heads[p.faith] == i ? T(f ? HEADS[p.faith].She : HEADS[p.faith].He) : p.occ == KNIGHT ? T("Sir") : "",
        };
        return before == "" ? FullName(i) : before + " " + FullName(i);
    }
    public static string Holds(Soul p) => p.title == 3 ? RealmName(p.tid) : p.title == 2 ? T($"the county of {VNAME[p.tid]}") : p.title == 1 ? SNAME[p.tid] : "";
    /// <summary>A kingdom is elective for as long as its law of succession says so.</summary>
    static int GovOf(Realm r) => r.gov < 2 ? r.law == 2 ? 1 : 0 : r.gov;
    public static string RealmName(int r) => Polish ? $"{T(GOV[GovOf(R(r))])} {VNAME[R(r).name]}" : $"{GOV[GovOf(R(r))]} of {VNAME[R(r).name]}";
    public static string RealmShort(int r) => VNAME[R(r).name];
    static readonly Pronouns he = new("he", "him", "his", "He"), she = new("she", "her", "her", "She");
    static Pronouns Pronoun(int i) => P(i).Has(FEMALE) ? she : he;
    static string HeOrShe(int i) => Pronoun(i).s;
    /// <summary>The three abilities furthest from ordinary, in words.</summary>
    public static string Describe(int i)
    {
        var p = P(i); using var _ = Speech.About(i);
        var s = Enumerable.Range(0, 12).OrderByDescending(k => Math.Abs(p.Attr(k) - 50)).Take(3).Select(k => p.Attr(k) > 50 ? Marked[k].High : Marked[k].Low).ToList();
        return T($"{s[0]}, {s[1]} and {s[2]}");
    }
    static readonly (string High, string Low)[] Marked =
    [
        ("strong", "frail"), ("hardy", "sickly"), ("nimble", "clumsy"), ("clever", "slow"), ("charming", "awkward"), ("brave", "timid"),
        ("devout", "irreverent"), ("ambitious", "content"), ("honest", "sly"), ("kind", "hard-hearted"), ("quick-tempered", "even-tempered"), ("hard-working", "idle"),
    ];
    public static List<string> TraitsOf(Soul p) => TRAIT.Where((_, k) => (p.traits >> k & 1) != 0).ToList();

    // ---- people
    public static int AgeOf(Soul p) => Floor(((p.Has(ALIVE) ? Month() : p.death) - p.birth) / 12.0);
    /// <summary>Age in the years of a human body: elves and dwarves age slowly once grown, and the dead not at all.</summary>
    public static double BodyAge(Soul p) { double a = ((p.Has(ALIVE) ? Month() : Math.Min(p.death, Month())) - p.birth) / 12.0; return a < 18 ? a : 18 + (a - 18) * AGEING[p.folk]; }
    static bool Adult(Soul p) => BodyAge(p) >= 14;
    static bool AtLiberty(Soul p) => !p.Has(JAILED);
    static bool Fit(Soul p) => Adult(p) && AtLiberty(p);
    static bool Grown(Soul q) => BodyAge(q) > 16;
    static bool IsHere(Soul q) => q.sett == Me().sett;
    static double MyAge() => BodyAge(Me());
    static bool IsF() => Me().Has(FEMALE);
    static int Class() => Me().cls;
    static bool AtWar() => R(RealmOf(Me())).war != 0;
    static bool InTown() => S(Me().sett).kind >= 2;
    static bool HasTrait(string name) => TraitsOf(Me()).Contains(name);

    // ---- what happens to the player
    /// <summary>Write a line in the player's journal. tone: big, good, bad, act or nothing.</summary>
    public static string Say(string t, string tone = "")
    {
        G.log.Add(new Line { m = Month(), t = t, tone = tone });
        if (G.log.Count > 900) G.log.RemoveRange(0, 200);
        return t;
    }
    /// <summary>Something for the family book.</summary>
    static void Deed(string t) => G.deeds.Add($"{YearOf(Month())}: {t}");
    /// <summary>A wife may draw on her husband's purse when it is the fuller one.</summary>
    static Soul Purse()
    {
        var p = Me();
        return p.Has(FEMALE) && Alive(p.spouse) && !P(p.spouse).Has(FEMALE) && P(p.spouse).wealth > p.wealth ? P(p.spouse) : p;
    }
    public static double Money() { var p = Me(); var q = Purse(); return q.i == p.i ? p.wealth : p.wealth + q.wealth; }
    static void Gain(double v)
    {
        var p = Me(); var q = Purse();
        if (v >= 0) { q.wealth += v; return; }
        double owed = -v, own = Math.Min(owed, p.wealth); p.wealth -= own; owed -= own;
        if (owed > 0 && q.i != p.i) q.wealth = Math.Max(0, q.wealth - owed);
    }
    /// <summary>A month's wage where the player lives: the measure of every price in the game.</summary>
    public static double Scale() => Math.Max(20, ProvOf(Me()).wage);
    /// <summary>What there is to live on: a child eats from its parents' purse.</summary>
    static double Larder()
    {
        var p = Me(); double w = Money();
        if (BodyAge(p) < 15) foreach (int i in new[] { p.mother, p.father }) if (Alive(i) && P(i).sett == p.sett) w += P(i).wealth;
        return w;
    }
    static void Mood(double v) { var p = Me(); p.mood = Limit(p.mood + v); }
    static void Heal(double v) { var p = Me(); p.health = Limit(p.health + v, 1); if (p.health <= 1 && v < 0) Die(C_ILL); }
    static void Strain(double v) => G.strain = Limit(G.strain + v);
    static void Fame(double v) { var p = Me(); p.rep = Limit(p.rep + v, -100, 100); }
    static int Ability(int k) => Me().Attr(k);
    static void Ability(int k, double v) => ShapeChild(G.id, k, v);
    static void ShapeChild(int i, int k, double v) { var p = P(i); p.SetAttr(k, Limit(p.Attr(k) + v, 1)); }
    static void Learn(string what, double v)
    {
        var p = Me();
        if (what == "skill") p.skill = Limit(p.skill + v); else if (what == "arms") p.arms = Limit(p.arms + v); else p.learn = Limit(p.learn + v);
    }
    static void Job(int o)
    {
        var p = Me();
        if (p.occ != o) { p.occ = o; p.skill = Math.Max(8, Round(p.skill * 0.35)); }
        G.occ = o;
    }
    static void Travel(int to, bool silent = false)
    {
        MoveTo(G.id, to); if (!G.visited.Contains(to)) G.visited.Add(to);
        if (!silent) Say(T($"You move to {SNAME[to]}, {A(KIND[S(to).kind])} in {VNAME[S(to).prov]}."));
        G.goodsAt = 0;
    }

    // ---- the player and others
    public static Tie BondWith(int i)
    {
        if (G.rel.TryGetValue(i, out var r)) return r;
        double v = Sim.Affinity(i, G.id) + (Sim.Kin(i, G.id) ? 25 : 0) + (P(i).spouse == G.id ? 30 : 0);
        return G.rel[i] = new Tie { v = Limit(v, -80, 90), since = Month() };
    }
    static void Bond(int i, double v, string? tag = null)
    {
        if (i == NONE) return;
        var r = BondWith(i); r.v = Limit(r.v + v, -100, 100); if (tag != null) r.tag = tag;
    }
    static List<int> Known() => G.rel.Keys.ToList();
    /// <summary>Somebody in the player's town who passes the test, or NONE.</summary>
    static int SomeoneHere(Func<Soul, bool>? test = null, int tries = 60)
    {
        int s = Me().sett;
        for (int k = 0; k < tries; k++) { int i = Sim.Neighbour(s); if (i != G.id && Alive(i) && !Played(i) && (test == null || test(P(i)))) return i; }
        return NONE;
    }
    static int SomeoneHere(Func<Soul, int, bool> test, int tries = 60) => SomeoneHere(q => test(q, q.i), tries);
    static int Meet()
    {
        int i = SomeoneHere(q => Math.Abs(BodyAge(q) - MyAge()) < 14 && MyAge() < 15 == BodyAge(q) < 15);
        if (i != NONE) BondWith(i);
        return i;
    }
    static int KnownHere(double lo, double hi = 101) => Pick(G.rel.Where(r => r.Value.v >= lo && r.Value.v < hi && Alive(r.Key) && IsHere(P(r.Key)) && r.Key != Me().spouse).Select(r => r.Key));
    static int Acquaintance(Func<Soul, int, double, bool> test) => Pick(G.rel.Where(r => Alive(r.Key) && r.Key != G.id && test(P(r.Key), r.Key, r.Value.v)).Select(r => r.Key));
    static int MyParent() => Alive(Me().mother) ? Me().mother : Alive(Me().father) ? Me().father : NONE;
    static int MySibling() => Pick(Siblings(G.id).Where(i => Alive(i) && IsHere(P(i))));
    static int MyChild(double from, double to) => Pick(Children(G.id).Where(i => Alive(i) && BodyAge(P(i)) >= from && BodyAge(P(i)) < to && IsHere(P(i))));
    static int MySpouse() => Me().spouse;
    static string Mum() { int i = MyParent(); return i == NONE ? T("the old woman who keeps you") : NameOf(i); }
    /// <summary>Several people and lists of people as one list.</summary>
    static List<int> People(params object[] who) => who.SelectMany(x => x as IEnumerable<int> ?? [(int)x]).ToList();
    static int Liege() => R(RealmOf(Me())).ruler;
    static Sett? BeastNear(Soul p) { foreach (int s in Sim.PlacesOf(S(p.sett).prov)) if (S(s).menace != 0) return S(s); return null; }
    static List<Sett> Domain(Soul p) => p.title == 1 ? [S(p.tid)] : p.title == 2 ? Sim.setts.Where(s => s.prov == p.tid).ToList() : [];
    static List<Sett> Seats(Soul p) => p.title == 3 ? Sim.provs.Where(v => v.realm == p.tid).Select(v => S(v.town)).ToList() : Domain(p);
    static Sett FolkSeat() { var p = Me(); return S(p.title == 3 ? V(R(p.tid).capital).town : p.title == 2 ? V(p.tid).town : p.tid); }
    static void CureLeprosy() { var p = Me(); if ((p.cond & (LEPER | CONSUMPTIVE)) != 0) p.cond &= ~(LEPER | CONSUMPTIVE); else Heal(25); }

    // ---- happenings
    public static readonly List<Chance> chances = new();
    static void Happening(string id, Func<double> weight, Func<SceneData?> make, int once = 24) => chances.Add(new(id, weight, make, once));
    static SceneData Scene(string title, string text, params Opt?[] opts) => new() { title = title, text = text, opts = Options(opts) };
    static List<Opt> Options(params Opt?[] opts) => opts.Where(x => x != null).ToList()!;
    static Opt Option(string t, Func<string?> f, string d = "", double? odds = null) => new() { t = t, f = _ => f(), d = d, o = odds };
    /// <summary>An answer that may fail: `val` is the player's ability, `diff` how hard it is.</summary>
    static Opt Test(string t, string d, double val, double diff, Func<string?> yes, Func<string?> no)
    {
        val += Tilt(d);
        return Option(t, () => Try(val, diff) ? yes() : no(), d, Odds(val, diff));
    }
    static readonly Dictionary<string, (string What, int By)> TraitHelp = new()
    {
        ["Brave"] = ("courage", 6), ["Craven"] = ("courage", -7), ["Charming"] = ("charm", 6), ["Awkward"] = ("charm", -6), ["Quick-witted"] = ("wits", 6), ["Honest"] = ("honesty", 5),
        ["Hard-working"] = ("diligence", 6), ["Idle"] = ("diligence", -6), ["Kind"] = ("kindness", 6), ["Cruel"] = ("kindness", -6), ["Calm"] = ("charm", 3), ["Hot-headed"] = ("charm", -3),
    };
    /// <summary>How traits and belongings help or hinder a test of the abilities named in `d`.</summary>
    static double Tilt(string d)
    {
        var low = d.ToLowerInvariant(); var it = G.items; double b = 0;
        if (low.Contains("arms") || low.Contains("command")) b += it["blade"] * 4 + it["armour"] * 4;
        if (low.Contains("charm") || low.Contains("renown")) b += it["clothes"] * 3;
        if (low.Contains("learning")) b += it["books"] * 4;
        if (low.Contains("agility") && it["horse"] > 0) b += 3;
        foreach (var n in TraitsOf(Me())) if (TraitHelp.TryGetValue(n, out var h) && low.Contains(h.What)) b += h.By;
        return b;
    }

    /// <summary>Weights for happenings that belong to a time of life or a state. Each is 0 when it does not apply.</summary>
    static double Ordinary() => MyAge() > 14 && !Me().Has(JAILED) && Me().army == 0 ? 1 : 0;
    static double Suffering(int cond) => (Me().cond & cond) != 0 ? 1 : 0;
    static int MonthOfYear() => Month() % 12;
    static double InMonths(params int[] m) => m.Contains(MonthOfYear()) ? Ordinary() : 0;
    static double KidAge(double a, double b, double w) => MyAge() >= a && MyAge() < b && !Me().Has(JAILED) ? w : 0;
    static double Old(double a, double w) => MyAge() >= a && Ordinary() > 0 ? w : 0;
    static double Lordly(double w) => Me().title > 0 && MyAge() > 14 ? w : 0;
    static double Married(double a, double b, double w) => MyAge() > 15 && Alive(Me().spouse) && MyAge() >= a && MyAge() < b && Me().army == 0 && !Me().Has(JAILED) ? w : 0;
    static double Career(string kind, int rank = 0) => CareerKind() == kind && CareerRank() >= rank && MyAge() > 14 && Me().title == 0 && !Me().Has(JAILED) ? 1 : 0;
    static double OnCouncil(int rank) => G.council != null && G.council.rank >= rank ? 1 : 0;
    /// <summary>A happening about a child of the player who is between the two ages and lives here.</summary>
    static void ChildHappening(string id, double from, double to, double weight, Func<int, string, SceneData?> make, int once = 30) =>
        Happening(id, () => MyAge() > 16 && !Me().Has(JAILED) && MyChild(from, to) != NONE ? weight : 0, () => { int i = MyChild(from, to); return i == NONE ? null : make(i, NameOf(i)); }, once);
    static void MarriageHappening(string id, double from, double to, double weight, Func<int, string, bool, SceneData?> make, int once = 24) =>
        Happening(id, () => Married(from, to, weight), () => { int i = MySpouse(); return make(i, NameOf(i), P(i).Has(FEMALE)); }, once);

    // ---- stories told in several steps, months apart
    static readonly Dictionary<string, Func<StoryData, SceneData?>[]> stories = new();
    static void Story(string id, Func<double> weight, Func<StoryData?>? begin, params Func<StoryData, SceneData?>[] steps)
    {
        stories[id] = steps;
        Happening("st-" + id, () => G.story != null || Me().Has(JAILED) || Me().army != 0 || MyAge() < 16 ? 0 : weight(), () =>
        {
            var d = begin == null ? new StoryData() : begin(); if (d == null) return null;
            G.story = new Tale { id = id, d = d };
            var e = steps[0](d); if (e == null) G.story = null;
            return e;
        }, 480);
    }
    /// <summary>The story goes on with step k after some months, and remembers these facts.</summary>
    static void Later(int k, int wait, params (string Name, double Value)[] facts)
    {
        G.story!.k = k; G.story.due = Month() + wait;
        foreach (var (name, value) in facts) G.story.d[name] = value;
    }
    static string End(string t) { G.story = null; return t; }
    static Func<StoryData?> Someone(Func<Soul, bool> test) => () => { int i = SomeoneHere(test); if (i == NONE) return null; BondWith(i); return new StoryData { who = i }; };
    static SceneData? NextStep() => stories[G.story!.id][G.story.k](G.story.d);

    static readonly HashSet<string> forChildrenToo = ["n-fire", "omen", "r-fey", "s-injury", "n-stranger", "own", "any"];
    static readonly HashSet<string> inGaol = ["prison", "a-body", "a-memoir", "a-will", "breaking", "cm-spirit", "d-blind", "d-cough", "f-inherit", "f-parentold", "i-childletter", "omen", "r-doubt", "r-vision", "l-plot"];
    /// <summary>What belongs to home, work and neighbours does not reach a soldier in the field.</summary>
    static bool WithTheArmy(string id) => id is "f-inherit" or "f-parentold" || !new[] { "own", "w-", "n-", "y-", "f-", "tc-", "cv-" }.Any(id.StartsWith);
    static void DrawEvent()
    {
        if (G.dead != null) return;
        var p = Me(); double body = MyAge();
        bool plague = S(p.sett).inf[PLAGUE] > 0 && G.flags["shut"] == 0;
        if (p.army == 0 && !Chance(body < 4 ? 0 : 0.30) && !plague && !p.Has(JAILED)) return;
        if (LessonNow is > 0 and < 4) return;
        double sum = 0; var may = new List<(Chance E, double Weight)>();
        foreach (var e in chances)
        {
            if (G.seen.TryGetValue("e" + e.Id, out double last) && Month() - last < e.Once) continue;
            if (body < 14 && !e.Id.StartsWith("c-") && !forChildrenToo.Contains(e.Id)) continue;
            if (p.Has(JAILED) ? !inGaol.Contains(e.Id) : p.army != 0 && !WithTheArmy(e.Id)) continue;
            // the more often something has happened, the less likely it is to happen again
            double times = G.count[e.Id], w = e.Weight() / (1 + 0.6 * Math.Max(0, times - 1)) * (times > 0 ? 1 : 1.4);
            if (w > 0) { sum += w; may.Add((e, w)); }
        }
        for (int t = 0; t < 4 && sum > 0; t++)
        {
            double r = Rnd() * sum; int k = may.FindIndex(x => (r -= x.Weight) <= 0); if (k < 0) return;
            var e = may[k].E; var m = e.Make(); if (m == null) continue;
            G.seen["e" + e.Id] = Month(); G.count[e.Id]++; m.id = e.Id; G.pending = m;
            return;
        }
    }
    /// <summary>The player's answer to the happening that waits. `text` is what they typed, where a scene asks for words.</summary>
    public static string Answer(int k, string text = "")
    {
        var e = G.pending; if (e == null || k < 0 || k >= e.opts.Count) return "";
        var c = e.opts[k]; G.pending = null; G.sum = NONE; text = text.Trim();
        if (e.name != NONE)
        {
            if (c.ask != "" && text != "") G.names[e.name] = text.Length > 24 ? text[..24] : text;
            return Say(T($"The child is named {NameOf(e.name)}."));
        }
        var t = c.f(text.Length > 40 ? text[..40] : text) ?? "";
        if (t != "") Say(e.title != "" && !t.StartsWith(T(e.title)) ? $"{T(e.title).TrimEnd('.', '?', '!')}. {t}" : t, G.dead != null ? "bad" : "act");
        PassJourney();
        return t;
    }
    static void PassJourney()
    {
        NextAsk(); int n = G.away; if (n == 0 || G.dead != null) return;
        if (Shared) { G.away = 0; Here.left = Math.Max(Here.left, n); return; } // the others are on the way too
        G.away = 0; for (int j = 0; j < n && G.dead == null && G.pending == null; j++) Step();
    }

    // ---- deeds
    public static readonly Dictionary<string, DeedDef> deeds = new();
    static void Action(string id, string group, string label, string desc, Func<Soul, bool> when, Func<Arg, string?> run, string need = "", bool freeAct = false, Func<Soul, double>? cost = null, Func<Soul, double>? odds = null) =>
        Action(id, group, () => label, desc, when, run, need, freeAct, cost, odds);
    static void Action(string id, string group, Func<string> label, string desc, Func<Soul, bool> when, Func<Arg, string?> run, string need = "", bool freeAct = false, Func<Soul, double>? cost = null, Func<Soul, double>? odds = null) =>
        deeds[id] = new(id, group, label, desc, when, run, need, freeAct, cost, odds);
    public static string DoAction(string id, Arg arg = default)
    {
        if (!deeds.TryGetValue(id, out var a) || G.dead != null || G.pending != null || !a.When(Me())) return T("That is not possible now.");
        if (!a.Free && G.acts < 1) return T("You have no time left this month.");
        if (!a.Free) G.acts--;
        if (id is "preach" or "voyage" or "tourney" or "service" or "extra" && G.career != null && CareerKind() != "") G.career!.p = Math.Min(99, G.career.p + 2.5);
        var t = a.Run(arg) ?? ""; if (t != "") Say(t, "act"); TakeSeat();
        PassJourney();
        return t;
    }

    /// <summary>The ability that helps in each trade.</summary>
    static readonly Dictionary<int, int> skillFit = new()
    {
        [FARMER] = STR, [HERDER] = DIL, [FISHER] = CON, [WOODCUTTER] = STR, [MINER] = STR, [HUNTER] = AGI, [MILLER] = DIL, [BAKER] = DIL, [BREWER] = DIL, [SMITH] = STR, [CARPENTER] = DIL,
        [MASON] = STR, [WEAVER] = DIL, [TAILOR] = AGI, [TANNER] = DIL, [POTTER] = AGI, [BUTCHER] = STR, [MERCHANT] = CHA, [PEDLAR] = CHA, [INNKEEPER] = CHA, [SAILOR] = BRA, [SERVANT] = DIL,
        [LABOURER] = STR, [SOLDIER] = BRA, [GUARD] = BRA, [PRIEST] = PIE, [MONK] = PIE, [SCHOLAR] = INT, [SCRIBE] = INT, [PHYSICIAN] = INT, [MIDWIFE] = KIN, [MAGE] = INT, [HEDGE] = INT,
        [MINSTREL] = CHA, [THIEF] = AGI, [STEWARD] = DIL, [JEWELLER] = AGI, [ARMOURER] = STR, [BANKER] = INT, [ADVENTURER] = BRA, [GRAVEDIGGER] = CON, [EXECUTIONER] = BRA, [SHIPWRIGHT] = DIL,
        [SALTER] = CON, [APOTHECARY] = INT,
    };
    static readonly HashSet<int> townOnly = [BAKER, TAILOR, BUTCHER, MERCHANT, SAILOR, SOLDIER, GUARD, SCHOLAR, SCRIBE, PHYSICIAN, JEWELLER, ARMOURER, BANKER, SHIPWRIGHT, APOTHECARY, MASON];
    static bool CELIBATE(int faith) => CREED[faith].Celib;

    // ---- callings and ranks
    public static readonly Dictionary<string, Ladder> LADDER = new()
    {
        ["arms"] = new([SOLDIER, KNIGHT, GUARD], ["", "serjeant", "captain", "colonel", "marshal"], "in arms"),
        ["church"] = new([PRIEST, MONK, BISHOP], ["", "dean", "provost", "bishop", "high prelate"], "in the faith"),
        ["craft"] = new([MILLER, BAKER, BREWER, SMITH, CARPENTER, MASON, WEAVER, TAILOR, TANNER, POTTER, BUTCHER, JEWELLER, ARMOURER, SHIPWRIGHT, APOTHECARY], ["", "master", "guild warden", "head of the guild"], "in the guild"),
        ["trade"] = new([MERCHANT, PEDLAR, INNKEEPER, BANKER], ["", "guild merchant", "consul of merchants", "mayor"], "in trade"),
        ["sea"] = new([FISHER, SAILOR], ["", "mate", "ship’s master", "admiral"], "at sea"),
        ["learning"] = new([SCHOLAR, SCRIBE, PHYSICIAN], ["", "master of arts", "doctor", "rector"], "in learning"),
        ["magic"] = new([MAGE, HEDGE], ["", "adept", "magister", "archmage"], "in the art"),
        ["service"] = new([SERVANT, STEWARD, COURTIER], ["", "head of the household", "chamberlain", "chancellor"], "in service"),
        ["shadow"] = new([THIEF, OUTLAW], ["", "trusted hand", "band leader", "prince of thieves"], "among thieves"),
        ["land"] = new([FARMER, HERDER, WOODCUTTER, THRALLW], ["", "hayward", "reeve", "bailiff"], "on the land"),
        ["stage"] = new([MINSTREL], ["", "known player", "court minstrel", "poet of the realm"], "on the stage"),
        ["pit"] = new([MINER, LABOURER, SALTER], ["", "foreman", "pit master", "warden of the mines"], "at the works"),
    };
    static readonly Dictionary<int, string> ladderOf = LADDER.SelectMany(l => l.Value.occ.Select(o => (o, l.Key))).ToDictionary(x => x.o, x => x.Key);
    /// <summary>What each rank multiplies pay by.</summary>
    static readonly double[] RPAY = [1, 1.45, 2.2, 3.4, 5];
    public static string CareerKind() => ladderOf.GetValueOrDefault(Me().occ, "");
    static int CareerRank()
    {
        var k = CareerKind(); if (k == "") return 0;
        if (G.career == null || G.career.k != k) { var p = Me(); G.career = new Career { k = k, r = BodyAge(p) > 32 && p.skill > 68 ? 1 : 0, at = Month() }; }
        return G.career.r;
    }
    public static int TopRank() => CareerKind() == "" ? 0 : LADDER[CareerKind()].ranks.Length - 1;
    public static string RankName() { int r = CareerRank(); return r > 0 ? LADDER[CareerKind()].ranks[r] : ""; }
    /// <summary>The skill and renown asked of someone who would rise from rank r.</summary>
    static double[] PromoNeed(int r) => r switch { 0 => [30, 0], 1 => [46, 10], 2 => [60, 22], _ => [72, 36] };
    static double PromoVal(Soul p) => p.skill * 0.55 + p.rep * 0.45 + G.favour * 0.4 + Ability(CHA) * 0.12 + Ability(AMB) * 0.1;

    // ---- belongings
    public static readonly Dictionary<string, AssetKind> ASSETS = new()
    {
        ["shop"] = new("workshop", 26, 0.17), ["inn"] = new("inn", 60, 0.16), ["mill"] = new("mill", 90, 0.15), ["ship"] = new("trading ship", 150, 0.24, 0.006, port: true),
        ["house"] = new("town house to let", 45, 0.1), ["flock"] = new("flock of sheep", 18, 0.19, 0.004), ["bank"] = new("counting house", 700, 0.2, town: 3),
    };
    public static readonly Dictionary<string, ItemKind> ITEMS = new()
    {
        ["home"] = new(["", "a tight stone cottage", "a good house with glass", "a hall with a hearth at each end", "a manor with gardens"], [0, 8, 40, 220, 1200], "better health and spirits"),
        ["horse"] = new(["", "a sturdy cob", "a fast courser", "a trained destrier"], [0, 9, 45, 200], "safer roads, surer flight"),
        ["blade"] = new(["", "a plain sword", "a balanced sword", "a sword with a name"], [0, 6, 35, 300], "better odds in a fight"),
        ["armour"] = new(["", "a padded coat", "a mail shirt", "full plate"], [0, 4, 40, 260], "better odds in a fight, lighter wounds"),
        ["books"] = new(["", "a shelf of three books", "a locked bookcase", "a library"], [0, 14, 80, 500], "faster study, better odds in argument"),
        ["clothes"] = new(["", "clothes without patches", "a dyed wool cloak and good boots", "silk and fur"], [0, 3, 22, 160], "better odds when charm counts"),
    };
    /// <summary>The next better thing of each kind.</summary>
    public static List<NextItem> NextItems() => ITEMS.Where(x => G.items[x.Key] + 1 < x.Value.n.Length)
        .Select(x => { int l = (int)G.items[x.Key] + 1; return new NextItem(x.Key, l, x.Value.n[l], x.Value.cost[l] * Scale(), x.Value.why); }).ToList();

    // ---- the town council
    static double CouncilCost(string k) => POLICY[k].Cost * Scale();
    static readonly Dictionary<string, int> policyDone = new() { ["sweep"] = B_CLEAN, ["school"] = B_SCHOOL, ["hospital"] = B_HOSPITAL };
    public static List<(string Id, Policy What, double Cost, bool Can)> Policies()
    {
        if (G.council == null) return [];
        var z = S(Me().sett);
        return POLICY.Where(x => (z.bld & policyDone.GetValueOrDefault(x.Key)) == 0 && !(x.Key == "walls" && z.walls > 4))
            .Select(x => (x.Key, x.Value, CouncilCost(x.Key), G.council.chest >= CouncilCost(x.Key))).ToList();
    }
    static bool MayStand(Soul p) => Fit(p) && p.title == 0 && p.army == 0 && p.cls >= FREE && BodyAge(p) >= 25 && S(p.sett).kind >= 2 && !p.Has(WANTED);
    public static double StandOdds(Soul p) => Odds(p.rep * 0.5 + Ability(CHA) * 0.4 + (p.cls > TOWN ? 12 : 0) + (G.council != null ? G.council.liked * 0.4 : 0), G.council != null ? 66 : 50);
    static double StandCost() => Scale() * (G.council != null ? 9 : 4);
    static void CouncilLikes(double v) { if (G.council != null) G.council.liked = Limit(G.council.liked + v); }

    // ---- ways of living
    public static readonly (string Id, string Name, string Why)[] ROUTINES =
    [
        ("work", "Work hard", "Earn more and sharpen your trade, at the cost of strain."), ("steady", "Live steadily", "An even life: some work, some rest."),
        ("study", "Study", "Improve learning and intellect."), ("arms", "Train at arms", "Build strength, courage and skill in arms."),
        ("people", "Keep company", "Warm your friendships and your name in the community."), ("pray", "Pray and serve", "Deepen piety and earn the goodwill of the faithful."),
        ("family", "Care for family", "Strengthen the household and raise your children well."), ("revel", "Make merry", "Cheer yourself, spend freely, risk your name."),
        ("rest", "Rest", "Mend body and mind."), ("scheme", "Scheme", "Gather secrets and leverage."),
    ];
    public static readonly (string Name, double Cost, double Mood)[] LIVING = [("Frugal", 0.72, -1.2), ("Plain", 1, 0), ("Comfortable", 1.9, 1.2), ("Lavish", 5, 2.4)];
    public static readonly Dictionary<string, (string Text, Func<Soul, bool> Done)> AMBITIONS = new()
    {
        ["rich"] = ("Amass a fortune of 200 crowns", p => p.wealth + p.land >= 20000), ["big"] = ("Raise five living children", _ => Children(G.id).Count(Alive) >= 5),
        ["lord"] = ("Hold a lordship", p => p.title >= 1), ["crown"] = ("Wear a crown", p => p.title == 3), ["sage"] = ("Become one of the learned (learning 80)", p => p.learn >= 80),
        ["blade"] = ("Master the art of arms (arms 85)", p => p.arms >= 85), ["saint"] = ("Be known as holy (piety 90, renown 40)", p => p.Attr(PIE) >= 90 && p.rep >= 40),
        ["world"] = ("See ten towns and cities", _ => G.visited.Count >= 10), ["old"] = ("Live to seventy", p => BodyAge(p) >= 70),
        ["love"] = ("Marry someone who truly loves you", p => Alive(p.spouse) && BondWith(p.spouse).v >= 80), ["master"] = ("Master your trade (skill 90)", p => p.skill >= 90),
        ["free"] = ("Win your freedom", p => p.cls >= FREE && G.flags["bornunfree"] != 0),
    };
    static void CheckAmbition()
    {
        var p = Me();
        if (p.title != 0) G.topTitle = T($"{new[] { "", T("Lord"), T("Count"), T("Ruler") }[p.title]} of {(p.title == 3 ? VNAME[R(p.tid).name] : p.title == 2 ? VNAME[p.tid] : SNAME[p.tid])}");
        if (G.ambition == null || !AMBITIONS[G.ambition].Done(p)) return;
        var what = AMBITIONS[G.ambition].Text.ToLowerInvariant();
        Say(T($"Your life's ambition is fulfilled: {what}."), "big"); Deed(T($"fulfilled an ambition: {what}")); Fame(10); Mood(35);
        G.done[G.ambition]++; G.ambition = null;
    }
}
