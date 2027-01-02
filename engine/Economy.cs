namespace Lives.Engine;

using static Defs;
using static Util;

// Harvests, workshops, markets, trade routes, prices and wages.
public static partial class Sim
{
    /// <summary>Which trades make each good.</summary>
    static readonly int[][] makers =
    {
        new[] { FARMER, THRALLW }, new[] { HERDER, HUNTER, BUTCHER }, new[] { FISHER }, new[] { SALTER, MINER }, new[] { WOODCUTTER }, new[] { HERDER },
        new[] { MINER }, new[] { WEAVER, TAILOR }, new[] { SMITH, CARPENTER, POTTER }, new[] { ARMOURER }, new[] { BREWER }, new[] { JEWELLER, MAGE },
    };
    /// <summary>What each good uses up per unit made.</summary>
    static readonly (int Good, float Per)[][] inputs = MakeInputs();
    static (int, float)[][] MakeInputs()
    {
        var t = new (int, float)[12][]; for (int i = 0; i < 12; i++) t[i] = [];
        t[CLOTH] = [(WOOL, 1f)]; t[TOOLS] = [(IRON, 0.5f), (TIMBER, 0.5f)]; t[Defs.ARMS] = [(IRON, 2f), (TIMBER, 0.5f)];
        t[ALE] = [(GRAIN, 0.06f)]; t[LUX] = [(IRON, 0.2f)];
        return t;
    }
    /// <summary>How costly each good is to haul.</summary>
    static readonly float[] bulk = { 1f, 0.8f, 0.7f, 0.6f, 1.3f, 0.45f, 0.6f, 0.14f, 0.2f, 0.12f, 0.9f, 0.04f };

    /// <summary>What a trade that sells no goods earns, compared with the common wage.</summary>
    static float Service(int o) => o switch
    {
        MILLER => 1.5f, BAKER => 1.15f, CARPENTER => 1.25f, MASON => 1.35f, TAILOR => 1.1f, TANNER => 1f, POTTER => 0.95f, BUTCHER => 1.35f, PEDLAR => 0.8f,
        INNKEEPER => 1.6f, SAILOR => 1.1f, SERVANT => 0.72f, LABOURER => 0.78f, SOLDIER => 1.2f, KNIGHT => 3.5f, GUARD => 1.1f, PRIEST => 1.4f, MONK => 0.9f,
        BISHOP => 9f, SCHOLAR => 1.7f, SCRIBE => 1.6f, PHYSICIAN => 2.8f, MIDWIFE => 0.95f, MAGE => 3f, HEDGE => 0.7f, MINSTREL => 0.75f, THIEF => 0.4f,
        BEGGAR => 0.3f, STEWARD => 2.2f, LORD => 9f, RULER => 60f, COURTIER => 2.6f, HOMEMAKER => 0.45f, THRALLW => 0.6f, BANKER => 7f, ADVENTURER => 1.6f,
        GRAVEDIGGER => 0.8f, EXECUTIONER => 1.5f, SHIPWRIGHT => 1.6f, APOTHECARY => 1.9f, RETIRED => 0.35f, OUTLAW => 0.4f, SQUIRE => 1f, HUNTER => 0.95f, _ => 0f,
    };
    /// <summary>The part of a worker's time that goes into a good.</summary>
    static float Share(int o, int good) => (o, good) switch
    {
        (HUNTER, MEAT) => 0.8f, (BUTCHER, MEAT) => 0.4f, (HERDER, MEAT) => 0.7f, (HERDER, WOOL) => 1f, (MINER, SALT) => 0.08f, (MINER, IRON) => 1f,
        (TAILOR, CLOTH) => 0.3f, (CARPENTER, TOOLS) => 0.25f, (POTTER, TOOLS) => 0.5f, (MAGE, LUX) => 0.4f, (THRALLW, GRAIN) => 0.8f, _ => 1f,
    };

    static float MonthsToHarvest() => Mod(7 - Season, 12) + 1f;

    /// <summary>Hours worked last month in a province, by trade.</summary>
    static float[] Labour(int q)
    {
        var l = new float[64];
        foreach (int s in PlacesOf(q)) { var w = setts[s].work; for (int o = 0; o < NOCC; o++) l[o] += w[o]; }
        return l;
    }

    /// <summary>Give everybody a trade, and tune output so that a new world makes about what it uses.</summary>
    static void Calibrate()
    {
        for (int k = 0; k < live.Count; k++)
        {
            int i = live[k]; ref var x = ref P(i); if (x.Body < 13.9f) continue;
            ChooseWork(i);
            if (x.occ == SQUIRE && x.Body > 20f) x.occ = KNIGHT;
            if (x.Body > 64f && x.title == 0 && x.cls != CLERGY && rng.Chance(0.45f)) x.occ = RETIRED;
            x.skill = U8(x.skill * 0.5f + Clamp(x.Body - 12f, 0f, 38f) * 1.2f + rng.F() * 14f);
        }
        Reindex();
        foreach (var z in setts) for (int o = 0; o < 64; o++) z.work[o] = z.occn[o] * 0.86f;
        var need = new float[12]; var made = new float[12]; Array.Fill(need, 1f); Array.Fill(made, 1f);
        for (int q = 0; q < provs.Count; q++)
        {
            var l = Labour(q); var v = provs[q];
            for (int k = 1; k < 12; k++) { need[k] += v.pop * NEED[k]; foreach (int o in makers[k]) made[k] += l[o] * Share(o, k) * YIELD[k] * v.endow[k]; }
        }
        need[WOOL] = need[CLOTH]; 
        need[IRON] = need[TOOLS] * 0.5f + need[Defs.ARMS] * 2f + need[LUX] * 0.2f;
        for (int k = 1; k < 12; k++) calib[k] = need[k] * 1.12f / made[k];
        foreach (var v in provs)
        {
            float n = v.pop;
            for (int k = 0; k < 12; k++) { v.cons[k] = Max(n * NEED[k], 0.1f); v.stock[k] = v.cons[k] * 4f; v.price[k] = BASE[k]; }
            v.stock[GRAIN] = n * 0.75f * 10.5f; v.cons[WOOL] = v.cons[CLOTH]; v.cons[IRON] = v.cons[TOOLS];
            v.stock[WOOL] = v.cons[WOOL] * 4f; v.stock[IRON] = v.cons[IRON] * 4f; v.wage = 24f; v.foodcost = 11f;
            for (int o = 0; o < 64; o++) v.inc[o] = 24f * Max(Service(o), 0.9f);
        }
    }

    /// <summary>Every spring decides the weather of the year for each province.</summary>
    static void Spring()
    {
        var r = rng; int np = provs.Count; int yr = month / 12;
        cool *= 0.55f;
        if (r.Chance(0.012f)) { cool = r.Range(0.12f, 0.34f); Event(E_VOLCANO, 2, (int)(cool * 100f)); }
        // once in a lifetime the rain does not stop for two or three summers, over a whole region (rains holds the centre and the years left)
        if ((rains & 7) > 0) rains--;
        else if (yr > 0 && r.Chance(0.016f)) { int q = r.Below(np); rains = q * 8 + 2 + r.Below(2); Event(E_RAIN, 2, q); }
        float wet = 0f, wx = 0f, wy = 0f;
        if ((rains & 7) > 0) { var v = provs[rains / 8]; wet = 0.5f; wx = v.x; wy = v.y; }
        float all = Noise(seed ^ 500, yr * 0.61f, 0.5f) * 0.16f;
        foreach (var v in provs)
            v.weather = Clamp(1f + all + Noise(seed ^ 501, v.x / 130f + yr * 7.31f, v.y / 130f) * 0.46f + (r.F() - 0.5f) * 0.12f - cool
                - wet * MathF.Exp(-(Sq(v.x - wx) + Sq(v.y - wy)) / 28900f), 0.25f, 1.4f);
    }

    static void EconomyMonth()
    {
        if (Season == 2) Spring();
        float output = 0f, traded = 0f, left = MonthsToHarvest();
        for (int q = 0; q < provs.Count; q++)
        {
            var l = Labour(q); var v = provs[q];
            Produce(v, l, ref output);
            Consume(v, q, left);
            Reprice(v, left);
        }
        foreach (var z in provs) z.trade *= 0.75f;
        for (int pass = 0; pass < 3; pass++) foreach (var e in edges) Trade(e, ref traded);
        for (int q = 0; q < provs.Count; q++) Incomes(provs[q], Labour(q));
        cur.output += output; cur.trade += traded;
    }

    static void Produce(Prov v, float[] l, ref float output)
    {
        float dv = 1f - v.dev * 0.6f;
        Array.Clear(v.prod);
        v.farmlab += l[FARMER] + l[THRALLW] * 0.8f;
        if (Season == 7)
        {
            float avg = v.farmlab / 12f; v.farmlab = 0f; float x = avg / (v.land * 0.28f);
            float y = v.land * 9f * 1.22f * (1f - MathF.Exp(-1.7f * x)) / (1f - MathF.Exp(-1.7f)) * v.weather * dv;
            v.stock[GRAIN] = v.stock[GRAIN] * 0.72f + y; v.prod[GRAIN] = y; v.harvest = y;
        }
        v.stock[GRAIN] *= 0.995f;
        float iron = 0.02f;
        for (int k = 1; k < 12; k++)
        {
            float m = 0f; foreach (int o in makers[k]) m += l[o] * Share(o, k);
            float made = m * YIELD[k] * Max(v.endow[k], 0.05f) * calib[k] * (k == MEAT || k == WOOL ? 0.7f + 0.3f * v.weather : 1f) * dv;
            made *= Clamp(v.price[k] / BASE[k] * 1.6f, 0.25f, 1.15f); // no point in filling a full warehouse
            float want = made;
            foreach (var (i, per) in inputs[k]) made = Min(made, v.stock[i] * 0.8f / per);
            foreach (var (i, per) in inputs[k])
            {
                v.stock[i] -= made * per;
                if (i == WOOL) v.cons[i] += (want * per - v.cons[i]) * 0.2f; else if (i == IRON) iron += want * per;
            }
            v.prod[k] = made;
            v.stock[k] = (v.stock[k] + made) * k switch { MEAT or Defs.FISH => 0.86f, ALE => 0.93f, _ => 0.99f };
            output += made * v.price[k];
        }
        v.cons[IRON] += (iron - v.cons[IRON]) * 0.2f;
        output += v.harvest / 12f * v.price[GRAIN];
    }

    static void Consume(Prov v, int q, float left)
    {
        float n = Math.Max(v.pop, 1), need = n * 0.94f, got = 0f;
        for (int t = 0; t < 2; t++)
        {
            int k = t == 0 ? Defs.FISH : MEAT;
            float c = Min(Min(need * NEED[k] * MathF.Pow(BASE[k] / v.price[k], 0.7f) * 1.05f, v.stock[k] * 0.7f), need * 0.45f);
            v.stock[k] -= c; v.cons[k] = v.cons[k] * 0.7f + Max(c, need * NEED[k] * 0.5f) * 0.3f; got += c;
        }
        float want = Max(need - got, 0f), cover = v.stock[GRAIN] / (want * left + 1f);
        float grain = Min(want * (cover >= 1f ? 1f : MathF.Pow(cover, 0.55f)), v.stock[GRAIN]);
        v.stock[GRAIN] -= grain; got += grain; v.cons[GRAIN] = want;
        float ra = Min(got / need, 1f);
        if (ra < 0.8f && v.ration >= 0.8f) Event(E_FAMINE, 1, q, (int)(ra * 100f));
        v.ration = v.ration * 0.4f + ra * 0.6f;

        float rich = Clamp(v.wage / Max(v.foodcost, 1f) / 2.4f, 0.5f, 2.2f);
        foreach (int k in comforts)
        {
            float el = k switch { LUX => 1.8f, CLOTH => 0.9f, ALE => 0.7f, _ => 0.3f };
            float c = Min(n * NEED[k] * MathF.Pow(rich, el) * MathF.Pow(BASE[k] / v.price[k], 0.75f), v.stock[k] * 0.6f);
            v.stock[k] -= c; v.cons[k] += (Max(c, n * NEED[k] * 0.3f) - v.cons[k]) * (k == TIMBER ? 0.2f : 0.3f);
        }
    }
    static readonly int[] comforts = { SALT, TIMBER, CLOTH, TOOLS, Defs.ARMS, ALE, LUX };

    /// <summary>Prices follow the stores.</summary>
    static void Reprice(Prov v, float left)
    {
        for (int k = 0; k < 12; k++)
        {
            float desire = k == GRAIN ? v.cons[k] * (left + 3f) : v.cons[k] * 3.5f;
            float t = BASE[k] * Clamp(MathF.Pow(desire / Max(v.stock[k], desire * 0.02f + 0.01f), k == GRAIN ? 1.15f : 0.7f), 0.3f, 9f);
            v.price[k] += (t - v.price[k]) * 0.3f;
        }
        v.foodcost = v.foodcost * 0.7f + 0.3f * (v.price[GRAIN] * 0.75f + v.price[MEAT] * 0.13f + v.price[Defs.FISH] * 0.12f);
    }

    static void Trade(Edge e, ref float traded)
    {
        Prov pa = provs[e.A], pb = provs[e.B]; int ra = pa.realm, rb = pb.realm;
        if (ra != rb && (realms[ra].war >> rb & 1) == 1) return;
        if (e.Sea && (pa.port & pb.port) == 0) return;
        float haul = e.Dist * (e.Sea ? 0.0022f : 0.0075f) * (1f + pa.dev + pb.dev);
        for (int k = 0; k < 12; k++)
        {
            float a = pa.price[k], b = pb.price[k];
            var (from, to, lo, hi) = a < b ? (pa, pb, a, b) : (pb, pa, b, a);
            float cost = 1.05f + haul * bulk[k] + (ra != rb ? 0.05f : 0f); if (hi < lo * cost) continue;
            float amt = Min((to.cons[k] + from.cons[k] * 0.5f) * Min(hi / lo / cost - 1f, 1.5f) * 0.7f, from.stock[k] * 0.08f);
            from.stock[k] -= amt; to.stock[k] += amt;
            float val = amt * (lo + hi) * 0.5f; traded += val;
            from.trade += val * 0.25f; to.trade += val * 0.25f; realms[ra].income += val * 0.012f; realms[rb].income += val * 0.012f;
        }
    }

    /// <summary>A great fair in a town: more goods change hands in its province, and those who live by trade earn up to a quarter more. Incomes() brings both back to the ordinary over some months. Fair upon fair adds little: the pay never passes these limits.</summary>
    public static void Fair(int s)
    {
        var v = ProvOf(s); v.trade *= 1.5f;
        void lift(int o, float most) => v.inc[o] = Max(v.inc[o], Min(v.inc[o] * 1.25f, v.wage * most));
        lift(MERCHANT, 14f); lift(PEDLAR, Service(PEDLAR) * 1.5f); lift(INNKEEPER, Service(INNKEEPER) * 1.5f);
    }
    /// <summary>Pay follows what the work fetches compared with ordinary times.</summary>
    static void Incomes(Prov v, float[] l)
    {
        float sum = 0f, cnt = 0f;
        for (int k = 0; k < 12; k++) foreach (int o in makers[k])
        {
            if (k == MEAT && o != HUNTER || k == SALT && o == MINER || o is THRALLW or TAILOR or CARPENTER or POTTER or BUTCHER or MAGE) continue;
            float per = 26f * o switch { SMITH => 1.4f, JEWELLER => 1.9f, ARMOURER => 1.7f, MINER => 1.1f, HERDER => 0.95f, WEAVER or WOODCUTTER => 0.9f, _ => 1f };
            if (k == GRAIN) per *= Min(v.harvest / 12f / Max(l[FARMER] + l[THRALLW] * 0.8f, 1f) / 3.9f, 1.8f) * Clamp(v.price[k] / BASE[k], 0.5f, 2.6f);
            else if (o == HERDER) per *= (0.55f * v.price[MEAT] / BASE[MEAT] + 0.45f * v.price[WOOL] / BASE[WOOL]) * MathF.Sqrt(Clamp(v.endow[k], 0.5f, 1.5f));
            else
            {
                float c = v.price[k], n = BASE[k]; foreach (var (i, u) in inputs[k]) { c -= v.price[i] * u; n -= BASE[i] * u; }
                per *= Max(c / n, 0.3f) * MathF.Sqrt(Clamp(v.endow[k], 0.4f, 1.8f));
            }
            v.inc[o] += (Clamp(per, 9f, 110f) - v.inc[o]) * (o == FARMER ? 0.10f : 0.12f);
            sum += v.inc[o] * l[o]; cnt += l[o];
        }
        float avg = cnt > 1f ? sum / cnt : 22f; v.wage += (Clamp(avg, 9f, 90f) - v.wage) * 0.06f;
        for (int o = 1; o < NOCC; o++) { float sv = Service(o); if (sv > 0f) v.inc[o] += (v.wage * sv - v.inc[o]) * 0.15f; }
        float mer = Max(l[MERCHANT], 1f);
        v.inc[MERCHANT] += (Min(v.wage * 1.1f + v.trade * 0.075f / mer, v.wage * 14f) - v.inc[MERCHANT]) * 0.1f;
        v.dev *= 0.965f; if (v.dev < 0.004f) v.dev = 0f;
    }
}
