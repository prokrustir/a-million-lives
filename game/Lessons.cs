namespace Lives.Play;

using Lives.Engine;
using static Lives.Engine.Defs;

/// <summary>
/// The tutorial: a dozen short lessons told while a real life goes on. Each says one thing, asks for one thing to be tried, and may be
/// skipped. Nothing about the life is different from any other, so when the lessons end it simply goes on.
/// </summary>
public static partial class Game
{
    /// <summary>Tab is where the thing to try is found; Done tells whether it has been tried (never, for lessons that are only read).</summary>
    public sealed record Lesson(string Tab, string Title, Func<string> Text, string Try, Func<bool>? Done);
    public static readonly Lesson[] LESSONS =
    [
        new("life", "This is you", () => T($"You are {NameOf(G.id)}, {AgeOf(Me())}, of {SNAME[Me().sett]}. You were not made for this lesson: {NameOf(G.id)} was born here, has a family here, and would have gone on without you. The bars on the Life page show how you are. Health at nothing means death. Spirits, strain and renown change what you can manage."),
            "Press your name at the top of the window and read who you are.", () => Noted("me")),
        new("life", "Time goes by the month", () => T(OnPhone ? "Nothing moves until you say so. Month, below the page, lets one month pass for you and for everyone alive. Season and Year let more pass, and stop by themselves when something needs you. Your journal, at the bottom of the Life page, keeps what happened." : "Nothing moves until you say so. Month, at the top, lets one month pass for you and for everyone alive. Season and Year let more pass, and stop by themselves when something needs you. Your journal, at the bottom of the Life page, keeps what happened."),
            "Press Month.", () => Month() > G.flags["l.month"]),
        new("life", "Things happen, and you choose", () => T("Now and then something happens that only you can answer. The number at the right of an answer is its chance of success. It comes from your abilities, skills, renown and health, and the words below the answer say which of them count. Answers without a number always work, but they may cost you something."),
            "Something lies in the road. Choose an answer.", () => G.pending == null),
        new("life", "Ordinary days", () => T("Most of a life is ordinary days. On the Life page you choose what yours are spent on. Working hard brings more money and more strain, study makes you cleverer, prayer and rest and company do you other good. You live by what your work pays, less tax and the cost of living, and the line below tells you what is left each month."),
            "Choose something else for your days. You can change it back at any time.", () => (Array.FindIndex(ROUTINES, r => r.Id == G.routine) + 1) != (int)G.flags["l.routine"]),
        new("deeds", "Two deeds a month", () => T("Besides your ordinary days you have time for two deeds each month. The Deeds page shows only what somebody of your age, rank and place can do, so the list changes as you do. A price and a chance stand at the right."),
            "Do one of the deeds. “Meet someone new” and “Work through the nights” are safe ones to begin with.", () => G.acts < 2),
        new("folk", "Everyone is somebody", () => T("Everyone you meet has a trade, a home, a temper and a history, and remembers how you treated them. The number beside a name is what they feel for you, from deep hatred below nothing to devotion near a hundred. Friends help you when things go wrong. Enemies do not wait for that."),
            "Open somebody on the People page. What you can do together is listed there, and each thing takes one of your two deeds.", () => Noted("person")),
        new("deeds", "Taking up a trade", () => T("“Take up a trade” on the Deeds page is how you change your work. It lists the trades of your town, what each pays in a month, and the chance that somebody takes you on, which grows with the right ability and with skill. If they refuse, you have lost one deed and may ask again. Skill grows by doing the work, and better skill is better pay. Land, a business or a title can feed you without any trade."),
            "Open “Take up a trade” and look. You can close the list without choosing.", () => Noted("trade")),
        new("market", "Buying, selling and leagues", () => T("Prices follow what a place grows, makes and lacks, so the same sack is dear in one town and cheap in the next. The Trade page shows where. Distances are in leagues. One league is about an hour on foot, so ten leagues are a long day. The farther a place is, the more it costs to carry goods or to move there, and the more can happen on the road."),
            "Look at the Trade page.", () => Noted("market")),
        new("life", "The map, and moving", () => T(OnPhone ? "Every dot on the map is a real place, with its own work, walls, rats and gossip. Open the Map tab, drag to look around, and use two fingers to come closer. Press a place to see who lives there and what it needs. “Move here” takes you there, and the move takes the whole month. Towns pay better, and are sick more often." : "Every dot on the map is a real place, with its own work, walls, rats and gossip. Drag to look around and use the wheel to come closer. Open a place to see who lives there and what it needs. “Move here” takes you there, and the move takes the whole month. Towns pay better, and are sick more often."),
            "Press any place on the map.", () => Noted("sett")),
        new("life", "Staying alive", () => T("Strain comes from hard work, grief and worry, and too much of it makes you ill. Rest, company and a quiet month bring it down. Plague, hunger and war come to whole towns, and a careful person hears of them in time: leave, shut the door, or buy grain before it is dear. You can also borrow, but a debt has a day, and the lender remembers it."), "", null),
        new("tree", "Love, children, and who comes after you", () => T("“Look for a match” under Deeds shows people who might marry you. Get to know them first and the chance grows. Children come of themselves, grow up, and take after both of you. When you die, you go on as one of them, or as a grandchild, niece, nephew, brother or sister, with what you left behind. So a life is short, but a family can be long."),
            "Look at the Family page.", () => Noted("tree")),
        new("life", "The rest is yours", () => T($"There is no goal but the one you choose. An ambition on the Life page gives you something to work for. You may become a mayor, a bishop, a thief or a grandmother. The Menu saves your world, and it also saves itself while you live. This was never a rehearsal: {NameOf(G.id)} is really here, and the life goes on from this month."), "", null),
    ];
    /// <summary>The lesson being told, from 1, or 0 for none.</summary>
    public static int LessonNow => G == null || G.dead != null ? 0 : (int)G.flags["lesson"];
    static bool Noted(string what) => G.flags["l." + what] != 0;
    /// <summary>On a phone things stand elsewhere, and there is no wheel.</summary>
    public static bool OnPhone;
    /// <summary>The window tells what the player has looked at.</summary>
    public static void Note(string what) { if (LessonNow > 0) G.flags["l." + what] = 1; }
    /// <summary>Go to a lesson; past the last one, or at 0, the lessons are over.</summary>
    public static void Teach(int n)
    {
        if (G == null) return;
        if (G.pending?.id == "lesson") G.pending = null;
        foreach (var k in new[] { "me", "person", "trade", "market", "sett", "tree" }) G.flags["l." + k] = 0;
        G.flags["lesson"] = n > LESSONS.Length ? 0 : n; G.flags["l.month"] = Month(); G.flags["l.routine"] = Array.FindIndex(ROUTINES, r => r.Id == G.routine) + 1;
        if (n == 3 && G.pending == null) { G.pending = LostPurse(); G.pending.id = "lesson"; }
        if (n == 5) G.acts = 2;
    }
    static SceneData LostPurse() => Scene(T("A purse in the road"), T("A purse lies in the road with eleven pence in it and nobody near. It is a good purse. Somebody is going to be sorry."),
        Test(T("Ask from door to door whose it is"), "Charm", Ability(CHA), 32, () => { Fame(4); Mood(6); return T("The fifth door is the right one. An old woman counts the pence twice and tells the whole street about you."); }, () => { Mood(-1); return T("Nobody owns up to losing it, and three people own up to it at once. You leave it with the priest."); }),
        Option(T("Leave it at the shrine"), () => { Mood(3); return T("The priest nods. Next week somebody has lit a candle for an honest stranger."); }),
        Option(T("Keep it"), () => { Gain(0.05); return T("Eleven pence. The purse is good too, but you will not be able to wear it here."); }, T("Nobody saw. Probably.")));

    /// <summary>Somebody for a first life: young, free, well, unmarried, with a family around them and a trade to outgrow.</summary>
    public static int Beginner()
    {
        int best = NONE; double most = double.MinValue; int from = (int)(Rnd() * Sim.live.Count);
        for (int k = 0; k < Sim.live.Count && (k < 60000 || best == NONE); k++)
        {
            int i = Sim.live[(from + k) % Sim.live.Count]; var p = P(i); int age = AgeOf(p);
            if (age is < 16 or > 19 || p.cls < FREE || p.cls > TOWN || p.title != 0 || p.spouse != NONE || p.ill != 0 || p.army != 0 || p.Has(JAILED) || p.health < 70 || p.occ is not (FARMER or LABOURER or HERDER or SERVANT)) continue;
            double good = (Alive(p.mother) ? 2 : 0) + (Alive(p.father) ? 2 : 0) + Math.Min(3, Siblings(i).Count(Alive)) + (S(p.sett).kind > 0 ? 2 : 0) + p.health / 50.0 + Rnd();
            if (good > most) { most = good; best = i; }
        }
        return best != NONE ? best : Search(new Query { ageMin = 16, ageMax = 24, max = 1 }).Ids.FirstOrDefault(NONE);
    }
}
