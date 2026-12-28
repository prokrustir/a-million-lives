namespace Lives.Play;

using static Lives.Engine.Defs;
using Lives.Engine;

/// <summary>A person the player has thought up, before they are born into the world.</summary>
public sealed class Draft
{
    public const int Ordinary = 50, Least = 10, Most = 95, Spare = 90;
    public string given = "", family = "";
    public bool female, parents = true;
    public int age = 20, culture = 2, cls = TOWN, occ = CARPENTER, faith = NONE, title, realm = NONE, sett = NONE, kind = -1;
    /// <summary>Hair, eyes, skin, build and height, each from 0 to 7.</summary>
    public int style;
    public int[] look = [2, 0, 1, 3, 4], attr = Enumerable.Repeat(Ordinary, 12).ToArray();
    public List<int> traits = new();
    public int Looks => look.Select((v, k) => v << k * 3).Sum();
    /// <summary>What is left to give to the abilities.</summary>
    public int Left => Spare - attr.Sum() + 12 * Ordinary;
}

// A person of the player's own making, given a place, a family and a past.
public static partial class Game
{
    public const int FirstClan = 52900;
    /// <summary>The callings open to each rank of society.</summary>
    public static int[] CallingsOf(int cls) => cls switch
    {
        THRALL => [THRALLW, SERVANT], SERF => [FARMER, HERDER, WOODCUTTER, FISHER, MINER, SMITH, WEAVER, SERVANT, LABOURER], FREE => [FARMER, HERDER, HUNTER, FISHER, WOODCUTTER, MINER, MILLER, BREWER, SMITH, WEAVER, LABOURER, SOLDIER, SAILOR, MIDWIFE, HEDGE, MINSTREL, THIEF, OUTLAW, BEGGAR],
        TOWN => [CARPENTER, SMITH, BAKER, BREWER, BUTCHER, TAILOR, WEAVER, MASON, POTTER, MERCHANT, PEDLAR, INNKEEPER, SAILOR, SOLDIER, GUARD, SERVANT, SCRIBE, SCHOLAR, PHYSICIAN, APOTHECARY, MIDWIFE, MAGE, MINSTREL, JEWELLER, ARMOURER, THIEF, ADVENTURER],
        PATRICIAN => [MERCHANT, BANKER, SCHOLAR, PHYSICIAN, JEWELLER, SHIPWRIGHT], CLERGY => [PRIEST, MONK, BISHOP], GENTRY => [KNIGHT, COURTIER, STEWARD, SCHOLAR, SOLDIER, ADVENTURER], _ => [COURTIER, KNIGHT, SCHOLAR],
    };
    /// <summary>A draft drawn by chance.</summary>
    public static Draft DrawDraft()
    {
        var here = Sim.setts.GroupBy(s => s.culture).Select(g => g.Key).ToList(); var d = new Draft { female = Chance(0.5), age = Between(16, 32), culture = PickOf(here), cls = Pick(SERF, FREE, FREE, TOWN, TOWN, TOWN, PATRICIAN, CLERGY, GENTRY, GENTRY, NOBLE) };
        d.occ = PickOf(CallingsOf(d.cls)); d.look = Enumerable.Range(0, 5).Select(_ => Between(0, 7)).ToArray(); d.look[2] = SkinOf(d.culture); d.traits = [Between(0, 31)]; d.style = Between(1, 10) | Between(1, 9) << 4;
        for (int k = 0; k < 12; k++) { int a = Between(0, 11), b = Between(0, 11), n = Between(1, 3) * 5; d.attr[a] = Math.Min(80, d.attr[a] + n); d.attr[b] = Math.Max(25, d.attr[b] - n); }
        while (d.Left >= 5) d.attr[Between(0, 11)] += 5; return d;
    }
    /// <summary>The shade of skin most common among a people.</summary>
    public static int SkinOf(int culture) { int i = Sim.live.FirstOrDefault(i => P(i).culture == culture && Chance(0.2), Sim.live[0]); return P(i).looks >> 6 & 7; }

    /// <summary>Bring the drafted person into the world, and return their number.</summary>
    public static int Make(Draft d)
    {
        int folk = CULT[d.culture].Folk; double real = d.age < 18 ? d.age : 18 + (d.age - 18) / AGEING[folk]; int birth = Month() - (int)(real * 12) - Between(0, 11);
        // a couple whose child this could be: of the same people and rank, and of an age for it
        int mother = NONE, father = NONE; double best = double.MinValue;
        if (d.parents) foreach (int w in Sim.live)
        {
            ref var x = ref Sim.people[w]; if (!x.Alive || !x.Female || x.culture != d.culture || x.spouse == NONE || x.kids > 9 || x.IsPlayer || !Alive(x.spouse) || P(x.spouse).folk != folk || x.title > 0 && d.title == 0) continue;
            double then = (birth - x.birth) / 12.0, body = then < 18 ? then : 18 + (then - 18) * AGEING[folk]; if (body is < 17 or > 43) continue;
            var v = Sim.provs[Sim.setts[x.sett].prov]; if (d.realm != NONE && v.realm != d.realm || d.sett != NONE && x.sett != d.sett) continue;
            int kin = x.cls == CLERGY ? TOWN : x.cls, want = d.cls == CLERGY ? TOWN : d.cls; double fit = -Math.Abs(kin - want) * 10 + (d.kind < 0 || Sim.setts[x.sett].kind == d.kind ? 6 : 0) + Rnd() * 4;
            if ((kin >= GENTRY) != (want >= GENTRY) || (kin == THRALL) != (want == THRALL) || fit <= best || Children(w).Any(c => Math.Abs(P(c).birth - birth) < 10)) continue;
            best = fit; mother = w; father = x.spouse;
        }
        int s = d.sett != NONE ? d.sett : mother != NONE ? P(mother).sett : NONE;
        if (s == NONE)
        {
            var may = Sim.setts.Where(z => z.pop > 0 && (d.realm == NONE || Sim.provs[z.prov].realm == d.realm) && (d.kind < 0 || z.kind == d.kind)).ToList(); var own = may.Where(z => z.culture == d.culture).ToList();
            s = own.Count > 0 ? PickOf(own).id : may.Count > 0 ? PickOf(may).id : Sim.setts[0].id;
        }
        var n = Sim.Blank(); if (d.female) n.Set(FEMALE); n.culture = (byte)d.culture; n.folk = (byte)folk; n.cls = (byte)d.cls; n.sett = n.home = (ushort)s; n.birth = (short)birth; n.name = (ushort)dice.Next(65536);
        n.faith = (byte)(d.faith != NONE ? d.faith : mother != NONE ? P(mother).faith : S(s).faith); n.surname = father != NONE ? (ushort)P(father).surname : d.cls >= GENTRY ? Sim.NobleSurname(d.culture) : Sim.LowSurname(d.culture, s);
        Sim.Endow(ref n, mother, father); n.looks = (ushort)(d.Looks | n.looks & 0x8000); for (int k = 0; k < 12; k++) n.attr[k] = (byte)d.attr[k];
        n.traits = 0; foreach (int t in d.traits) n.traits |= 1u << t; n.health = 85; n.mood = 62; n.immune |= 1 << SMALLPOX | 1 << MEASLES;
        bool grown = d.age >= 14; double years = Math.Max(0, d.age - 14); n.occ = (byte)(grown ? d.occ : CHILD); var (money, land) = Sim.StartWealth(d.cls, Sim.rng); if (grown) { n.wealth = money; n.land = land; }
        n.skill = (byte)Math.Min(70, 10 + years * 2.2 + d.attr[DIL] * 0.1); n.arms = (byte)(d.occ is SOLDIER or KNIGHT or GUARD or ADVENTURER or OUTLAW ? 35 + Math.Min(30, years * 2) : d.cls >= GENTRY && !d.female ? 30 : 12); n.learn = (byte)(d.cls >= PATRICIAN || d.occ is SCHOLAR or SCRIBE or PHYSICIAN or MAGE or APOTHECARY ? 35 + d.attr[INT] / 5 : 8);
        if (!grown) n.skill = 0; if (n.learn > 14) n.Set(LITERATE); if (d.occ is MAGE or HEDGE) n.Set(GIFTED);
        if (grown && d.cls == CLERGY && CELIBATE(n.faith)) n.Set(VOW); if (d.occ == OUTLAW) n.Set(WANTED);
        int id = Sim.Add(n); if (mother != NONE) Sim.LinkChild(id, mother, father); Slot(id, mother, father);
        if (d.family.Trim() != "") { int free = FirstClan; while (clans.ContainsKey(free)) free++; clans[free] = d.family.Trim() is { Length: > 24 } l ? l[..24] : d.family.Trim(); P(id).surname = free; }
        if (d.style != 0) styles[id] = d.style;
        if (d.title > 0 && grown)
        {
            var v = S(s).prov; if (d.title == 1) { int z = Sim.PlacesOf(v).Where(z => z != V(v).town).DefaultIfEmpty(V(v).town).MaxBy(z => S(z).id == s ? 1e9 : S(z).pop); Sim.GiveSett(z, id); P(id).sett = z; }
            else if (d.title == 2) { Sim.GiveProv(v, id); P(id).sett = V(v).town; } else { int r = d.realm != NONE ? d.realm : V(v).realm; Sim.Crown(r, id); P(id).sett = V(R(r).capital).town; }
            P(id).wealth = Math.Max(P(id).wealth, 25000);
        }
        Sim.Reindex(); return id;
    }
    /// <summary>LinkChild puts a child first, as the youngest. An older one belongs further along the chain.</summary>
    static void Slot(int id, int mother, int father)
    {
        foreach (bool f in new[] { true, false })
        {
            int who = f ? mother : father; if (who == NONE) continue; var l = Sim.Children(who).OrderByDescending(c => Sim.people[c].birth).ToList(); Sim.people[who].child = l[0];
            for (int k = 0; k < l.Count; k++) { int next = k + 1 < l.Count ? l[k + 1] : NONE; if (f) Sim.people[l[k]].sibm = next; else Sim.people[l[k]].sibf = next; }
        }
    }
    /// <summary>Make the drafted person and take up their life.</summary>
    public static void LiveAs(Draft d) { if (G != null) Leave(); var n = d.given.Trim(); NewLife(Make(d), null, n.Length > 24 ? n[..24] : n); }
}
