namespace Lives.Engine;

using static Defs;
using static Util;
using static Geo;

// The creation of a world: provinces, cultures, realms, settlements and every inhabitant.
public static partial class Sim
{
    /// <summary>What a world may be asked to be: the width of the map, how much of it is land, how many realms, and which of the five folks live there.</summary>
    public sealed record Plan(int Width = 768, float Land = 0.46f, int Realms = 24, int Folks = 31)
    {
        public bool Lives(int culture) => (Folks >> CULT[culture].Folk & 1) != 0;
    }
    static Plan plan = new();

    public static void Create(uint newSeed, int people_, Plan? asked = null)
    {
        plan = asked ?? new(); if ((plan.Folks & 31) == 0) plan = plan with { Folks = 31 }; Geo.Measure(plan.Width);
        Array.Fill(heads, NONE); foreach (var c in council) Array.Fill(c, NONE); Lead(NONE, NONE, 1); unborn.Clear(); bands = NoBands(); retinues.Clear(); covens.Clear(); battles.Clear(); pastWars.Clear(); goneBattles = goneWars = 0; FirstCreeds.CopyTo(CREED, 0);
        seed = newSeed; target = people_; month = 0; hands.RemoveRange(1, hands.Count - 1); player = NONE; cool = 0; rains = 0; plagueUntil = 0; plagueForce = 1f;
        live.Clear(); setts.Clear(); provs.Clear(); realms.Clear(); events.Clear(); eventCount = 0; years.Clear(); cur = new Year();
        nobleMen.Clear(); beasts.Clear(); inherit.Clear(); EndCampaign(); remap = null; Array.Clear(faithParent);
        calib = new float[12]; Array.Fill(calib, 1f);
        wars = new War[32]; for (int i = 0; i < 32; i++) wars[i] = new War();
        people = new Person[(int)(target * 2.7f) + 2000]; peopleCount = 0;

        var r = rng = new Rng((seed + 1UL) * 0x9E3779B97F4A7C15UL);
        for (int k = 0; k < 8; k++) r.Next();
        geo = new Geo(seed, plan.Land);
        (var seeds, edges) = geo.Provinces((int)(184 * MathF.Pow(plan.Width / 768f, 1.6f) * MathF.Sqrt(plan.Land / 0.46f)), r);
        int np = seeds.Count;
        adj = new List<(int, float, bool)>[np];
        for (int q = 0; q < np; q++) adj[q] = new();
        foreach (var e in edges) { adj[e.A].Add((e.B, e.Dist, e.Sea)); adj[e.B].Add((e.A, e.Dist, e.Sea)); }

        var cells = new List<int>[np];
        for (int q = 0; q < np; q++) cells[q] = new();
        for (int i = 0; i < N; i++) if (geo.prov[i] != NOPROV) cells[geo.prov[i]].Add(i);

        DescribeProvinces(cells, r);
        SpreadCultures(seeds);
        var capitals = FoundRealms(r);
        var sizes = FoundSettlements(cells, capitals, r);
        FindNeighbours();

        int ns = setts.Count;
        resStart = new int[ns + 1]; residents = [];
        singleMen = new List<int>[ns]; singleWomen = new List<int>[ns]; armies = new List<int>[MAXR];
        for (int i = 0; i < ns; i++) { singleMen[i] = new(); singleWomen[i] = new(); }
        for (int i = 0; i < MAXR; i++) armies[i] = new();

        // yearly chance of death from ordinary causes by year of bodily age, turned into a monthly chance
        for (int a = 0; a < 130; a++)
        {
            float y = a switch
            {
                0 => 0.155f, 1 => 0.055f, 2 => 0.03f, 3 or 4 => 0.016f, <= 9 => 0.006f, <= 14 => 0.004f,
                _ => 0.0042f + 0.00085f * MathF.Exp((a - 20f) * 0.086f),
            };
            mortality[a] = 1f - MathF.Pow(1f - Min(y, 0.97f), 1f / 12f);
        }
        for (int i = 0; i < ns; i++) Populate(i, sizes[i]);
        InitialTitles();
        for (int f = 0; f < NFAITH; f++) if (HolyRealm(f) is >= 0 and var holy) heads[f] = realms[holy].ruler;
        Reindex(); CouncilMonth();
        Calibrate();
    }

    static void DescribeProvinces(List<int>[] cells, Rng r)
    {
        float total = 0f;
        for (int q = 0; q < cells.Length; q++)
        {
            var v = new Prov { id = q, name = q }; provs.Add(v);
            var cnt = new int[16]; float sx = 0f, sy = 0f;
            foreach (int c in cells[q]) { v.land += geo.fert[c]; cnt[geo.biome[c]]++; sx += c % MW; sy += c / MW; }
            float n = Math.Max(cells[q].Count, 1); v.x = sx / n; v.y = sy / n;
            v.biome = Best(Enumerable.Range(0, 16), b => cnt[b]);
            float Share(int b) => cnt[b] / n;
            int shore = 0; foreach (int c in cells[q]) if (geo.SeaBeside(c, false)) shore++;
            float coast = shore / n;
            var e = v.endow; Array.Fill(e, 1f);
            e[MEAT] = 0.6f + Share(STEPPE) * 1.6f + Share(HILL) * 0.9f + Share(PLAIN) * 0.3f + Share(SCRUB) * 0.2f;
            e[WOOL] = e[MEAT];
            e[Defs.FISH] = 0.35f + Min(coast * 7f, 1.3f);
            e[SALT] = 0.15f + Min(coast * 5f, 0.9f) + Share(DESERT) * 1.2f + (r.Chance(0.12f) ? 1.2f : 0f);
            e[TIMBER] = 0.25f + Share(FOREST) + Share(TAIGA) * 1.2f + Share(ELDER) * 0.9f + Share(HILL) * 0.4f;
            e[IRON] = 0.12f + Share(MOUNTAIN) * 2f + Share(HILL) * 1.3f + Share(ASH) * 1.4f + (r.Chance(0.15f) ? 0.8f : 0f);
            e[LUX] = 0.6f + Share(DESERT) * 1.2f + Share(ELDER) * 2f + Share(MOUNTAIN) * 1.2f + (r.Chance(0.1f) ? 0.9f : 0f);
            e[ALE] = 0.7f + Share(SCRUB) * 0.8f + Share(PLAIN) * 0.4f;
            v.port = coast > 0.012f ? 1 : 0;
            v.fort = 0.6f + Share(MOUNTAIN) * 1.5f + Share(HILL) * 0.6f + r.F() * 0.5f;
            total += v.land;
        }
        foreach (var v in provs) v.land *= target * 1.22f / total;
    }

    static float ProvDist(Prov a, Prov b) => MathF.Sqrt(Sq(a.x - b.x) + Sq(a.y - b.y));

    /// <summary>Each culture takes the free region that suits it best, then they spread overland.</summary>
    static void SpreadCultures(List<int> seeds)
    {
        int np = provs.Count;
        float Suit(int c, int q)
        {
            var k = CULT[c]; var v = provs[q];
            float warm = v.y / MH, dry = 1f - geo.wet[seeds[q]];
            return 2f - MathF.Abs(warm - k.Warm) * 5f - MathF.Abs(dry - k.Dry) * 1.6f + (v.biome == k.Like ? 1.3f : 0f)
                + v.endow[IRON] * (k.Folk == 1 ? 0.9f : 0f) + (c == 0 || c == 5 ? v.port * 0.5f : 0f);
        }
        var cul = new int[np]; Array.Fill(cul, 255);
        var cost = new float[np]; Array.Fill(cost, float.MaxValue);
        var heap = new List<(float Cost, int Prov, int Culture)>(); var taken = new List<int>();
        // homelands of the other folks are chosen before those of humans
        foreach (int c in Enumerable.Range(0, 16).Where(plan.Lives).OrderBy(c => CULT[c].Folk == 0))
        {
            float Room(int q) { float d = 200f; foreach (int t in taken) d = Min(d, ProvDist(provs[t], provs[q])); return d / 200f * 2.2f; }
            int best = Best(Enumerable.Range(0, np).Where(q => !taken.Contains(q)), q => Suit(c, q) + Room(q));
            taken.Add(best); heap.Add((0f, best, c)); cost[best] = 0f; cul[best] = c;
        }
        var count = new int[16]; bool humans = (plan.Folks & 1) != 0; // without humans the other folks fill the whole land
        while (heap.Count > 0)
        {
            int k = 0; for (int i = 1; i < heap.Count; i++) if (heap[i].Cost < heap[k].Cost) k = i;
            var (d, q, c) = heap[k]; heap[k] = heap[^1]; heap.RemoveAt(heap.Count - 1);
            if (d > cost[q] || cul[q] != c) continue;
            count[c]++; int folk = CULT[c].Folk;
            if (humans && count[c] >= (folk == 0 ? np : (folk == 3 ? 10 : 7) * np / 184 + 1)) continue;
            foreach (var (b, dist, sea) in adj[q])
            {
                float step = dist * (sea ? 2.4f : 1f) * Max(2.6f - Suit(c, b), 0.35f) * (folk > 0 && humans ? 1.5f : 1f);
                if (d + step < cost[b]) { cost[b] = d + step; cul[b] = c; heap.Add((d + step, b, c)); }
            }
        }
        for (int q = 0; q < np; q++) { int c = cul[q] == 255 ? cul[Least(Enumerable.Range(0, np).Where(o => cul[o] != 255), o => ProvDist(provs[o], provs[q]))] : cul[q]; provs[q].culture = c; provs[q].faith = CULT[c].Faith; }
    }

    /// <summary>Realms start from a capital and grow, inside their own culture first.</summary>
    static List<int> FoundRealms(Rng r)
    {
        int np = provs.Count, wanted = Math.Clamp(plan.Realms, 2, Math.Min(MAXR - 8, np)); var own = new int[np]; Array.Fill(own, 255);
        var caps = new List<int>();
        var byCulture = new List<int>[16]; for (int c = 0; c < 16; c++) byCulture[c] = new();
        for (int q = 0; q < np; q++) byCulture[provs[q].culture].Add(q);
        var quota = new int[16];
        // a people without a realm of its own lives under its neighbours
        foreach (int c in Enumerable.Range(0, 16).Where(c => byCulture[c].Count > 0).OrderByDescending(c => byCulture[c].Count).Take(wanted)) quota[c] = 1;
        while (quota.Sum() < wanted)
            quota[Best(Enumerable.Range(0, 16).Where(c => quota[c] < byCulture[c].Count), c => (float)byCulture[c].Count / Math.Max(quota[c], 1))]++;

        for (int c = 0; c < 16; c++) for (int n = 0; n < quota[c]; n++)
        {
            int b = Best(byCulture[c].Where(q => !caps.Contains(q)), q =>
            {
                float d = 120f; foreach (int t in caps) d = Min(d, ProvDist(provs[t], provs[q]));
                return provs[q].land * 0.001f + d / 14f;
            });
            caps.Add(b); own[b] = realms.Count;
            var k = CULT[c];
            var x = new Realm
            {
                capital = b, name = b, culture = c, faith = k.Faith, gov = k.Gov, law = k.Gov == 1 ? 2 : k.Law, alive = true, tax = 0.1f, stability = 0.6f, legit = 0.7f,
                founded = -r.Below(3000) - 60, serf = (int)(k.Serf * 100f), tol = (int)(CREED[k.Faith].Tol * 100f), treasury = 60000f,
            };
            x.color = r.Next();
            x.id = realms.Count; realms.Add(x);
        }
        int holy = Least(Enumerable.Range(0, realms.Count).Where(i => realms[i].faith == 1), i => byCulture[realms[i].culture].Count);
        if (holy >= 0) { realms[holy].gov = 3; realms[holy].law = 2; }

        var push = realms.Select(_ => r.Range(0.6f, 1.7f)).ToArray();
        var size = new float[realms.Count]; Array.Fill(size, 1f);
        while (true)
        {
            float low = float.MaxValue; int take = -1, by = -1;
            for (int q = 0; q < np; q++)
            {
                int o = own[q]; if (o == 255) continue;
                foreach (var (b, d, sea) in adj[q])
                {
                    if (own[b] != 255) continue;
                    float s = size[o] / push[o] * 12f + ProvDist(provs[caps[o]], provs[b]) * 0.7f + d * (sea ? 0.9f : 0.3f)
                        + (provs[b].culture != realms[o].culture ? 90f : 0f);
                    if (s < low) { low = s; take = b; by = o; }
                }
            }
            if (take < 0) break;
            own[take] = by; size[by] += 1f;
        }
        for (int q = 0; q < np; q++)
        {
            if (own[q] == 255) own[q] = Least(Enumerable.Range(0, realms.Count), o => Sq(provs[caps[o]].x - provs[q].x) + Sq(provs[caps[o]].y - provs[q].y));
            provs[q].realm = provs[q].core = own[q];
        }
        return caps;
    }

    /// <summary>Place a city, perhaps a market town, and villages in every province. Returns how many people each should hold.</summary>
    static List<int> FoundSettlements(List<int>[] cells, List<int> caps, Rng r)
    {
        int np = provs.Count; var plan = new List<int>();
        float Pull(int q) => provs[q].land * (1f + provs[q].port * 0.5f) * (caps.Contains(q) ? 2.6f : 1f);
        var rank = Enumerable.Range(0, np).OrderByDescending(Pull).ToList();
        for (int q = 0; q < np; q++)
        {
            var v = provs[q]; v.s0 = setts.Count;
            float ppl = v.land / 1.22f; float rk = rank.IndexOf(q);
            float city = Max(Min(16500f * (target / 1e6f) / MathF.Pow(rk + 2f, 0.62f), ppl * 0.5f), 180f);
            float left = ppl - city; var sizes = new List<float> { city };
            if (left > 3000f) { float t = Clamp(left * r.Range(0.05f, 0.12f), 500f, 2600f); sizes.Add(t); left -= t; }
            while (left > 60f) { float t = 130f + 330f * r.F() * r.F(); t = Min(t + r.F() * 190f, left); sizes.Add(t); left -= t; }

            var used = new List<int>();
            for (int k = 0; k < sizes.Count; k++)
            {
                float z = sizes[k], top = -1e9f; int cell = cells[q][0];
                for (int tries = k == 0 ? 90 : 14; tries > 0; tries--)
                {
                    int i = cells[q][r.Below(cells[q].Count)];
                    float md = 1e9f; foreach (int u in used) { float dx = (float)(u % MW) - i % MW, dy = (float)(u / MW) - i / MW; md = Min(md, dx * dx + dy * dy); }
                    if (md < 2f) continue;
                    float sc = Min(geo.fert[i], 1.4f) * 2f + geo.river[i] * (k < 2 ? 0.9f : 0.2f) + (geo.SeaBeside(i, true) ? (k < 2 ? 1.6f : 0.3f) : 0f)
                        + MathF.Sqrt(Min(md, k == 1 ? 900f : 16f)) * 0.2f + r.F();
                    if (sc > top) { top = sc; cell = i; }
                }
                used.Add(cell);
                var x = new Sett { id = setts.Count, cell = cell, prov = q, name = setts.Count, founded = -r.Below(9000) - 240, link = v.s0, culture = v.culture, faith = v.faith };
                x.kind = z > 4200f ? 3 : z > 1100f ? 2 : z > 260f ? 1 : 0;
                if (k == 0 && x.kind < 2 && z > 450f) x.kind = 2;
                bool coast = geo.SeaBeside(cell, true);
                x.spec = k < 2 ? 0 : Specialty(v, geo.biome[cell], coast, r);
                if (z > 150f) x.bld |= B_CHURCH;
                if (x.kind >= 2) x.bld |= B_MARKET | B_MILL; else if (r.Chance(0.4f)) x.bld |= B_MILL;
                if (x.kind == 3) x.bld |= B_GUILD | B_HOSPITAL | B_CATHEDRAL;
                if (k == 0 && coast) x.bld |= B_PORT;
                if (x.spec == 2) x.bld |= B_MINE;
                if (k == 0 || r.Chance(0.09f)) x.bld |= B_CASTLE;
                if (r.Chance(0.05f)) x.bld |= B_ABBEY;
                if (x.kind == 3 && r.Chance(0.4f) || k == 0 && caps.Contains(q)) x.bld |= B_SCHOOL;
                if (x.kind == 3 && r.Chance(0.3f)) x.bld |= B_ARENA;
                if (CULT[x.culture].Folk == 2 || x.kind == 3 && r.Chance(0.12f)) if (x.kind >= 2) x.bld |= B_TOWER;
                x.walls = x.kind switch { 3 => 3, 2 => 1 + r.Below(2), _ => (x.bld & B_CASTLE) != 0 ? 1 : 0 };
                x.cap = z * 1.22f; plan.Add((int)z); setts.Add(x);
            }
            v.s1 = setts.Count; v.town = v.s0;
        }
        return plan;
    }

    static int Specialty(Prov v, byte b, bool coast, Rng r)
    {
        var e = v.endow;
        if (coast && r.Chance(0.42f)) return e[SALT] > 0.7f && r.Chance(0.16f) ? 5 : 1;
        if (e[IRON] > 0.6f && (b == HILL || b == MOUNTAIN || b == ASH || r.Chance(0.1f)) && r.Chance(0.4f)) return 2;
        if ((b == FOREST || b == TAIGA || b == ELDER) && r.Chance(0.24f)) return 3;
        if ((b == STEPPE || b == HILL || b == SCRUB) && r.Chance(0.45f)) return 4;
        return e[ALE] > 1.1f && r.Chance(0.09f) ? 6 : 0;
    }

    static void FindNeighbours()
    {
        near = new int[setts.Count][];
        for (int i = 0; i < setts.Count; i++)
        {
            int q = setts[i].prov, a = setts[i].cell; var c = new List<(int D, int S)>();
            foreach (int z in adj[q].Where(t => !t.Sea).Select(t => t.To).Prepend(q))
                for (int j = provs[z].s0; j < provs[z].s1; j++)
                {
                    if (j == i) continue;
                    int b = setts[j].cell, dx = a % MW - b % MW, dy = a / MW - b / MW;
                    c.Add((dx * dx + dy * dy, j));
                }
            c.Sort();
            near[i] = Enumerable.Range(0, 6).Select(k => k < c.Count ? c[k].S : provs[q].s0).ToArray();
        }
    }

    public static Person Blank() => new()
    {
        mother = NONE, father = NONE, spouse = NONE, child = NONE, sibf = NONE, sibm = NONE, friend = NONE, rival = NONE, lover = NONE,
        tid = NOTID, death = short.MaxValue, lastb = short.MinValue / 2, health = 75, mood = 55, flags = ALIVE,
    };
    public static int Add(in Person x)
    {
        if (peopleCount == people.Length) Array.Resize(ref people, people.Length * 5 / 4);
        people[peopleCount] = x; live.Add(peopleCount);
        return peopleCount++;
    }
    public static void LinkChild(int c, int mo, int fa)
    {
        ref var x = ref P(c); x.mother = mo; x.father = fa;
        if (mo != NONE) { ref var m = ref P(mo); x.sibm = m.child; m.child = c; if (m.kids < 255) m.kids++; }
        if (fa != NONE) { ref var f = ref P(fa); x.sibf = f.child; f.child = c; if (f.kids < 255) f.kids++; }
    }

    /// <summary>Abilities, looks and temperament: from the parents where they are known, otherwise from folk averages.</summary>
    public static void Endow(ref Person x, int mo, int fa)
    {
        var r = rng; var fo = FOLKATTR[x.folk];
        for (int k = 0; k < 12; k++)
        {
            float pop = 50f + fo[k];
            float mid = mo != NONE && fa != NONE ? ((float)P(mo).attr[k] + P(fa).attr[k]) * 0.5f
                : mo != NONE ? (P(mo).attr[k] + pop) * 0.5f : fa != NONE ? (P(fa).attr[k] + pop) * 0.5f : pop;
            var (h, sd) = mo == NONE && fa == NONE ? (1f, 16f) : k < 4 ? (0.62f, 12.5f) : (0.45f, 14f);
            float v = pop + (mid - pop) * h + r.Gauss() * sd;
            if (k == STR) v += x.Female ? -7f : 5f;
            x.attr[k] = (byte)Clamp(v, 1f, 100f);
        }
        // looks: 3 bits each of hair, eyes, skin, build and height
        int looks = 0;
        for (int k = 0; k < 5; k++)
        {
            int sh = k * 3, from = r.Below(10), v;
            if (from < 4 && mo != NONE) v = P(mo).looks >> sh & 7;
            else if (from < 8 && fa != NONE) v = P(fa).looks >> sh & 7;
            else
            {
                float w = CULT[x.culture].Warm;
                if (k == 0) { float top = w > 0.6f ? 2.2f : w > 0.4f ? 5f : 7.99f, u = r.F(); v = (int)((u * u * 0.6f + u * 0.4f) * top); }
                else if (k == 1) v = r.Below(5) + x.culture % 3 & 7;
                else if (k == 2) v = Math.Min((int)(w * 6f + r.F() * 1.8f), 7);
                else v = (int)Clamp(r.Gauss() * 1.4f + 3.5f, 0f, 7f);
            }
            looks |= v << sh;
        }
        x.looks = (ushort)looks;
        x.traits = DrawTraits(ref x, r);
        float gift = (mo != NONE && P(mo).Has(GIFTED) || fa != NONE && P(fa).Has(GIFTED) ? 0.16f : 0.0012f) * (x.folk == 2 ? 3f : 1f);
        if (r.Chance(gift)) x.Set(GIFTED);
    }
    /// <summary>The first 18 traits come in opposite pairs that follow an ability, high then low.</summary>
    static readonly int[] traitAbility = { BRA, KIN, HON, DIL, TEM, AMB, PIE, CHA, INT };
    /// <summary>Two to four marks of character out of 32, leaning towards the abilities.</summary>
    static uint DrawTraits(ref Person x, Rng r)
    {
        uint t = 0; int n = 2 + r.Below(3);
        for (int m = 0; m < n; m++) for (int tries = 0; tries < 8; tries++)
        {
            int k = r.Below(32); float lean = 0f;
            if (k < 18) { lean = x.attr[traitAbility[k / 2]] - 50f; if (k % 2 == 1) lean = -lean; }
            if ((t >> (k ^ 1) & 1) == 0 && (k >= 18 && r.Chance(0.35f) || r.F() * 45f < lean)) { t |= 1u << k; break; }
        }
        return t;
    }
    public static ushort LowSurname(int culture, int sett) { uint h = Hash2((uint)sett, (uint)rng.Below(26)); return (ushort)(culture * 3000 + h % 3000); }
    public static ushort NobleSurname(int culture) => (ushort)(50000 + culture * 180 + rng.Below(180));

    /// <summary>What a head of a household of each class owns at the start: money and land.</summary>
    public static (float Money, float Land) StartWealth(int cls, Rng r)
    {
        float l = MathF.Exp(r.Gauss() * 0.75f);
        return cls switch
        {
            THRALL => (5f * l, 0f), SERF => (110f * l, 0f), FREE => (240f * l, 420f * l), TOWN => (420f * l, 160f * l), PATRICIAN => (9000f * l, 9000f * l),
            CLERGY => (260f * l, 0f), GENTRY => (4200f * l, 14000f * l), _ => (26000f * l, 90000f * l),
        };
    }
    static void ChildhoodImmunity(ref Person x, float age, Rng r)
    {
        if (r.Chance(0.93f * Min(age / 12f, 1f))) x.immune |= 1 << SMALLPOX;
        if (r.Chance(0.95f * Min(age / 12f, 1f))) x.immune |= 1 << MEASLES;
    }

    /// <summary>Fill a settlement with families, oldest first, so that younger couples have living parents and siblings.</summary>
    static void Populate(int si, int n)
    {
        var r = rng; var st = setts[si]; int c = st.culture; var k = CULT[c]; int folk = k.Folk;
        int hh = (int)Max(n / 3.8f, 3f); bool town = st.kind >= 2;
        var elders = new List<int>(); // wives; the husband is found through her
        float slow = 1f / AGEING[folk];
        float Real(float body) => body < 18f ? body : 18f + (body - 18f) * slow;

        for (int h = 0; h < hh; h++)
        {
            float q = (h + r.F()) / hh;
            float ba = 19f + 59f * MathF.Pow(1f - q, 1.75f); // body age of the head, 78 down to 19, more of the young
            float ha = Real(ba), wa = Real(Max(ba - 1f - r.F() * 6f, 17f));
            int mix = c;
            if (r.Chance(town ? 0.12f : 0.02f)) { var near = adj[st.prov]; if (near.Count > 0) mix = provs[near[r.Below(near.Count)].To].culture; }
            int cls;
            if (h > hh / 12 && h % 61 == 0 || (st.bld & B_CASTLE) != 0 && h == hh / 8) cls = GENTRY;
            else if (town) { float x = r.F(); cls = x < 0.012f && st.kind == 3 ? NOBLE : x < 0.045f ? PATRICIAN : x < 0.9f ? TOWN : x < 0.93f ? THRALL : FREE; }
            else { float x = r.F(); cls = x < k.Serf ? SERF : x < 0.97f || k.Serf < 0.03f ? FREE : THRALL; }

            int MakeAdult(float age, bool female, int cls)
            {
                int pm = NONE;
                if (elders.Count > 0 && age < 58f * slow) for (int t = 0; t < 5; t++)
                {
                    int e = elders[r.Below(elders.Count)]; ref var me = ref P(e);
                    float d = -me.birth / 12f - age, bd = d < 18f ? d : 18f + (d - 18f) / slow;
                    if (bd > 17f && bd < 43f && me.culture == mix && me.kids < 9 && Math.Abs(me.cls - cls) <= 1 && !Children(e).Any(o => Math.Abs(P(o).birth + age * 12f + 6f) < 17f)) { pm = e; break; }
                }
                int pf = pm != NONE ? P(pm).spouse : NONE;
                var x = Blank(); if (female) x.Set(FEMALE);
                x.culture = (byte)mix; x.folk = CULT[mix].Folk; x.faith = CULT[mix].Faith;
                x.cls = pm != NONE && P(pm).cls != CLERGY ? P(pm).cls : (byte)cls;
                x.sett = x.home = (ushort)si; x.birth = (short)(-(int)(age * 12f) - r.Below(12)); x.name = (ushort)r.Next();
                x.surname = pf != NONE ? P(pf).surname : x.cls >= GENTRY ? NobleSurname(mix) : LowSurname(mix, si);
                var (money, land) = StartWealth(x.cls, r); x.wealth = money * (female ? 0.15f : 1f); x.land = female ? 0f : land;
                Endow(ref x, pm, pf);
                x.skill = (byte)(r.F() * 30f + Min(40f, Max(age - 14f, 0f) * 2f));
                x.learn = (byte)(x.cls >= PATRICIAN ? 25 + r.Below(35) : r.Below(12));
                if (r.Chance(x.cls switch { THRALL or SERF => 0.01f, FREE => 0.04f, TOWN => 0.2f, _ => 0.75f })) x.Set(LITERATE);
                x.arms = (byte)(female ? r.Below(10) : x.cls >= GENTRY ? 40 + r.Below(40) : 5 + r.Below(25));
                ChildhoodImmunity(ref x, age, r);
                int i = Add(x); if (pm != NONE || pf != NONE) LinkChild(i, pm, pf);
                return i;
            }
            int w = MakeAdult(wa, true, cls);
            int m = r.Chance(Clamp((ba - 40f) * 0.009f, 0.02f, 0.4f)) ? NONE : MakeAdult(ha, false, P(w).cls);
            if (m != NONE && !(P(m).father != NONE && P(m).father == P(w).father)) { P(w).spouse = m; P(m).spouse = w; }
            else P(w).Set(WIDOWED);

            // children still at home
            int hus = P(w).spouse; float body = P(w).Body, y = 18.5f;
            while (y < Min(body, 43f))
            {
                y += 0.9f + r.F() * 2.6f;
                float cb = (body - y) * (body - y > 18f ? slow : 1f); if (cb < 0f) break;
                float surv = cb < 1f ? 0.9f : cb < 5f ? 0.74f : cb < 15f ? 0.66f : 0.6f;
                surv *= y > 36f ? 0.55f : 1f;
                if (cb > 16f) surv *= Max(1f - (cb - 16f) / 7f, 0f);
                if (!r.Chance(surv)) continue;
                var x = Blank(); if (r.Chance(0.49f)) x.Set(FEMALE);
                ref var mum = ref P(w);
                x.culture = mum.culture; x.folk = mum.folk; x.faith = mum.faith; x.cls = mum.cls; x.sett = x.home = (ushort)si;
                x.birth = (short)(-(int)(cb * 12f) - r.Below(6)); x.name = (ushort)r.Next();
                x.surname = hus != NONE ? P(hus).surname : mum.surname;
                Endow(ref x, w, hus); if (x.cls >= PATRICIAN && cb > 8f) x.Set(LITERATE);
                ChildhoodImmunity(ref x, cb, r);
                LinkChild(Add(x), w, hus);
            }
            if (P(w).Body > 34f) elders.Add(w);
        }
    }
}
