namespace Lives.Ui;

using Godot;
using Lives.Play;
using static Lives.Play.Game;
using L = Lives.Ui.Look;

// Hair, beard, clothes and headwear: for a person of the player's own making, and before the mirror at any time of life.
public partial class Main
{
    static readonly string[] WOMENSHAIR = ["Loose and long", "Two braids", "One long braid", "A crown of braids", "High bun", "Low knot", "Short bob", "Curls", "Long waves", "Coils over the ears"];
    static readonly string[] MENSHAIR = ["Short crop", "Bowl cut", "Long and loose", "Swept back", "Curls", "Shaved head", "Topknot", "Monk’s crown", "Side parting", "Shaved sides"];
    static readonly string[] BEARDS = ["Clean-shaven", "Stubble", "Moustache", "Long moustache", "Goatee", "Short beard", "Full beard", "Long beard", "Forked beard", "Braided beard", "Side whiskers"];
    static readonly string[] CLOTHES = ["Plain smock", "Laced jerkin", "Embroidered tunic", "Cloak with a hood", "Mail shirt", "Fur collar", "Robe and stole", "Buttoned doublet", "Gown and gold chain", "Motley"];
    static readonly string[] HATS = ["Bare head", "Straw hat", "Hood", "Cap", "Headscarf", "Fur hat", "Feathered hat", "Wreath of flowers", "Circlet", "Helmet", "Pilgrim’s hat"];
    static readonly string[] DYES = ["Red", "Rust", "Mustard", "Green", "Teal", "Blue", "Purple", "Wine", "Black", "White"];

    /// <summary>The choices, each drawn on the person themselves. `set` gets the whole of the new style.</summary>
    void Wardrobe(Portrait.Sitter b, Action<int> set, Adder add)
    {
        int put(int k, int v) => b.Style & ~(15 << k * 4) | v << k * 4; int now(int k) => b.Style >> k * 4 & 15; const int BARE = 1 << 12;
        void part(int k, string name, string[] l, string auto)
        {
            var g = L.Grid(L.Phone ? 3 : 5);
            for (int v = 0; v <= l.Length; v++)
            {
                int to = put(k, v); var face = Portrait.Of(b with { Style = k < 2 ? to & ~(15 << 12) | BARE : to }, 76); face.SizeFlagsHorizontal = SizeFlags.ShrinkCenter;
                var t = L.Text(T(v == 0 ? auto : l[v - 1]), null, 14); t.HorizontalAlignment = HorizontalAlignment.Center; var c = new Card(L.Column(2, face, t), () => set(to)); if (now(k) == v) L.Mark(c, true).AddThemeStyleboxOverride("panel", Chosen()); g.AddChild(c);
            }
            add(L.Section(name), g);
        }
        part(0, T("Hairstyle"), b.Female ? WOMENSHAIR : MENSHAIR, "As it grows"); if (!b.Female && b.Body >= 16) part(1, T("Beard"), BEARDS, "As it grows"); part(2, T("Clothes"), CLOTHES, "What people of your rank wear");
        var f = L.Flow(); f.AddThemeConstantOverride("h_separation", 5);
        for (int v = 0; v <= DYES.Length; v++)
        {
            int to = put(4, v); var dot = new Button { CustomMinimumSize = new Vector2(34, 34), TooltipText = T(v == 0 ? "Undyed, or as it comes" : DYES[v - 1]) };
            foreach (var s in new[] { "normal", "hover", "pressed" }) { var box = L.Box(new Color(v == 0 ? "c8bfa8" : Portrait.DYE[v - 1]), 17, 0, 0, now(4) == v ? L.Gold : s == "hover" ? L.Mute : L.LineC); box.SetBorderWidthAll(now(4) == v ? 4 : 1); dot.AddThemeStyleboxOverride(s, box); }
            dot.Pressed += () => set(to); f.AddChild(L.Mark(dot, now(4) == v));
        }
        add(L.Gap(4), L.Labelled(T("Colour of the clothes"), f)); part(3, T("On your head"), HATS, "What people of your rank wear");
    }
    static StyleBoxFlat Chosen() { var s = L.Box(L.Paper, 8, 0, 0, L.Gold); s.SetBorderWidthAll(4); s.SetExpandMarginAll(3); return s; }
    /// <summary>The player before a mirror. Everything here may be changed at any time, and costs nothing.</summary>
    void MirrorPage(Adder add)
    {
        if (!Living) return; void wear(int style) { Dress(style); Paint(true); }
        add(L.Title(T("In front of the mirror")), L.Row(18, Portrait.Of(G!.id, L.Phone ? 116 : 150), L.Column(8, L.Text(T("Change what you like, whenever you like. It takes no time and costs nothing."), null, 18), L.Flow(L.Button(T("Everything as it was"), () => wear(0))))));
        Wardrobe(Portrait.Sitter.Of(G.id), wear, add);
    }
}
