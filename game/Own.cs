namespace Lives.Play;

using static Lives.Engine.Defs;
using Lives.Engine;

// Happenings that belong to one person, growing out of a fear, a hope or a keepsake of theirs, and general ones that can come to anyone they fit; data/scenes.txt holds them and explains its own form.
public static partial class Game
{
    sealed record OwnAnswer(string Text, int Ability, double Difficulty, string[] Good, string GoodEnd, string[] Bad, string BadEnd);
    sealed record OwnScene(string[] Fits, string Key, string Title, string Text, List<OwnAnswer> Answers) { public bool NeedsFriend; }
    static readonly List<OwnScene> ownScenes = new();
    static readonly string[] AbilityWord = ["strong", "tough", "quick", "clever", "charm", "brave", "pious", "", "honest", "kind", "temper", "hard"];
    static readonly string[] AbilityName = ["Strength", "Hardiness", "Agility", "Wits", "Charm", "Courage", "Piety", "", "Honesty", "Kindness", "Temper", "Diligence"];

    public static void ReadScenes(string file)
    {
        ownScenes.Clear(); string[] fits = []; string key = "";
        foreach (var line in file.Split('\n').Select(l => l.Trim()))
        {
            if (line == "" || line[0] == '#') continue;
            if (line[0] == '@') { int bar = line.IndexOf('|'); fits = bar < 0 ? [] : WordsOf(line[1..bar].Trim()); key = line[(Math.Max(bar, 0) + 1)..].Trim(); continue; }
            var f = line.Split('|').Select(x => x.Trim()).ToArray();
            if (line[0] != '-') { ownScenes.Add(new(fits, key, f[0], f[1], []) { NeedsFriend = line.Contains("{F}") }); continue; }
            var scene = ownScenes[^1]; if (line.Contains("{F}") || line.Contains("friend ")) scene.NeedsFriend = true;
            string say = f[0][1..].Trim(); int test = -1; double hard = 0;
            if (f.Length > 3) { int q = say.LastIndexOf('?'); var w = say[(q + 1)..].Trim().Split(' '); test = Array.IndexOf(AbilityWord, w[0]); hard = double.Parse(w[1], System.Globalization.CultureInfo.InvariantCulture); say = say[..q].Trim(); }
            scene.Answers.Add(new(say, test, hard, Effects(f[1]), f[2], f.Length > 3 ? Effects(f[3]) : [], f.Length > 3 ? f[4] : ""));
        }
    }

    /// <summary>"mood 5, deed did this, and that" is two effects: a deed comes last and may have commas in it.</summary>
    static string[] Effects(string t)
    {
        int k = t.IndexOf("deed "); var plain = (k < 0 ? t : t[..k]).Split(',', StringSplitOptions.TrimEntries | StringSplitOptions.RemoveEmptyEntries);
        return k < 0 ? plain : [.. plain, t[k..]];
    }

    static void OwnHappening() => Happening("own", () => MyAge() < 5 ? 0 : 2.4, () =>
    {
        var marks = Marks(G.id); uint who = Self(Me());
        var lines = new[] { "fear", "hope", "keepsake" }.Select(l => Pick(l, who, marks, G.id, true)).Where(t => t != "").ToList();
        return PlayScene(ownScenes.Where(s => lines.Any(l => l.Contains(s.Key)) && FitsScene(s, marks)).ToList());
    }, 20);

    static readonly string[] SeasonWord = ["winter", "winter", "spring", "spring", "spring", "summer", "summer", "summer", "autumn", "autumn", "autumn", "winter"];
    /// <summary>General happenings are the scenes whose key begins with a star. What the season, the realm and one's place add to the marks of a person is only of use here.</summary>
    static void GeneralHappening() => Happening("any", () => MyAge() < 5 ? 0 : 5, () =>
    {
        var marks = Marks(G.id); void add(string w, bool on) { if (on) marks.Add(w); }
        bool army = Me().army != 0; double age = MyAge(); marks.Add(SeasonWord[Month() % 12]);
        add("war", AtWar()); add("army", army); add("lord", Me().title is > 0 and < 3); add("crown", Me().title == 3);
        return PlayScene(ownScenes.Where(s => s.Key[0] == '*' && FitsScene(s, marks) && (!army || s.Fits.Contains("army"))
            && (age >= 14 || s.Fits.Contains("child") || age >= 12 && s.Fits.Contains("youth"))).ToList());
    }, 4);

    static bool FitsScene(OwnScene s, HashSet<string> marks) => s.Fits.All(w => w[0] == '-' ? !marks.Contains(w[1..]) : marks.Contains(w))
        && !(G.seen.TryGetValue("own " + s.Key, out double last) && Month() - last < 240);
    static SceneData? PlayScene(List<OwnScene> fit)
    {
        if (fit.Count == 0) return null;
        var scene = fit[(int)(Rnd() * fit.Count)]; int friend = NONE; bool young = MyAge() < 14;
        if (scene.NeedsFriend && (friend = SomeoneHere(q => q.i != Me().spouse && !Sim.Kin(q.i, G.id) && (young ? BodyAge(q) is > 5 and < 15 : Grown(q)))) == NONE) return null;
        string fill(string t) => T(t).Replace("{F}", friend == NONE ? "" : FullName(friend)).Replace("{T}", SNAME[Me().sett]);
        string end(string[] effects, string text) { foreach (var e in effects) Affect(e, friend); return fill(text); }
        G.seen["own " + scene.Key] = Month();
        return Scene(fill(scene.Title), fill(scene.Text), scene.Answers.Select(a =>
        {
            double cost = a.Good.Where(e => e.StartsWith("coin -")).Sum(e => Amount(e)) * -Scale(); if (cost > Money()) return null;
            string words = fill(a.Text) + (cost > 0 ? $" ({Coin(cost)})" : "");
            return a.Ability < 0 ? Option(words, () => end(a.Good, a.GoodEnd))
                : Test(words, AbilityName[a.Ability], Ability(a.Ability), a.Difficulty, () => end(a.Good, a.GoodEnd), () => { end(a.Bad, ""); return G.dead != null ? "" : fill(a.BadEnd); });
        }).ToArray());
    }

    static double Amount(string effect) => double.Parse(effect[(effect.IndexOf(' ') + 1)..], System.Globalization.CultureInfo.InvariantCulture);
    /// <summary>One effect of an answer, such as "mood 5".</summary>
    static void Affect(string effect, int friend)
    {
        string what = effect[..effect.IndexOf(' ')]; if (what == "deed") { Deed(T(effect[5..]).Replace("{T}", SNAME[Me().sett])); return; }
        double v = Amount(effect); int k = Array.IndexOf(AbilityWord, what);
        if (k >= 0) Ability(k, v);
        else if (what == "mood") Mood(v); else if (what == "health") Heal(v); else if (what == "strain") Strain(v); else if (what == "fame") Fame(v);
        else if (what == "coin") Gain(v * Scale()); else if (what == "friend") Bond(friend, v); else if (what is "learn" or "arms" or "skill") Learn(what, v);
        else throw new FormatException("Unknown effect in scenes.txt: " + effect);
    }
    /// <summary>What is wrong with data/scenes.txt, for the tests: every key must name one line, and every scene must be complete.</summary>
    public static IEnumerable<string> SceneFaults()
    {
        var all = new[] { "fear", "hope", "keepsake" }.SelectMany(l => details[l]).ToList();
        foreach (var s in ownScenes)
        {
            int n = all.Count(d => d.Text.Contains(s.Key)); if (s.Key[0] != '*' && n != 1) yield return $"'{s.Key}' names {n} lines";
            if (s.Answers.Count < 2) yield return $"'{s.Key}' has {s.Answers.Count} answers";
            if (s.Answers.All(a => a.Good.Any(e => e.StartsWith("coin -")))) yield return $"'{s.Key}' has no answer for the poor";
            foreach (var e in s.Answers.SelectMany(a => a.Good.Concat(a.Bad))) if (!e.StartsWith("deed ") && !new[] { "mood", "health", "strain", "fame", "coin", "friend", "learn", "arms", "skill" }.Concat(AbilityWord).Contains(e.Split(' ')[0])) yield return $"'{s.Key}': {e}";
        }
        if (ownScenes.GroupBy(s => s.Key).FirstOrDefault(g => g.Count() > 1) is { } twice) yield return $"'{twice.Key}' stands twice";
    }
    public static int SceneCount => ownScenes.Count;
    public static IEnumerable<string> SceneTitles => ownScenes.Select(s => s.Title);
}
