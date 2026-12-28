global using static Lives.Play.Speech;

namespace Lives.Play;

using System.Runtime.CompilerServices;
using System.Text;
using System.Text.RegularExpressions;
using Lives.Engine;

/// <summary>
/// The language of the game. Everything is written in English in the code, inside T(...); data/polish.txt says the same in Polish.
/// An English sentence with gaps, such as $"{who} marries {whom}.", is looked up as "{0} marries {1}.", and the Polish one may ask of a gap:
///   {0}  as it is          {0:g}  another case: g(enitive), a(ccusative), i(nstrumental); C and c for a capital or a small letter; F and M to speak of a woman or a man
///   {0?m|f|n}  by the gender of whoever stands in gap 0      {?m|f}  by the gender of whoever is spoken of, usually the player      {0#1|2|5}  by number
/// A word may carry a hint after a bar, "Large|size", for places where one English word needs two in Polish.
/// </summary>
public static class Speech
{
    public static bool Polish;
    sealed record Noun(string Plain, string Of, string Object, char Gender);
    static readonly Dictionary<string, string> said = new(), low = new();
    static readonly Dictionary<string, Noun> nouns = new();
    static readonly HashSet<string> men = new(), women = new();
    [ThreadStatic] static bool? woman;
    /// <summary>For the tests: when set, every text that had no Polish is put here.</summary>
    public static HashSet<string>? Missed; static readonly HashSet<string> made = new();
    static string Miss(string key, string s) { if (Missed != null) lock (made) if (!made.Contains(s)) Missed.Add(key); return s; }
    static string Made(string s) { if (Missed != null) lock (made) made.Add(s); return s; }

    /// <summary>Read data/polish.txt: "English, tab, Polish", or for nouns "=English, tab, Polish, tab, genitive, tab, accusative, tab, gender".</summary>
    public static void ReadPolish(string file)
    {
        said.Clear(); low.Clear(); nouns.Clear();
        foreach (var line in file.Split('\n'))
        {
            var f = line.TrimEnd('\r').Split('\t'); if (f.Length < 2) continue;
            string key = f[0].Replace("\\n", "\n"), to = f[1].Replace("\\n", "\n");
            if (key[0] == '=') { key = key[1..]; string at(int k) => f.Length > k && f[k] != "" ? f[k] : to; nouns[key.ToLowerInvariant()] = new(to, at(2), at(3), f.Length > 4 && f[4] != "" ? f[4][0] : ' '); said.TryAdd(key, to); }
            else said[key] = to;
            low.TryAdd(key.ToLowerInvariant(), to);
        }
        foreach (var c in Words.CULTURES) { men.UnionWith(c.Men); women.UnionWith(c.Women); }
        foreach (var n in men.Intersect(women).ToList()) (n[^1] == 'a' ? men : women).Remove(n);
    }

    // ---- saying things
    public static string T(string s)
    {
        if (!Polish || s.Length == 0) { int bar = s.IndexOf('|'); return bar < 0 ? s : s[..bar]; }
        return said.TryGetValue(Key(s), out var p) || low.TryGetValue(Key(s).ToLowerInvariant(), out p) && (p = Like(p, s)) != "" ? Made(Fill(p, [])) : Miss(s, s.Split('|')[0]);
    }
    public static string T(Sentence s) => s.Said();
    static string Key(string s) => s.Replace('’', '\'');

    [InterpolatedStringHandler]
    public readonly struct Sentence
    {
        readonly StringBuilder text; readonly List<string>? gaps; readonly StringBuilder? key;
        public Sentence(int length, int count) { text = new(length + count * 10); if (Polish) { gaps = new(count); key = new(length + count * 3); } }
        public void AppendLiteral(string s) { text.Append(s); key?.Append(s); }
        public void AppendFormatted<V>(V v, string? format = null)
        {
            var s = v is IFormattable f ? f.ToString(format, System.Globalization.CultureInfo.InvariantCulture) : v?.ToString() ?? ""; text.Append(s);
            if (gaps != null) { key!.Append('{').Append(gaps.Count).Append('}'); gaps.Add(s); }
        }
        public string Said()
        {
            var plain = text.ToString(); var list = gaps; if (list == null) return plain;
            if (!said.TryGetValue(Key(key!.ToString()), out var p)) p = Miss(key.ToString() + " <" + string.Join("|", list), key.ToString());
            p = Fill(p, list); return Made(plain.Length > 0 && char.IsUpper(plain[0]) ? Words.Cap(p) : p);
        }
    }

    // ---- who is spoken of
    static bool Player => Game.G != null && Game.G.id < Sim.peopleCount && Sim.people[Game.G.id].Female;
    /// <summary>For as long as it is held, "{?m|f}" speaks of this person and not of the player.</summary>
    public static Speaking About(int i) => new(i >= 0 && Sim.people[i].Female);
    public readonly struct Speaking : IDisposable { readonly bool? before; public Speaking(bool f) { before = woman; woman = f; } public void Dispose() => woman = before; }

    static readonly Regex gap = new(@"\{(\d*)(?:([:?#])([^{}]*))?\}", RegexOptions.Compiled);
    static string Fill(string p, List<string> gaps)
    {
        if (!p.Contains('{')) return p;
        return gap.Replace(p, m =>
        {
            string n = m.Groups[1].Value, kind = m.Groups[2].Value, more = m.Groups[3].Value; int k = n == "" ? -1 : int.Parse(n); if (k >= gaps.Count || k < 0 && kind == "") return m.Value;
            if (kind == "?") { var w = more.Split('|'); char g = k < 0 ? (woman ?? Player) ? 'f' : 'm' : Gender(gaps[k]) is var x && x != ' ' ? x : (woman ?? Player) ? 'f' : 'm'; return g == 'n' && w.Length > 2 ? w[2] : g == 'f' && w.Length > 1 ? w[1] : w[0]; }
            if (kind == "#") return Count(gaps[k], more.Split('|'));
            char how = more == "" ? ' ' : more[0]; bool her = woman ?? Player;
            if (how is 'F' or 'M') her = how == 'F'; else for (int j = k - 1; j >= 0; j--) { char g = Gender(gaps[j]); if (g is 'f' or 'm') { her = g == 'f'; break; } }
            var s = Word(gaps[k], how, her); int at = m.Index; return at > 1 && p[at - 1] == ' ' && p[at - 2] is '.' or '!' or '?' && how != 'c' ? Words.Cap(s) : s;
        });
    }
    static string Count(string n, string[] w)
    {
        n = n.Replace("\u00a0", "").Replace(",", ""); if (n == "1") return w[0]; if (n.Contains('.')) return w[1];
        int v = int.TryParse(n, out int x) ? Math.Abs(x) : 0; return v % 10 is > 1 and < 5 && v % 100 is < 12 or > 14 ? w[1] : w[2];
    }

    static readonly Regex number = new(@"^-?\d{1,3}([,\u00a0]\d{3})*(\.\d+)?$|^-?\d+(\.\d+)?$", RegexOptions.Compiled), nth = new(@"^\d+(st|nd|rd|th)$", RegexOptions.Compiled), money = new(@"^(\S+) (korony|pensy)$", RegexOptions.Compiled);
    static string Bare(string s) => s.StartsWith("a ") ? s[2..] : s.StartsWith("an ") ? s[3..] : s.StartsWith("the ") ? s[4..] : s;
    /// <summary>What stood in a gap, in Polish and in the case asked for.</summary>
    static string Word(string s, char how, bool her)
    {
        if (s == "") return s;
        if (number.IsMatch(s)) return s.Replace(",", "\u00a0").Replace('.', ',');
        if (nth.IsMatch(s)) return s[..^2] + ".";
        string key = Key(s), small = key.ToLowerInvariant(), bare = Bare(small); string? p = null; bool found = false;
        if (nouns.TryGetValue(small, out var noun) || nouns.TryGetValue(bare, out noun)) { p = how == 'g' ? noun.Of : how == 'a' ? noun.Object : said.TryGetValue(key, out var exact) ? exact : noun.Plain; found = true; if (char.IsLower(s[0])) p = Small(p); }
        else if (said.TryGetValue(key, out p) || low.TryGetValue(small, out p) || low.TryGetValue(bare, out p)) found = true;
        if (!found) p = how == 'i' && Gender(s) != ' ' ? With(s) : how == 'g' && money.Match(s) is { Success: true } m && !m.Groups[1].Value.Contains(',') ? m.Groups[1].Value + (m.Groups[2].Value == "korony" ? " koron" : " pensów") : s.StartsWith("the ") ? s[4..] : s.StartsWith("The ") ? s[4..] : char.IsLower(s[0]) ? Miss("gap: " + s, s) : s;
        else { p = Like(p!, s); if (p.Contains('{')) p = Fill(p.Replace("{?", her ? "{0?" : "{1?"), ["she", "he"]); }
        return how == 'C' ? Words.Cap(p!) : how == 'c' ? Small(p!) : p!;
    }
    static string Small(string s) => s == "" ? s : char.ToLower(s[0]) + s[1..];
    static string Like(string p, string s) => char.IsUpper(s[0]) ? p.StartsWith("{?") ? Regex.Replace(p, @"^\{\?([^|}]*)\|([^}]*)\}", m => $"{{?{Words.Cap(m.Groups[1].Value)}|{Words.Cap(m.Groups[2].Value)}}}") : Words.Cap(p) : p;

    static readonly string[] titles = ["Król", "Królowa", "Doża", "Dożyna", "Arcypatriarcha", "Arcymatriarchini", "Wielki", "Wielka", "Cesarz", "Cesarzowa", "Hrabia", "Hrabina", "Pan", "Pani", "Rycerz"];
    /// <summary>m, f or n for a name, a pronoun or a word such as "daughter"; a blank for anything else.</summary>
    static char Gender(string s)
    {
        if (s == "") return ' '; var small = s.ToLowerInvariant();
        if (small is "she" or "her" or "herself" or "woman") return 'f'; if (small is "he" or "him" or "his" or "himself" or "man") return 'm';
        if (nouns.TryGetValue(Bare(small), out var n)) return n.Gender;
        var w = s.Split(' '); int k = Array.IndexOf(titles, w[0]); if (k >= 0) return w[0][^1] == 'a' && w[0] is not ("Doża" or "Arcypatriarcha" or "Hrabia") || w[0] is "Pani" or "Arcymatriarchini" ? 'f' : 'm';
        if (women.Contains(w[0])) return 'f'; if (men.Contains(w[0])) return 'm';
        foreach (var h in Lives.Engine.Sim.hands) if (h.seat is Seat { life: { } g }) foreach (var (i, name) in g.names) if (s.StartsWith(name)) return Sim.people[i].Female ? 'f' : 'm';
        return ' ';
    }
    /// <summary>"with Brokk Alefoot": z Brokkiem Alefootem.</summary>
    static string With(string s)
    {
        bool her = Gender(s) == 'f'; var w = s.Split(' '); for (int k = 0; k < w.Length && w[k] is not ("z" or "von" or "de" or "di"); k++) w[k] = one(w[k]); return string.Join(' ', w);
        string one(string n) => n.Length < 2 ? n : n[^1] == 'a' ? n[..^1] + "ą" : her ? n : n[^1] == 'o' ? n[..^1] + (n[^2] is 'k' or 'g' ? "iem" : "em") : n[^1] is 'k' or 'g' ? n + "iem" : "eiouyéëß".Contains(n[^1]) ? n : n + "em";
    }
}
