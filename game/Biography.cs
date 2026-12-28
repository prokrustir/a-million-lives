namespace Lives.Play;

using static Lives.Engine.Defs;
using static Lives.Play.Words;
using Lives.Engine;

// What there is to tell about a person: the small true things about them, and the story of their years.
public static partial class Game
{
    /// <summary>One line of data/details.txt: whom it fits and what it says.</summary>
    sealed record Detail(string[] Fits, string Text, uint Seed);
    static readonly Dictionary<string, List<Detail>> details = new();
    static readonly string[] Seen = ["mark", "habit", "others"], Daily = ["home", "day", "table"], Kept = ["keepsake", "belief"], Within = ["fear", "hope"];

    /// <summary>Read the lists of details. The file explains its own form.</summary>
    public static void ReadDetails(string file)
    {
        details.Clear(); List<Detail> list = new();
        foreach (var line in file.Split('\n').Select(l => l.Trim()))
        {
            if (line == "" || line[0] == '#') continue;
            if (line[0] == '[') { details[line.Trim('[', ']')] = list = new(); continue; }
            int bar = line.IndexOf('|'); list.Add(new(WordsOf(line[..bar]), line[(bar + 1)..], Seed(line)));
        }
    }
    /// <summary>Split "poor =hedge witch" into its words: a trade or a trait may have a space in it and always comes last.</summary>
    static string[] WordsOf(string s)
    {
        int k = s.IndexOfAny(['+', '=']);
        var plain = (k < 0 ? s : s[..k]).Split(' ', StringSplitOptions.RemoveEmptyEntries);
        return k < 0 ? plain : [.. plain, s[k..].Trim()];
    }
    static uint Seed(string s) { uint h = 2166136261; foreach (char c in s) h = (h ^ c) * 16777619; return h; }

    /// <summary>The words that fit a person now.</summary>
    static HashSet<string> Marks(int i)
    {
        var p = P(i); var s = S(p.sett); double b = BodyAge(p); var w = new HashSet<string>();
        void add(string name, bool on) { if (on) w.Add(name); }
        double month = Math.Max(20, V(s.prov).wage), worth = p.wealth + p.land;
        if (b < 14) foreach (int j in new[] { p.father, p.mother }) if (Alive(j)) { worth = P(j).wealth + P(j).land; break; }
        w.Add(p.Has(FEMALE) ? "f" : "m"); w.Add(b < 12 ? "child" : b < 22 ? "youth" : b < 58 ? "grown" : "old");
        if (b >= 14) { w.Add(p.spouse != NONE ? "married" : p.Has(WIDOWED) ? "widowed" : "single"); w.Add(Children(i).Any(Alive) ? "parent" : "childless"); add("little", Children(i).Any(c => Alive(c) && BodyAge(P(c)) < 11 && P(c).sett == p.sett)); }
        add("fathered", Alive(p.father) && P(p.father).sett == p.sett);
        w.Add(p.cls >= NOBLE || p.cls >= PATRICIAN && p.cls != CLERGY || worth > month * 60 ? "rich" : worth < month * 5 || p.cls <= SERF && worth < month * 12 ? "poor" : "middling");
        w.Add(s.kind == 3 ? "city" : s.kind == 2 ? "town" : "village"); if (s.kind == 3 && Seed("inn" + s.id) % 3 == 0) w.Add("town");
        add("coast", s.spec is 1 or 5 || (s.bld & B_PORT) != 0);
        byte land = Sim.geo.biome[s.cell];
        add("hills", land is Geo.HILL or Geo.MOUNTAIN); add("woods", land is Geo.FOREST or Geo.TAIGA or Geo.ELDER || s.spec == 3); add("dry", land is Geo.SCRUB or Geo.DESERT); add("cold", land is Geo.ICE or Geo.TAIGA); add("marsh", land == Geo.MARSH);
        add("bound", p.cls <= SERF); add("free", p.cls == FREE); add("burgher", p.cls is TOWN or PATRICIAN); add("clergy", p.cls == CLERGY); add("noble", p.cls >= GENTRY);
        w.Add(FOLK[p.folk].ToLowerInvariant()); add("reads", p.Has(LITERATE)); add("gift", p.Has(GIFTED)); add("jailed", p.Has(JAILED));
        add("sick", p.ill != 0); add("lame", (p.cond & LAME) != 0); add("blind", (p.cond & BLIND) != 0); add("scarred", (p.cond & SCARRED) != 0);
        foreach (var t in TraitsOf(p)) w.Add("+" + t);
        w.Add("=" + OCC[p.occ]); return w;
    }

    /// <summary>The line of a list that belongs to this person. Everyone draws a number for every line that fits, and the lowest wins, so a line only changes when a life does. Lines that ask for more are likelier.</summary>
    static string Pick(string list, uint who, HashSet<string> marks, int i, bool plain = false)
    {
        Detail? best = null; double low = double.MaxValue;
        if (details.TryGetValue(list, out var all)) foreach (var d in all)
        {
            double weight = 1; bool fits = true;
            foreach (var w in d.Fits)
            {
                bool not = w[0] == '-'; if (marks.Contains(not ? w[1..] : w) == not) { fits = false; break; }
                weight += w[0] switch { '=' => 14, '+' => 5, _ => w is "jailed" ? 6 : w == "child" ? 3.5 : w is "dwarf" or "elf" or "orc" or "halfling" or "clergy" or "noble" ? 4 : 1.2 };
            }
            if (!fits) continue;
            double score = -Math.Log((Util.Hash(who ^ d.Seed) + 1.0) / 4294967298.0) / weight; if (score < low) { low = score; best = d; }
        }
        if (best == null) return ""; if (plain) return best.Text;
        var q = Pronoun(i); using var _ = Speech.About(i); return T(best.Text).Replace("{N}", NameOf(i)).Replace("{s}", q.s).Replace("{S}", q.S).Replace("{o}", q.o).Replace("{p}", q.p).Replace("{P}", Cap(q.p));
    }
    static uint Self(Soul p) => Util.Hash((uint)(p.birth * 7919 + p.name * 104729 + p.looks * 31 + p.home));

    /// <summary>Four short paragraphs about a living person: how they strike others, their days, what they keep, what they fear and hope.</summary>
    public static List<string> PortraitOf(int i)
    {
        var p = P(i); if (!p.Has(ALIVE) || BodyAge(p) < 3) return [];
        var marks = Marks(i); uint who = Self(p); string Paragraph(string[] lists) => string.Join(" ", lists.Select(l => Pick(l, who, marks, i)).Where(t => t != ""));
        return new[] { Daily, Seen, Kept, Within }.Select(Paragraph).Where(t => t != "").ToList();
    }

    // ---- the story of the years
    static readonly string[] NTH = ["", "first", "second", "third", "fourth", "fifth", "sixth", "seventh", "eighth", "ninth", "tenth"];
    public readonly record struct Moment(int Month, string Text);

    /// <summary>What a person has lived through, in order: birth, children, and whatever stayed in their memory.</summary>
    public static List<Moment> StoryOf(int i)
    {
        using var _ = Speech.About(i); var p = P(i); var name = NameOf(i); var q = Pronoun(i); uint who = Self(p); var l = new List<(int Month, int Order, string Text)>(); int order = 0;
        string say(params string[] ways) => ways[Util.Hash(who + (uint)order * 7) % (uint)ways.Length];
        void add(int month, string text) => l.Add((month, order++, text));

        var kin = Siblings(i).Where(s => P(s).mother == p.mother && P(s).birth < p.birth).Count() + 1;
        string from = string.Join(Polish ? " i " : " and ", new[] { p.father, p.mother }.Where(j => j != NONE).Select(j => P(j).occ is CHILD or HOMEMAKER or RETIRED ? NameOf(j) : T($"{NameOf(j)}, {A(OCC[P(j).occ])}") + (Polish ? "" : ",")));
        add(p.birth, T($"{name} is born in {SNAME[p.home]}") + (from == "" ? "." : T($", the {(p.mother == NONE || kin == 1 ? "first" : kin < 11 ? NTH[kin] : Ordinal(kin))} child of {from.TrimEnd(',')}.")));
        foreach (int c in Children(i))
            if (P(c).birth > p.birth) add(P(c).birth, say(T($"{Cap(q.p)} {(P(c).Has(FEMALE) ? "daughter" : "son")} {NameOf(c)} is born."), T($"{NameOf(c)} is born, {A(P(c).Has(FEMALE) ? "girl" : "boy")}.")));

        var mem = Enumerable.Range(0, 6).Select(k => Memory(i, k)).Where(m => m != 0).ToList();
        uint lastWed = mem.LastOrDefault(m => m >> 27 == M_WED);
        foreach (uint m in mem)
        {
            int d = (int)(m & 16383), month = (int)(m >> 14 & 8191);
            string town = d < SNAME.Length ? SNAME[d] : T("another place"); int young = (month - p.birth) / 12;
            var text = (int)(m >> 27) switch
            {
                M_MOVE => say(T($"{q.S} moves to {town}."), T($"{q.S} leaves for {town} with what {q.s} can carry."), T($"{q.S} settles in {town}.")),
                M_WORK => d == RETIRED ? T($"{q.S} puts down {q.p} tools and lets others do the work.") : d == ADVENTURER ? T($"{q.S} takes the road in search of something larger.") : d == BEGGAR ? T($"There is no work, and {q.s} begins to beg.") : d == OUTLAW ? T($"{q.S} takes to the woods with a price on {q.p} head.") : d == THIEF ? T($"{q.S} finds that stealing pays better than asking.") : say(T($"{q.S} becomes {A(OCC[d])}."), T($"{q.S} takes up work as {A(OCC[d])}.")),
                M_WED => m == lastWed && p.spouse != NONE ? say(T($"{q.S} marries {FullName(p.spouse)}, who is {d}."), T($"{q.S} weds {FullName(p.spouse)}, aged {d}.")) : T($"{q.S} marries. The other half of the pair is {d}."),
                M_WIDOW => say(T($"{q.S} is widowed: {q.p} {(p.Has(FEMALE) ? "husband" : "wife")} {Dies(d)}."), T($"{Cap(q.p)} {(p.Has(FEMALE) ? "husband" : "wife")} {Dies(d)}, and the house is quiet.")),
                M_CHILD => (d >> 6 & 127) is var age && (d >> 13 & 1) == 1 ? T($"{q.S} loses a daughter{AtAge(age)}, who {Dies(d & 63)}.") : T($"{q.S} loses a son{AtAge(age)}, who {Dies(d & 63)}."),
                M_GRIEF => (d >> 6 & 1) == 1 ? T($"The one {q.s} loves {Dies(d & 63)}.") : say(T($"A close friend {Dies(d & 63)}."), T($"{q.S} buries a friend, who {Dies(d & 63)}.")),
                M_PARENT => (Polish ? ParentDies(p.Has(FEMALE), (d >> 6 & 1) == 1, d & 63) : $"{Cap(q.p)} {((d >> 6 & 1) == 1 ? "mother" : "father")} {Dies(d & 63)}.") + (young < 14 ? T($" {q.S} is {Math.Max(young, 0)}.") : ""),
                M_ORPHAN => T($"{q.S} is an orphan now, at {young}, and is taken in by whoever will."),
                M_ILL => d == SMALLPOX ? T($"{q.S} catches smallpox, and lives.") : say(T($"{q.S} comes through {ILL[d]} alive."), T($"{Cap(ILL[d])} takes {q.o}, and lets {q.o} go again.")),
                M_LOVE => d == 1 ? T($"{q.S} falls in love with someone {q.s} is not married to.") : say(T($"{q.S} falls in love."), T($"{q.S} is in love, and everybody can see it.")),
                M_HEART => d == 1 ? T($"{q.S} is left, and does not eat for a week.") : T($"{q.S} breaks off a love affair, and is not proud of how."),
                M_FRIEND => say(T($"{q.S} finds a true friend in {town}."), T($"In {town} {q.s} makes the friend of {q.p} life.")),
                M_ENEMY => say(T($"{q.S} makes an enemy in {town}."), T($"A quarrel in {town} never quite heals.")),
                M_RISE => (d >> 4) <= SERF ? T($"{q.S} is unfree no longer.") : (d & 15) >= GENTRY ? T($"{q.S} is raised to the {CLASS[d & 15].ToLowerInvariant()}.") : T($"{q.S} comes up in the world, and is counted among the {Many(d & 15)}."),
                M_FALL => (d & 15) <= SERF ? T($"Ruined, {q.s} gives up {q.p} freedom for bread.") : T($"{q.S} comes down in the world, to the {Many(d & 15)}."),
                M_BATTLE => say(T($"{q.S} fights for {RealmOr(d)}, and comes home."), T($"{q.S} stands in the line for {RealmOr(d)}, and lives.")),
                M_SACK => T($"Soldiers sack {town}. {q.S} hides until they have gone."),
                M_HUNGER => say(T("There is no bread this year."), T($"{q.S} goes hungry, with everyone around {q.o}.")),
                M_TITLE => d == 3 ? T($"{q.S} is crowned.") : d == 2 ? T($"{q.S} becomes the holder of a county.") : T($"{q.S} is given a village to hold."),
                M_HURT => (d & MAIMED) != 0 ? T($"{q.S} is maimed for life.") : (d & BLIND) != 0 ? T($"{q.S} loses {q.p} sight.") : (d & LAME) != 0 ? T($"{Cap(q.p)} leg is broken and heals badly. {q.S} limps from now on.") : (d & MAD) != 0 ? T($"Something in {q.p} mind gives way.") : (d & LEPER) != 0 ? T($"White patches appear on {q.p} skin.") : T($"{q.S} begins to cough blood."),
                M_READ => say(T($"{q.S} learns to read."), T($"Letters begin to make words. {q.S} reads everything there is.")),
                M_BEAST => d == 5 ? T($"{q.S} puts an end to a band of robbers.") : d == 4 ? T($"{q.S} kills the wolves that nobody else would go near.") : T($"{q.S} kills a {BEAST[d].Replace("pack of ", "")}{(d == 3 ? " pack" : "")}, and there are witnesses."),
                M_KILL => d == 1 ? T($"{q.S} kills a rival in a duel.") : T($"{q.S} kills someone, and it does not come out."),
                M_COURT => d == 1 ? T($"{q.S} is caught stealing, and loses a hand for it.") : T($"{q.S} is caught stealing, and is flogged."),
                M_FAITH => T($"{q.S} turns to {FAITH[d][0]}."),
                M_STILL => say(T("A child is born dead."), T($"{q.S} loses a child before it is born.")),
                M_THEFT => T($"{q.S} is robbed of {Coin(d * 10)}."),
                _ => "",
            };
            if (text != "") add(month, text);
        }
        if (!p.Has(ALIVE)) l.Add((p.death, 999, T($"{name} {DiedOf(p.cause)}, {(AgeOf(p) < 1 ? T("before a first birthday") : T($"at {AgeOf(p)}"))}.")));
        return l.OrderBy(t => t.Month).ThenBy(t => t.Order).Select(t => new Moment(t.Month, t.Text)).ToList();
    }
    static string ParentDies(bool hers, bool mother, int cause) { using var _ = new Speech.Speaking(mother); return $"{(hers ? "Jej" : "Jego")} {(mother ? "matka" : "ojciec")} {T(DiedOf(cause))}."; }
    /// <summary>The same as DiedOf in the present: "dies of plague", "falls in battle".</summary>
    static string Dies(int cause) { var t = DiedOf(cause); if (Polish) return t; int k = t.IndexOf(' '); var w = k < 0 ? t : t[..k]; return w switch { "died" => "dies", "fell" => "falls", "was" => "is", "drowned" => "drowns", _ => w } + (k < 0 ? "" : t[k..]); }
    /// <summary>What a long talk brings out: one of the small true things about a person, or something they have lived through.</summary>
    static string Learned(int i)
    {
        if (BodyAge(P(i)) < 5) return "";
        var past = StoryOf(i).Skip(1).ToList();
        if (past.Count > 0 && Chance(0.35)) { var m = PickOf(past); return T($" {NameOf(i)} speaks of {DateOf(m.Month)}. {m.Text}"); }
        var t = Pick(Pick("table", "keepsake", "belief", "fear", "hope", "habit"), Self(P(i)), Marks(i), i);
        return t == "" ? "" : T($" You learn something new. {t}");
    }
    /// <summary>The news in an answer to a letter, if there has been any lately.</summary>
    static string Answered(int i)
    {
        var now = StoryOf(i).Where(m => Month() - m.Month < 36 && m.Month > P(i).birth).ToList();
        return now.Count == 0 ? T(" The answer is short, and says that all is as it was.") : T($" The answer has news from {DateOf(now[^1].Month)}. {now[^1].Text}");
    }
    static uint Memory(int i, int k) => Sim.people[i].mem[k];
    static string AtAge(int age) => age < 1 ? T(" in the cradle") : T($" of {age}");
    static string Many(int cls) => cls switch { THRALL => "thralls", SERF => "serfs", FREE => T("free farmers"), TOWN => "townsfolk", PATRICIAN => T("great families of the town"), CLERGY => "clergy", _ => CLASS[cls].ToLowerInvariant() };
    static string RealmOr(int r) => r < Sim.realms.Count ? T($"the {RealmName(r)}") : T("a realm long gone");
}
