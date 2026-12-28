namespace Lives.Play;

using static Lives.Engine.Defs;
using static Lives.Play.Words;
using Lives.Engine;

/// <summary>What the player has done to win a crown that is given by vote.</summary>
public sealed class Canvass { public int realm = Defs.NONE, back = Defs.NONE, count = -99, asked = -99; public Dictionary<int, double> sway = new(); /// <summary>Offices promised, and to whom.</summary>
    public Dictionary<int, int> seats = new(); }

// Crowns that are given by vote: standing for them, winning over the great lords, and the day of the count.
public static partial class Game
{
    static Canvass Bid() { int r = RealmOf(Me()); if (G.bid == null || G.bid.realm != r) G.bid = new() { realm = r }; return G.bid; }
    static bool HoldsProvince(Soul p, int r) => p.title == 2 && V(p.tid).realm == r;
    /// <summary>Whom the player works for in the race: themselves, somebody else, or nobody. A great lord stands unless they say otherwise.</summary>
    public static int MySide() { var v = Bid(); return v.back != NONE ? v.back : HoldsProvince(Me(), v.realm) ? G.id : NONE; }
    /// <summary>Tell the world what the player has done to win votes.</summary>
    static void PushVotes()
    {
        var v = Bid(); bool open = Sim.Elective(v.realm); if (!open || !Fit(Me()) || Me().title == 3 || v.back != NONE && !Alive(v.back)) v.back = NONE;
        Sim.Campaign(v.back); if (!open) return; int s = MySide(); if (s == NONE) return;
        foreach (var e in Sim.Race(v.realm).Votes) if (e.Voter != G.id) Sim.Sway(e.Voter, s, v.sway.GetValueOrDefault(e.Voter) + (s == G.id ? BondWith(e.Voter).v * 0.35 : 0));
    }
    public static bool MayBeChosen()
    {
        var p = Me(); int r = RealmOf(p); if (!Living || !Fit(p) || !Sim.Elective(r) || p.title >= 3 || BodyAge(p) < 18) return false;
        return R(r).gov == 3 ? p.cls == CLERGY || p.title == 2 : p.title > 0 || p.cls >= GENTRY && p.cls != CLERGY || p.cls == PATRICIAN || MyOffice() >= 0 || CareerRank() >= 4;
    }
    static void SwayBy(int i, double n) { var v = Bid(); v.sway[i] = Limit(v.sway.GetValueOrDefault(i) + n, -60, 90); PushVotes(); }
    static void SwayAll(double n) { var v = Bid(); foreach (var e in Sim.Race(v.realm).Votes) if (e.Voter != G.id) v.sway[e.Voter] = Limit(v.sway.GetValueOrDefault(e.Voter) + n, -60, 90); PushVotes(); }
    static double ChestFor() => Scale() * 45;
    static int FreeSeat(int i) { var v = Bid(); if (v.seats.ContainsValue(i)) return -1; var free = Enumerable.Range(0, Sim.SEATS).Where(k => !v.seats.ContainsKey(k) && (k != Sim.CHAPLAIN || P(i).occ is PRIEST or MONK or BISHOP)).ToList(); return free.Count == 0 ? -1 : free.MaxBy(k => Sim.Fitness(i, k)); }
    static double WooVal(int i) => Ability(CHA) * 0.7 + BondWith(i).v * 0.35 + Me().rep * 0.15;
    static double DareVal() => Ability(INT) * 0.7 + G.secrets * 3;
    static void Back(int i) { var v = Bid(); if (v.back != i) { v.back = i; v.sway.Clear(); v.seats.Clear(); } PushVotes(); }

    /// <summary>What the player may do about the crown with one great lord, however far away.</summary>
    static void VoteDeeds(int i, Action<string, string, string, double?> add)
    {
        var p = Me(); var v = Bid(); int r = v.realm; if (!Sim.Elective(r) || !Fit(p) || p.title == 3 || BodyAge(p) < 16) return;
        var (c, l) = Sim.Race(r); int s = MySide();
        if (l.Any(e => e.Voter == i) && s != NONE && s != i)
        {
            add("vt-talk", T("Speak to them about the crown"), T("They have a vote"), Odds(WooVal(i), 44));
            if (Money() >= ChestFor()) add("vt-gift", T($"Send a heavy chest ({Coin(ChestFor())})"), T("A vote has its price, like everything else"), null);
            if (s == G.id && FreeSeat(i) is >= 0 and var k) add("vt-seat", T($"Promise them the seat of the {T(SEAT[k].Name)}"), T("It falls due on the day you are crowned"), null);
            if (G.secrets > 0) add("vt-dare", T("Remind them of a secret"), T("They will not forget who said it"), Odds(DareVal(), 46));
        }
        if (c.Contains(i) && v.back != i && (HoldsProvince(p, r) || MayBeChosen())) add("vt-back", T("Support them for the crown"), T("You tell everyone whom you want"), null);
        if (v.back == i) add("vt-drop", T("Withdraw your support"), T("Quietly, if that is possible"), null);
    }
    static string? Canvassed(string id, int i)
    {
        var n = NameOf(i);
        switch (id)
        {
            case "vt-talk":
                if (Try(WooVal(i), 44)) { SwayBy(i, Between(14, 24)); Bond(i, 4); return Pick(T($"{n} listens to the end, and pours you a second cup."), T($"{n} says nothing, and nods at the right places."), T($"{n} asks what will happen to the salt tax. You have an answer.")); }
                SwayBy(i, -6); return Pick(T($"{n} talks about horses until you leave."), T($"{n} has heard all this before, from better speakers."));
            case "vt-gift":
                Gain(-ChestFor()); if (P(i).Attr(HON) > 72) { SwayBy(i, -14); Fame(-3); return T($"{n} sends the chest back, unopened, by daylight."); }
                SwayBy(i, 30); return T($"{n} is touched by your kindness, and has the lid tested by a smith.");
            case "vt-seat": { int k = FreeSeat(i); Bid().seats[k] = i; SwayBy(i, 38); return T($"{n} looks at the wall, and tries out a title under the breath. You have promised the seat of the {T(SEAT[k].Name)}."); }
            case "vt-dare":
                if (Try(DareVal(), 46)) { G.secrets--; SwayBy(i, 45); Bond(i, -20); return T($"{n} goes white, and then becomes very polite."); }
                SwayBy(i, -30); Bond(i, -30); Fame(-3); return T($"{n} laughs. Everyone knew that already.");
            case "vt-back": Back(i); Bond(i, 25); return T($"You drink to {n} in front of everybody. Now you had better be right.");
            case "vt-drop": Back(NONE); Bond(i, -25); return T($"{n} hears of it before you have finished the letter.");
        }
        return null;
    }

    // ---- the throne stands empty for a month
    /// <summary>Those who may be chosen and how many votes each would have today, most first.</summary>
    public static List<(int Who, int Votes)> Tally((List<int> Standing, List<Sim.Leaning> Votes) q) => q.Standing.Select(i => (i, q.Votes.Count(e => e.For == i))).OrderByDescending(x => x.Item2).ToList();
    static string TallyText((List<int>, List<Sim.Leaning>) q) => string.Join(", ", Tally(q).Select(x => x.Who == G.id ? T($"you {x.Votes}") : T($"{FullName(x.Who)} {x.Votes}")));
    static SceneData? VoteScene()
    {
        if (G.bid is not { } v) return null; int r = Sim.vacant;
        if (r != NONE && r == v.realm && r == RealmOf(Me()) && Fit(Me()) && v.asked != Month()) { v.asked = Month(); return MySide() == NONE ? null : v.back == NONE ? ChooseSide() : LastWords(); }
        var b = Sim.ballot; if (b.Realm != v.realm || b.Month < Month() - 1 || b.Month == v.count) return null;
        v.count = b.Month; return TheCount(b);
    }
    static SceneData ChooseSide()
    {
        int r = Bid().realm; var q = Sim.Race(r); var o = new List<Opt?> { Option(T("For yourself"), () => { Back(G.id); G.pending = LastWords(); return T("You say it aloud. The room does not laugh, which is a beginning."); }) };
        foreach (var (i, _) in Tally(q).Where(x => x.Who != G.id).Take(2)) o.Add(Option(T($"For {FullName(i)}"), () => { Back(i); Bond(i, 20); G.pending = LastWords(); return T($"{NameOf(i)} takes your hand in both of theirs."); }));
        o.Add(Option(T("For nobody, yet"), () => T("You keep your counsel. Everyone thinks that you are hiding something.")));
        return Scene(T("The throne is empty"), T($"The old ruler of {RealmShort(r)} is dead, and the lords ride in to choose a new one. If they voted today: {TallyText(q)}. You have a vote, and people are asking for whom."), o.ToArray());
    }
    static SceneData LastWords()
    {
        int r = Bid().realm, s = MySide(); var q = Sim.Race(r); bool mine = s == G.id; var weak = q.Votes.Where(e => e.For != s && e.Voter != G.id).OrderBy(e => e.By).Select(e => e.Voter).ToList(); int w = weak.Count > 0 ? weak[0] : NONE; double c = ChestFor() * 2;
        return Scene(T("The night before the vote"), T($"The lords of {RealmShort(r)} are all under one roof, and nobody is asleep. If they voted now: {TallyText(q)}.") + (mine ? "" : " " + T($"You are for {NameOf(s)}.")),
            Test(T("Speak to them all at supper"), "Charm", Ability(CHA), 50, () => { SwayAll(16); return T("You keep it short. The silence afterwards is the good kind."); }, () => { SwayAll(-8); return T("You lose your thread somewhere around the founding of the realm."); }),
            w != NONE && Money() >= c ? Option(T($"Go from door to door with a purse ({Coin(c)})"), () => { Gain(-c); foreach (int i in weak.Take(3)) SwayBy(i, P(i).Attr(HON) > 72 ? -10 : 28); return T("Three doors open, and three doors close again. Your purse is lighter each time."); }) : null,
            w != NONE && mine && FreeSeat(w) >= 0 ? Option(T($"Promise {NameOf(w)} the seat of the {T(SEAT[FreeSeat(w)].Name)}"), () => Canvassed("vt-seat", w)) : null,
            q.Standing.Any(i => i != s) ? Test(T("Spread a story about the strongest rival"), "Wits", Ability(INT), 52, () => { SwayAll(13); Ability(HON, -1); return T("By midnight it has a goat in it. You did not put the goat in."); }, () => { SwayAll(-12); Fame(-5); return T("It comes back to you by breakfast, with your name on it."); }) : null,
            Option(T("Go to bed"), () => { Mood(4); return T("You sleep. It is noticed, and rather admired."); }));
    }
    static SceneData TheCount(Sim.Count b)
    {
        var v = Bid(); int r = b.Realm, win = b.Winner, was = v.back; var seats = v.seats.Where(x => Alive(x.Value)).ToList(); var realm = R(r); var how = T($"{b.Votes} of {b.All} votes");
        v.back = NONE; v.sway.Clear(); v.seats.Clear(); PushVotes();
        if (win == G.id)
        {
            Deed(T($"was chosen to rule {RealmShort(r)} by {how}")); var t = T($"They count twice, and it stays the same: {how}, for you. Somebody is already looking for the crown.");
            if (seats.Count == 0) return Scene(T("You are chosen"), t,
                Option(T("Thank every one of them by name"), () => { foreach (var e in Sim.Race(r).Votes) if (e.Voter != G.id) Bond(e.Voter, 8); return T("It takes until evening. They will tell their grandchildren that you knew the name of the horse."); }),
                Option(T("Thank heaven"), () => { realm.legit = Math.Min(1, realm.legit + 0.08f); return T("Heaven, as usual, lets it stand."); }), Option(T("Say that they have chosen well"), () => { Fame(5); Mood(8); return T("There is a short pause, and then a long cheer."); }));
            return Scene(T("You are chosen"), t + " " + T($"{string.Join(", ", seats.Select(x => NameOf(x.Value)))}: they stand nearest to you, and they are smiling. You promised them something."),
                Option(T("Keep every promise"), () => { foreach (var (k, i) in seats) { Sim.Seat(r, k, i); Bond(i, 20); } G.lastEv = Sim.eventCount; Fame(8); realm.stability = Math.Min(1, realm.stability + 0.05f); return T("The seats at your table are filled before the feast is cold."); }),
                Option(T("Forget the promises"), () => { foreach (var (_, i) in seats) { Bond(i, -55); if (P(i).title == 2) V(P(i).tid).unrest += 0.18f; } Fame(-8); return T("They go on smiling. That is what worries you."); }),
                Test(T("Say that it was all a misunderstanding"), "Charm", Ability(CHA), 58, () => { foreach (var (_, i) in seats) Bond(i, -8); return T("They go home believing that they had asked for land. You did not promise land either."); }, () => { foreach (var (_, i) in seats) Bond(i, -40); Fame(-4); return T("Nobody has misunderstood anything, and they say so, one after another."); }));
        }
        var nw = NameOf(win); var head = T($"{FullName(win)} is chosen with {how}.");
        if (was == win) return Scene(T("Your side has won"), head + " " + T("You were for them from the beginning, or near enough."),
            Option(T("Ask for nothing"), () => { G.favour += 18; Bond(win, 25); return T($"{nw} remembers people who ask for nothing. There are so few."); }),
            MyOffice() < 0 && Fit(Me()) && Me().title < 3 ? Option(T($"Ask for the seat of the {T(SEAT[WantedOffice().Seat].Name)}"), () => { Bond(win, 5); TakeOffice(WantedOffice().Seat); return T("It is yours before the candles are out."); }) : null,
            Option(T("Ask for your costs"), () => { double c = Scale() * 70; Gain(c); realm.treasury -= (float)c; return T($"{Coin(c)}, counted out by a clerk who does not look up."); }));
        bool lost = was == G.id || was == NONE; int q = Me().tid; bool can = lost && Me().title == 2 && realm.provs >= 3 && realm.capital != q;
        return Scene(T("Somebody else is chosen"), head + " " + (lost ? T($"You had {b.Mine}.") : T($"Your side had {b.Mine}.")),
            Option(T("Kneel before the others do"), () => { Bond(win, 22); G.favour += 8; return T($"{nw} lifts you up, and says something kind that everybody hears."); }), Option(T("Ride home without a word"), () => { Mood(-6); Bond(win, -8); return T("It rains all the way. That seems right."); }),
            Test(T("Demand that they count again"), "Wits", Ability(INT), 60, () => { double c = Scale() * 50; Gain(c); realm.legit = Math.Max(0, realm.legit - 0.1f); return T($"Two votes turn out to be the same man in two hats. The crown stays where it is, but {Coin(c)} finds its way to you."); }, () => { Fame(-6); Bond(win, -20); return T("They count again, slowly, looking at you all the while. It comes out worse."); }),
            can ? Option(T("Refuse to kneel, and raise your own banner"), () => { if (Sim.Revolt(q, G.id) == NONE) return T("Nobody follows you out of the hall."); SetPlayer(G.id); Deed(T("lost a vote, and took a crown anyway")); return T($"You walk out, and half the hall walks out with you. By the time you reach {VNAME[q]} you are a ruler, and at war."); }, T("This means war.")) : null);
    }

    // ---- on the way there
    static bool VotesHere() { int r = RealmOf(Me()); return Fit(Me()) && Me().title < 3 && Sim.Elective(r) && R(r).ruler != NONE; }
    static void RegisterVotes()
    {
        Action("stand", "Standing", "Stand for the crown", "This crown is given by vote. When the throne falls empty, the lords may choose you.", p => MayBeChosen() && MySide() != G.id,
            _ => { Back(G.id); Fame(3); return T($"You let it be known that you would not say no. Look under Realm to see who would vote for you in {RealmShort(Bid().realm)}."); }, freeAct: true);
        Action("standdown", "Standing", "Give up your claim to the crown", "Some people sleep better without one.", p => Fit(p) && Bid().back == G.id, _ => { Back(NONE); Strain(-6); return T("You take your name out of it. Several people are nicer to you at once."); }, freeAct: true);
        Happening("el-cough", () => VotesHere() && BodyAge(P(Liege())) > 55 && Bid().back == NONE && (Me().title == 2 || MayBeChosen()) ? 4 : 0, () =>
        {
            int i = Liege();
            return Scene(T("The ruler coughs"), T($"{Titled(i)} coughed all through the council, and everyone counted. In {RealmShort(RealmOf(Me()))} a crown does not go from parent to child by itself. The lords vote."),
                Option(T("Begin to visit people"), () => { Back(G.id); SwayAll(5); return T("You have never been so interested in other people’s children. Look under Realm to see who would vote for you."); }),
                Option(T("Send the ruler a warm cloak"), () => { Bond(i, 12); G.favour += 5; return T("It is worn at once. The cough stays."); }), Option(T("Think of other things"), () => { Mood(3); return T("Crowns are heavy, and cold in winter."); }));
        }, 40);
        Happening("el-asks", () => VotesHere() && HoldsProvince(Me(), RealmOf(Me())) && MySide() == G.id ? 3 : 0, () =>
        {
            int i = First(Sim.Race(RealmOf(Me())).Standing.Where(j => j != G.id)); if (i == NONE) return null; var n = NameOf(i); double k = Scale() * 40;
            return Scene(T("A guest who wants something"), T($"{FullName(i)} praises your walls, your soup and your judgement, in that order. It is about your vote, when the day comes."),
                Option(T($"Take {Coin(k)} and give your word"), () => { Gain(k); Back(i); Bond(i, 20); return T($"You are now for {n}. It is a comfortable feeling, and it jingles."); }),
                Option(T($"Take {Coin(k)} and mean nothing by it"), () => { Gain(k); Ability(HON, -2); Bond(i, 10); return T("You nod in a way that could mean anything. It will be remembered as a yes."); }),
                Option(T("Say that you may stand yourself"), () => { Back(G.id); Bond(i, -15); Fame(3); return T($"{n} puts down the spoon."); }));
        }, 48);
        Happening("el-story", () => VotesHere() && Bid().back == G.id ? 6 : 0, () => Scene(T("A story about you"), T("In every inn on the north road they are telling how you once sold the same horse to three brothers. It was two brothers."),
            Test(T("Tell it yourself, and better"), "Charm", Ability(CHA), 46, () => { SwayAll(9); Fame(4); return T("By spring it is the story of how clever you are."); }, () => { SwayAll(-6); return T("You leave out the second brother. Somebody puts him back in."); }),
            Option(T("Give the brothers a horse each"), () => { Gain(-Math.Min(Money(), Scale() * 12)); SwayAll(6); return T("They ride about on them, being grateful."); }), Option(T("Find out who began it"), () => { G.secrets++; return T("It was a rival’s cook. Cooks know things, and this one now tells them to you."); })), 14);
    }
}
