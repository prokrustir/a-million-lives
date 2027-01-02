namespace Lives.Play;

using static Lives.Engine.Defs;
using Lives.Engine;

// Beginning and ending a life, passing a month in the world, marriage matches, armies and followed people.
public static partial class Game
{
    /// <summary>A person whose news the player asked for, and how things stood when last looked at.</summary>
    public sealed class Followed { public int id, title, sett, spouse, occ, kids; public bool over; }

    /// <summary>Make a new world and let its history run for some years before anyone looks. `progress` is told each year.</summary>
    public static void NewWorld(uint seed, int size, int years, Action<int>? progress = null, Sim.Plan? plan = null)
    {
        G = null!; followed.Clear(); news.Clear(); lived.Clear(); newFaiths.Clear(); clans.Clear(); styles.Clear(); inks.Clear();
        Sim.Create(seed, size, plan); NameWorld();
        for (int k = 0; k < years * 12; k++) { if (k % 12 == 0) progress?.Invoke(k / 12); Sim.Tick(); }
        progress?.Invoke(years);
    }
    static void NameWorld()
    {
        var used = new HashSet<string>();
        SNAME = Words.PlaceNames(Sim.setts.Select(s => s.culture).ToList(), (int)Sim.seed, used);
        VNAME = Words.PlaceNames(Sim.provs.Select(v => v.culture).ToList(), (int)Sim.seed + 5, used);
        NameFaiths();
    }
    static void NameFaiths()
    {
        FAITH = Words.FAITH.Select(f => f.ToArray()).ToArray();
        foreach (var (k, n) in newFaiths) FAITH[k] = [n, "preacher"];
    }

    /// <summary>Take up the life of person i; `from` is the life that ended, when i is an heir; `given` a name of the player's choice.</summary>
    public static void NewLife(int i, Life? from = null, string given = "")
    {
        if (Played(i)) return; PutAway(); SetPlayer(i); var p = P(i);
        G = new Life { id = i, start = Month(), lastEv = Sim.eventCount, occ = p.occ, house = from?.house ?? Surname(p.surname) };
        G.visited.Add(p.sett);
        if (lived.Find(c => c.id == i) is { } before) { G.log = before.log; G.deeds = before.deeds; lived.Remove(before); } // back in a life left earlier: its journal goes on
        if (from != null)
        {
            G.names = from.names; G.thralls = from.thralls; G.dynasty = from.dynasty; G.generation = from.generation + 1; G.done = from.done;
            foreach (var (k, v) in from.items) G.items[k] = v;
            G.assets = from.assets; G.favour = from.favour / 2; G.works = from.works; G.host = from.host; G.hostHome = from.hostHome;
        }
        if (given != "") G.names[i] = given;
        if (p.preg > 0) { var (fa, wed) = Sim.FatherOfUnborn(i); G.preg = new Pregnancy { m = p.preg, fa = fa, wed = wed }; p.preg = 0; }
        SnapshotKin();
        int age = AgeOf(p);
        Say(from != null
            ? T($"You take up the life of {FullName(i)}, {age} years old, of the {(G.generation < 11 ? NTH[G.generation] : Ordinal(G.generation))} generation of your line.")
            : T($"You are {Titled(i)}, {(age < 1 ? T("a newborn") : age + T(" years old"))}, {A(Words.OCC[p.occ])} of {SNAME[p.sett]} in the {RealmName(RealmOf(p))}."), "big");
        var parents = new[] { p.mother, p.father }.Where(Alive).ToList();
        if (parents.Count > 0)
            Say(T($"Your {string.Join(T(" and your "), parents.Select(x => T($"{(P(x).Has(FEMALE) ? "mother" : "father")} {NameOf(x)}, {A(Words.OCC[P(x).occ])}") + (Polish ? "" : ",")))} {(parents.Count > 1 ? "are" : "is")} still living."));
        if (p.cls < FREE) G.flags["bornunfree"] = 1;
        if (p.cls == THRALL && Owner() is >= 0 and var o) Say(T($"You are the property of {FullName(o)}."), "bad");
        TakeSeat(); PushHost();
    }
    /// <summary>Stop living a life and only watch the world.</summary>
    public static void Leave() { PutAway(); SetPlayer(NONE); Sim.Lead(NONE, NONE, 1); Sim.Campaign(NONE); G = null!; }

    static bool Die(int cause)
    {
        if (G.dead != null) return true;
        var p = Me(); int i = G.id; var heirs = HeirsOf(i); double left = p.wealth + p.land;
        G.dead = new Death { cause = cause, age = AgeOf(p), when = Month() };
        Sim.Kill(i, cause); P(i).Set(PINNED); G.pending = null;
        Say(T($"{FullName(i)} {DiedOf(cause)}, aged {G.dead.age}."), "big");
        G.dynasty.Add(new Forebear
        {
            id = i, name = FullName(i), birth = p.birth, death = Month(), cause = Words.CAUSE[cause], how = T(DiedOf(cause)), occ = T(Words.OCC[G.occ != 0 ? G.occ : p.occ]),
            place = SNAME[p.sett], wealth = Math.Round(left), kids = p.kids, title = G.topTitle, deeds = G.deeds.Take(14).ToList(),
        });
        G.heirs = heirs.Where(k => Alive(k) && !Played(k)).ToList();
        return true;
    }

    static void SnapshotKin()
    {
        var p = Me(); var l = new HashSet<int> { p.mother, p.father, p.spouse, p.friend, p.lover };
        // the family stays on its page after death: parents, theirs, the spouse, the children and whoever they were had with
        foreach (int i in new[] { p.mother, p.father }.Where(i => i != NONE).SelectMany(i => new[] { i, P(i).mother, P(i).father }).Append(p.spouse).Concat(Children(G.id).SelectMany(c => new[] { c, P(c).mother, P(c).father }))) if (i != NONE) P(i).Set(PINNED);
        l.UnionWith(Children(G.id)); l.UnionWith(Siblings(G.id));
        foreach (var (i, r) in G.rel) if (Math.Abs(r.v) > 45 || r.tag != "") l.Add(i);
        G.kinAlive = l.Where(i => Alive(i) && i != G.id).ToList();
    }

    // ---- the engine's rules, as the player needs them
    static void SetPlayer(int i)
    {
        if (Sim.player != NONE) { var old = P(Sim.player); old.Set(PLAYER, false); if (old.title == 3) R(old.tid).player = false; }
        Sim.player = i; if (i == NONE) return;
        var p = P(i); p.Set(PLAYER | PINNED); if (p.title == 3) R(p.tid).player = true;
    }
    /// <summary>Move house without giving up a title, and take the husband or wife along.</summary>
    static void MoveTo(int i, int s)
    {
        ref var x = ref Sim.people[i]; int from = x.sett; byte title = x.title; ushort flags = x.flags;
        x.title = 0; Sim.MoveHouse(i, s); x.sett = (ushort)s; x.title = title; x.flags = flags;
        if (Alive(x.spouse) && Sim.people[x.spouse].sett == from) Sim.people[x.spouse].sett = (ushort)s;
    }
    /// <summary>Join the army of realm r, or go home when r is NONE.</summary>
    static void Enlist(int i, int r)
    {
        ref var x = ref Sim.people[i];
        if (x.army > 0) { Sim.armies[x.army - 1].Remove(i); x.army = 0; x.Clear(LEVY); }
        if (r < 0 || r >= MAXR) return;
        x.army = (byte)(r + 1); x.Set(LEVY); Sim.armies[r].Add(i); R(r).armymen++;
    }
    /// <summary>Unmarried people near person i whom they might marry, the best match first.</summary>
    public static List<int> Matches(int i)
    {
        var x = P(i); bool fem = x.Has(FEMALE), high = x.cls is GENTRY or NOBLE; double b = BodyAge(x);
        var near = new List<int> { x.sett }; near.AddRange(Sim.near[x.sett]); near.Add(ProvOf(x).town);
        var from = new HashSet<int>(); foreach (int s in near) from.UnionWith((fem ? Sim.singleMen : Sim.singleWomen)[s]);
        if (high && fem) from.UnionWith(Sim.nobleMen);
        else if (high) from.UnionWith(Sim.live.Where(k => P(k) is var y && y.cls is GENTRY or NOBLE && y.Has(FEMALE) && y.spouse == NONE && BodyAge(y) is > 16 and < 45));
        var fit = new List<(double Score, int Id)>();
        foreach (int k in from)
        {
            if (!Alive(k) || k == i || Sim.HandOf(k) != null && k != G?.id) continue;
            var y = P(k); double apart = Math.Abs(BodyAge(y) - b); int rank = Math.Abs(y.cls - x.cls);
            if (y.folk != x.folk || y.spouse != NONE || y.Has(VOW | JAILED) || apart > 16 || BodyAge(y) < 16 || rank > 3 || Sim.Kin(i, k)) continue;
            fit.Add((Sim.Affinity(k, i) + Sim.Affinity(i, k) - apart * 1.2 - rank * 7 + y.Attr(CHA) / 4.0 + (y.sett == x.sett ? 12 : 0), k));
        }
        return fit.OrderByDescending(t => t.Score).Take(60).Select(t => t.Id).ToList();
    }

    // ---- a month in the world
    /// <summary>One month for everyone. True when the long dead were dropped and people have new numbers.</summary>
    static bool TickWorld()
    {
        Sim.Tick(); NamePlaces(); bool moved = Sim.remap != null;
        if (moved) styles = Moved(styles);
        foreach (var h in Sim.hands) Sim.For(h, () =>
        {
            if (moved) { foreach (var f in followed) f.id = Moved(f.id); foreach (var c in lived) c.id = Moved(c.id); }
            followed.RemoveAll(f => f.id == NONE);
            foreach (var f in followed) if (!f.over) FollowOne(f, moved);
            if (news.Count > 300) news.RemoveRange(0, 100);
        });
        return moved;
    }
    /// <summary>A month without a player.</summary>
    public static void WatchMonth() => StepAll();

    static void Look(Followed f) { var p = P(f.id); f.title = p.title; f.sett = p.sett; f.spouse = p.spouse; f.occ = p.occ; f.kids = p.kids; }
    static void FollowOne(Followed f, bool moved)
    {
        var p = P(f.id); var name = FullName(f.id); if (moved) f.spouse = p.spouse;
        void Put(string t) => news.Add(new Line { m = Month(), t = t });
        if (!p.Has(ALIVE)) { Put(T($"{name} {DiedOf(p.cause)}, aged {AgeOf(p)}.")); f.over = true; return; }
        if (p.title > f.title) Put(T($"{Titled(f.id)} now holds {Holds(p)}.")); else if (p.title < f.title) Put(T($"{name} has lost a title."));
        if (p.spouse != f.spouse && p.spouse != NONE) Put(T($"{name} has married {FullName(p.spouse)}."));
        if (p.sett != f.sett) Put(T($"{name} has moved to {SNAME[p.sett]}."));
        if (p.kids > f.kids) Put(T($"{name} has a new child."));
        if (p.occ != f.occ && p.occ != RETIRED) Put(T($"{name} is now {A(Words.OCC[p.occ])}."));
        Look(f);
    }
    /// <summary>Begin or stop following somebody's life from afar.</summary>
    public static string Follow(int i)
    {
        if (followed.RemoveAll(f => f.id == i) > 0) return T("You no longer follow them.");
        if (followed.Count >= 40) return T("You already follow forty people.");
        var n = new Followed { id = i }; Look(n); followed.Add(n);
        return T($"You will hear what becomes of {FullName(i)}. Look under World, Followed.");
    }

    /// <summary>The new number of a person after the long dead were dropped.</summary>
    static int Moved(int i) => i >= 0 && i < Sim.remap!.Length ? Sim.remap[i] : NONE;
    static Dictionary<int, T> Moved<T>(Dictionary<int, T> d)
    {
        var to = new Dictionary<int, T>();
        foreach (var (i, v) in d) { int j = Moved(i); if (j != NONE) to[j] = v; }
        return to;
    }
    static void RemapGame()
    {
        G.id = Moved(G.id); G.rel = Moved(G.rel); G.names = Moved(G.names);
        if (G.bid is { } bid) { bid.back = Moved(bid.back); bid.sway = Moved(bid.sway); bid.seats = bid.seats.Select(x => (x.Key, Who: Moved(x.Value))).Where(x => x.Who != NONE).ToDictionary(x => x.Key, x => x.Who); }
        G.kinAlive = G.kinAlive.Select(Moved).Where(i => i != NONE).ToList();
        // what was seen of one person is kept under a letter and their number, which now means someone else
        foreach (var k in G.seen.Keys.Where(k => k.Length > 1 && k.Skip(1).All(char.IsDigit)).ToList()) G.seen.Remove(k);
        foreach (var d in G.dynasty) d.id = Moved(d.id);
        if (G.preg != null) G.preg.fa = Moved(G.preg.fa);
        foreach (var l in G.loans) l.to = Moved(l.to);
        List<int> all(List<int> l) => l.Select(Moved).Where(i => i != NONE).ToList();
        G.heirs = all(G.heirs); G.owner = Moved(G.owner); G.natural = Moved(G.natural); G.thralls = all(G.thralls); G.secret = all(G.secret); G.hidden = Moved(G.hidden);
        G.newborn = NONE; G.pupil = Moved(G.pupil); G.exSpouse = Moved(G.exSpouse);
        if (G.story != null && G.story.d.who != NONE && (G.story.d.who = Moved(G.story.d.who)) == NONE) G.story = null; // they are long dead
    }
}
