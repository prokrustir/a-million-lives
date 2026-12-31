namespace Lives.Ui;

using Godot;
using Lives.Play;

/// <summary>Colours, type and the small pieces every page is made of.</summary>
public static class Look
{
    /// <summary>Is this a phone or a tablet? LIVES_PHONE=2 on a computer shows the game as a phone would, at that scale, to try it out.</summary>
    public static readonly bool Phone = OS.HasFeature("mobile") || OS.GetEnvironment("LIVES_PHONE") != "";
    /// <summary>What stands in pairs beside each other on a computer stands one below the other on a phone.</summary>
    public static readonly int Two = Phone ? 1 : 2;
    /// <summary>On a phone a choice opens a list over the whole screen instead of a small menu.</summary>
    public static System.Action<OptionButton>? Pick;

    public static readonly Color Paper = new("ffffff"), Soft = new("e9eef9"), SoftHover = new("d8e2f7"), Ink = new("17142b"), Mute = new("575370"), LineC = new("cbd3e8");
    public static readonly Color Lapis = new("2347a6"), Deep = new("1c3a8c"), DeepHover = new("2c50b0"), Red = new("c22d19"), RedHover = new("a32412"), Good = new("1f7a4a"), Gold = new("f0bf3a");
    public static readonly Font Body = Load("AlegreyaSans-Regular"), Medium = Load("AlegreyaSans-Medium"), Bold = Load("AlegreyaSans-Bold"), Heavy = Load("AlegreyaSans-ExtraBold");
    public static readonly Font Gothic = new FontVariation { BaseFont = Load("GrenzeGotisch"), VariationOpentype = new Godot.Collections.Dictionary { ["wght"] = 700 } };
    static FontFile Load(string name) => GD.Load<FontFile>($"res://fonts/{name}.ttf");

    public static StyleBoxFlat Box(Color fill, int radius = 8, int x = 14, int y = 8, Color? line = null)
    {
        var s = new StyleBoxFlat { BgColor = fill, ContentMarginLeft = x, ContentMarginRight = x, ContentMarginTop = y, ContentMarginBottom = y };
        s.SetCornerRadiusAll(radius);
        if (line != null) { s.SetBorderWidthAll(2); s.BorderColor = line.Value; }
        return s;
    }

    public static Theme MakeTheme()
    {
        var t = new Theme { DefaultFont = Body, DefaultFontSize = 17 };
        // an empty box with a clear edge; Godot's own looks switched off
        var box = Image.CreateEmpty(18, 18, false, Image.Format.Rgba8); box.Fill(Mute); box.FillRect(new Rect2I(2, 2, 14, 14), Paper); t.SetIcon("unchecked", "CheckBox", ImageTexture.CreateFromImage(box));
        t.SetColor("font_color", "Label", Ink);
        foreach (var kind in new[] { "Button", "OptionButton" })
        {
            t.SetStylebox("normal", kind, Box(Soft)); t.SetStylebox("hover", kind, Box(SoftHover)); t.SetStylebox("pressed", kind, Box(LineC)); t.SetStylebox("disabled", kind, Box(new Color(Soft, 0.5f)));
            t.SetStylebox("focus", kind, new StyleBoxFlat { DrawCenter = false, BorderColor = Gold, BorderWidthLeft = 3, BorderWidthRight = 3, BorderWidthTop = 3, BorderWidthBottom = 3, CornerRadiusBottomLeft = 9, CornerRadiusBottomRight = 9, CornerRadiusTopLeft = 9, CornerRadiusTopRight = 9 });
            foreach (var c in new[] { "font_color", "font_hover_color", "font_pressed_color", "font_focus_color", "font_hover_pressed_color" }) t.SetColor(c, kind, Ink);
            t.SetColor("font_disabled_color", kind, new Color(Ink, 0.45f)); t.SetFont("font", kind, Bold);
        }
        t.SetFont("font", "OptionButton", Medium);
        t.SetStylebox("normal", "LineEdit", Box(Paper, 8, 10, 7, LineC)); t.SetStylebox("focus", "LineEdit", Box(Paper, 8, 10, 7, Gold));
        t.SetColor("font_color", "LineEdit", Ink); t.SetColor("caret_color", "LineEdit", Ink); t.SetColor("font_placeholder_color", "LineEdit", new Color(Mute, 0.7f)); t.SetColor("selection_color", "LineEdit", new Color(Lapis, 0.3f));
        t.SetColor("default_color", "RichTextLabel", Ink); t.SetFont("normal_font", "RichTextLabel", Body); t.SetFont("bold_font", "RichTextLabel", Bold); t.SetFontSize("normal_font_size", "RichTextLabel", 17); t.SetFontSize("bold_font_size", "RichTextLabel", 17);
        t.SetColor("selection_color", "RichTextLabel", new Color(Lapis, 0.25f)); t.SetConstant("line_separation", "RichTextLabel", 2);
        t.SetStylebox("panel", "PopupMenu", Box(Paper, 6, 6, 6, LineC)); t.SetColor("font_color", "PopupMenu", Ink); t.SetColor("font_hover_color", "PopupMenu", Ink); t.SetStylebox("hover", "PopupMenu", Box(SoftHover, 4, 4, 2)); t.SetConstant("v_separation", "PopupMenu", 8);
        t.SetColor("font_color", "CheckBox", Ink); t.SetColor("font_hover_color", "CheckBox", Ink); t.SetColor("font_pressed_color", "CheckBox", Ink); t.SetColor("font_hover_pressed_color", "CheckBox", Ink); t.SetColor("font_focus_color", "CheckBox", Ink);
        foreach (var state in new[] { "normal", "hover", "pressed", "hover_pressed", "disabled", "focus" }) t.SetStylebox(state, "CheckBox", new StyleBoxEmpty());
        t.SetStylebox("panel", "TooltipPanel", Box(Ink, 6, 10, 6)); t.SetColor("font_color", "TooltipLabel", Paper);
        var grab = Box(LineC, 5, 0, 0); var grabHot = Box(Mute, 5, 0, 0); var rail = Box(new Color(Soft, 0.6f), 5, 5, 5);
        foreach (var bar in new[] { "VScrollBar", "HScrollBar" }) { t.SetStylebox("grabber", bar, grab); t.SetStylebox("grabber_highlight", bar, grabHot); t.SetStylebox("grabber_pressed", bar, grabHot); t.SetStylebox("scroll", bar, rail); }
        // a slider: a thin rail, blue as far as it is set, and a round knob
        t.SetStylebox("slider", "HSlider", Box(LineC, 3, 3, 3)); foreach (var part in new[] { "grabber_area", "grabber_area_highlight" }) t.SetStylebox(part, "HSlider", Box(Lapis, 3, 3, 3));
        var knob = Image.CreateEmpty(20, 20, false, Image.Format.Rgba8); for (int y = 0; y < 20; y++) for (int x = 0; x < 20; x++) knob.SetPixel(x, y, new Color(Deep, Mathf.Clamp(9.5f - new Vector2(x - 9.5f, y - 9.5f).Length(), 0, 1)));
        foreach (var part in new[] { "grabber", "grabber_highlight", "grabber_disabled" }) t.SetIcon(part, "HSlider", ImageTexture.CreateFromImage(knob));
        return t;
    }

    // ---- text
    public static Label Text(string s, Color? color = null, int size = 17, Font? font = null, bool wrap = true)
    {
        var l = new Label { Text = T(s), SizeFlagsHorizontal = Control.SizeFlags.ExpandFill, MouseFilter = Control.MouseFilterEnum.Ignore };
        if (wrap) { l.AutowrapMode = TextServer.AutowrapMode.WordSmart; l.CustomMinimumSize = new Vector2(20, 0); }
        l.AddThemeFontSizeOverride("font_size", size);
        if (color != null) l.AddThemeColorOverride("font_color", color.Value);
        if (font != null) l.AddThemeFontOverride("font", font);
        return l;
    }
    public static Label Title(string s, int size = 32, Color? color = null) => Text(s, color, size, Gothic);
    /// <summary>A heading inside a page, with some air above it.</summary>
    public static Control Section(string s) { var m = Margin(Title(s, 25), 0, 14, 0, 0); return m; }
    public static Label Faint(string s, int size = 16) => Text(s, Mute, size);
    /// <summary>Running text with colours and bold in BBCode. Escape anything that did not come from here with Plain().</summary>
    public static RichTextLabel Rich(string bb)
    {
        var r = new RichTextLabel { BbcodeEnabled = true, FitContent = true, ScrollActive = false, SelectionEnabled = true, SizeFlagsHorizontal = Control.SizeFlags.ExpandFill, FocusMode = Control.FocusModeEnum.None };
        r.Text = bb; return r;
    }
    public static string Plain(string s) => s.Replace("[", "[lb]");

    // ---- layout
    public static VBoxContainer Column(int gap = 6, params Control?[] c) => Fill(new VBoxContainer(), gap, c);
    public static HBoxContainer Row(int gap = 8, params Control?[] c) => Fill(new HBoxContainer(), gap, c);
    static T Fill<T>(T box, int gap, Control?[] c) where T : BoxContainer
    {
        box.AddThemeConstantOverride("separation", gap); box.SizeFlagsHorizontal = Control.SizeFlags.ExpandFill; box.MouseFilter = Control.MouseFilterEnum.Ignore;
        foreach (var x in c) if (x != null) box.AddChild(x);
        return box;
    }
    /// <summary>Pieces that run on to the next line when the page is narrow.</summary>
    public static HFlowContainer Flow(params Control?[] c)
    {
        var f = new HFlowContainer { SizeFlagsHorizontal = Control.SizeFlags.ExpandFill }; f.AddThemeConstantOverride("h_separation", 7); f.AddThemeConstantOverride("v_separation", 7);
        foreach (var x in c) if (x != null) f.AddChild(x);
        return f;
    }
    public static GridContainer Grid(int columns, params Control?[] c)
    {
        var g = new GridContainer { Columns = columns, SizeFlagsHorizontal = Control.SizeFlags.ExpandFill }; g.AddThemeConstantOverride("h_separation", 14); g.AddThemeConstantOverride("v_separation", 6);
        foreach (var x in c) if (x != null) { x.SizeFlagsHorizontal = Control.SizeFlags.ExpandFill; g.AddChild(x); }
        return g;
    }
    public static MarginContainer Margin(Control c, int left, int top, int right, int bottom)
    {
        var m = new MarginContainer { SizeFlagsHorizontal = Control.SizeFlags.ExpandFill, MouseFilter = Control.MouseFilterEnum.Ignore };
        m.AddThemeConstantOverride("margin_left", left); m.AddThemeConstantOverride("margin_top", top); m.AddThemeConstantOverride("margin_right", right); m.AddThemeConstantOverride("margin_bottom", bottom);
        m.AddChild(c); return m;
    }
    public static PanelContainer Panel(Color fill, Control c, int radius = 12, int pad = 16)
    {
        var p = new PanelContainer { SizeFlagsHorizontal = Control.SizeFlags.ExpandFill }; p.AddThemeStyleboxOverride("panel", Box(fill, radius, pad, pad)); p.AddChild(c); return p;
    }
    public static Control Gap(int h) => new Control { CustomMinimumSize = new Vector2(0, h) };

    // ---- buttons
    public static Button Button(string t, System.Action act, bool enabled = true)
    {
        var b = new Button { Text = T(t), Disabled = !enabled, CustomMinimumSize = new Vector2(0, 40) }; b.Pressed += act; return b;
    }
    public static Button Strong(string t, System.Action act, bool enabled = true) => Tint(Button(t, act, enabled), Deep, DeepHover, Paper);
    /// <summary>The one of several buttons that is already chosen. Marked, so that readers of the screen know it too.</summary>
    public static Button Chosen(string t) => Mark(Strong(t, () => { }), true);
    public static T Mark<T>(T b, bool chosen) where T : Control { if (chosen) b.SetMeta("chosen", true); return b; }
    public static T Tint<T>(T b, Color fill, Color hover, Color ink) where T : Button
    {
        b.AddThemeStyleboxOverride("normal", Box(fill)); b.AddThemeStyleboxOverride("hover", Box(hover)); b.AddThemeStyleboxOverride("pressed", Box(hover)); b.AddThemeStyleboxOverride("disabled", Box(new Color(fill, 0.45f)));
        foreach (var c in new[] { "font_color", "font_hover_color", "font_pressed_color", "font_focus_color" }) b.AddThemeColorOverride(c, ink);
        b.AddThemeColorOverride("font_disabled_color", new Color(ink, 0.6f));
        return b;
    }
    /// <summary>A word that leads to another page.</summary>
    public static Button Link(string t, System.Action act)
    {
        var b = new Button { Text = T(t), Flat = true, Alignment = HorizontalAlignment.Left, SizeFlagsHorizontal = Control.SizeFlags.ShrinkBegin, ClipText = false, MouseDefaultCursorShape = Control.CursorShape.PointingHand };
        foreach (var s in new[] { "normal", "hover", "pressed", "disabled" }) b.AddThemeStyleboxOverride(s, new StyleBoxEmpty());
        foreach (var c in new[] { "font_color", "font_pressed_color", "font_focus_color" }) b.AddThemeColorOverride(c, Lapis);
        b.AddThemeColorOverride("font_hover_color", Red); b.Pressed += act; return b;
    }
    public static Control Tag(string t, bool warn = false)
    {
        var p = new PanelContainer(); p.AddThemeStyleboxOverride("panel", Box(warn ? Red : Soft, 12, 10, 3)); p.AddChild(Text(t, warn ? Paper : Ink, 15, Medium, wrap: false)); return p;
    }
    /// <summary>A list to choose from. Each entry has a value of its own; `picked` hears the value.</summary>
    public static OptionButton Choice<T>(IEnumerable<(T Value, string Name)> list, T now, System.Action<T> picked)
    {
        var o = new OptionButton { SizeFlagsHorizontal = Control.SizeFlags.ExpandFill, FitToLongestItem = false, ClipText = true, CustomMinimumSize = new Vector2(0, 40) }; var values = new List<T>();
        foreach (var (v, n) in list) { o.AddItem(Speech.T(n)); if (EqualityComparer<T>.Default.Equals(v, now)) o.Selected = values.Count; values.Add(v); }
        o.ItemSelected += k => picked(values[(int)k]);
        if (Phone)
        {
            var cover = new Button { Flat = true, FocusMode = Control.FocusModeEnum.None }; foreach (var s in new[] { "normal", "hover", "pressed" }) cover.AddThemeStyleboxOverride(s, new StyleBoxEmpty());
            o.MouseFilter = Control.MouseFilterEnum.Ignore; cover.Pressed += () => Pick?.Invoke(o); o.AddChild(cover); cover.SetAnchorsAndOffsetsPreset(Control.LayoutPreset.FullRect);
        }
        return o;
    }
    public static Control Labelled(string name, Control c) => Column(2, Faint(name, 15), c);

    // ---- figures
    public static Control Bar(string name, double v, Color? color = null, string? shown = null, double most = 100, int nameWidth = 96)
    {
        var n = Text(name, null, 16, wrap: false); n.SizeFlagsHorizontal = Control.SizeFlags.Fill; n.CustomMinimumSize = new Vector2(nameWidth, 0); n.ClipText = true;
        var w = Text(shown ?? Math.Round(v).ToString(), null, 16, Bold, wrap: false); w.SizeFlagsHorizontal = Control.SizeFlags.Fill; w.CustomMinimumSize = new Vector2(shown == null ? 28 : 54, 0); w.HorizontalAlignment = HorizontalAlignment.Right;
        return Row(6, n, new Meter { Share = (float)Math.Clamp(v / most, 0, 1), Fill = color ?? Lapis, SizeFlagsHorizontal = Control.SizeFlags.ExpandFill, CustomMinimumSize = new Vector2(30, 22) }, w);
    }
    public static string Percent(double v) => Math.Round(v * 100) + "%";
}

/// <summary>A horizontal bar that shows a share from 0 to 1.</summary>
public partial class Meter : Control
{
    public float Share; public Color Fill; public float Thick = 8;
    static readonly StyleBoxFlat rail = Look.Box(Look.Soft, 4, 0, 0); StyleBoxFlat? full;
    public override void _Draw()
    {
        var r = new Rect2(0, (Size.Y - Thick) / 2, Size.X, Thick); DrawStyleBox(rail, r);
        full ??= Look.Box(Fill, 4, 0, 0); if (Share > 0) DrawStyleBox(full, new Rect2(r.Position, new Vector2(Math.Max(6, r.Size.X * Share), Thick)));
    }
}

/// <summary>A button that holds other controls and grows with them.</summary>
public partial class Card : PanelContainer
{
    readonly Button button = new(); public readonly MarginContainer Inner;
    public Card(Control content, System.Action act)
    {
        AddThemeStyleboxOverride("panel", new StyleBoxEmpty()); SizeFlagsHorizontal = SizeFlags.ExpandFill;
        button.Pressed += act; AddChild(button); Inner = Look.Margin(content, 10, 7, 12, 7); AddChild(Inner);
    }
    public Card() : this(new Control(), () => { }) { }
    public bool Disabled { set { button.Disabled = value; Inner.Modulate = new Color(1, 1, 1, value ? 0.5f : 1); } }
    public bool Flat { set => button.Flat = value; }
}
