namespace Lives.Ui;

using System.Globalization;
using System.Text;
using Godot;
using Lives.Play;
using static Lives.Engine.Defs;

/// <summary>Portraits are drawn from the same numbers that describe a person: hair, eyes, build, age, folk, rank and trade.</summary>
public static class Portrait
{
    public static readonly string[] HAIR = ["#1d1a22", "#3a2720", "#5b3a26", "#7a4526", "#8f3f1f", "#c2501f", "#d9ae5c", "#eadfbe"], EYES = ["#5a3a22", "#2c2220", "#7d6a35", "#4c8a4a", "#77828c", "#3d78b8", "#9fc3dd", "#c98a2a"];
    public static readonly string[] SKIN = ["#f6dcc9", "#f0cdb2", "#e6b892", "#d39c70", "#b87a4e", "#93582f", "#6f3f22", "#4f2c19"], ORCSKIN = ["#7f9a5b", "#6d8a52", "#8d9a66", "#5f7a4c"];
    public static readonly string[] PEOPLES = ["#4a7fb0", "#7a4c9a", "#c2473a", "#3f8f5c", "#2f55b8", "#d07a35", "#8a2f55", "#b8892e", "#1f9a96", "#5a87c9", "#d1532c", "#6b6f7c", "#8a6a4a", "#5fa35a", "#7a3030", "#9aa83a"];
    static readonly string[] CLOTH = ["#8b7b66", "#7f7458", "#6f7f52", "#5c6f9c", "#7a2f4c", "#e9e6df", "#8c2f2a", "#5b2a7c"];

    /// <summary>What a portrait needs to know, so that people who never lived can be drawn as well.</summary>
    public record struct Sitter(int Id, int Looks, double Body, bool Female, bool Alive, int Folk, int Culture, int Class, int Occ, int Title, int Cond, bool Ill, int Style = 0)
    {
        public static Sitter Of(int i) { var p = Game.P(i); return new(p.looks * 31 + (p.birth + 30000) * 977 + p.name * 7, p.looks, Math.Floor(Game.BodyAge(p)), p.Has(FEMALE), p.Has(ALIVE), p.folk, p.culture, p.cls, p.occ, p.title, p.cond, p.ill != 0, Game.styles.GetValueOrDefault(i)); }
    }

    // ---- hair, beards, clothes and headwear
    /// <summary>Drawings from data/styles.txt: what goes behind the head, and what goes before it.</summary>
    static readonly Dictionary<string, (string Back, string Front)> WEAR = ReadWear();
    static Dictionary<string, (string, string)> ReadWear() => FileAccess.GetFileAsString("res://data/styles.txt").TrimStart('@').Split("\n@").Select(t => t.Split('\n')).ToDictionary(l => l[0], l => (l[1], l[2]));
    public static readonly string[] DYE = ["#8c2f2a", "#b8622a", "#c79a2e", "#4f7a3a", "#2f7a74", "#2f55a0", "#5b2a7c", "#8a2f55", "#2b2933", "#e9e6df"];
    record struct Worn(string Hair, int Beard, int Cloth, int Hat, string Dye);
    /// <summary>What somebody wears and how they wear their hair. A choice is packed in Style, four bits each: hair, beard, clothes, headwear, dye. Where it is 0, it follows from who they are. Beard 1 and headwear 1 mean none.</summary>
    static Worn Wears(Sitter b, Func<int, double> R)
    {
        int v(int k) => b.Style >> k * 4 & 15; int any(int n, params int[] l) => l[(int)Math.Floor(R(n) * l.Length)];
        bool child = b.Body < 14, high = b.Class >= GENTRY, fighter = b.Occ is SOLDIER or KNIGHT or GUARD, cleric = b.Occ is PRIEST or MONK; int hair = v(0), beard = v(1), cloth = v(2), hat = v(3), dye = v(4);
        if (hair == 0) hair = b.Female ? child ? any(10, 1, 2, 7, 9, 3) : high ? any(10, 4, 5, 9, 10, 1, 3) : any(10, 1, 2, 3, 6, 7, 9, 8, 5) : cleric ? 8 : b.Body > 45 && R(7) > 0.6 ? 6 : b.Folk == 2 ? 3 : child ? any(10, 1, 2, 5, 9) : high ? any(10, 3, 4, 1, 9, 2, 5) : any(10, 1, 2, 1, 4, 5, 9, 1, 3, 7, 10, 2);
        if (b.Female || b.Body < 16) beard = 1; else if (beard == 0) beard = b.Folk == 1 ? any(6, 8, 9, 10, 8, 7) : b.Folk == 2 || b.Body <= 19 || R(5) <= 0.42 ? 1 : 1 + (b.Body < 26 ? any(6, 1, 2, 4, 5) : any(6, 1, 2, 3, 4, 5, 6, 7, 5, 6, 10, 8));
        if (cloth == 0) cloth = b.Title == 3 ? 6 : fighter ? 5 : b.Class == CLERGY ? 7 : b.Occ == MINSTREL ? 10 : child ? high ? 3 : 1 : b.Class switch { < TOWN => any(12, 1, 2, 1, 4, 1), TOWN => any(12, 2, 3, 8, 1, 4), PATRICIAN => any(12, 9, 9, 6), GENTRY => any(12, 8, 6, 3), _ => any(12, 6, 9, 8) };
        if (hat == 0 && !child) hat = b.Title == 3 ? 12 : b.Title > 0 ? 13 : fighter ? 10 : b.Occ == BISHOP ? 14 : cleric ? b.Female ? 15 : 1 : b.Occ is MAGE or HEDGE ? 16 : b.Class <= FREE && b.Occ is FARMER or HERDER or WOODCUTTER or LABOURER && R(9) > 0.45 ? 2 : b.Female && !high && b.Body > 24 && R(9) > 0.5 ? 5 : b.Class == PATRICIAN || b.Occ is SCHOLAR or MERCHANT ? 4 : high && !b.Female && R(9) > 0.6 ? 7 : 1;
        if (hat > 1 && hat is not (8 or 9 or 12 or 13)) hair = b.Female ? hair is 5 or 10 ? 6 : hair : hair == 7 ? 4 : hair == 10 ? 1 : hair;
        return new((b.Female ? "hairf" : "hairm") + hair, beard - 1, cloth, hat - 1, dye > 0 ? DYE[dye - 1] : b.Class == TOWN || high && b.Title == 0 ? DYE[(int)Math.Floor(R(11) * 9)] : CLOTH[b.Class]);
    }

    static readonly Dictionary<(Sitter, int), ImageTexture> made = new();
    /// <summary>Drawn finer than shown, for screens with small dots.</summary>
    public static float Detail = 2;
    /// <summary>Set while a page is made for somebody who only reads.</summary>
    public static bool Plain;
    public static TextureRect Of(int i, int size) => Of(Sitter.Of(i), size);
    public static TextureRect Of(Sitter s, int size, bool round = true)
    {
        if (Plain) return new TextureRect(); if (made.Count > 1500) made.Clear();
        if (!made.TryGetValue((s, size), out var t))
        {
            var im = new Image(); im.LoadSvgFromString(Svg(s), size * Detail / 80f);
            if (round) Round(im, 0.12f); if (!s.Alive) Fade(im);
            made[(s, size)] = t = ImageTexture.CreateFromImage(im);
        }
        return new TextureRect { Texture = t, CustomMinimumSize = new Vector2(size, size), ExpandMode = TextureRect.ExpandModeEnum.IgnoreSize, StretchMode = TextureRect.StretchModeEnum.Scale, SizeFlagsVertical = Control.SizeFlags.ShrinkCenter, SizeFlagsHorizontal = Control.SizeFlags.ShrinkBegin, MouseFilter = Control.MouseFilterEnum.Ignore };
    }
    static void Round(Image im, float share)
    {
        int n = im.GetWidth(); float r = n * share;
        for (int y = 0; y < r; y++) for (int x = 0; x < r; x++)
        {
            float d = MathF.Sqrt((r - x - 0.5f) * (r - x - 0.5f) + (r - y - 0.5f) * (r - y - 0.5f)) - r + 0.5f; if (d <= 0) continue;
            foreach (var (a, b) in new[] { (x, y), (n - 1 - x, y), (x, n - 1 - y), (n - 1 - x, n - 1 - y) }) { var c = im.GetPixel(a, b); c.A *= 1 - Math.Min(1, d); im.SetPixel(a, b, c); }
        }
    }
    static void Fade(Image im)
    {
        for (int y = 0; y < im.GetHeight(); y++) for (int x = 0; x < im.GetWidth(); x++) { var c = im.GetPixel(x, y); float v = c.Luminance; im.SetPixel(x, y, new Color(v, v, v, c.A * 0.65f)); }
    }

    static string Shade(string hex, double k) => "#" + string.Concat(new[] { 1, 3, 5 }.Select(i => ((int)Math.Clamp(Math.Round(Convert.ToInt32(hex.Substring(i, 2), 16) * k), 0, 255)).ToString("x2")));

    public static string Svg(Sitter b)
    {
        int G(int k) => b.Looks >> k * 3 & 7;
        double R(int n) => (unchecked((uint)(b.Id + 7) * (2654435761u + (uint)n * 97)) >> 9) % 1000 / 1000.0;
        bool old = b.Body > 52, child = b.Body < 14, dwarf = b.Folk == 1, elf = b.Folk == 2, orc = b.Folk == 3, half = b.Folk == 4;
        var skin = orc ? ORCSKIN[b.Id & 3] : SKIN[G(2)]; if (b.Ill) skin = Shade(skin, 0.93);
        string dk = Shade(skin, 0.82), hair = old ? (b.Body > 64 ? "#e6e4e0" : "#a9a49d") : HAIR[G(0)], hd = Shade(hair, 0.75);
        double eye = b.Female ? 3.1 : 2.8, w = (child ? 17 : 18) + G(3) * 0.75 + (dwarf || half ? 2 : 0) - (elf ? 2 : 0), h = (child ? 20 : 23) + (elf ? 2 : 0) - (dwarf ? 2 : 0), cy = child ? 44 : 41, L = 40 - w, E = 40 + w;
        var s = new StringBuilder();
        // numbers inside a drawing always use a point, whatever the language of the computer
        void Put(FormattableString t) => s.Append(t.ToString(CultureInfo.InvariantCulture));
        Put($"<rect width='80' height='80' fill='{PEOPLES[b.Culture]}'/><path d='M0 0H80V26Q40 6 0 30Z' fill='#fff' opacity='.13'/>");
        var on = Wears(b, R); var hat = on.Hat is > 0 and < 11 ? WEAR["hat" + on.Hat] : ("", ""); string dark = Shade(on.Dye, 0.72), light = Shade(on.Dye, 1.32);
        string Dress(string t) => t.Replace("{h}", hair).Replace("{d}", hd).Replace("{s}", dk).Replace("{c}", on.Dye).Replace("{e}", dark).Replace("{l}", light);
        void Wear(string t) { if (t == "") return; Put($"<g transform='translate(40 {cy}) scale({w / 20} {h / 23})'>"); s.Append(Dress(t)).Append("</g>"); }
        Wear(WEAR[on.Hair].Back); Wear(hat.Item1);
        if (child) s.Append("<g transform='translate(40 82) scale(.84 .9) translate(-40 -82)'>"); s.Append(Dress(WEAR["cloth" + on.Cloth].Front)); if (child) s.Append("</g>");
        // ears and face
        if (elf) Put($"<path d='M{L + 2} {cy}L{L - 9} {cy - 11}L{L + 3} {cy + 7}Z' fill='{skin}'/><path d='M{E - 2} {cy}L{E + 9} {cy - 11}L{E - 3} {cy + 7}Z' fill='{dk}'/>");
        else Put($"<ellipse cx='{L}' cy='{cy + 1}' rx='3.4' ry='5' fill='{skin}'/><ellipse cx='{E}' cy='{cy + 1}' rx='3.4' ry='5' fill='{dk}'/>");
        Put($"<path d='M{L} {cy - 6}Q{L} {cy - h} 40 {cy - h}Q{E} {cy - h} {E} {cy - 6}Q{E} {cy + h * 0.62} 40 {cy + h * 0.86 + (orc ? 2 : 0)}Q{L} {cy + h * 0.62} {L} {cy - 6}Z' fill='{skin}'/>");
        Put($"<path d='M40 {cy - h}Q{E} {cy - h} {E} {cy - 6}Q{E} {cy + h * 0.62} 40 {cy + h * 0.86}Q{40 + w * 0.7} {cy + 4} {40 + w * 0.5} {cy - h * 0.8}Z' fill='#000' opacity='.07'/>");
        // eyes and brows
        double ex = w * 0.43, ey = cy - 1;
        foreach (int d in new[] { -1, 1 })
        {
            double x = 40 + d * ex;
            Put($"<ellipse cx='{x}' cy='{ey}' rx='{eye + 0.7}' ry='{eye - 0.6}' fill='#fff'/><circle cx='{x + 0.4}' cy='{ey}' r='1.9' fill='{EYES[G(1)]}'/><circle cx='{x + 0.4}' cy='{ey}' r='.9' fill='#120f14'/>");
            Put($"<path d='M{x - 4.4} {ey - 5 + (d < 0 ? R(1) * 2 : 0)}Q{x} {ey - 7.4} {x + 4.4} {ey - 5 + (d > 0 ? R(1) * 2 : 0)}' stroke='{hd}' stroke-width='{(b.Female ? 1.2 : 1.9)}' fill='none'/>");
        }
        if ((b.Cond & BLIND) != 0) Put($"<path d='M{40 - ex - 6} {ey - 3}L{E} {ey - 9}M{40 - ex - 5} {ey}h10' stroke='#26222c' stroke-width='3'/>");
        double nose = 5 + R(2) * 3, my = cy + h * 0.5;
        Put($"<path d='M40 {ey + 1}Q{43 + R(3) * 2} {ey + nose} {40 + R(3)} {ey + nose + 1}' stroke='{dk}' stroke-width='1.8' fill='none' stroke-linecap='round'/>");
        Put($"<path d='M35 {my}Q40 {my + R(4) * 4 - 0.6} 45 {my}' stroke='{(b.Female ? "#a8443f" : Shade(skin, 0.6))}' stroke-width='{(b.Female ? 2 : 1.6)}' fill='none' stroke-linecap='round'/>");
        if (orc) Put($"<path d='M34.6 {my + 1}l1-5 1.7 5ZM45.4 {my + 1}l-1-5-1.7 5Z' fill='#fbf6e6'/>");
        if (old) Put($"<path d='M{40 - ex - 5} {ey + 5}q4 2 7 0M{40 + ex - 2} {ey + 5}q4 2 7 0M33 {cy - h * 0.55}h14' stroke='{dk}' stroke-width='1' fill='none'/>");
        if ((b.Cond & SCARRED) != 0) foreach (var (x, y) in new[] { (-9, 7), (8, 9), (-5, 12), (11, 3), (-12, 2) }) Put($"<circle cx='{40 + x}' cy='{cy + y}' r='1' fill='{dk}'/>");
        // beard and hair, then headwear
        if (on.Beard > 0) Wear(WEAR["beard" + on.Beard].Front); Wear(WEAR[on.Hair].Front); Wear(hat.Item2); double top = cy - h, y0 = top + 3;
        switch (on.Hat) // signs of rank and calling that nobody chooses
        {
            case 11: Put($"<path d='M{L} {y0 + 4}L{L - 2} {y0 - 12}L31 {y0 - 3}L40 {y0 - 14}L49 {y0 - 3}L{E + 2} {y0 - 12}L{E} {y0 + 4}Z' fill='#f0bf3a'/><path d='M{L} {y0}H{E}V{y0 + 4}H{L}Z' fill='#c78a1e'/><circle cx='40' cy='{y0 + 1}' r='2' fill='#d5341f'/>"); break;
            case 12: Put($"<path d='M{L - 1} {y0 + 4}V{y0 - 1}H{E + 1}V{y0 + 4}Z' fill='#f0bf3a'/><circle cx='40' cy='{y0 + 1.5}' r='2' fill='#2347a6'/>"); break;
            case 13: Put($"<path d='M{L + 3} {y0 + 4}Q28 {y0 - 10} 40 {y0 - 20}Q52 {y0 - 10} {E - 3} {y0 + 4}Z' fill='#fff'/><path d='M38.5 {y0 - 16}h3V{y0 + 4}h-3Z' fill='#e8b93c'/>"); break;
            case 14: Put($"<path d='M{L - 5} 72Q{L - 9} {top - 7} 40 {top - 7}Q{E + 9} {top - 7} {E + 5} 72L{E - 1} {cy + 8}Q{E} {top + 6} 40 {top + 5}Q{L} {top + 6} {L + 1} {cy + 8}Z' fill='#2b2933'/>"); break;
            case 15: Put($"<path d='M{L - 9} {y0 + 5}Q40 {y0 - 4} {E + 9} {y0 + 5}Q40 {y0 + 1} {L - 9} {y0 + 5}ZM{L + 1} {y0 + 2}L46 {y0 - 26}L{E - 1} {y0 + 2}Z' fill='#3a2a7a'/>"); break;
            case 9 when b.Occ == KNIGHT: Put($"<path d='M40 {top - 8}Q48 {top - 22} 58 {top - 10}Q48 {top - 12} 42 {top - 6}Z' fill='#d5341f'/>"); break;
        }
        return $"<svg xmlns='http://www.w3.org/2000/svg' viewBox='0 0 80 80' width='80' height='80'>{s}</svg>";
    }
}
