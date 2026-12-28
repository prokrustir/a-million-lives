namespace Lives.Ui;

using Godot;
using Lives.Engine;
using Lives.Play;
using static Lives.Play.Game;
using L = Lives.Ui.Look;

/// <summary>What is going on, as far as the music cares.</summary>
public enum Mood { Everyday, Battle, Death }

/// <summary>
/// The music behind the game. Everyday tunes come one after another with some quiet between them; a battle and a death each bring
/// their own, and afterwards the everyday tune goes on where it stopped. Which files there are is written in music/list.txt.
/// </summary>
public partial class Music : Node
{
    /// <summary>One tune: when it is played, its file, its name, who made it, under which licence and where that can be read, and where it came from.</summary>
    public sealed record Tune(Mood When, string File, string Name, string By, string Licence, string Terms, string From);
    public static readonly List<Tune> All = [];
    const float Silent = -50, Fade = 1.6f; const double Quiet = 25;

    readonly Dictionary<Mood, AudioStreamPlayer> players = []; readonly Dictionary<Mood, Tween> fades = []; readonly Dictionary<Mood, float> stopped = []; readonly Random dice = new();
    readonly Dictionary<Mood, Tune> last = []; Mood mood = Mood.Everyday; double wait; float loud = 0.5f; bool on = true;

    /// <summary>From 0 to 1, as the ear hears it.</summary>
    public float Loud { get => loud; set { loud = Math.Clamp(value, 0, 1); Set(); } }
    public bool On { get => on; set { on = value; Set(); } }
    /// <summary>The tune that is heard now, if one is.</summary>
    public Tune? Now => On && players.TryGetValue(mood, out var p) && p.Playing && !p.StreamPaused ? last.GetValueOrDefault(mood) : null;

    public override void _Ready()
    {
        ProcessMode = ProcessModeEnum.Always;
        if (All.Count == 0) foreach (var line in Godot.FileAccess.GetFileAsString("res://music/list.txt").Split('\n')) if (line.Split('|') is { Length: 7 } f && !line.StartsWith('#')) All.Add(new(Enum.Parse<Mood>(f[0].Trim()), f[1].Trim(), f[2].Trim(), f[3].Trim(), f[4].Trim(), f[5].Trim(), f[6].Trim()));
        if (AudioServer.GetBusIndex("Music") < 0) { AudioServer.AddBus(); AudioServer.SetBusName(AudioServer.BusCount - 1, "Music"); }
        foreach (var m in Enum.GetValues<Mood>()) { var p = players[m] = new AudioStreamPlayer { Bus = "Music", VolumeDb = Silent }; AddChild(p); p.Finished += () => Ended(m); }
        Set(); Begin(mood);
    }
    void Set()
    {
        int bus = AudioServer.GetBusIndex("Music"); if (bus < 0) return;
        AudioServer.SetBusVolumeDb(bus, Mathf.LinearToDb(Math.Max(0.0001f, loud * loud))); AudioServer.SetBusMute(bus, !on || loud == 0);
        foreach (var p in players.Values) p.StreamPaused = !on; // nothing is worked out that nobody hears
    }
    /// <summary>Say what is going on. Nothing happens as long as that stays the same.</summary>
    public void Feel(Mood now)
    {
        if (now == mood) return; var was = mood; mood = now; FadeTo(was, Silent, () => { stopped[was] = players[was].GetPlaybackPosition(); players[was].Stop(); }); wait = 0; Begin(now);
    }
    void Begin(Mood m)
    {
        var p = players[m];
        if (!p.Playing)
        {
            // an everyday tune that was broken off goes on; the others begin at the beginning
            float from = m == Mood.Everyday ? stopped.GetValueOrDefault(m) : 0; stopped.Remove(m); if (from == 0 || p.Stream == null) { from = 0; if (Next(m) is not { } t) return; last[m] = t; p.Stream = GD.Load<AudioStream>("res://music/" + t.File); }
            if (p.Stream == null) return; p.VolumeDb = Silent; p.Play(from); p.StreamPaused = !on;
        }
        FadeTo(m, 0, null);
    }
    Tune? Next(Mood m) { var l = All.Where(t => t.When == m).ToList(); if (l.Count > 1 && last.TryGetValue(m, out var old)) l.Remove(old); return l.Count == 0 ? null : l[dice.Next(l.Count)]; }
    void Ended(Mood m) { stopped.Remove(m); if (m != mood) return; if (m == Mood.Battle) Begin(m); else if (m == Mood.Everyday) wait = Quiet; } // the lament is played once
    void FadeTo(Mood m, float db, Action? then)
    {
        if (fades.Remove(m, out var old)) old.Kill(); var t = fades[m] = CreateTween(); t.TweenProperty(players[m], "volume_db", db, Fade).SetTrans(Tween.TransitionType.Sine).SetEase(db > Silent ? Tween.EaseType.Out : Tween.EaseType.In); if (then != null) t.TweenCallback(Callable.From(then));
    }
    public override void _Process(double delta) { if (wait > 0 && on && (wait -= delta) <= 0) Begin(mood); }
}

public partial class Main
{
    readonly Music music = new();
    /// <summary>What the person at the screen is going through.</summary>
    Mood MoodNow => start.Visible ? Mood.Everyday : G?.dead != null ? Mood.Death : G?.pending?.mine != null ? Mood.Battle : Mood.Everyday;

    /// <summary>The switch and the slider for the music.</summary>
    Control MusicControls()
    {
        var on = new CheckBox { Text = T("Music"), ButtonPressed = music.On }; on.Toggled += v => { music.On = v; KeepSettings(); };
        var loud = new HSlider { MinValue = 0, MaxValue = 1, Step = 0.05, Value = music.Loud, CustomMinimumSize = new Vector2(190, 36), TooltipText = T("How loud the music is"), SizeFlagsVertical = SizeFlags.ShrinkCenter }; loud.ValueChanged += v => music.Loud = (float)v; loud.DragEnded += _ => KeepSettings(); loud.FocusExited += KeepSettings;
        return Keep(L.Row(14, on, loud), "never");
    }
    void MusicCredits(Adder add)
    {
        add(L.Title(T("Who made the music")), L.Text(T("The recordings were made equally loud for the game. Nothing else was changed.")));
        foreach (var t in Music.All) add(L.Panel(L.Soft, L.Column(2, L.Text(t.Name, null, 19, L.Bold), L.Text(T($"by {t.By}. Licence: {t.Licence}"), L.Mute, 16), L.Flow(L.Link(T("Where it comes from"), () => OS.ShellOpen(t.From)), L.Link(T("The licence"), () => OS.ShellOpen(t.Terms)))), 12, 12));
    }

    /// <summary>For testing: everyday life, a battle and a death, with what is heard written down and recorded to music.wav.</summary>
    async Task TourMusic(string folder, Func<string, Task> shot, Func<Task> rest)
    {
        async Task hear(string when, double seconds) { RenderingServer.RenderLoopEnabled = false; await ToSignal(GetTree().CreateTimer(seconds), SceneTreeTimer.SignalName.Timeout); GD.Print($"{when}: {MoodNow}, {music.Now?.Name ?? "silence"}"); }
        var tape = new AudioEffectRecord(); AudioServer.AddBusEffect(AudioServer.GetBusIndex("Music"), tape); tape.SetRecordingActive(true);
        await hear("choosing", 5); int r = Sim.realms.FindIndex(o => o.alive && o.ruler != Defs.NONE); await LiveNow(R(r).ruler, null); await rest(); await hear("life", 4); Menu(); await shot("m1-menu"); Shut(); Open("music", 0); await shot("m2-credits");
        // a scene that shows two hosts is what a battle is to the music
        var g = G!; var was = g.pending; g.pending = new SceneData { title = "Battle", mine = new(r, 100, 70), foe = new(r, 100, 70) }; await hear("battle", 6); g.pending = was; await hear("after the battle", 5);
        music.On = false; await hear("switched off", 2); music.On = true; await hear("switched on", 2); await Work(() => { Sim.Kill(g.id, 3); return null; }); for (int k = 0; k < 5 && g.dead == null; k++) await Work(() => { Fate(); if (g.dead == null) Step(); return null; }); await hear("death", 6);
        Leave(); await hear("afterwards", 5); tape.SetRecordingActive(false); tape.GetRecording().SaveToWav(folder + "/music.wav"); StartScreen(); await shot("m3-start");
    }
}
