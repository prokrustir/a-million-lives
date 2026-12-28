namespace Lives.Engine;

using static Defs;
using static Util;

// Things that come from outside the ordinary course of life: pestilence, beasts, witch hunts, new buildings and new teachings.
public static partial class Sim
{
    static void Wonders()
    {
        Outbreaks(); WildBeasts(); WitchHunt(); Build(); NewTeaching();
    }

    /// <summary>Sickness smoulders somewhere in the wide world and comes back by ship and road.</summary>
    static void Outbreaks()
    {
        var r = rng; int mon = Season; float k = target / 1e6f;
        void Seed(int d, float often)
        {
            for (int t = r.Round(often * k); t > 0; t--) { int s = r.Chance(0.7f) ? provs[r.Below(provs.Count)].town : r.Below(setts.Count); for (int n = 0; n < 3; n++) SeedIllness(s, d); }
        }
        Seed(SMALLPOX, 0.85f); Seed(MEASLES, 0.9f); Seed(FLU, mon < 3 || mon > 9 ? 1.3f : 0.2f); Seed(FLUX, mon > 4 && mon < 10 ? 2.6f : 0.7f); Seed(TYPHUS, 0.55f); Seed(GREY, 0.006f);
        if (month > plagueUntil) { if (r.Chance(0.0016f)) { plagueUntil = month + 30 + r.Below(50); plagueForce = r.Range(0.34f, 0.57f); if (r.Chance(0.3f)) { plagueForce = r.Range(0.6f, 0.74f); Event(E_DOOM, 3, 0); } } }
        else if (r.Chance(0.35f)) { var ports = provs.Where(v => v.port == 1).ToList(); int s = ports[r.Below(ports.Count)].town; for (int n = 0; n < 4; n++) SeedIllness(s, PLAGUE); }
    }

    /// <summary>Beasts: 1 dragon, 2 troll, 3 pack of ghouls, 4 dire wolves, 5 robber band, 6 a host of the dead, 7 a vampire. The strength of each:</summary>
    static readonly int[] might = { 0, 9, 4, 2, 3, 3, 5, 3 };
    static void WildBeasts()
    {
        var r = rng;
        if (r.Chance(0.10f) && beasts.Count < 14)
        {
            int s = r.Below(setts.Count); var z = setts[s];
            if (z.kind < 2 && z.menace == 0)
            {
                byte b = geo.biome[z.cell];
                int kind = r.Chance(0.05f) ? 1 : r.Chance(provs[z.prov].dev > 0.2f || z.anyrisk ? 0.3f : 0.05f) ? r.Chance(0.4f) ? VAMPIRE : RISEN : b is Geo.ASH or Geo.MARSH ? 2 + r.Below(2) : b is Geo.HILL or Geo.MOUNTAIN ? 2 : r.Chance(0.3f) ? 5 : 3 + r.Below(3);
                z.menace = kind; beasts.Add((s, kind, 0)); Event(E_BEAST, kind == 1 ? 3 : 1, s, kind);
            }
        }
        for (int k = 0; k < beasts.Count;)
        {
            var (s, kind, age) = beasts[k]; beasts[k] = (s, kind, age + 1); var z = setts[s]; int force = might[kind];
            bool over = age > 30 && r.Chance(0.08f) || z.menace == 0;
            for (int n = r.Round(force * 0.5f); n > 0; n--) { int v = Neighbour(s); if (v != NONE && !P(v).IsPlayer && r.Chance(0.5f)) Kill(v, C_BEAST); }
            if (kind == 1) provs[z.prov].dev = Min(provs[z.prov].dev + 0.03f, 0.8f);
            for (int n = 0; n < 3; n++)
            {
                int h = Neighbour(r.Chance(0.4f) ? s : near[s][r.Below(6)]); if (h == NONE) continue;
                ref var x = ref P(h); if (x.IsPlayer || x.occ is not (KNIGHT or ADVENTURER or SOLDIER or MAGE or LORD) || x.Body >= 50f || !r.Chance(0.4f)) continue;
                if (x.arms * 0.6f + x.attr[STR] * 0.2f + x.attr[BRA] * 0.2f + r.F() * 60f > 48f + force * 9f)
                {
                    x.Set(HERO); Note(h, M_BEAST, kind); x.rep = (sbyte)Math.Min(x.rep + 30, 127); x.wealth += 300f * force;
                    Event(E_SLAIN, kind == 1 ? 3 : 1, h, kind, s); over = true; break;
                }
                if (r.Chance(0.5f)) Kill(h, C_BEAST);
            }
            if (over) { z.menace = 0; beasts[k] = beasts[^1]; beasts.RemoveAt(beasts.Count - 1); } else k++;
        }
    }
    static void WitchHunt()
    {
        var r = rng; if (!r.Chance(0.25f)) return;
        int s = r.Below(setts.Count), n = 0; var z = setts[s];
        if (!r.Chance(CREED[z.faith].Witch * (0.35f + (1f - provs[z.prov].ration) + (z.anyrisk ? 0.4f : 0f)))) return;
        for (int t = 0; t < 60; t++)
        {
            int i = Neighbour(s); if (i == NONE) continue; ref var x = ref P(i); if (x.IsPlayer || x.title != 0) continue;
            if (x.occ == HEDGE || x.Has(GIFTED) || x.occ == MIDWIFE && r.Chance(0.1f) || x.Female && x.Body > 45f && r.Chance(0.02f)) { Kill(i, C_WITCH); n++; }
        }
        if (n > 0) Event(E_WITCH, 1, s, n);
    }

    static readonly (int Building, int People)[] works =
    {
        (B_CHURCH, 60), (B_MILL, 100), (B_MARKET, 900), (B_GUILD, 2500), (B_HOSPITAL, 2500), (B_SCHOOL, 3000), (B_CASTLE, 300), (B_ABBEY, 200), (B_CATHEDRAL, 5000), (B_ARENA, 6000), (B_TOWER, 7000),
    };
    /// <summary>Rich, settled places add to themselves.</summary>
    static void Build()
    {
        var r = rng; if (!r.Chance(0.35f)) return;
        int at = r.Below(provs.Count); var v = provs[at]; int s = r.Chance(0.6f) ? v.town : SomePlace(at); var z = setts[s]; var u = realms[v.realm];
        if (!(v.dev < 0.1f && v.ration > 0.97f && u.treasury > 15000f)) return;
        var c = works.Where(t => (z.bld & t.Building) == 0 && z.pop >= t.People).ToList();
        if (c.Count > 0) { int b = c[r.Below(c.Count)].Building; z.bld |= b; u.treasury -= 6000f; if (b >= B_CATHEDRAL || z.kind == 3) Event(E_BUILD, 1, s, b); }
        else if (z.walls < 5 && z.kind >= 2) { z.walls++; u.treasury -= 5000f; }
    }
    static void NewTeaching()
    {
        var r = rng; if (!r.Chance(0.0016f)) return;
        int f = NONE; for (int k = 9; k < 12 && f == NONE; k++) if (!live.Take(4000).Any(i => P(i).faith == k) && setts.TrueForAll(z => z.faithn[k] == 0)) f = k;
        if (f == NONE) return;
        var v = provs[r.Below(provs.Count)]; int town = v.town, par = setts[town].faith; faithParent[f] = par; CREED[f] = FirstCreeds[f];
        var c = new List<int> { town }; for (int k = 0; k < 8; k++) c.Add(v.s0 + r.Below(v.s1 - v.s0));
        foreach (int s in c) for (int k = resStart[s]; k < resStart[s + 1]; k++) { ref var x = ref P(residents[k]); if (x.Alive && x.faith == par && !x.IsPlayer && r.Chance(0.6f)) x.faith = (byte)f; }
        Event(E_HERESY, 2, f, par, town);
    }
}
