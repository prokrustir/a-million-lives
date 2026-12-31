namespace Lives.Engine;

using static Defs;

using System.Runtime.InteropServices;
using System.Text.Json;

/// <summary>Writing the whole world to a file and reading it back, so that a month after loading is the month that would have been.</summary>
public static partial class Sim
{
    const int Format = 1;
    static readonly JsonSerializerOptions json = new() { IncludeFields = true };

    /// <summary>The small things that are neither people, places nor powers.</summary>
    sealed class Loose
    {
        public uint seed; public int month, target, eventCount, player, rains, plagueUntil; public float cool, plagueForce; public ulong rng;
        public float[] calib = []; public int[] faithParent = [], live = [], nobleMen = [], inherit = [], residents = [], resStart = [];
        public List<int[]> beasts = new();
        /// <summary>Who leads each faith, and its rules as they stand. Worlds saved before faiths had heads lack both.</summary>
        public int[]? heads; public Creed[]? creeds;
        /// <summary>The great offices, and the army the player leads. Older worlds lack them, and rulers fill the seats within months.</summary>
        public int[][]? council; public int[]? lead, empty; /** <summary>The other players: who they are, and what they lead.</summary> */ public int[][]? others;
        /// <summary>Hired soldiers, secret cults and the record of battles and wars, which older worlds lack too.</summary>
        public Band[]? bands; public List<Retinue>? retinues; public List<Coven>? covens; public List<Battle>? battles; public List<Past>? past; public int[]? gone;
        /// <summary>Mother, father and 1 for a husband, of every child on its way. Older worlds lack it: there the father is looked for at the birth.</summary>
        public int[][]? unborn;
    }

    public static void Save(BinaryWriter w)
    {
        w.Write(Format);
        Json(w, new Loose
        {
            seed = seed, month = month, target = target, eventCount = eventCount, player = hands[0].who, rains = rains, plagueUntil = plagueUntil,
            cool = cool, plagueForce = plagueForce, rng = rng.State, calib = calib, faithParent = faithParent, live = live.ToArray(),
            nobleMen = nobleMen.ToArray(), inherit = inherit.ToArray(), residents = residents, resStart = resStart,
            beasts = beasts.Select(b => new[] { b.Sett, b.Kind, b.Age }).ToList(), heads = heads, creeds = CREED,
            council = council, lead = Leading(hands[0]), others = hands.Skip(1).Select(h => new[] { h.who }.Concat(Leading(h)).ToArray()).ToArray(), empty = [vacant, vacatedBy],
            bands = bands, retinues = retinues, covens = covens, battles = battles, past = pastWars, gone = [goneBattles, goneWars],
            unborn = unborn.Select(u => new[] { u.Key, u.Value.Father, u.Value.Wed ? 1 : 0 }).ToArray(),
        });
        w.Write(people.Length); Raw<Person>(w, people.AsSpan(0, peopleCount));
        Raw<float>(w, geo.elev); Raw<float>(w, geo.fert); Raw<float>(w, geo.temp); Raw<float>(w, geo.wet);
        Raw<byte>(w, geo.biome); Raw<byte>(w, geo.river); Raw<ushort>(w, geo.prov);
        Json(w, setts); Json(w, provs); Json(w, realms); Json(w, wars); Json(w, years); Json(w, cur);
        Raw<Ev>(w, events.ToArray()); Json(w, near); Json(w, adj); Json(w, edges);
        Json(w, singleMen); Json(w, singleWomen); Json(w, armies);
    }

    public static void Load(BinaryReader r)
    {
        if (r.ReadInt32() != Format) throw new InvalidDataException("This world was saved by a different version of the game.");
        var o = Json<Loose>(r);
        seed = o.seed; month = o.month; target = o.target; eventCount = o.eventCount; hands.RemoveRange(1, hands.Count - 1); hands[0].who = o.player; rains = o.rains; plagueUntil = o.plagueUntil;
        cool = o.cool; plagueForce = o.plagueForce; rng = new Rng(o.rng); calib = o.calib; residents = o.residents; resStart = o.resStart; remap = null;
        if (o.heads != null) o.heads.CopyTo(heads, 0); else Array.Fill(heads, NONE); (o.creeds ?? FirstCreeds).CopyTo(CREED, 0);
        for (int k = 0; k < MAXR; k++) if (o.council != null) o.council[k].CopyTo(council[k], 0); else Array.Fill(council[k], NONE);
        Give(hands[0], o.lead ?? [NONE, NONE, 1, NONE, 0]);
        EndCampaign(); if (o.empty is { } z) (vacant, vacatedBy) = (z[0], z[1]);
        Kept = o.others ?? []; bands = o.bands ?? NoBands(); Fill(retinues, o.retinues ?? []); Fill(covens, o.covens ?? []); Fill(battles, o.battles ?? []); Fill(pastWars, o.past ?? []); (goneBattles, goneWars) = o.gone is { } old ? (old[0], old[1]) : (0, 0);
        unborn.Clear(); foreach (var u in o.unborn ?? []) unborn[u[0]] = (u[1], u[2] == 1);
        o.faithParent.CopyTo(faithParent, 0); Fill(live, o.live); Fill(nobleMen, o.nobleMen); Fill(inherit, o.inherit);
        Fill(beasts, o.beasts.Select(b => (b[0], b[1], b[2])));
        int room = r.ReadInt32(); var p = Raw<Person>(r); peopleCount = p.Length; people = new Person[room]; p.CopyTo(people, 0);
        var elev = Raw<float>(r); Geo.Measure((int)MathF.Round(MathF.Sqrt(elev.Length * 1.5f))); geo = new Geo(); elev.CopyTo(geo.elev, 0);
        Raw<float>(r).CopyTo(geo.fert, 0); Raw<float>(r).CopyTo(geo.temp, 0); Raw<float>(r).CopyTo(geo.wet, 0);
        Raw<byte>(r).CopyTo(geo.biome, 0); Raw<byte>(r).CopyTo(geo.river, 0); Raw<ushort>(r).CopyTo(geo.prov, 0);
        Fill(setts, Json<List<Sett>>(r)); Fill(provs, Json<List<Prov>>(r)); Fill(realms, Json<List<Realm>>(r)); wars = Json<War[]>(r);
        Fill(years, Json<List<Year>>(r)); cur = Json<Year>(r); Fill(events, Raw<Ev>(r));
        near = Json<int[][]>(r); adj = Json<List<(int, float, bool)>[]>(r); edges = Json<List<Edge>>(r);
        singleMen = Json<List<int>[]>(r); singleWomen = Json<List<int>[]>(r); armies = Json<List<int>[]>(r);
    }

    static int[] Leading(Hand h) => [h.realm, h.aim, h.how, h.war, h.place];
    static void Give(Hand h, int[] l) => (h.realm, h.aim, h.how, h.war, h.place) = (l[0], l[1], l[2], l[3], l[4]);
    /// <summary>What the other players had in hand when the world was saved. The game gives each of them a hand, and fills it from here.</summary>
    public static int[][] Kept { get; private set; } = [];
    public static void Take(Hand h, int[] kept) { h.who = kept[0]; Give(h, kept[1..]); hands.Add(h); }

    static void Fill<T>(List<T> to, IEnumerable<T> from) { to.Clear(); to.AddRange(from); }
    static void Json<T>(BinaryWriter w, T v) { var b = JsonSerializer.SerializeToUtf8Bytes(v, json); w.Write(b.Length); w.Write(b); }
    static T Json<T>(BinaryReader r) => JsonSerializer.Deserialize<T>(Block(r, r.ReadInt32()), json)!;
    static void Raw<T>(BinaryWriter w, ReadOnlySpan<T> v) where T : unmanaged { w.Write(v.Length); w.Write(MemoryMarshal.AsBytes(v)); }
    static T[] Raw<T>(BinaryReader r) where T : unmanaged
    {
        var a = new T[r.ReadInt32()]; var to = MemoryMarshal.AsBytes(a.AsSpan());
        r.BaseStream.ReadExactly(to);
        return a;
    }
    static byte[] Block(BinaryReader r, int n) { var b = new byte[n]; r.BaseStream.ReadExactly(b); return b; }
}
