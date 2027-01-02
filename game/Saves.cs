namespace Lives.Play;

using System.IO.Compression;
using System.Text.Json;
using Lives.Engine;

/// <summary>A saved game is one squeezed file: a short heading, the player's life, and the whole world.</summary>
public static class Saves
{
    public sealed record Heading(string Date, string Who, int People, DateTime When);
    sealed class Player { public Life? life; public List<Game.Followed> followed = new(); public List<Line> news = new(); public List<Chronicle> lived = new(); public Dictionary<int, string> faiths = new(), clans = new(); public Dictionary<int, int> styles = new(); public Dictionary<int, uint> inks = new(); public string[] setts = [], provs = []; public List<Seat> others = new(); }
    static readonly JsonSerializerOptions json = new() { IncludeFields = true };

    public static void Save(string path) => Write(path, Copy());
    /// <summary>Everything a saved game holds, taken at once. Squeezing and writing it can go on while the world moves.</summary>
    public static MemoryStream Copy()
    {
        // room for the people, the lists of the living, the map and the rest: a buffer that is too small doubles, and a big world then needs far more memory
        var all = new MemoryStream(Sim.peopleCount * System.Runtime.CompilerServices.Unsafe.SizeOf<Person>() + Sim.live.Count * 20 + Geo.N * 20 + 8000000); using var w = new BinaryWriter(all, System.Text.Encoding.UTF8, true);
        w.Write(JsonSerializer.Serialize(new Heading(Game.DateOf(Sim.month), Game.G != null ? Game.FullName(Game.G.id) : T("the world, unattended"), Sim.live.Count, DateTime.Now), json));
        w.Write(JsonSerializer.Serialize(new Player { life = Game.G, followed = Game.followed, news = Game.news, lived = Game.lived, faiths = Game.newFaiths, clans = Game.clans, styles = Game.styles, inks = Game.inks, setts = Game.SNAME, provs = Game.VNAME, others = Sim.hands.Skip(1).Select(Game.At).ToList() }, json));
        Sim.Save(w); w.Flush(); return all;
    }
    public static void Write(string path, MemoryStream all)
    {
        var part = path + ".part";
        using (var file = File.Create(part)) using (var z = new BrotliStream(file, CompressionLevel.Fastest)) { all.Position = 0; all.CopyTo(z, 1 << 20); }
        File.Move(part, path, true); // only a complete file takes the place of the old one
    }

    /// <summary>What a saved game holds, or null when there is none that can be read.</summary>
    public static Heading? Peek(string path)
    {
        try { using var r = Open(path); return JsonSerializer.Deserialize<Heading>(r.ReadString(), json); }
        catch (Exception e) when (e is IOException or InvalidDataException or JsonException or InvalidOperationException) { return null; }
    }

    public static void Load(string path)
    {
        using var r = Open(path); r.ReadString();
        var p = JsonSerializer.Deserialize<Player>(r.ReadString(), json)!;
        Sim.Load(r);
        Game.clans = p.clans; Game.styles = p.styles; Game.inks = p.inks; Game.lived = p.lived; Game.Restore(p.life, p.followed, p.news, p.faiths, p.setts, p.provs);
        foreach (var (s, kept) in p.others.Zip(Sim.Kept)) { var h = new Hand { seat = s }; Sim.Take(h, kept); s.idle = true; Sim.For(h, Game.TakeAgain); }
    }
    static BinaryReader Open(string path) => new(new BrotliStream(File.OpenRead(path), CompressionMode.Decompress));
}

public static partial class Game
{
    internal static void TakeAgain() { if (G != null) TakeSeat(); }
    internal static void Restore(Life? life, List<Followed> follow, List<Line> lines, Dictionary<int, string> faiths, string[] setts, string[] provs)
    {
        G = life!; followed = follow; news = lines; newFaiths = faiths; SNAME = setts; VNAME = provs; NameFaiths(); NamePlaces(); TakeSeat();
    }
}
