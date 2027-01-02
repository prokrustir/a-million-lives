namespace Lives.Play;

using static Lives.Engine.Defs;
using static Lives.Play.Words;
using Lives.Engine;

/// <summary>A place at the table: one player, the life they live, and what they follow. The first belongs to the person at the screen.</summary>
public sealed class Seat
{
    public Life? life;
    public List<Game.Followed> followed = new(); public List<Line> news = new();
    /// <summary>The journals of the lives this player has lived before.</summary>
    public List<Chronicle> lived = new();
    /// <summary>For a seat that a language model has: the service and model that play it, or nothing when another program does; how many moves it may make, 0 for no limit.</summary>
    public string address = "", model = ""; public int moves;
    /// <summary>A number that stays the same as long as the seat is there. It is part of the address for other programs.</summary>
    public int number;
    /// <summary>How many months this player is ready to let pass.</summary>
    [System.Text.Json.Serialization.JsonIgnore] public int left;
    /// <summary>Nobody is playing this life now. It goes on by habit, and nobody waits for it.</summary>
    [System.Text.Json.Serialization.JsonIgnore] public bool idle;
    /// <summary>What the player has said last, or why they stopped.</summary>
    [System.Text.Json.Serialization.JsonIgnore] public string said = "";
    /// <summary>Questions from other players that wait until the present one is answered.</summary>
    internal readonly Queue<Func<SceneData?>> asks = new();
}

// Several players in one world: who sits at the table, a month that passes for all of them at once, and what they do to one another.
public static partial class Game
{
    public static Seat At(Hand h) => (Seat)(h.seat ??= new Seat());
    /// <summary>The seat of whoever is acting now.</summary>
    public static Seat Here => At(Sim.Mine);
    /// <summary>The life being lived. Empty while the player only watches the world.</summary>
    public static Life G { get => Here.life!; set => Here.life = value; }
    public static List<Followed> followed { get => Here.followed; set => Here.followed = value; }
    public static List<Line> news { get => Here.news; set => Here.news = value; }
    public static List<Chronicle> lived { get => Here.lived; set => Here.lived = value; }
    /// <summary>The journal and the deeds of a life that the player lives or has lived, or null.</summary>
    public static Chronicle? ChronicleOf(int i) => G != null && G.id == i ? new Chronicle { id = i, name = FullName(i), log = G.log, deeds = G.deeds, book = G.dead != null ? G.dynasty.LastOrDefault() : null } : lived.Find(c => c.id == i);
    /// <summary>Every life played in this world, the present one first and then from the latest to the earliest. Forebears from saves that kept no journals have only the word of the family book.</summary>
    public static List<Chronicle> LivesPlayed()
    {
        var all = lived.Concat((G?.dynasty ?? []).Where(d => d.id != G!.id && lived.All(c => c.id != d.id)).Select(d => new Chronicle { id = d.id, name = d.name, book = d })).OrderByDescending(c => c.log.Count > 0 ? c.log[^1].m : c.book?.death ?? 0);
        return G == null ? all.ToList() : all.Prepend(ChronicleOf(G.id)!).ToList();
    }
    /// <summary>Put the journal of the present life away, to be read later.</summary>
    static void PutAway() { if (G != null) Store(ChronicleOf(G.id)!); }
    /// <summary>One person has one journal, also when several players lived their life.</summary>
    static void Store(Chronicle c)
    {
        if (lived.Find(x => x.id == c.id) is not { } had) { lived.Add(c); return; }
        had.log = had.log.Concat(c.log).OrderBy(l => l.m).ToList(); had.deeds = had.deeds.Concat(c.deeds).ToList(); had.book = c.book ?? had.book; had.ai &= c.ai;
    }
    /// <summary>Whether anybody else plays in this world.</summary>
    public static bool Shared => Sim.hands.Count > 1;
    static bool Lives(Hand h) => At(h).life is { dead: null };
    /// <summary>The other player who lives as this person, or null.</summary>
    public static Hand? Other(int i) => Sim.HandOf(i) is { } h && h != Sim.Mine && At(h).life?.id == i ? h : null;
    /// <summary>Whether somebody else at the table lives as this person, so that nobody can take their life over.</summary>
    static bool Played(int i) => Other(i) != null;

    /// <summary>A new player sits down and takes up the life of person i.</summary>
    public static Hand SitDown(int i, string address, string model, int moves)
    {
        var h = new Hand { seat = new Seat { number = Sim.hands.Max(x => At(x).number) + 1, address = address, model = model, moves = moves } };
        Sim.hands.Add(h); Sim.For(h, () => NewLife(i)); return h;
    }
    /// <summary>A player leaves the table. The person they were lives on like everybody else, and whoever sits at the screen keeps the journals.</summary>
    public static void StandUp(Hand h) { if (h == Sim.hands[0]) return; Sim.For(h, Leave); Sim.hands.Remove(h); Sim.For(Sim.hands[0], () => At(h).lived.ForEach(c => { c.ai = true; Store(c); })); }

    // ---- the month
    /// <summary>How things stood for a player before the month began.</summary>
    sealed record Before(HashSet<int> Kids, int Title, int Tid, int Realm);
    /// <summary>One month of the player's life, and of everyone else's. Everybody at the table lives through it.</summary>
    public static void Step() { if (G.dead == null && G.pending == null) StepAll(); }
    /// <summary>The same, whatever state the player is in: for a month that others are waiting for.</summary>
    public static void StepAll()
    {
        var all = Sim.hands.ToList(); var was = new Dictionary<Hand, Before>();
        foreach (var h in all) Sim.For(h, () => { if (At(h).idle && Lives(h) && G.pending != null) ByHabit(); if (Lives(h)) was[h] = BeforeMonth(); });
        if (TickWorld()) foreach (var h in all) Sim.For(h, () => { if (G == null) return; RemapGame(); if (was.TryGetValue(h, out var w)) was[h] = w with { Kids = w.Kids.Select(Moved).ToHashSet(), Title = G.dead == null ? Me().title : 0 }; });
        foreach (var h in all) if (was.TryGetValue(h, out var w)) Sim.For(h, () => { Fate(); if (G.dead == null) AfterMonth(w); NextAsk(); });
        foreach (var h in all) Sim.For(h, Fate);
        foreach (var h in all) { var s = At(h); if (s.left > 0) s.left--; if (s.life is { } g && (g.pending != null || g.dead != null)) s.left = 0; }
    }
    /// <summary>A life that nobody plays answers for itself, as the dice fall.</summary>
    static void ByHabit() { for (int k = 0; k < 6 && G.pending != null && G.dead == null; k++) Answer(Between(0, G.pending.opts.Count - 1)); G.pending = null; }
    /// <summary>A player whose person was killed by somebody else learns of it here.</summary>
    public static void Fate() { if (G is { dead: null } && G.id >= 0 && !P(G.id).Has(ALIVE)) Die(P(G.id).cause); }

    // ---- between players
    /// <summary>Tell the player who lives as person i something, in words made for them.</summary>
    static void Tell(int i, Func<string> what, string tone = "news", Action? also = null) { if (Other(i) is { } h && Lives(h)) Sim.For(h, () => { Say(what(), tone); also?.Invoke(); At(h).left = 0; }); }
    /// <summary>Put a question to another player. They answer when they come to it.</summary>
    static void Question(Hand h, Func<SceneData?> make) { At(h).asks.Enqueue(make); Sim.For(h, NextAsk); }
    static void NextAsk() { var s = Here; while (G is { dead: null, pending: null } && s.asks.TryDequeue(out var make)) { G.pending = make(); if (G.pending != null) s.left = 0; } }

    public const int WordsMost = 400;
    /// <summary>Say something to another player, wherever they are. It costs no time.</summary>
    public static string SpeakTo(Hand to, string words)
    {
        words = words.Replace('\n', ' ').Trim(); if (words == "") return T("You say nothing."); if (words.Length > WordsMost) words = words[..WordsMost] + "…"; if (!Living || !Lives(to)) return T("There is nobody to hear it.");
        int me = G.id, them = At(to).life!.id; Say(T($"You say to {FullName(them)}: “{words}”"), "act"); Sim.For(to, () => { BondWith(me); Say(T($"{FullName(me)} says to you: “{words}”"), "word"); At(to).left = 0; }); return T($"{NameOf(them)} has heard you.");
    }
    /// <summary>What another player hears of a deed done to them. `was` tells how things stood before it.</summary>
    static void Heard(string id, int i, bool wed)
    {
        int me = G.id; if (Other(i) == null) return; string n() => FullName(me); bool alive = Alive(i);
        if (!alive) return; // they learn of their death in another way
        switch (id)
        {
            case "talk": Tell(i, () => T($"{n()} has come to spend time with you.")); break; case "letter": Tell(i, () => T($"{n()} has written you a letter.")); break; case "visit": Tell(i, () => T($"{n()} has come a long way to see you.")); break;
            case "gift": Tell(i, () => T($"{n()} gives you a gift."), "good"); break; case "insult": Tell(i, () => T($"{n()} insults you in front of others."), "bad"); break; case "flirt": Tell(i, () => T($"{n()} speaks to you of love.")); break;
            case "leave": if (wed && Me().spouse != i) Tell(i, () => T($"{n()} has had your marriage declared void."), "bad"); else Tell(i, () => T($"{n()} has asked to annul your marriage. The clergy refused."), "bad"); break;
            case "tryst": Tell(i, () => T($"{n()} has spent the night with you.")); break; case "verses": Tell(i, () => T($"{n()} has written verses for you.")); break;
            case "breakoff": Tell(i, () => T($"{n()} has ended things between you."), "bad"); break; case "teach": Tell(i, () => T($"{n()} teaches you something."), "good"); break; case "endow": Tell(i, () => T($"{n()} gives you money for a start in life."), "good"); break;
            case "disown": Tell(i, () => T($"{n()} has disowned you."), "bad"); break; case "mend": Tell(i, () => T($"{n()} offers you a hand in peace.")); break; case "friend": Tell(i, () => T($"{n()} swears friendship to you."), "good"); break;
            case "duel": Tell(i, () => T($"{n()} has fought you. You are hurt: your health is {Round(Me().health)}."), "bad"); break; case "murder": Tell(i, () => T($"{n()} has tried to murder you."), "bad"); break;
            case "rob": Tell(i, () => T("Somebody has been through your things. Money is missing."), "bad"); break; case "askmoney": Tell(i, () => T($"{n()} has asked you for money.")); break;
        }
    }
    /// <summary>Ask another player to marry. They decide themselves.</summary>
    static string AskHand(int i)
    {
        int me = G.id; var from = Sim.Mine; var to = Other(i)!;
        bool still() => Alive(me) && Alive(i) && P(me).spouse == NONE && P(i).spouse == NONE && G.id == i;
        Question(to, () => !still() ? null : Scene(T("Somebody asks for your hand"), T($"{Titled(me)}, {AgeOf(P(me))} years old, {A(Words.OCC[P(me).occ])} of {SNAME[P(me).sett]}, asks you to marry. Nobody else can answer this for you."),
            Option(T("Yes"), () =>
            {
                if (!still()) return T("It is too late for that."); int home = Me().sett; Sim.Wed(me, i); if (Me().sett != home && P(me).sett == home) Travel(home, true); Bond(me, 20); Mood(20); Deed(T($"married {FullName(me)}"));
                Sim.For(from, () => { if (G?.id == me) { Say(T($"{FullName(i)} says yes. You are married."), "big"); Bond(i, 20); Mood(20); Deed(T($"married {FullName(i)}")); Here.left = 0; } }); return T($"You marry {FullName(me)}.");
            }),
            Option(T("No"), () => { Sim.For(from, () => { if (G?.id == me && G.dead == null) { Say(T($"{FullName(i)} says no."), "bad"); Mood(-10); } }); return T($"You tell {NameOf(me)} that it cannot be."); })));
        return T($"You have asked {NameOf(i)}. You will hear the answer.");
    }
}
