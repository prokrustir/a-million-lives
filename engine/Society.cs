namespace Lives.Engine;

using static Defs;
using static Util;

// Company, courtship and quarrels; the choice of a trade; and what each birthday brings.
public static partial class Sim
{
    static int Standing(int cls) => cls switch { THRALL => 0, SERF => 1, FREE => 2, TOWN => 2, PATRICIAN => 4, CLERGY => 3, GENTRY => 5, _ => 6 };

    /// <summary>Would this woman take this man?</summary>
    static bool Acceptable(int f, int m)
    {
        ref var x = ref P(f); ref var y = ref P(m);
        if (x.folk != y.folk || !y.Alive || !x.Alive || y.spouse != NONE || x.spouse != NONE || x.Has(VOW | JAILED | PLAYER) || y.Has(VOW | JAILED | PLAYER) || Kin(f, m)) return false;
        var r = rng; float a = x.Body, b = y.Body;
        if (b < 17f || b - a > 9f + r.F() * 16f || a - b > 4f + r.F() * 5f) return false;
        if (Math.Abs(Standing(x.cls) - Standing(y.cls)) > 1 && !r.Chance(0.05f)) return false;
        if (x.faith != y.faith && !r.Chance(CREED[x.faith].Tol * 0.5f)) return false;
        if (y.occ == BEGGAR && !r.Chance(0.1f)) return false;
        // a match needs a livelihood
        if (y.cls <= TOWN && y.wealth < 25f && !r.Chance(0.45f)) return false;
        return Affinity(f, m) + (int)(r.F() * 50f) > 14;
    }

    /// <summary>Women of marrying age look over the unmarried men nearby. Returns true when there is a wedding.</summary>
    static bool Courtship(int i, float body)
    {
        ref var x = ref P(i); var r = rng; var k = CULT[x.culture];
        float ready = k.Folk == 0 ? k.Wed : 18f + (k.Wed - 18f) * AGEING[k.Folk];
        var v = ProvOf(x.sett); float land = 1.15f * Clamp(MathF.Sqrt(v.land * 0.8f / Math.Max(v.pop, 1)), 0.9f, 1.7f) - (1f - v.ration) * 2f;
        if (body <= ready - 3f || !r.Chance((body > ready ? 0.16f : 0.035f) * land * (x.Has(WIDOWED) ? 0.45f : 1f))) return false;
        for (int t = 0; t < 3; t++)
        {
            int s = t < 2 ? x.sett : near[x.sett][r.Below(6)];
            var l = x.cls >= GENTRY ? nobleMen : singleMen[s]; if (l.Count == 0) continue;
            int m = l[r.Below(l.Count)]; if (Acceptable(i, m)) { Wed(i, m); return true; }
        }
        return false;
    }

    /// <summary>Everyone meets someone now and then: friends, enemies, lovers, thieves.</summary>
    static void Social(int i, float body)
    {
        ref var x = ref P(i); var r = rng;
        if (x.Female && x.spouse == NONE && !x.Has(VOW) && body < 46f && Courtship(i, body)) return;
        if (!r.Chance(0.07f)) return;
        int o = x.lover != NONE && r.Chance(0.3f) ? x.lover : Neighbour(x.sett); if (o == NONE || o == i) return;
        ref var y = ref P(o); if (y.Body < 14f || y.IsPlayer) return;
        int a = Affinity(i, o) + (int)(r.Gauss() * 12f);
        if (a > 22 && x.friend == NONE) { x.friend = o; Note(i, M_FRIEND, x.sett); x.AddMood(6); if (y.friend == NONE) y.friend = i; }
        else if (a < -26 && x.rival == NONE)
        {
            x.rival = o; Note(i, M_ENEMY, x.sett);
            if (y.rival == NONE) { y.rival = i; Note(o, M_ENEMY, x.sett); }
            if (x.friend == o) x.friend = NONE;
            if (y.friend == i) y.friend = NONE;
        }
        // love, wise or not
        if (a > 16 && x.Female != y.Female && x.lover == NONE && y.lover == NONE && x.folk == y.folk && !Kin(i, o) && x.spouse != o && MathF.Abs(body - y.Body) < 12f && body < 50f)
        {
            float pr = x.spouse == NONE && y.spouse == NONE ? 0.35f : x.mood < 40 || (x.traits >> 5 & 1) == 1 ? 0.05f : 0.012f;
            if (r.Chance(pr) && !x.Has(VOW) && !y.Has(VOW))
            {
                x.lover = o; y.lover = i; x.AddMood(10);
                Note(i, M_LOVE, x.spouse != NONE ? 1 : 0); Note(o, M_LOVE, y.spouse != NONE ? 1 : 0);
            }
        }
        else if (x.lover == o && x.spouse == NONE && y.spouse == NONE && x.folk == y.folk && r.Chance(0.35f)
            && !x.Has(VOW | JAILED | PLAYER) && !y.Has(VOW | JAILED | PLAYER) && !Kin(i, o)) Wed(i, o);
        else if (x.lover != NONE && r.Chance(0.12f))
        {
            int l = x.lover; x.lover = NONE; Note(i, M_HEART, 0);
            if (P(l).lover == i) { P(l).lover = NONE; Note(l, M_HEART, 1); }
        }
        if (x.rival != NONE && P(x.rival).Alive && x.attr[TEM] > 55 && r.Chance(0.05f) && !P(x.rival).IsPlayer) Quarrel(i);
        if (x.occ is THIEF or OUTLAW && r.Chance(0.8f)) Steal(i, o);
    }

    static void Quarrel(int i)
    {
        ref var x = ref P(i); int v = x.rival; ref var z = ref P(v); var r = rng; if (z.sett != x.sett) return;
        bool duel = x.cls >= GENTRY && z.cls >= GENTRY;
        float mine = x.arms + (float)x.attr[STR] + r.F() * 80f, theirs = z.arms + (float)z.attr[STR] + r.F() * 80f;
        var (lose, by) = mine > theirs ? (v, i) : (i, v); bool big = P(lose).title >= 2;
        Kill(lose, duel ? C_DUEL : C_MURDER); if (big) Event(E_MURDER, 2, lose, by);
        ref var w = ref P(by);
        if (!duel && r.Chance(0.5f)) { if (r.Chance(0.6f)) TryKill(by, C_EXEC); else { w.Set(WANTED); w.occ = OUTLAW; } }
        w.rival = NONE; if (w.Alive) Note(by, M_KILL, duel ? 1 : 0);
    }
    static void Steal(int i, int o)
    {
        ref var x = ref P(i); ref var y = ref P(o); var r = rng; var st = setts[x.sett];
        float take = Min(y.wealth * 0.08f, 300f); y.wealth -= take; x.wealth += take; if (take > 60f) Note(o, M_THEFT, (int)(take / 10f));
        float guard = (float)st.occn[GUARD] / Math.Max(st.pop, 1);
        if (!r.Chance(0.06f + guard * 4f)) return;
        x.rep = I8(x.rep - 20); float k = r.F();
        if (k < 0.3f) TryKill(i, C_EXEC);
        else if (k < 0.5f) { x.cond |= MAIMED; x.occ = BEGGAR; Note(i, M_COURT, 1); }
        else { x.occ = LABOURER; Note(i, M_COURT, 0); }
    }

    /// <summary>What a settlement of each kind needs of a trade, as a share of its working people.</summary>
    static float Needs(int kind, int spec, int o, bool sick)
    {
        bool t = kind >= 2, city = kind == 3;
        return o switch
        {
            FARMER => city ? 0.10f : t ? 0.24f : spec switch { 0 => 0.78f, 1 => 0.38f, 2 => 0.36f, 3 => 0.42f, 4 => 0.36f, 5 => 0.36f, _ => 0.52f },
            HERDER => t ? 0.02f : spec == 4 ? 0.46f : 0.085f,
            FISHER => spec == 1 ? 0.40f : t ? 0.02f : 0.002f,
            WOODCUTTER => spec == 3 ? 0.32f : t ? 0.004f : 0.014f,
            MINER => spec == 2 ? 0.44f : 0f,
            SALTER => spec == 5 ? 0.42f : 0f,
            HUNTER => spec == 3 ? 0.05f : t ? 0f : 0.006f,
            MILLER => t ? 0.008f : 0.007f, BAKER => t ? 0.030f : 0f, BREWER => spec == 6 ? 0.26f : t ? 0.040f : 0.012f,
            SMITH => t ? 0.040f : 0.013f, CARPENTER => t ? 0.034f : 0.007f, MASON => t ? 0.024f : 0.001f,
            WEAVER => t ? 0.135f : 0.022f, TAILOR => t ? 0.034f : 0f, TANNER => t ? 0.022f : 0.002f, POTTER => t ? 0.014f : 0.002f,
            BUTCHER => t ? 0.020f : 0f, MERCHANT => city ? 0.035f : t ? 0.026f : 0f, PEDLAR => 0.006f,
            INNKEEPER => t ? 0.014f : 0.003f, SAILOR => t ? 0.025f : spec == 1 ? 0.05f : 0f, SERVANT => t ? 0.085f : 0.018f, LABOURER => t ? 0.12f : 0.045f,
            SOLDIER => t ? 0.022f : 0.001f, GUARD => t ? 0.018f : 0.0015f,
            PRIEST => t ? 0.010f : 0.005f, SCHOLAR => city ? 0.004f : t ? 0.001f : 0f, SCRIBE => t ? 0.010f : 0f, PHYSICIAN => t ? 0.004f : 0f,
            APOTHECARY => t ? 0.004f : 0f, MIDWIFE => 0.004f, MINSTREL => t ? 0.004f : 0.0005f,
            JEWELLER => city ? 0.016f : t ? 0.007f : 0f, ARMOURER => city ? 0.010f : t ? 0.005f : 0f, BANKER => city ? 0.002f : 0f, STEWARD => 0.003f,
            SHIPWRIGHT => t ? 0.008f : 0f, GRAVEDIGGER => sick ? 0.006f : 0.0015f, EXECUTIONER => city ? 0.0003f : 0f,
            THIEF => t ? 0.006f : 0.001f, BEGGAR => t ? 0.008f : 0.001f, HEDGE => 0.0008f, _ => 0f,
        };
    }
    /// <summary>How open each trade is to women, before the customs of the culture.</summary>
    static float WomensShare(int o) => o switch
    {
        FARMER => 0.75f, HERDER => 0.5f, WEAVER => 2f, BREWER => 1.4f, SERVANT => 1.8f, MIDWIFE => 8f, INNKEEPER => 0.7f, TAILOR => 1f, BAKER => 0.5f, PEDLAR => 0.5f,
        HEDGE => 2f, BEGGAR => 1f, FISHER => 0.25f, LABOURER => 0.5f, APOTHECARY => 0.5f, SALTER => 0.5f, MINSTREL => 0.6f, THIEF => 0.4f, MERCHANT => 0.2f, _ => 0.03f,
    };
    static bool SerfMay(int o) => o is FARMER or HERDER or FISHER or WOODCUTTER or MINER or MILLER or SMITH or WEAVER or SERVANT or LABOURER or BREWER or SALTER or CARPENTER or MIDWIFE or HEDGE;
    static float Cube(float v) => v * v * v;

    /// <summary>Find a person work: by birth, gift or vow, or else what the place needs, what pays, and what a parent did.</summary>
    public static void ChooseWork(int i)
    {
        ref var x = ref P(i); var st = setts[x.sett]; int old = x.occ, now = PickWork(ref x, st);
        if (now == old) return;
        x.occ = (byte)now; Note(i, M_WORK, now); if (st.occn[old] > 0) st.occn[old]--; st.occn[now]++;
        x.skill = old != CHILD && old != SQUIRE ? (byte)(x.skill / 3 + 8) : (byte)(8f + x.attr[INT] * 0.12f);
        if (now is PRIEST or MONK or BISHOP)
        {
            if (x.cls < GENTRY) x.cls = CLERGY;
            if (CREED[x.faith].Celib && x.spouse == NONE) x.Set(VOW);
            if (rng.Chance(0.8f)) x.Set(LITERATE);
        }
    }
    static int PickWork(ref Person x, Sett st)
    {
        var r = rng; bool fem = x.Female; var k = CULT[x.culture];
        if (x.title > 0) return x.title == 3 ? RULER : LORD;
        if (x.cls == THRALL) return r.Chance(0.55f) ? THRALLW : SERVANT;
        if (x.Has(GIFTED) && r.Chance(0.6f)) return CREED[st.faith].Witch > 0.5f && x.cls < TOWN ? HEDGE : MAGE;
        if (x.cls >= GENTRY)
        {
            float q = r.F(); bool celib = CREED[x.faith].Celib;
            if (fem) { if (q < 0.12f && celib) { x.Set(VOW); return MONK; } return COURTIER; }
            if (q < 0.17f && x.attr[PIE] > 45) { if (celib) x.Set(VOW); return r.Chance(0.25f) ? BISHOP : PRIEST; }
            return q < 0.62f ? (x.Body < 19f ? SQUIRE : KNIGHT) : q < 0.7f ? SCHOLAR : COURTIER;
        }
        if (x.attr[PIE] > 62 && r.Chance((st.bld & B_ABBEY) != 0 ? 0.10f : 0.022f)) { x.Set(VOW); return MONK; }
        if (fem && x.spouse != NONE && r.Chance(Max(0.62f - k.Women * 0.5f, 0.05f))) return HOMEMAKER;

        var pv = provs[st.prov]; float adults = st.pop * 0.54f, wage = Max(pv.wage, 1f), sum = 0f;
        int parent = fem ? x.mother : x.father, trade = parent != NONE ? P(parent).occ : 0;
        Span<float> wt = stackalloc float[NOCC]; wt.Clear();
        for (int o = 1; o < NOCC; o++)
        {
            float t = Needs(st.kind, st.spec, o, st.anyrisk); if (t == 0f || x.cls == SERF && !SerfMay(o)) continue;
            float want = t * adults * MathF.Pow(Clamp(pv.inc[o] / wage, 0.35f, 2.6f), 0.8f);
            if (o == FARMER) want *= MathF.Sqrt(Clamp(pv.price[GRAIN] / BASE[GRAIN], 0.6f, 2.5f));
            float q = Max(want - st.occn[o], 0f) + want * 0.06f;
            if (fem) q *= WomensShare(o) * k.Women * 1.6f;
            if (o == trade) q *= 3.5f;
            q *= o switch
            {
                PRIEST => Cube(x.attr[PIE] / 45f) * (fem && !CREED[x.faith].Women ? 0f : 1f),
                SCHOLAR or SCRIBE or PHYSICIAN or BANKER => Cube(x.attr[INT] / 50f) * (x.Has(LITERATE) ? 3f : 0.1f),
                SOLDIER or GUARD => Sq(x.attr[BRA] / 50f),
                THIEF => Max(1.6f - x.attr[HON] / 50f, 0.02f),
                MERCHANT => x.attr[CHA] / 50f,
                MINER or MASON or LABOURER => 0.4f + x.attr[STR] / 85f,
                MINSTREL => Cube(x.attr[CHA] / 50f),
                _ => 1f,
            };
            wt[o] = q; sum += q;
        }
        if (sum <= 0f) return LABOURER;
        float at = r.F() * sum; for (int o = 1; o < NOCC; o++) { at -= wt[o]; if (at <= 0f) return o; }
        return 1;
    }

    /// <summary>Everything that is settled once a year, on a person's birthday.</summary>
    static void Yearly(int i, float body)
    {
        ref var x = ref P(i); var r = rng; var st = setts[x.sett]; var pv = provs[st.prov]; int age = x.Age; bool town = st.kind >= 2;
        if (age >= 7 && age < 14)
        {
            float l = x.cls switch { NOBLE => 7f, GENTRY or PATRICIAN => 5.5f, TOWN => 1.6f, _ => 0.35f } + ((st.bld & B_SCHOOL) != 0 ? 1.2f : 0f);
            x.learn = (byte)Min(x.learn + l * r.F() * 1.6f * x.attr[INT] / 50f, 100f);
            if (x.learn > 14) { if (!x.Has(LITERATE)) Note(i, M_READ, 0); x.Set(LITERATE); }
            if (x.cls >= GENTRY && !x.Female) x.arms = (byte)Math.Min(x.arms + 4 + r.Below(4), 60);
            return;
        }
        if (body < 14f) return;
        if (x.occ == CHILD) { ChooseWork(i); return; }
        if (x.occ == SQUIRE && body > 20f) { x.occ = KNIGHT; Note(i, M_WORK, KNIGHT); x.arms = (byte)Math.Min(x.arms + 8, 90); }
        // practice makes perfect, age dulls it
        if (body < 55f) { if (x.skill < 95 && r.F() * 100f < 95f - x.skill) x.skill += (byte)(x.attr[DIL] > 60 ? 2 : 1); } else if (x.skill > 10) x.skill--;
        if (x.occ is SOLDIER or KNIGHT or GUARD or ADVENTURER or OUTLAW && x.arms < 95) x.arms += (byte)r.Below(3);
        if (x.occ is SCHOLAR or PRIEST or MONK or SCRIBE or MAGE or PHYSICIAN && x.learn < 97) x.learn += (byte)r.Below(3);

        int was = x.cond;
        if (r.Chance(town ? 0.0022f : 0.0009f)) x.cond |= CONSUMPTIVE;
        if (r.Chance(0.00022f)) x.cond |= LEPER;
        if (r.Chance(0.0006f)) x.cond |= (byte)(r.Below(4) switch { 0 => BLIND, 1 => LAME, 2 => MAIMED, _ => MAD });
        if (geo.biome[st.cell] == Geo.MARSH && r.Chance(0.25f)) { x.ill = AGUE; x.illm = 3; }
        if (x.Female && body < 30f && r.Chance(0.003f)) x.cond |= BARREN;
        int hurt = was ^ x.cond; if (hurt != 0 && (hurt & BARREN) == 0) Note(i, M_HURT, hurt);
        if (pv.ration < 0.8f && x.cls < GENTRY) Note(i, M_HUNGER, 0);

        if (x.mood < 55) x.mood += 5; else if (x.mood > 65) x.mood -= 3;
        if (x.mood < 8 && r.Chance(0.02f)) { Kill(i, C_GRIEF); return; }
        if (x.Has(JAILED) && r.Chance(0.5f)) x.Clear(JAILED);
        if (body > 63f && x.title == 0 && x.occ != RETIRED && x.cls != CLERGY && r.Chance(0.16f)) { x.occ = RETIRED; Note(i, M_WORK, RETIRED); }
        if (x.title > 0) return;

        bool poor = x.wealth < 30f && x.cls <= TOWN;
        if (x.occ != RETIRED && x.cls != CLERGY && x.cls < GENTRY
            && r.Chance(x.occ is BEGGAR or OUTLAW ? 0.22f : x.occ == HOMEMAKER && x.spouse == NONE ? 0.6f : poor ? 0.07f : 0.018f)) ChooseWork(i);
        if (x.occ == KNIGHT && x.spouse == NONE && x.attr[BRA] > 60 && r.Chance(0.02f)
            || x.cls <= TOWN && x.attr[BRA] > 78 && x.attr[AMB] > 60 && body < 30f && r.Chance(0.02f)) { x.occ = ADVENTURER; Note(i, M_WORK, ADVENTURER); }
        RiseOrFall(i, ref x, st, pv);
        if (!x.Female || x.spouse == NONE) Wander(i, ref x, st, pv, body);

        // faith: neighbours, preachers and the law of the land all pull
        int prayed = x.faith, sf = setts[x.sett].faith; var realm = realms[pv.realm]; float strict = 1f - realm.tol / 100f;
        if (x.faith != sf && r.Chance(0.022f + CREED[x.faith].Tol * 0.02f)) x.faith = (byte)sf;
        else if (x.faith != realm.faith && x.cls != CLERGY && r.Chance((0.004f + strict * 0.02f) * Max(1.2f - x.attr[PIE] / 90f, 0.05f))) x.faith = (byte)realm.faith;
        if (prayed != x.faith) Note(i, M_FAITH, x.faith);
        if (x.culture != st.culture && CULT[st.culture].Folk == x.folk && age < 30 && r.Chance(0.015f)) x.culture = (byte)st.culture;
    }

    static int Rank(int cls) => cls switch { CLERGY => 3, FREE => 2, TOWN => 3, PATRICIAN => 4, _ => cls };
    static void RiseOrFall(int i, ref Person x, Sett st, Prov pv)
    {
        var r = rng; bool town = st.kind >= 2; int stood = x.cls;
        switch (x.cls)
        {
            case THRALL: if (r.Chance(0.010f)) { x.cls = FREE; ChooseWork(i); } break;
            case SERF:
                float scarce = Clamp(1.25f - pv.pop / (pv.land * 0.82f), 0.05f, 0.9f); // when hands are few, lords must let people go
                if (r.Chance(0.0045f * scarce * 4f * (1.4f - realms[pv.realm].serf / 100f)) || x.wealth > 900f && r.Chance(0.25f)) { x.wealth *= 0.6f; x.cls = FREE; }
                break;
            case FREE:
                if (town && r.Chance(0.12f)) x.cls = TOWN;
                else if (x.wealth < 6f && realms[pv.realm].serf > 20 && !town && r.Chance(0.02f)) { x.cls = SERF; x.land = 0f; }
                else if (x.wealth > 700f && r.Chance(0.2f)) { float b = x.wealth * 0.4f; x.wealth -= b; x.land += b; }
                break;
            case TOWN:
                if (x.wealth + x.land > 5500f && r.Chance(0.12f)) x.cls = PATRICIAN; else if (!town && r.Chance(0.2f)) x.cls = FREE;
                break;
            case PATRICIAN:
                if (x.wealth + x.land < 1800f && r.Chance(0.2f)) x.cls = TOWN;
                else if (x.wealth > 60000f && r.Chance(0.02f)) { x.cls = GENTRY; Event(E_ENNOBLE, 0, i); }
                else if (r.Chance(0.15f)) { float b = x.wealth * 0.25f; x.wealth -= b; x.land += b; }
                break;
            case GENTRY: if (x.wealth < 250f && x.land < 2500f && r.Chance(0.12f)) x.cls = FREE; break;
        }
        if (stood != x.cls) Note(i, Rank(x.cls) > Rank(stood) ? M_RISE : M_FALL, x.cls | stood << 4);
    }

    /// <summary>Moving: to market towns, away from hunger and war, or for love of the road.</summary>
    static void Wander(int i, ref Person x, Sett st, Prov pv, float body)
    {
        var r = rng; int here = x.sett;
        float bad = (1f - pv.ration) * 0.5f + pv.dev * 0.12f + st.unrest * 0.02f + (st.menace > 0 ? 0.03f : 0f) + (st.pop > st.cap * 1.15f ? 0.02f : 0f);
        float go = (x.spouse == NONE ? 0.03f : 0.008f) * (x.cls == SERF ? 0.35f : x.cls == THRALL ? 0f : 1f) * (body > 40f ? 0.3f : 1f) + bad * (x.cls == SERF ? 0.5f : 1f);
        if (!r.Chance(go)) return;
        float top = 0f; int best = here;
        for (int t = 0; t < 5; t++)
        {
            int c;
            if (t < 2) c = pv.town;
            else if (t < 4) c = near[here][r.Below(6)];
            else { var a = adj[st.prov]; if (a.Count == 0) continue; int to = a[r.Below(a.Count)].To; c = r.Chance(0.5f) ? provs[to].town : SomePlace(to); }
            if (c == here) continue;
            var z = setts[c]; var q = provs[z.prov];
            float room = Min(z.cap * (z.kind >= 2 ? 1.25f : 1.1f) / Math.Max(z.pop, 8), 4f);
            float v = r.F() * room * room * q.ration * (1f - q.dev * 0.8f) * (z.kind >= 2 ? 1.35f : 1f) * (z.culture == x.culture ? 1f : 0.5f)
                * (z.menace > 0 ? 0.4f : 1f) * Clamp(q.wage / Max(pv.wage, 1f), 0.5f, 2f);
            if (v > top) { top = v; best = c; }
        }
        if (best == here || top <= 0.35f) return;
        if (x.cls == SERF) x.cls = FREE;
        MoveHouse(i, best);
        if (setts[best].kind != st.kind || setts[best].spec != st.spec) ChooseWork(i);
    }

    static bool Remembered(int i, int keepMonths, HashSet<int> fathers) { ref var x = ref P(i); return x.Alive || x.Has(PINNED) || month - x.death < keepMonths || fathers.Contains(i); }
    /// <summary>Drop the long dead so that memory stays bounded. remap[old] = new lets the game follow its ids.</summary>
    static void Compact(int keepMonths)
    {
        int n = peopleCount; var to = new int[n]; int k = 0; var fathers = unborn.Values.Select(u => u.Father).ToHashSet();
        for (int i = 0; i < n; i++) to[i] = Remembered(i, keepMonths, fathers) ? k++ : NONE;
        // unlink dropped children from the sibling chains before anything moves
        for (int i = 0; i < n; i++)
        {
            if (to[i] == NONE) continue; bool f = P(i).Female; int last = NONE, head = NONE;
            for (int c = P(i).child; c != NONE;)
            {
                int next = f ? P(c).sibm : P(c).sibf;
                if (to[c] != NONE) { if (last == NONE) head = c; else if (f) P(last).sibm = c; else P(last).sibf = c; last = c; }
                c = next;
            }
            if (last != NONE) { if (f) P(last).sibm = NONE; else P(last).sibf = NONE; }
            P(i).child = head;
        }
        int M(int v) => v == NONE ? NONE : to[v];
        for (int i = 0; i < n; i++)
        {
            if (to[i] == NONE) continue; var x = P(i);
            x.mother = M(x.mother); x.father = M(x.father); x.spouse = M(x.spouse); x.child = M(x.child); x.friend = M(x.friend); x.rival = M(x.rival); x.lover = M(x.lover);
            // siblings through a forgotten parent are forgotten too
            x.sibf = x.father == NONE ? NONE : M(x.sibf); x.sibm = x.mother == NONE ? NONE : M(x.sibm);
            people[to[i]] = x;
        }
        peopleCount = k;
        for (int i = 0; i < live.Count; i++) live[i] = to[live[i]];
        RenumberUnborn(M);
        foreach (var a in armies) { for (int i = 0; i < a.Count; i++) a[i] = to[a[i]]; a.RemoveAll(v => v == NONE); }
        foreach (var z in setts) z.lord = M(z.lord);
        foreach (var z in provs) z.lord = M(z.lord);
        foreach (var z in realms) z.ruler = M(z.ruler);
        for (int f = 0; f < NFAITH; f++) heads[f] = M(heads[f]);
        foreach (var c in council) for (int seat = 0; seat < SEATS; seat++) c[seat] = M(c[seat]);
        for (int i = 0; i < events.Count; i++)
        {
            var e = events[i]; if (e.kind == E_PLACE || e.kind == E_ACT && e.a == 20) { e.b = M(e.b); events[i] = e; continue; }
            if (e.kind is not (E_RULER or E_WED or E_DEATH or E_LORD or E_MURDER or E_ENNOBLE or E_SLAIN or E_HEAD or E_SEAT)) continue;
            e.a = M(e.a); if (e.kind is E_WED or E_MURDER) e.b = M(e.b);
            events[i] = e;
        }
        foreach (var h in hands) { h.who = M(h.who); h.back = M(h.back); h.ballot = h.ballot with { Winner = M(h.ballot.Winner) }; }
        for (int i = 0; i < inherit.Count; i++) inherit[i] = M(inherit[i]);
        inherit.RemoveAll(i => i == NONE);
        foreach (var c in covens) c.lead = M(c.lead);
        foreach (var t in retinues) t.who = M(t.who);
        RenumberAnnals(M);
        // several passes in one month act as one
        if (remap == null) remap = to; else for (int i = 0; i < remap.Length; i++) remap[i] = M(remap[i]);
        Reindex();
    }
}
