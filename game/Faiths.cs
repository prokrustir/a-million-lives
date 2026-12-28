namespace Lives.Play;

using static Lives.Engine.Defs;
using static Lives.Engine.Sim;
using Lives.Engine;

// Standing at the head of a faith, being chosen to it, and changing what it asks.
public static partial class Game
{
    /// <summary>What the head of each faith is called.</summary>
    static readonly (string He, string She)[] HEADS =
    [
        ("High Hearthkeeper", "High Hearthkeeper"), ("High Patriarch", "High Matriarch"), ("Archdruid", "Archdruidess"), ("Grand Hierophant", "Grand Hierophant"), ("Keeper of the Lantern", "Keeper of the Lantern"), ("Voice of the Sky", "Voice of the Sky"),
        ("Eldest", "Eldest"), ("Master of the Forge", "Mistress of the Forge"), ("High Blood-speaker", "High Blood-speaker"), ("First Preacher", "First Preacher"), ("First of the Few", "First of the Few"), ("First Mender", "First Mender"),
    ];
    public static string HeadName(int f, bool female) => T(female ? HEADS[f].She : HEADS[f].He);
    /// <summary>Each change: what the player orders, what it does, and how the chronicle tells it.</summary>
    public static readonly Dictionary<Reform, (string Name, string Why, string News)> REFORMS = new()
    {
        [Reform.ClergyMayWed] = ("Let the clergy marry", "Vows no longer forbid a family.", "the clergy may marry"),
        [Reform.ClergyVow] = ("Forbid the clergy to marry", "Those who serve the altar belong to nobody else.", "the clergy may no longer marry"),
        [Reform.WomenServe] = ("Admit women to the altar", "Women may be priests, bishops and more.", "women may serve at the altar"),
        [Reform.WomenBarred] = ("Close the altar to women", "Only men may be priests.", "women may no longer serve at the altar"),
        [Reform.Tolerance] = ("Preach forbearance", "Other faiths are neighbours, not enemies.", "other faiths are to be left in peace"),
        [Reform.Strictness] = ("Preach purity", "Those outside the faith are to be shunned.", "those of other faiths are to be shunned"),
        [Reform.Alms] = ("Open the treasury to the poor", "A larger part of every gift goes to the hungry.", "more of every gift goes to the poor"),
        [Reform.EndTrials] = ("End the witch trials", "No one is to burn on a neighbour’s word.", "witch trials are forbidden"),
        [Reform.Witchfinders] = ("Send out witchfinders", "The gifted will live in fear.", "witchfinders are sent out"),
        [Reform.HolyWar] = ("Bless the sword", "War for the faith is holy.", "war for the faith is holy"),
        [Reform.Peace] = ("Preach peace", "No war is holy.", "no war is holy"),
    };
    public static double Followers(int f) => setts.Sum(z => (double)z.faithn[f]);
    /// <summary>Whether the player may order changes in this faith: as its head, or as a ruler of that faith, who finds it harder.</summary>
    public static bool MayReform(int f) => Living && Me().faith == f && (heads[f] == G.id || Me().title == 3) && !Me().Has(JAILED);
    public static double ReformOdds(int f)
    {
        var p = Me(); int h = heads[f]; bool head = h == G.id;
        return Odds((Ability(CHA) + Ability(PIE)) * 0.22 + p.rep * 0.35 + (head ? 32 : Alive(h) ? BondWith(h).v * 0.3 + 6 : 12) + (p.title == 3 ? R(p.tid).legit * 12 : 0), 48);
    }
    public static int ReformWait() => (int)Math.Max(0, G.seen.Get("reform", -99) + 12 - Month());
    public static string DoReform(int f, Reform k)
    {
        if (!MayReform(f) || !Open(f, k)) return T("That is not possible now.");
        if (ReformWait() > 0) return T("The last change has not yet been read out in every village.");
        if (G.acts < 1) return T("You have no time left this month."); G.acts--; G.seen["reform"] = Month();
        if (!Chance(ReformOdds(f)))
        {
            Fame(-6); Strain(10); if (Alive(heads[f]) && heads[f] != G.id) Bond(heads[f], -15);
            return T("The council sits for nine days, eats a great deal, and decides to decide later.");
        }
        Change(f, k, G.id); G.lastEv++; Fame(7); Ability(AMB, 1); Deed(T($"changed the faith: {T(REFORMS[k].News)}"));
        if (k is Reform.WomenServe or Reform.ClergyMayWed or Reform.EndTrials && Chance(0.25)) { foreach (var v in provs) if (v.faith == f) v.unrest = Math.Min(1, v.unrest + 0.05f); return T("It is read from every pulpit. In some places the pulpit is then broken up for firewood."); }
        return T("It is read from every pulpit, and by the spring nobody remembers that it was ever otherwise.");
    }
    /// <summary>A ruler makes a church of his own.</summary>
    public static string DoBreakAway()
    {
        var p = Me(); if (p.title != 3 || heads[p.faith] == G.id) return T("That is not possible now."); if (G.acts < 1) return T("You have no time left this month."); G.acts--;
        int old = heads[p.faith], f = BreakAway(p.tid, G.id); if (f == NONE) return T("The world is already full of new teachings. Yours is taken for one of the others.");
        G.lastEv++; newFaiths[f] = FAITH[f][0]; if (Alive(old)) Bond(old, -80); R(p.tid).legit = Math.Max(0, R(p.tid).legit - 0.15f); R(p.tid).stability = Math.Max(0, R(p.tid).stability - 0.15f); Deed(T("broke with the old faith and founded a church of the realm"));
        G.pending = Scene(T("What shall it be called?"), T("The bishops of the realm kneel in a row. Some of them are very slow about it."), new Opt { t = T("Give it a name"), ask = T("Name your faith"), f = t => { if (t != "") newFaiths[f] = t; NameFaiths(); return T($"They say it back to you, all together: {FAITH[f][0]}."); } }, Option(T($"Keep the name the people use: {FAITH[f][0]}"), () => T("It was already theirs.")));
        return T("You are the head of the faith in your own land from today. The abbeys are being counted.");
    }

    // ---- the empty seat
    static bool MayStandForHead(Soul p) => p.title == 0 && MayLead(G.id, p.faith) && !p.Has(JAILED) && (CareerRank() >= 3 || p.occ == BISHOP);
    static double ChosenOdds() { int f = Me().faith, rival = Favourite(f); double mine = Weight(G.id) + G.favour * 0.5 + G.flags["backers"] * 9 + CareerRank() * 6; return Limit(1 / (1 + Math.Exp(((rival == NONE ? 0 : Weight(rival)) - mine) / 14)), 0.03, 0.95); }
    static SceneData? SeatEmpty()
    {
        var p = Me(); if (heads[p.faith] != NONE || !MayStandForHead(p) || Month() - G.seen.Get("seat", -99) < 6) return null;
        G.seen["seat"] = Month(); int f = p.faith, rival = Favourite(f); var o = ChosenOdds();
        string lost() { if (rival != NONE) Raise(f, rival); return rival == NONE ? T("Nobody is chosen.") : T($"The smoke is for {FullName(rival)}."); }
        return Scene(T("The seat is empty"), T($"The {HeadName(f, false)} is dead. The great of {FAITH[f][0]} are locked in until they agree. {(rival == NONE ? "" : T($"Most of them speak of {FullName(rival)}."))}"),
            new Opt { t = T("Let your name be spoken"), d = T("Rank, learning, renown and backers"), o = o, f = _ => { if (!Chance(o)) { Mood(-10); return lost(); } BecomeHead(f); return T("They kneel, one after another. The floor is cold, and you find that you are thinking about the floor."); } },
            Option(T("Lend your voices to the strongest"), () => { if (rival != NONE) Bond(rival, 40); G.favour += 8; Gain(Scale() * 10); return lost(); }),
            Option(T("Stay out of it"), () => { Ability(HON, 1); return lost(); }));
    }
    static void BecomeHead(int f)
    {
        bool crown = HolyRealm(f) >= 0; Raise(f, G.id); if (crown) SetPlayer(G.id); G.lastEv = eventCount; G.occ = Me().occ; Fame(30); Mood(20); G.flags["backers"] = 0;
        Say(T($"You are the {HeadName(f, IsF())}, the head of {FAITH[f][0]}."), "big"); Deed(T($"was chosen to lead {FAITH[f][0]}"));
    }
    static void RegisterFaiths()
    {
        Action("backers", "Faith", "Gather backers", "The seat of the head of the faith will be empty one day. Suppers, letters, promises.",
            p => Fit(p) && MayStandForHead(p) && heads[p.faith] != G.id && G.flags["backers"] < 8,
            _ =>
            {
                Gain(-Math.Min(Money(), Scale() * 5));
                if (Try((Ability(CHA) + Ability(AMB)) / 2.0 + Me().rep * 0.1, 48)) { G.flags["backers"]++; return T($"One more who will remember your name when the doors are locked. You have {G.flags["backers"]}."); }
                Strain(5); return T("He eats your swan and says that he will pray about it.");
            },
            cost: _ => Scale() * 5, odds: p => Odds((Ability(CHA) + Ability(AMB)) / 2.0 + p.rep * 0.1, 48));
        Action("depose", "Faith", "Call a council against the head of the faith", "If the great of the faith follow you, the seat is yours. If not, you will not be forgiven.",
            p => Fit(p) && MayStandForHead(p) && Alive(heads[p.faith]) && heads[p.faith] != G.id && G.flags["backers"] >= 3,
            _ =>
            {
                int f = Me().faith, old = heads[f];
                if (Chance(DeposeOdds())) { if (P(old).title == 0) Job(old, MONK); heads[f] = NONE; BecomeHead(f); Bond(old, -90); return T($"{NameOf(old)} reads the paper twice, takes off the ring, and asks whether there will be a pension."); }
                G.flags["backers"] = 0; Bond(old, -80); Fame(-15); G.career!.r = Math.Max(0, G.career.r - 2); if (G.career.r < 3) Job(PRIEST); return T("They followed you as far as the door. You are sent to a parish with more sheep than people.");
            },
            odds: _ => DeposeOdds());
        Action("synod", "Faith", "Send out a letter to all the faithful", "To be read aloud in every village, in your name.",
            p => Fit(p) && heads[p.faith] == G.id,
            _ =>
            {
                if (Try((Ability(INT) + Ability(PIE)) / 2.0, 44)) { Fame(6); foreach (var v in provs) if (v.faith == Me().faith) v.unrest = Math.Max(0, v.unrest - 0.03f); return T("In a hundred cold churches people nudge each other at the third sentence."); }
                Fame(-2); return T("It is eleven pages long. Most villages stop at the second.");
            },
            odds: _ => Odds((Ability(INT) + Ability(PIE)) / 2.0, 44));
    }
    static double DeposeOdds() { int h = heads[Me().faith]; return h == NONE ? 0 : Limit(1 / (1 + Math.Exp((Weight(h) + 22 - Weight(G.id) - G.flags["backers"] * 9) / 14)), 0.03, 0.9); }
    static void Job(int i, int o) { P(i).occ = o; }
}
