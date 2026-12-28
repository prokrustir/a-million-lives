namespace Lives.Engine;

using static Defs;
using static Util;

// What lords do to the land itself: where they live, the places they found, and the soldiers they pay.
public static partial class Sim
{
    /// <summary>How many settlements there were when the world began. The first of each province stand together, s0 to s1; later ones follow at the end of the list.</summary>
    public static int FirstPlaces => provs.Count > 0 ? provs[^1].s1 : 0;
    /// <summary>Every settlement of a province, old and new.</summary>
    public static IEnumerable<int> PlacesOf(int q)
    {
        for (int s = provs[q].s0; s < provs[q].s1; s++) yield return s;
        for (int s = FirstPlaces; s < setts.Count; s++) if (setts[s].prov == q) yield return s;
    }
    public static int SomePlace(int q)
    {
        var v = provs[q]; int old = v.s1 - v.s0, more = 0; for (int s = FirstPlaces; s < setts.Count; s++) if (setts[s].prov == q) more++;
        int k = rng.Below(old + more); return k < old ? v.s0 + k : PlacesOf(q).ElementAt(k);
    }

    /// <summary>A lord lives where the land is ruled from. The household comes along; a child brings its mother. The player's own move is made, and told, by the game.</summary>
    static void TakeSeat(int i, int s)
    {
        if (i == NONE || P(i).sett == s || P(i).IsPlayer) return;
        int m = P(i).mother;
        if (P(i).Body < 15f && m != NONE && P(m).Alive && P(m).title == 0 && P(m).sett == P(i).sett && !P(m).IsPlayer) MoveHouse(m, s);
        MoveTitled(i, s);
    }

    static float Apart(int a, int b) => Sq(a % Geo.MW - b % Geo.MW) + Sq(a / Geo.MW - b / Geo.MW);
    /// <summary>The best empty spots of a province: high ground for a castle, good soil and water for anything else. Best first, never close together.</summary>
    public static List<int> Sites(int q, bool castle)
    {
        var taken = setts.Where(z => z.prov == q || adj[q].Exists(a => a.To == z.prov)).Select(z => z.cell).ToArray(); var l = new List<(float Worth, int Cell)>();
        for (int i = 0; i < geo.prov.Length; i++)
        {
            byte b = geo.biome[i]; if (geo.prov[i] != q || !Geo.IsLand(b)) continue;
            float far = 1e9f; foreach (int u in taken) far = Min(far, Apart(u, i)); if (far < 3f) continue;
            float v = castle ? (b is Geo.HILL or Geo.MOUNTAIN ? 1.6f : 0f) + geo.elev[i] * 1.5f + geo.river[i] * 0.4f : Min(geo.fert[i], 1.4f) * 2f + geo.river[i] * 0.7f;
            l.Add((v + (geo.SeaBeside(i, true) ? 0.8f : 0f) + MathF.Sqrt(Min(far, 36f)) * 0.15f + (unchecked((uint)i * 2654435761u) >> 20) / 4096f * 0.6f, i));
        }
        var to = new List<int>(); foreach (var (_, c) in l.OrderByDescending(t => t.Worth)) if (to.TrueForAll(o => Apart(o, c) > 25f)) { to.Add(c); if (to.Count > 5) break; }
        return to;
    }
    /// <summary>Found a settlement on an empty spot, and bring its first families from the crowded villages around. Returns its number.</summary>
    public static int FoundPlace(int cell, int kind, bool castle, int lord)
    {
        int q = geo.prov[cell], id = setts.Count; var v = provs[q]; byte b = geo.biome[cell]; bool sea = geo.SeaBeside(cell, true);
        var x = new Sett { id = id, cell = cell, prov = q, name = id, founded = month, link = v.town, culture = v.culture, faith = v.faith, kind = kind };
        x.spec = kind >= 2 ? 0 : sea ? 1 : v.endow[IRON] > 0.6f && b is Geo.HILL or Geo.MOUNTAIN or Geo.ASH ? 2 : b is Geo.FOREST or Geo.TAIGA or Geo.ELDER ? 3 : b is Geo.STEPPE or Geo.HILL or Geo.SCRUB ? 4 : 0;
        x.bld = (kind >= 2 ? B_CHURCH | B_MARKET | B_MILL : 0) | (castle ? B_CASTLE : 0) | (x.spec == 2 ? B_MINE : 0) | (kind >= 2 && sea ? B_PORT : 0);
        x.walls = (kind >= 2 ? 1 : 0) + (castle ? 2 : 0); x.cap = kind switch { 0 => 150f, 1 => 360f, _ => 1700f };
        // the nearest six, both ways
        var c = adj[q].Where(a => !a.Sea).Select(a => a.To).Prepend(q).Distinct().SelectMany(PlacesOf).Select(j => (Far: Apart(cell, setts[j].cell), Place: j)).OrderBy(t => t.Far).ToList();
        foreach (var (d, j) in c.Take(12))
        {
            float From(int t) => Apart(setts[j].cell, setts[t].cell); int far = Best(Enumerable.Range(0, 6), k => From(near[j][k])); if (d < From(near[j][far])) near[j][far] = id;
        }
        if (castle) v.fort = Min(v.fort + 0.35f, 4f);
        setts.Add(x); near = [.. near, Enumerable.Range(0, 6).Select(k => k < c.Count ? c[k].Place : v.town).ToArray()]; resStart = [.. resStart, resStart[^1]]; singleMen = [.. singleMen, new()]; singleWomen = [.. singleWomen, new()];

        var from = c.Select(t => t.Place).Where(t => provs[setts[t].prov].realm == v.realm).ToList(); var go = new List<int>();
        float want = Min(kind switch { 0 => 45f, 1 => 110f, _ => 380f }, from.Sum(t => setts[t].pop) * 0.07f), got = 0f;
        for (int k = 0; k < 6000 && got < want && from.Count > 0; k++)
        {
            int s = from[rng.Below(from.Count)]; if (setts[s].pop < 90) continue; int h = Neighbour(s); if (h == NONE) continue; ref var y = ref P(h);
            if (!y.Alive || y.sett == id || y.title > 0 || y.cls is > TOWN or THRALL || y.Has(PLAYER | PINNED | VOW | JAILED | LEVY) || y.Body < 17f || y.Body > 44f) continue;
            if (y.cls == SERF) y.cls = FREE;
            MoveHouse(h, id); go.Add(h); if (y.spouse != NONE && P(y.spouse).sett == id) { go.Add(y.spouse); got += 1f; }
            got += 1f + Math.Min((int)y.kids, 4) * 0.6f;
        }
        Reindex(); foreach (int h in go) if (P(h).Alive) ChooseWork(h);
        Reindex(); for (int o = 0; o < 64; o++) x.work[o] = x.occn[o] * 0.8f;
        if (lord != NONE) GiveSett(id, lord);
        Event(E_PLACE, lord != NONE ? 2 : 1, id, lord != NONE ? lord : v.lord, kind, castle ? 1 : 0); return id;
    }
    /// <summary>Give a village the rights of a town, or a town the rights of a city.</summary>
    public static void Charter(int s, int by)
    {
        var z = setts[s]; z.kind = Math.Clamp(z.kind + 1, 2, 3); z.spec = 0; z.cap = Max(Max(z.cap, z.kind == 3 ? 5200f : 1700f), z.pop * 1.4f);
        z.bld |= B_CHURCH | B_MARKET | B_MILL | (z.kind == 3 ? B_GUILD : 0); z.walls = Math.Max(z.walls, 1); Event(E_PLACE, 2, s, by, z.kind, 2);
    }
    /// <summary>A castle rises over a place that already stands.</summary>
    public static void RaiseCastle(int s, int by)
    {
        var z = setts[s]; z.bld |= B_CASTLE; z.walls = Math.Min(z.walls + 1, 5); var v = provs[z.prov]; v.fort = Min(v.fort + 0.35f, 4f); Event(E_PLACE, 2, s, by, z.kind, 3);
    }

    /// <summary>Lords of quiet, crowded counties found a village now and then.</summary>
    static void EstateMonth()
    {
        retinues.RemoveAll(t => t.who == NONE || !P(t.who).Alive || t.band.men < 0.5f);
        // a count with more soldiers than the crown begins to wonder about that
        foreach (var t in retinues.ToArray())
        {
            ref var x = ref P(t.who); if (x.title != 2 || x.IsPlayer || x.attr[AMB] < 40) continue; int q = x.tid; var g = realms[provs[q].realm];
            if (g.capital != q && g.war == 0 && t.band.worth > g.manpower * 0.35f && rng.Chance(0.03f)) Revolt(q, t.who);
        }
        if (setts.Count - FirstPlaces > 160 || !rng.Chance(0.022f * target / 1e6f)) return; float top = 0.95f; int best = NONE;
        for (int n = 0; n < 6; n++)
        {
            int q = rng.Below(provs.Count); var v = provs[q]; float full = v.pop / Max(PlacesOf(q).Sum(s => setts[s].cap), 1f);
            if (v.ration > 0.97f && v.dev < 0.1f && v.occup == 255 && v.lord != NONE && !P(v.lord).IsPlayer && full > top) { top = full; best = q; }
        }
        if (best != NONE && Sites(best, false) is { Count: > 0 } spots) FoundPlace(spots[0], 1, false, NONE);
    }

    // ---- soldiers for pay

    /// <summary>Hired soldiers fight beside the levies: how many there are and what they are worth in the field.</summary>
    public sealed class Band
    {
        public float men, worth;
        public int Thin(float share) { int n = rng.Round(men * share); if (men > 0f) { float k = Max(1f - n / men, 0f); men *= k; worth *= k; } return n; }
    }
    /// <summary>Soldiers who follow one person. `realm` is whose side they fight on: 255 for that of the land where their master lives, 254 for nobody's.</summary>
    public sealed class Retinue { public int who, realm = 255; public Band band = new(); }
    static Band[] bands = NoBands(); static readonly List<Retinue> retinues = new();
    static Band[] NoBands() => Enumerable.Range(0, MAXR).Select(_ => new Band()).ToArray();
    static int SideOf(Retinue t) => t.realm != 255 ? t.realm : HomeRealm(t.who);
    public static Band? Followers(int i) => retinues.Find(t => t.who == i)?.band;
    public static void Follow(int i, int realm, float men, float worth) { retinues.RemoveAll(t => t.who == i); if (men >= 0.5f) retinues.Add(new Retinue { who = i, realm = realm, band = new Band { men = men, worth = worth } }); }
    /// <summary>The companies a realm has hired for itself, and those that lords and others bring along.</summary>
    static IEnumerable<Band> Hired(int r) => retinues.Where(t => t.who != NONE && SideOf(t) == r).Select(t => t.band).Prepend(bands[r]);
    public static int HiredMen(int r) => (int)Hired(r).Sum(b => b.men);
    /// <summary>A ruler at war with money to spare buys soldiers, and sends them home when it is over.</summary>
    static void BandsMonth(int r)
    {
        var x = realms[r]; var b = bands[r]; if (!x.alive || x.war == 0 || x.player || x.treasury < 0f) { b.men = b.worth = 0f; return; }
        x.treasury -= b.men * 34f; if (!(x.treasury > x.pop * 1.2f + 9000f && b.men < x.pop * 0.004f && rng.Chance(0.25f))) return;
        float n = MathF.Round(Max(x.pop * 0.0015f, 5f)); x.treasury -= n * 70f; b.men += n; b.worth += n * 1.7f;
    }
}
