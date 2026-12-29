namespace Lives.Play;

using static Lives.Engine.Defs;
using static Lives.Play.Words;
using Lives.Engine;

// What the player can choose to do: work, love, crime, war, rule.
public static partial class Game
{
    static void RegisterDeeds()
    {
        // livelihood
        Action("trade", "Livelihood", "Take up a trade", "Look for a place in another line of work.",
            p => BodyAge(p) >= 12 && AtLiberty(p) && p.title < 2 && !p.Has(LEVY),
            arg =>
            {
                int o = arg.Number; var t = Trades().Find(x => x.o == o);
                if (t == null) return T("That trade is closed to you here.");
                if (Chance(t.odds)) { Job(o); if (o == 18 && Me().cls < TOWN && Me().cls > SERF) Me().cls = TOWN; Mood(5); return T($"You are taken on as {A(OCC[o])}."); }
                Strain(4);
                return T($"Nobody will take you on as {A(OCC[o])}. Perhaps later, or elsewhere.");
            },
            need: "trade");
        Action("extra", "Livelihood", "Work through the nights", "Extra pay for extra sweat.",
            p => Fit(p) && p.title == 0 && p.occ != 0 && p.occ is not (BEGGAR or RETIRED),
            _ => { var g = ProvOf(Me()).inc[Me().occ] * 0.45; Gain(g); Strain(9); if (Chance(0.4)) Learn("skill", 1); return T($"You earn an extra {Coin(g)}."); });
        Action("master", "Livelihood", "Present a masterpiece", "Ask the guild to name you a master. Needs skill 60.",
            p => Fit(p) && p.skill >= 60 && G.flags["master"] == 0 && p.occ is MILLER or BAKER or BREWER or SMITH or CARPENTER or MASON or WEAVER or TAILOR or TANNER or POTTER or BUTCHER or JEWELLER or ARMOURER or SHIPWRIGHT or APOTHECARY,
            _ =>
            {
                Gain(-Scale() * 3);
                if (Try(Me().skill + Me().rep * 0.2, 68))
                {
                    G.flags["master"] = Me().occ; Fame(14); Learn("skill", 6);
                    if (Me().cls == FREE) Me().cls = TOWN;
                    Deed(T($"became a master {OCC[Me().occ]}"));
                    return T("The masters pass your work from hand to hand and nod. You are one of them now.");
                }
                Mood(-8);
                return T("The masters find fault with the work. You may try again.");
            },
            cost: _ => Scale() * 3,
            odds: p => Odds(p.skill + p.rep * 0.2, 68));
        Action("buyland", "Livelihood", "Buy land", "Put coin into fields that pay rent every month.",
            p => Fit(p) && p.cls != SERF && p.cls != THRALL,
            arg =>
            {
                double x = arg.Amount; var v = Math.Min(Money(), x);
                if (v < 50) return T("You have too little to buy even a strip of field.");
                Gain(-v); Me().land += v * 0.95;
                return T($"You buy land worth {Coin(v * 0.95)}.");
            },
            need: "sum");
        Action("sellland", "Livelihood", "Sell land", "Turn fields back into coin.",
            p => Fit(p) && p.land > 50,
            arg => { double x = arg.Amount; var v = Math.Min(Me().land, x); Me().land -= v; Gain(v * 0.88); return T($"You sell land and receive {Coin(v * 0.88)}."); },
            need: "sum");
        Action("invest", "Livelihood", "Buy a business", "A workshop, an inn, a mill, a ship or a counting house that earns while you do other things.",
            p => Fit(p) && p.cls >= FREE,
            arg =>
            {
                string k = arg.Word; var a = ASSETS[k]; var c = a.cost * Scale();
                if (Money() < c) return T($"You would need {Coin(c)}.");
                Gain(-c); G.assets.Add(new Asset { k = k, s = Me().sett, price = c }); Fame(3);
                return T($"You now own {A(a.n)} in {SNAME[Me().sett]}.");
            },
            need: "asset");
        Action("borrow", "Livelihood", "Borrow money", "Two years to repay, with a fifth on top.",
            p => Fit(p) && p.cls >= FREE && S(p.sett).kind >= 2 && !G.loans.Any(l => l.owe),
            _ =>
            {
                var c = Math.Max(Scale() * 12, Me().land * 0.5 + Scale() * Me().rep * 0.3); Gain(c);
                G.loans.Add(new Loan { owe = true, sum = c * 1.2, due = Month() + 24, to = NONE });
                return T($"A moneylender counts out {Coin(c)}. You owe {Coin(c * 1.2)} by {DateOf(Month() + 24)}.");
            });
        Action("lend", "Livelihood", "Lend money", "Lend to a neighbour at interest, and hope.",
            p => Fit(p) && Money() > Scale() * 25 && p.cls >= TOWN,
            _ =>
            {
                var i = SomeoneHere(q => Grown(q) && q.cls >= FREE);
                if (i == NONE) return T("Nobody needs your money.");
                var c = Money() * 0.2; Gain(-c); G.loans.Add(new Loan { sum = c * 1.22, due = Month() + 18, to = i }); Bond(i, 8);
                return T($"You lend {Coin(c)} to {FullName(i)}, {A(OCC[P(i).occ])}.");
            });
        Action("beg", "Livelihood", "Beg for alms", "Swallow your pride at the church door.",
            p => AtLiberty(p) && Money() < Scale() && p.title == 0,
            _ => { var g = Scale() * (0.15 + Rnd() * 0.5); Gain(g); Mood(-4); Fame(-1); return T($"Passers-by spare you {Coin(g)}."); });
        Action("freedom", "Bondage", "Buy your freedom", "Pay your lord to be released from bondage.",
            p => Fit(p) && p.cls < FREE,
            _ =>
            {
                var c = Scale() * 14;
                if (Money() < c) return T($"Your lord asks {Coin(c)}.");
                Gain(-c); Unbind(); Mood(30); Fame(5); Deed(T("bought freedom from bondage"));
                return T("The steward reads out the charter. You belong to yourself.");
            },
            cost: _ => Scale() * 14);
        Action("runaway", "Bondage", "Run from your lord", "A year and a day in a town makes you free, if they do not catch you.",
            p => Fit(p) && p.cls < FREE,
            _ =>
            {
                var t = V(S(Me().sett).prov).town;
                if (Try(Ability(AGI) + G.secrets * 5, 48))
                {
                    Travel(t); Unbind(); Me().Set(WANTED); Job(LABOURER); Mood(15);
                    return T("You slip away before dawn and lose yourself among the townsfolk.");
                }
                Heal(-22); Fame(-8); Mood(-15);
                return T("The lord’s men ride you down and flog you in front of the village.");
            },
            odds: _ => Odds(Ability(AGI) + G.secrets * 5, 48));

        // mind and body
        Action("book", "Mind and body", "Study with a teacher", "Pay for lessons in letters, numbers and law.",
            p => AtLiberty(p) && BodyAge(p) >= 6,
            _ =>
            {
                var c = Scale() * 1.2;
                if (Money() < c && BodyAge(Me()) >= 14) return T($"Lessons cost {Coin(c)}.");
                if (BodyAge(Me()) >= 14) Gain(-c);
                else { foreach (int q in new[] { Me().father, Me().mother }) { if (Alive(q)) { P(q).wealth = Math.Max(0, P(q).wealth - c); break; } } }
                Learn("learn", 2 + (Ability(INT) > 60 ? 1 : 0) + ((S(Me().sett).bld & B_SCHOOL) != 0 ? 2 : 0));
                if (Chance(0.2)) Ability(INT, 1);
                if (Me().learn > 14) Me().Set(LITERATE);
                return T("You learn a good deal.");
            },
            cost: _ => Scale() * 1.2);
        Action("spar", "Mind and body", "Train with weapons", "Practise with a partner until your arms ache.",
            p => AtLiberty(p) && BodyAge(p) >= 9,
            _ =>
            {
                Learn("arms", 2);
                if (Chance(0.25)) Ability(STR, 1);
                Strain(3);
                if (Chance(0.05)) { Heal(-9); return T("You learn much and limp home."); }
                return T("Your guard is quicker than it was.");
            });
        Action("hunt", "Mind and body", "Go hunting", "Meat, fresh air and a little danger. Poaching, if you are not of rank.",
            p => Fit(p),
            _ =>
            {
                var p = Me(); bool g = Try(Ability(AGI) * 0.6 + p.arms * 0.4, 42); Strain(-7);
                if (p.cls < GENTRY && p.title == 0 && Chance(0.12))
                {
                    G.crime += 1; Fame(-3); Gain(-Scale());
                    return T("A forester catches you with a snare in hand. You pay the fine.");
                }
                if (Chance(0.02)) { Heal(-30); return G.dead != null ? "" : T("A boar turns on you and opens your leg."); }
                if (g) { Gain(Scale() * 0.6); Mood(5); return T("You bring home venison."); }
                return T("You see nothing but tracks.");
            });
        Action("heal", "Mind and body", "See a physician", "Purges, poultices and good advice.",
            p => p.ill > 0 || p.health < 55,
            _ =>
            {
                var c = Scale() * 1.6;
                if (Money() < c) return T($"The physician wants {Coin(c)}.");
                Gain(-c); G.care = 0.3;
                if (Chance(0.72)) { Heal(9); return T("The treatment helps."); }
                Heal(-3);
                return T("You are bled twice and feel no better.");
            },
            cost: _ => Scale() * 1.6);
        Action("magic", "Mind and body", "Practise the gift", "Reach for the power that others fear.",
            p => p.Has(GIFTED) && BodyAge(p) >= 8,
            _ =>
            {
                bool r = Try(Ability(INT) * 0.5 + G.spells * 1.6 + Me().learn * 0.3, 40);
                if (r)
                {
                    G.spells++;
                    if (G.spells == 5) { Deed(T("mastered the first workings of magic")); return T("Fire answers when you call it. You have learned the first true working."); }
                    if (G.spells % 6 == 0) { Heal(12); return T("You learn to turn the gift inward and mend yourself."); }
                    return T("The gift grows steadier in your hands.");
                }
                if (Chance(0.12)) { Heal(-18); return G.dead != null ? "" : T("The working slips and burns you from within."); }
                var w = (new[] { 0.1, 1, 0, 0.6, 0.4, 0.1, 0.2, 0.2, 0, 0.7, 0.9, 0 })[S(Me().sett).faith];
                if (Chance(0.10 * w)) { G.suspect = G.suspect + 1; Fame(-6); return T("Someone saw the light under your door. People are whispering."); }
                return T("Nothing comes, tonight.");
            },
            odds: p => Odds(Ability(INT) * 0.5 + G.spells * 1.6 + p.learn * 0.3, 40));
        Action("charm", "Mind and body", "Sell charms and cures", "Quiet trade for someone with the gift.",
            p => p.Has(GIFTED) && G.spells >= 4 && Fit(p),
            _ =>
            {
                var g = Scale() * (0.6 + G.spells * 0.08); Gain(g);
                if (Chance(0.05)) { G.suspect = G.suspect + 1; return T($"You earn {Coin(g)}, and a dark look from the priest."); }
                return T($"Your cures bring in {Coin(g)}.");
            });

        // people
        Action("meet", "People", "Meet someone new", "Fall into talk at the well, the market or the ale bench.",
            p => AtLiberty(p) && BodyAge(p) >= 4,
            _ =>
            {
                var i = Meet();
                if (i == NONE) return T("Nobody new to be found.");
                Bond(i, 5); var q = P(i);
                return T($"You get to know {Titled(i)}, {AgeOf(q)}, {A(OCC[q.occ])}. {(BondWith(i).v > 15 ? T("You like each other at once.") : BondWith(i).v < -8 ? T("You do not take to each other.") : "")}");
            });
        Action("feast", "People", "Give a feast", "Food and drink for everyone you know.",
            p => Fit(p) && Money() > Scale() * 6,
            _ =>
            {
                var c = Math.Max(Scale() * 5, Money() * 0.04); Gain(-c); var n = 0;
                foreach (int i in Known()) { if (Alive(i) && P(i).sett == Me().sett) { Bond(i, 9); n++; } }
                Fame(3 + Math.Min(6, (double)c / Scale() / 5.0)); Mood(9); Strain(-6);
                return T($"{(n != 0 ? n.ToString() : T("A few"))} guests eat and drink at your cost. It is talked about for weeks.");
            },
            cost: _ => Math.Max(Scale() * 5, Money() * 0.04));
        Action("court", "People", "Look for a match", "See who might marry you. Opens a list of real people.",
            p => BodyAge(p) >= 15 && p.spouse == NONE && !p.Has(VOW),
            _ => null,
            need: "match", freeAct: true);
        Action("nokids", "People", () => G.flags["nochild"] != 0 ? T("Hope for children") : T("Try to avoid children"), "Changes the odds of conceiving.",
            p => p.Has(FEMALE) && p.spouse != NONE && BodyAge(p) < 47,
            _ =>
            {
                G.flags["nochild"] = (G.flags["nochild"] == 0 ? 1 : 0);
                return G.flags["nochild"] != 0 ? T("You take what care the midwives advise.") : T("You leave it to fate.");
            },
            freeAct: true);

        // faith
        Action("confess", "Faith", "Seek absolution", "Lay down what weighs on you.",
            p => BodyAge(p) >= 8,
            _ => { Strain(-14); Mood(4); if (G.crime > 0) G.crime -= 1; if (Chance(0.3)) Ability(PIE, 1); return T("You leave lighter than you came."); });
        Action("tithe", "Faith", "Give to the faith", "A tenth of your coin for the poor and the altar.",
            p => Fit(p) && Money() > 20,
            _ => { var c = Money() * 0.1; Gain(-c); Fame(2 + Math.Min(8, (double)c / Scale())); if (Chance(0.5)) Ability(PIE, 1); Mood(3); return T($"You give {Coin(c)}."); });
        Action("pilgrim", "Faith", "Go on pilgrimage", "Three months on the road to the holiest place of your faith.",
            p => Fit(p) && p.title < 3 && !p.Has(LEVY),
            _ =>
            {
                G.away = 3; var d = Rnd(); Gain(-Math.Min(Money(), Scale() * 4)); Ability(PIE, 5); Fame(7); Strain(-20); Mood(12);
                Deed(T("made a pilgrimage"));
                if (d < 0.05)
                {
                    Heal(-30);
                    return G.dead != null ? "" : T("Robbers on the mountain road take your cloak and nearly your life, but you reach the shrine barefoot.");
                }
                if (d < 0.12) { CureLeprosy(); return T("At the shrine something you had carried for years is lifted from your body."); }
                var s = Between(0, Sim.setts.Count - 1);
                if (!G.visited.Contains(s)) G.visited.Add(s);
                return T($"You pass through {SNAME[s]}, sleep in barns, and stand at last before the shrine. You come home changed.");
            });
        Action("vows", "Faith", "Take holy vows", "Enter the service of the faith.",
            p => Fit(p) && p.cls != CLERGY && p.spouse == NONE && p.title == 0,
            _ =>
            {
                var p = Me();
                if (Try(Ability(PIE) + p.learn * 0.3 + p.rep * 0.2, 48))
                {
                    if ((p.Has(FEMALE) && !CREED[p.faith].Women) || p.learn < 14) Job(MONK); else Job(PRIEST);
                    p.cls = CLERGY;
                    if (CELIBATE(p.faith)) p.Set(VOW);
                    p.Set(LITERATE); p.learn = Math.Max(p.learn, 16); Mood(10); Deed(T($"entered the service of {FAITH[p.faith][0]}"));
                    return T($"You are received as {(p.occ == PRIEST ? A(FAITH[p.faith][1]) : T("one of the cloister"))}.");
                }
                return T("They tell you to pray on it for another year.");
            },
            odds: p => Odds(Ability(PIE) + p.learn * 0.3 + p.rep * 0.2, 48));
        Action("preach", "Faith", "Preach", "Speak to the crowd and turn hearts to your faith.",
            p => Fit(p) && p.occ is PRIEST or MONK or BISHOP,
            _ =>
            {
                bool g = Try((Ability(CHA) + Ability(PIE)) / 2.0, 50);
                if (!g) return T("The crowd drifts away.");
                var n = 0;
                for (int k = 0; k < 40; k++)
                {
                    var i = Sim.Neighbour(Me().sett);
                    if (i != NONE && Alive(i) && P(i).faith != Me().faith && Chance(0.4)) { P(i).faith = Me().faith; n++; }
                }
                Fame(4);
                return n != 0 ? T($"Your words catch fire. {n} people take up {FAITH[Me().faith][0]}.") : T("They listen in silence, and some weep.");
            });
        Action("bishop", "Faith", "Seek high office", "Ask to be raised over the other clergy.",
            p => Fit(p) && p.occ == PRIEST && p.rep > 20 && p.learn > 40,
            _ =>
            {
                var p = Me(); Gain(-Math.Min(Money(), Scale() * 15));
                if (Try(p.learn * 0.4 + p.rep * 0.5 + G.favour, 62))
                {
                    Job(BISHOP); p.skill = 50; CareerRank(); G.career!.r = Math.Max(3, G.career.r); G.career.p = 0; Fame(20); Deed(T("was raised to high office in the faith"));
                    return T("The ring is placed on your finger. You now sit among the great of the faith.");
                }
                return T("Another, better connected, is chosen.");
            },
            cost: _ => Scale() * 15,
            odds: p => Odds(p.learn * 0.4 + p.rep * 0.5 + G.favour, 62));
        Action("convert", "Faith", "Change your faith", "Take up the teaching that most people here follow.",
            p => BodyAge(p) >= 14 && p.faith != S(p.sett).faith,
            _ =>
            {
                var p = Me(); p.faith = S(p.sett).faith; Ability(PIE, -10);
                foreach (int i in new[] { p.mother, p.father, p.spouse }) { if (Alive(i)) Bond(i, -18); }
                return T($"You now follow {FAITH[p.faith][0]}. Your family is not pleased.");
            });

        // shadows
        Action("steal", "Shadows", "Steal", "Lift a purse from someone who can spare it.",
            p => AtLiberty(p) && BodyAge(p) >= 8 && p.title == 0,
            _ => { var i = SomeoneHere(q => Grown(q) && q.wealth > 60); if (i == NONE) return T("Nobody here is worth robbing."); return Theft(i); },
            odds: _ => Odds(Ability(AGI) + G.secrets, 50));
        Action("smuggle", "Shadows", "Run contraband", "Good money past the toll-men at night.",
            p => Fit(p) && (S(p.sett).kind >= 2 || ProvOf(p).port != 0),
            _ =>
            {
                G.crime += 1;
                if (Try(Ability(INT) * 0.5 + Ability(AGI) * 0.5 + G.secrets, 46))
                {
                    var g = Scale() * (2 + Rnd() * 4); Gain(g);
                    return T($"The barrels get through. You clear {Coin(g)}.");
                }
                return Caught("smuggling", 1);
            },
            odds: _ => Odds(Ability(INT) * 0.5 + Ability(AGI) * 0.5 + G.secrets, 46));
        Action("blackmail", "Shadows", "Use a secret", "Someone pays, someone hates you.",
            p => Fit(p) && G.secrets > 0,
            _ =>
            {
                G.secrets--; var c = Known().Where(i => BondWith(i).tag == "has a secret" && Alive(i));
                var i = c.Count() != 0 ? Pick(c) : SomeoneHere(q => q.cls >= TOWN);
                if (i == NONE) return T("The one it concerned is gone.");
                BondWith(i).tag = "";
                Bond(i, -50); G.crime += 1; var g = Math.Min(P(i).wealth * 0.3, Scale() * 40); P(i).wealth -= g; Gain(g);
                return T($"{FullName(i)} turns white, and pays {Coin(g)}.");
            });
        Action("outlaw", "Shadows", "Take to the woods", "Leave the law behind and live by the road.",
            p => Fit(p) && p.title == 0 && p.occ != OUTLAW,
            _ => { Job(OUTLAW); Me().Set(WANTED); Fame(-15); return T("You sleep under leaves tonight, among people who ask no names."); });
        Action("ambush", "Shadows", "Rob travellers", "A log across the road and a loud voice.",
            p => Fit(p) && p.occ == OUTLAW,
            _ =>
            {
                G.crime += 3;
                if (Try((Me().arms + Ability(BRA)) / 2.0, 40)) { var g = Scale() * (1.5 + Rnd() * 7); Gain(g); return T($"A trader’s cart yields {Coin(g)}."); }
                if (Chance(0.5)) { Heal(-24); return G.dead != null ? "" : T("The guards were hidden in the wagon. You get away bleeding."); }
                return Caught("robbery", 2);
            },
            odds: _ => Odds((Me().arms + Ability(BRA)) / 2.0, 40));

        // arms
        Action("enlist", "Arms", "Enlist as a soldier", "Steady pay, and war when it comes.",
            p => Fit(p) && p.occ != SOLDIER && p.occ != KNIGHT && p.title == 0 && !p.Has(VOW) && (p.cond & (MAIMED | BLIND | LAME)) == 0,
            _ =>
            {
                if (Me().Has(FEMALE) && !Try(Ability(INT), 45)) return T("The serjeant laughs and sends you away. Another day, in other clothes, perhaps.");
                Job(SOLDIER); Me().arms = Math.Max(Me().arms, 22);
                return T("You take the coin and put on the coat.");
            });
        Action("war", "Arms", "March to war", "Join the army in the field.",
            p => Fit(p) && R(RealmOf(p)).war != 0 && p.army == 0 && !p.Has(VOW) && (p.cond & (MAIMED | BLIND)) == 0,
            _ => { Enlist(G.id, RealmOf(Me())); G.war = 0; return T($"You march with the army of {RealmShort(RealmOf(Me()))}."); });
        Action("desert", "Arms", "Leave the army", "Go home. They hang people for it.",
            p => p.army > 0 && p.title < 3,
            _ =>
            {
                bool h = Try(Ability(AGI), 45); Enlist(G.id, 99);
                if (h) { Fame(-8); Me().Set(WANTED); return T("You slip past the pickets in the rain and walk home."); }
                return Caught("desertion", 1.6);
            },
            odds: _ => Odds(Ability(AGI), 45));
        Action("tourney", "Arms", "Ride in a tournament", "Glory, ransom and broken bones.",
            p => Fit(p) && p.cls >= GENTRY && p.arms > 30 && !p.Has(FEMALE),
            _ =>
            {
                var c = Scale() * 5;
                if (Money() < c) return T($"Entry and harness cost {Coin(c)}.");
                Gain(-c); var s = (Me().arms * 1.2 + Ability(STR) * 0.5 + Ability(BRA) * 0.3) / 2.0;
                if (Try(s, 62))
                {
                    var g = c * (4 + Rnd() * 6); Gain(g); Fame(14); Mood(15); G.favour += 4; Deed(T("won a tournament"));
                    return T($"You unhorse four men in a row. The prize and ransoms come to {Coin(g)}.");
                }
                if (Chance(0.04)) { Die(C_ACCIDENT); return T("A lance splinters through your visor."); }
                Heal(-Between(4, 18));
                return G.dead != null ? "" : T("You are thrown in the second course and carried off on a hurdle.");
            },
            odds: p => Odds((p.arms * 1.2 + Ability(STR) * 0.5 + Ability(BRA) * 0.3) / 2.0, 62),
            cost: _ => Scale() * 5);
        Action("slay", "Arms",
            () => T($"Hunt the {BEAST[BeastNear(Me())!.menace]}"),
            "The people offer a reward to whoever is brave or mad enough.",
            p => Fit(p) && BeastNear(p) != null,
            _ =>
            {
                var z = BeastNear(Me())!; var k = z.menace; var m = (new[] { 0, 88, 62, 48, 44, 46, 66, 70 })[k];
                var s = Me().arms * 0.7 + Ability(BRA) * 0.2 + Ability(STR) * 0.2 + G.spells * 1.5;
                if (Try(s, m))
                {
                    z.menace = 0; var g = Scale() * (new[] { 0, 400, 30, 14, 9, 14, 40, 60 })[k]; Gain(g); Fame((new[] { 0, 70, 25, 15, 10, 12, 28, 35 })[k]);
                    Me().Set(HERO); G.favour += 15; Mood(20); Sim.Event(12, k == 1 ? 3 : 1, G.id, k, z.id, 0); G.lastEv++;
                    Deed(T($"slew the {BEAST[k]} of {SNAME[z.id]}"));
                    return T($"It is done. You carry the proof back to {SNAME[z.id]} and are given {Coin(g)}.");
                }
                if (Chance(k == 1 ? 0.6 : 0.22)) { Die(C_BEAST); return T("It was stronger."); }
                Heal(-Between(20, 45));
                return G.dead != null ? "" : T("You barely escape with your life.");
            },
            odds: p => Odds(p.arms * 0.7 + Ability(BRA) * 0.2 + Ability(STR) * 0.2 + G.spells * 1.5, (new[] { 0, 88, 62, 48, 44, 46, 66, 70 })[BeastNear(p)!.menace]));
        Action("adventure", "Arms", "Seek adventure", "Old barrows, drowned towers, hidden valleys. Two months away.",
            p => Fit(p) && p.title < 2 && p.army == 0,
            _ =>
            {
                var s = (Me().arms + Ability(AGI) + Ability(BRA)) / 3.0 + G.spells; G.away = 2;
                if (Me().occ == ADVENTURER) Learn("skill", 2);
                if (Try(s, 50))
                {
                    var g = Scale() * (3 + Rnd() * Rnd() * 90); Gain(g); Fame(5); Mood(10);
                    return Pick(T($"Under a fallen tower you find a chest of old coin worth {Coin(g)}."), T($"You guide a lost caravan home and are paid {Coin(g)}."), T($"A barrow yields a gold torc. It fetches {Coin(g)}."), T($"You bring back a lord’s stolen child and {Coin(g)} in thanks."));
                }
                if (Chance(0.06)) { Die(Pick(INNKEEPER, MERCHANT)); return T("You do not come back."); }
                Heal(-Between(8, 30));
                return G.dead != null ? "" : T("You find only cold camps, empty tombs and something with too many teeth.");
            },
            odds: p => Odds((p.arms + Ability(AGI) + Ability(BRA)) / 3.0 + G.spells, 50));
        Action("service", "Standing", "Serve at court", "Win the favour of your ruler.",
            p => Fit(p) && p.title < 3 && (p.cls >= PATRICIAN || p.rep > 25),
            _ =>
            {
                var r = Liege();
                if (r == NONE || r == G.id) return T("There is nobody to serve.");
                if (Try((Ability(CHA) + Ability(INT)) / 2.0 + Me().rep * 0.2, 48)) { G.favour += 6; Bond(r, 7); return T($"{Titled(r)} notices you."); }
                Bond(r, -2);
                return T("You wait in cold corridors and are not called.");
            },
            odds: p => Odds((Ability(CHA) + Ability(INT)) / 2.0 + p.rep * 0.2, 48));
        Action("gentry", "Standing", "Petition for arms", "Ask to be received among the gentry. Needs wealth or renown.",
            p => Fit(p) && p.cls < GENTRY && p.cls >= FREE && p.cls != CLERGY,
            _ =>
            {
                var c = Scale() * 90; var p = Me();
                if (Money() + p.land < c) return T($"Nobody believes in a poor gentleman. You need about {Coin(c)} in land and coin.");
                if (Try(G.favour * 1.2 + p.rep * 0.5 + (Money() + p.land) / c * 6, 48))
                {
                    Gain(-Math.Min(Money(), c * 0.4)); p.cls = GENTRY; G.favour -= 10; Fame(15); Deed(T("was received into the gentry"));
                    return T("The herald draws up your arms. Your children will be born with a name that opens doors.");
                }
                Gain(-Scale() * 6);
                return T("Your petition is lost in some clerk’s chest.");
            },
            odds: p => Odds(G.favour * 1.2 + p.rep * 0.5 + (Money() + p.land) / (Scale() * 90) * 6, 48));
        Action("fief", "Standing", "Ask for a lordship", "Your ruler may grant you a village to hold.",
            p => Fit(p) && p.cls >= GENTRY && p.title == 0,
            _ =>
            {
                var p = Me();
                if (Try(G.favour + p.rep * 0.4 + p.arms * 0.15, 58))
                {
                    var v = S(p.sett).prov; var q = V(v); var best = NONE; double bs = -1;
                    foreach (int s in Sim.PlacesOf(v))
                    {
                        if (s == q.town) continue;
                        var z = S(s); var sc = (z.lord == NONE ? 500 : 0) + z.pop * Rnd();
                        if (sc > bs && (z.lord == NONE || P(z.lord).title == 1)) { bs = sc; best = s; }
                    }
                    if (best == NONE) return T("There is no land to give.");
                    Sim.GiveSett(best, G.id); Travel(best, true); G.favour -= 15; Deed(T($"was granted the lordship of {SNAME[best]}"));
                    return T($"You kneel, and rise as lord of {SNAME[best]}.");
                }
                G.favour -= 3;
                return T("Your ruler smiles and speaks of other things.");
            },
            odds: p => Odds(G.favour + p.rep * 0.4 + p.arms * 0.15, 58));
        Action("county", "Standing", "Ask for the county", "Reach for the whole province.",
            p => Fit(p) && p.title == 1,
            _ =>
            {
                var p = Me(); var v = S(p.sett).prov;
                if (R(RealmOf(p)).capital == v) return T("The ruler keeps this county for the crown.");
                if (Try(G.favour + p.rep * 0.4, 74))
                {
                    Sim.GiveProv(v, G.id); G.favour -= 30; Deed(T($"became lord of {VNAME[v]}"));
                    return T($"The old lord is set aside. {VNAME[v]} is yours.");
                }
                var l = V(v).lord;
                if (l != NONE) Bond(l, -25);
                G.favour -= 6;
                return T("The present lord hears of it, and will not forget.");
            },
            odds: p => Odds(G.favour + p.rep * 0.4, 74));
        Action("revolt", "Standing", "Raise the banner of revolt", "Break from the realm and take the crown of your own county. This means war.",
            p => Fit(p) && p.title == 2 && R(V(p.tid).realm).provs >= 3 && R(V(p.tid).realm).capital != p.tid,
            _ =>
            {
                var p = Me(); var v = p.tid; var s = V(v).unrest * 60 + p.rep * 0.4 + Ability(BRA) * 0.3 + StrongHand();
                if (Try(s, 45))
                {
                    var r = Sim.Revolt(v, G.id);
                    if (r == NONE) return T("The moment passes. Nobody rises.");
                    SetPlayer(G.id); Deed(T("raised a revolt and took a crown"));
                    return T($"The bells ring from tower to tower. You are crowned in {VNAME[v]}, and the old ruler’s army is already marching.");
                }
                if (Chance(0.4)) { Die(C_EXEC); return T("You are betrayed at the first tavern, tried for treason and beheaded."); }
                Sim.GiveProv(v, NONE); Me().Set(WANTED);
                return T("Your captains lose heart. You are stripped of your county and flee.");
            },
            odds: p => Odds(V(p.tid).unrest * 60 + p.rep * 0.4 + Ability(BRA) * 0.3 + StrongHand(), 45));
        Action("court2", "Lordship", "Hold court", "Hear quarrels and give judgement.",
            p => p.title > 0,
            _ =>
            {
                var p = Me();
                if (Try((Ability(HON) + Ability(INT)) / 2.0, 42))
                {
                    Fame(5);
                    foreach (var z in Domain(p).Skip(0).Take(40)) z.unrest = (float)(Math.Max(0, z.unrest - 0.2));
                    if (p.title == 2) V(p.tid).unrest *= 0.85f;
                    if (p.title == 3) { R(p.tid).legit = (float)(Math.Min(1, R(p.tid).legit + 0.03)); R(p.tid).stability = (float)(Math.Min(1, R(p.tid).stability + 0.02)); }
                    return T("Your judgements are thought fair, even by those who lose.");
                }
                Fame(-3);
                return T("You misjudge a boundary dispute, and both sides go away angry.");
            });
        Action("buildx", "Lordship", "Build for your people", "A church, a mill, a school, a hospital or walls for your seat.",
            p => p.title > 0,
            arg =>
            {
                int bit = arg.Number; var p = Me(); var s = p.title == 3 ? V(R(p.tid).capital).town : p.title == 2 ? V(p.tid).town : p.tid;
                var z = S(s); var c = BuildingCost(bit); bool tr = p.title == 3 && R(p.tid).treasury > c;
                if (!tr && Money() < c) return T($"The masons ask {Coin(c)}.");
                if (tr) R(p.tid).treasury -= (float)c; else Gain(-c);
                if (bit == 0) z.walls = Math.Min(5, z.walls + 1); else z.bld |= bit;
                Fame(8); Deed(T($"built {(bit == 0 ? T("new walls") : A(BUILD[System.Numerics.BitOperations.Log2((uint)bit)]))} at {SNAME[s]}"));
                return T($"Work begins on {(bit == 0 ? T("the walls") : "the " + BUILD[System.Numerics.BitOperations.Log2((uint)bit)])} of {SNAME[s]}.");
            },
            need: "build");
        Action("alms", "Lordship", "Open the granaries", "Feed the hungry from your own stores.",
            p => p.title > 0,
            _ =>
            {
                var p = Me(); var c = Scale() * (new[] { 0, 8, 40, 150 })[p.title];
                if (Money() < c) return T($"It would cost {Coin(c)}.");
                Gain(-c); Fame(9); List<int> vs = p.title == 3 ? CrownLands() : new() { p.title == 2 ? p.tid : S(p.tid).prov };
                foreach (int k in vs) { var v = V(k); v.stock[0] = (float)(v.stock[0] + v.pop * 0.5); v.unrest = (float)(Math.Max(0, v.unrest - 0.06)); }
                return T("Carts of grain go out to the villages. People bless your name.");
            },
            cost: _ => Scale() * (new[] { 0, 8, 40, 150 })[Me().title]);
        Action("freeserfs", "Lordship", "Free the serfs", "Give every bound family on your land its freedom.",
            p => p.title == 1 || p.title == 2,
            _ =>
            {
                var p = Me(); var n = 0; var land = Domain(p).Select(z => z.id).ToHashSet();
                foreach (int i in PeopleWhere(q => q.cls < FREE && land.Contains(q.sett))) { P(i).cls = FREE; n++; }
                Fame(12); G.favour -= 8; Ability(KIN, 3); Deed(T($"freed {n} serfs"));
                return T($"{n} people are read their charters. Your neighbours among the lords are furious.");
            });
    }

    /// <summary>Trades the player could try to enter here, the most promising first.</summary>
    public static List<TradeOffer> Trades()
    {
        var p = Me(); var s = S(p.sett); var v = ProvOf(p); bool f = p.Has(FEMALE); var b = BodyAge(p); var found = new List<TradeOffer>();
        for (int o = 1; o < 57; o++)
        {
            if (o is CHILD or KNIGHT or BISHOP or STEWARD or LORD or RULER or COURTIER or HOMEMAKER or THRALLW or ADVENTURER or EXECUTIONER or RETIRED or OUTLAW or SQUIRE || o == p.occ)
            {
                continue;
            }
            if (o is PRIEST or MONK || townOnly.Contains(o) && s.kind < 2) continue;
            if ((o == MINER && s.spec != 2) || (o == SALTER && s.spec != 5) || (o == FISHER && s.spec != 1 && (s.bld & B_PORT) == 0)) continue;
            if (o == MAGE && !(p.Has(GIFTED) && p.learn > 25)) continue;
            if (o == HEDGE && !p.Has(GIFTED)) continue;
            if (p.cls == SERF && o is not (FARMER or HERDER or FISHER or WOODCUTTER or MINER or MILLER or SMITH or WEAVER or SERVANT or LABOURER or BREWER or SALTER or CARPENTER or MIDWIFE))
            {
                continue;
            }
            double d = 46; var note = ""; var k = skillFit.GetValueOrDefault(o, DIL); var val = Ability(k) + p.rep * 0.2;
            if (o is SCHOLAR or SCRIBE or PHYSICIAN or BANKER or APOTHECARY)
            {
                if (!p.Has(LITERATE)) continue;
                d = o == SCRIBE ? 45 : 62; val = (p.learn * 1.3 + Ability(INT)) / 2.0;
            }
            if (o == BANKER && Money() < Scale() * 200) continue;
            if (o == MERCHANT) { if (Money() < Scale() * 14) continue; note = T("needs trading money"); }
            if (o is SMITH or JEWELLER or ARMOURER or MASON or TAILOR or BAKER or BUTCHER) { d = 54; if (b > 20) d += 6; note = T("a guild trade"); }
            if (o is SOLDIER or GUARD) { val = (p.arms + Ability(STR) + Ability(BRA)) / 3.0; d = 34; }
            if (f && o is not (FARMER or HERDER or BAKER or BREWER or WEAVER or TAILOR or PEDLAR or INNKEEPER or SERVANT or LABOURER or MIDWIFE or HEDGE or MINSTREL or APOTHECARY or MAGE or THIEF or BEGGAR or SALTER))
            {
                d += 18; note = T("rarely open to women");
            }
            if (o == MIDWIFE && !f) continue;
            if (o is FARMER or LABOURER or SERVANT or BEGGAR or PEDLAR) d = 15;
            if ((p.father != NONE && P(p.father).occ == o) || (p.mother != NONE && P(p.mother).occ == o)) { d -= 18; note = T("your family’s trade"); }
            found.Add(new() { o = o, n = Cap(OCC[o]), odds = Odds(val, d), pay = v.inc[o] * 0.85, note = note });
        }
        return found.OrderByDescending(t => t.pay * t.odds).ToList();
    }

    static string Theft(int i)
    {
        var q = P(i); G.crime += 2;
        if (Try(Ability(AGI) + G.secrets, 50))
        {
            var g = Math.Min(q.wealth * 0.15, Scale() * 9); q.wealth -= g; Gain(g);
            if (Chance(0.3)) Ability(AGI, 1);
            Ability(HON, -1);
            return T($"You take {Coin(g)} from {FullName(i)} and are gone.");
        }
        return Caught("theft", 1, i);
    }

    static string Caught(string what, double grade, int victim = NONE)
    {
        var p = Me();
        if (victim != NONE) Bond(victim, -40);
        Fame(-10 * grade); Say(T($"You are caught and accused of {what}."), "bad");
        G.pending = new SceneData { title = T("Before the court"), text = T($"The bailiff reads the charge: {what}. {(p.cls >= GENTRY ? T("Your rank will count for something.") : T("The people of the town crowd in to watch."))}"), opts = Options(
            new Opt { t = T("Plead your innocence"), d = T("Wits and charm"), o = Odds((Ability(INT) + Ability(CHA)) / 2.0 + p.rep * 0.2, 55), f = _ => Try((Ability(INT) + Ability(CHA)) / 2.0 + p.rep * 0.2, 55) ? T("The witnesses stumble over their stories. You walk free.") : Sentence(grade) },
            new Opt { t = T("Confess and beg mercy"), f = _ => { Fame(-3); return Sentence(grade - 0.5); } },
            Money() > Scale() * 8 * grade ? new Opt { t = T($"Bribe the judge with {Coin(Scale() * 8 * grade)}"), f = _ => { Gain(-Scale() * 8 * grade); return Chance(0.85) ? T("The papers are mislaid. You go home.") : Sentence(grade + 0.5); } } : null,
            new Opt { t = T("Break away and run"), d = T("Agility"), o = Odds(Ability(AGI), 56), f = _ =>
            {
                if (Try(Ability(AGI), 56))
                {
                    Me().Set(WANTED); Job(OUTLAW);
                    return T("You go over the wall and do not stop until the trees close behind you. You are an outlaw now.");
                }
                Heal(-15);
                return G.dead != null ? "" : Sentence(grade + 0.5);
            } }) };
        return T("You are caught.");
    }

    static string Manslaughter(string name)
    {
        Caught("manslaughter", 1.2);
        return T($"{name} hits the ground and does not get up.");
    }

    /// <summary>What a lord can build: the building's bit (0 for walls), its name, and its cost in months of wages.</summary>
    public static readonly (int Bit, string Name, double Cost)[] BUILDINGS =
    [
        (0, "Stronger walls", 120), (B_CHURCH, "Church", 60), (B_MILL, "Mill", 60), (B_MARKET, "Market", 90), (B_SCHOOL, "School", 160), (B_HOSPITAL, "Hospital", 160),
        (B_ABBEY, "Abbey", 120), (B_ARENA, "Tourney ground", 200), (B_TOWER, "Wizards’ tower", 200), (B_CATHEDRAL, "Cathedral", 200),
    ];
    public static double BuildingCost(int bit) => BUILDINGS.First(b => b.Bit == bit).Cost * Scale();

    static string Sentence(double g)
    {
        var p = Me();
        if (BodyAge(p) < 15) { Heal(-8); Fame(-2); return G.dead != null ? "" : T("You are a child, so it is the birch, in front of everyone, and then home."); }
        if (p.cls >= GENTRY) g -= 0.7;
        var r = Rnd() + g * 0.35;
        if (r > 1.35) { Die(C_EXEC); return T("You are condemned to hang."); }
        if (r > 1.0 && p.cls < GENTRY) { p.cond |= MAIMED; Heal(-20); return T("The sentence is a hand. You will never again be whole."); }
        if (r > 0.7) { p.Set(JAILED); G.jail = 6 + Round(12 * g); return T($"You are sentenced to {G.jail} months in gaol."); }
        var c = Money() * 0.4; Gain(-c);
        return T($"You are fined {Coin(c)} and shamed at the pillory.");
    }

    /// <summary>What the player can do with person i now.</summary>
    public static List<PersonDeed> PersonActions(int i)
    {
        var p = Me(); var q = P(i); var can = new List<PersonDeed>();
        if (i == G.id || !q.Has(ALIVE) || G.dead != null) return can;
        bool here = q.sett == p.sett || q.spouse == G.id; var r = BondWith(i); var b = BodyAge(p); var qb = BodyAge(q);
        void add(string id, string t, string d, double? o = null) => can.Add(new() { id = id, t = t, d = d, o = o });
        if (!here)
        {
            add("letter", T("Send a letter"), p.Has(LITERATE) ? T("Keep the bond alive") : T("You must pay a scribe"));
            if (r.v > 30) add("visit", T("Visit them"), T("A few weeks on the road")); VoteDeeds(i, add);
            return can;
        }
        if (p.Has(JAILED)) return can;
        add("talk", T("Spend time together"), T("Grow closer"), Odds(Ability(CHA), 35));
        if (Money() > Scale() * 0.5) add("gift", T($"Give a gift ({Coin(GiftCost(i))})"), T("Warm them to you"));
        add("insult", T("Insult them"), T("In front of others"));
        if (b >= 15 && qb >= 15 && q.folk == p.folk && !Sim.Kin(i, G.id))
        {
            bool opp = (p.Has(FEMALE)) != (q.Has(FEMALE));
            if (p.lover != i && p.spouse != i) { add("flirt", T("Court them"), T("Speak of love"), Odds(Ability(CHA) * 0.6 + r.v * 0.4 + (q.spouse != NONE ? -18 : 0), 42)); }
            if (opp && p.spouse == NONE && q.spouse == NONE && !p.Has(VOW) && !q.Has(VOW))
            {
                add("propose", T("Propose marriage"), Played(i) ? T("Another player answers this") : T("Their family will weigh rank, wealth and feeling"), Played(i) ? null : ProposeOdds(i));
            }
        }
        if (p.spouse == i)
        {
            add("tender", T("A quiet evening together"), T("Tend the marriage"));
            add("leave", T("Ask to annul the marriage"), T("The faith does not like it"), Odds(p.rep * 0.3 + G.favour + 30, 55));
        }
        BondDeeds(i, p, q, r, add); VoteDeeds(i, add);
        if (p.lover == i) add("breakoff", T("End the affair"), T("Kindly, if possible"));
        if (p.mother != i && p.father != i && (q.mother == G.id || q.father == G.id))
        {
            if (qb >= 6 && qb < 16)
            {
                add("teach", T("Teach your child"), T("Pass on what you know"));
                add("school", T($"Pay for schooling ({Coin(Scale() * 3)})"), T("Letters open doors"));
            }
            if (qb >= 15 && q.spouse == NONE && !q.Has(VOW) && !Played(i)) add("match", T("Arrange a marriage"), T("Find them a good match"));
            if (qb >= 14) add("endow", T($"Give them {Coin(Money() * 0.2)}"), T("A start in life"));
            add("disown", T("Disown them"), T("Cut them from your house"));
        }
        if (r.v < -10) add("mend", T("Make peace"), T("Offer your hand"), Odds(Ability(KIN) * 0.5 + Ability(CHA) * 0.5, 50));
        if (b >= 14 && qb >= 14)
        {
            if (q.wealth > 40) add("rob", T("Steal from them"), T("Quietly"), Odds(Ability(AGI) + G.secrets, 50));
            if (r.v < 0) add("duel", p.cls >= GENTRY && q.cls >= GENTRY ? T("Challenge to a duel") : T("Pick a fight"), T("Settle it with steel or fists"), DuelOdds(i));
            add("murder", T("Murder them"), T("In the dark. There is no undoing it"), Odds(Ability(INT) * 0.4 + p.arms * 0.4 + G.secrets * 2 - (q.title * 8), 46));
        }
        if (G.last != null && r.v > 35 && P(i).wealth > Money() * 2)
        {
            add("askmoney", T("Ask for money"), T("Friends help friends"), Odds(r.v * 0.6 + q.Attr(KIN) * 0.3, 55));
        }
        if (r.v > 30 && p.friend != i) add("friend", T("Swear friendship"), T("For good and ill"));
        if (b >= 14 && qb < 14 && q.Has(ORPHAN)) add("adopt", T("Take in the orphan"), T("Raise them as your own"));
        return can;
    }

    /// <summary>Another player loves nobody by the dice: they must have shown it.</summary>
    static bool LikesMe(int i) { int me = G.id; return Other(i) is not { } h || Sim.For(h, () => G.rel.TryGetValue(me, out var t) && t.v > 25); }
    static double GiftCost(int i)
    {
        return Scale() * (new[] { 0.4, 0.5, 0.6, 1, 5, 1, 5, 14 })[P(i).cls] * (P(i).title == 3 ? 4 : 1);
    }

    public static double ProposeOdds(int i)
    {
        var p = Me(); var q = P(i); var rk = new[] { 0, 1, 2, 2, 4, 3, 5, 6 }; var dc = rk[p.cls] - rk[q.cls];
        return Odds(BondWith(i).v * 0.5 + 26 + dc * (dc < 0 ? 13 : 5) + (Ability(CHA) - 50) * 0.3 + p.rep * 0.2 + Math.Min(14, Math.Log2(1 + Money() / Scale())) - Math.Abs(BodyAge(p) - BodyAge(q)) * 0.7 - (p.faith != q.faith ? 16 : 0) - ((p.cond & (MAIMED | BLIND | LEPER | CONSUMPTIVE | MAD)) != 0 ? 14 : 0) + p.title * 10, 48);
    }

    static double DuelOdds(int i)
    {
        var p = Me(); var q = P(i);
        return Limit(1.0 / (1 + Math.Exp((q.arms + q.Attr(STR) - p.arms - Ability(STR) - (p.health - q.health) * 0.3 - G.spells) / 26.0)), 0.04, 0.96);
    }

    public static string DoPerson(string id, int i)
    {
        var q = P(i); var p = Me(); var n = NameOf(i); var pr = Pronoun(i);
        if (G.acts < 1) return T("You have no time left this month.");
        if (!PersonActions(i).Any(a => a.id == id)) return T("That is no longer possible.");
        G.acts--; if (Canvassed(id, i) is { } said) return said; if (id is "propose" or "elope" && Played(i)) return AskHand(i);
        bool wed = p.spouse == i; var end = PersonDeedDone(id, i); Heard(id, i, wed); return end;
    }
    static string PersonDeedDone(string id, int i)
    {
        var q = P(i); var p = Me(); var n = NameOf(i); var pr = Pronoun(i);
        switch (id)
        {
            case "talk":
            {
                if (Try(Ability(CHA), 35))
                {
                    Bond(i, Between(4, 10)); Mood(2);
                    return Pick(T($"You and {n} talk until the candle gutters."), T($"{n} tells you things {pr.s} has told nobody."), T($"You make {n} laugh."), T($"You and {n} walk out past the last houses and back.")) + Learned(i);
                }
                Bond(i, -2);
                return T($"The talk with {n} goes badly.");
            }
            case "gift":
            {
                var c = GiftCost(i); Gain(-Math.Min(c, Money())); q.wealth += c * 0.6; Bond(i, Between(7, 14));
                return T($"{n} is pleased with your gift.");
            }
            case "insult":
            {
                Bond(i, -22); q.mood -= 5;
                if (q.Attr(TEM) > 60 && Chance(0.3)) { Heal(-8); return T($"{n} hits you in the mouth."); }
                Fame(Try(Ability(INT), 55) ? 1 : -3);
                return T($"{n} will remember that.");
            }
            case "flirt":
            {
                if (Try(Ability(CHA) * 0.6 + BondWith(i).v * 0.4 + (q.spouse != NONE ? -18 : 0), 42))
                {
                    Bond(i, 14); Mood(9);
                    if (BondWith(i).v > 40 && LikesMe(i))
                    {
                        if (p.lover != NONE && Alive(p.lover) && p.lover != i) { Bond(p.lover, -50); P(p.lover).lover = NONE; }
                        p.lover = i; q.lover = G.id;
                        if (p.spouse != NONE || q.spouse != NONE) { G.crime += 1; return T($"{n} loves you. It must stay secret."); }
                        return T($"{n} loves you, and says so.");
                    }
                    return T($"{n} blushes and does not leave.");
                }
                Bond(i, -5); Mood(-4);
                return T($"{n} turns you down.");
            }
            case "propose":
            {
                if (Chance(ProposeOdds(i)))
                {
                    if (p.lover != NONE && p.lover != i && Alive(p.lover)) Bond(p.lover, -60);
                    var w0 = Money(); var keep = p.sett; Sim.Wed(G.id, i);
                    if (Me().sett != keep && P(i).sett == keep) Travel(keep, true);
                    Bond(i, 20); Mood(20); Fame(2); Deed(T($"married {FullName(i)}")); var rise = MarriedInto(i); var add = Money() - w0;
                    return T($"You marry {FullName(i)}.{(add > Scale() ? T($" The match brings {Coin(add)} into the household.") : "")}{rise}");
                }
                Bond(i, -6); Mood(-10);
                return Pick(T($"{n} says no, gently."), T($"{n}'s family will not hear of it."), T($"{n} asks for time, which means no."));
            }
            case "tryst": case "verses": case "elope": case "claim": case "own": case "legit": case "recognise": case "raise": case "buykin": case "manumit": case "sellthrall": return BondDeed(id, i);
            case "tender":
            {
                Bond(i, Between(5, 12)); Mood(5); Strain(-6);
                return T($"You and {n} let the world go by for an evening.") + Learned(i);
            }
            case "leave":
            {
                if (Try(p.rep * 0.3 + G.favour + 30, 55)) { p.spouse = NONE; q.spouse = NONE; Bond(i, -40); Fame(-8); return T($"Your marriage to {n} is declared void."); }
                Bond(i, -25);
                return T("The clergy refuse, and now the whole parish knows you asked.");
            }
            case "breakoff":
            {
                q.lover = NONE; p.lover = NONE; Bond(i, -25); Mood(-8);
                return T($"You end things with {n}.");
            }
            case "teach":
            {
                var (k, what) = PickOf([(INT, "letters"), (STR, T("the use of a staff")), (DIL, T("honest work")), (KIN, T("how to treat others"))]);
                q.SetAttr(k, Limit(q.Attr(k) + 2)); if (k == STR) q.arms = Limit(q.arms + 3); else q.learn = Limit(q.learn + 3);
                Bond(i, 7);
                return T($"You teach {n} {what}.");
            }
            case "school":
            {
                Gain(-Math.Min(Money(), Scale() * 3)); q.learn = Limit(q.learn + 9);
                if (q.learn > 14) q.Set(LITERATE);
                return T($"{n} begins lessons.");
            }
            case "match":
            {
                var c = Matches(i).Where(Alive); var j = Pick(c.Where(k => Math.Abs(P(k).cls - q.cls) < 3));
                if (j == NONE) return T("No family of the right kind is looking for a match.");
                if (Chance(0.45 + p.rep * 0.004 + Math.Min(0.3, Money() / Scale() / 400.0)))
                {
                    var d = Math.Min(Money() * 0.1, Scale() * 60); Gain(-d); q.wealth += d; Sim.Wed(i, j); Bond(j, 15);
                    Bond(i, BondWith(i).v > 20 ? 4 : -8);
                    return T($"{n} marries {FullName(j)}, {A(OCC[P(j).occ])} of {SNAME[P(j).sett]}. You settle {Coin(d)} on them.");
                }
                return T($"Talks with the family of {FullName(j)} come to nothing.");
            }
            case "endow":
            {
                var c = Money() * 0.2; Gain(-c); q.wealth += c; Bond(i, 18);
                return T($"{n} thanks you with wet eyes.");
            }
            case "disown":
            {
                Bond(i, -80, "disowned"); Fame(-4); q.Set(EXILE);
                foreach (int j in People(p.spouse, Children(G.id))) { if (Alive(j) && j != i) Bond(j, -15); }
                return T($"{n} leaves with a bundle and does not look back. {pr.S} will not inherit your titles.");
            }
            case "mend":
            {
                if (Try(Ability(KIN) * 0.5 + Ability(CHA) * 0.5, 50))
                {
                    Bond(i, 25);
                    if (q.rival == G.id) q.rival = NONE;
                    if (p.rival == i) p.rival = NONE;
                    return T($"{n} takes your hand.");
                }
                Bond(i, -4);
                return T($"{n} spits on the ground.");
            }
            case "rob": return Theft(i);
            case "duel":
            {
                bool w = Chance(DuelOdds(i)); bool rank = p.cls >= GENTRY && q.cls >= GENTRY;
                if (w)
                {
                    Fame(rank ? 8 : 1); Learn("arms", 1);
                    if (Chance(rank ? 0.3 : 0.08))
                    {
                        Sim.Kill(i, C_DUEL); G.crime += rank ? 0 : 3; Deed(T($"killed {FullName(i)} in a fight"));
                        return rank ? T($"You run {n} through. Honour is satisfied.") : Manslaughter(n);
                    }
                    Bond(i, -15); q.health = Math.Max(5, q.health - 30);
                    return T($"You beat {n} and leave {pr.o} in the mud.");
                }
                if (Chance(rank ? 0.16 : 0.03)) { Die(C_DUEL); return T($"{n}'s blade finds you."); }
                Heal(-Between(12, 30));
                if (Chance(0.08)) p.cond |= MAIMED;
                Fame(-4);
                return G.dead != null ? "" : T($"{n} beats you.");
            }
            case "murder":
            {
                G.crime += 6; Ability(KIN, -4); Strain(20);
                if (Try(Ability(INT) * 0.4 + p.arms * 0.4 + G.secrets * 2 - q.title * 8, 46))
                {
                    var nm = FullName(i); Sim.Kill(i, C_MURDER); G.dark = G.dark + 1;
                    if (Chance(0.22)) return Caught("murder", 2.4);
                    return T($"{nm} is found in the morning. Nobody looks at you.");
                }
                Bond(i, -90); q.rival = G.id;
                return Caught(T("attempted murder"), 1.8, i);
            }
            case "askmoney":
            {
                if (Try(BondWith(i).v * 0.6 + q.Attr(KIN) * 0.3, 55))
                {
                    var c = Math.Min(q.wealth * 0.12, Scale() * 20); q.wealth -= c; Gain(c); Bond(i, -12);
                    return T($"{n} gives you {Coin(c)}.");
                }
                Bond(i, -8);
                return T($"{n} finds a reason to say no.");
            }
            case "friend":
            {
                p.friend = i;
                if (q.friend == NONE || Chance(0.7)) q.friend = G.id;
                Bond(i, 12); Mood(6);
                return T($"You and {n} are sworn friends.");
            }
            case "adopt":
            {
                Bond(i, 40, "ward"); q.sett = p.sett; q.Set(ORPHAN, false);
                if (p.Has(FEMALE)) { if (q.mother == NONE) q.mother = G.id; } else if (q.father == NONE) q.father = G.id;
                Fame(6); Ability(KIN, 2); Deed(T($"took in the orphan {n}"));
                return T($"{n} has a place at your fire now.");
            }
            case "letter":
            {
                if (!p.Has(LITERATE)) Gain(-Math.Min(Money(), Scale() * 0.2));
                Bond(i, 5);
                return T($"You send word to {n} in {SNAME[q.sett]}.") + Answered(i);
            }
            case "visit":
            {
                Bond(i, 12); Strain(-3);
                if (!G.visited.Contains(q.sett)) G.visited.Add(q.sett);
                G.acts = 0;
                return T($"You travel to {SNAME[q.sett]} and spend some days with {n}.");
            }
        }
        return "";
    }

    /// <summary>What a ruler can order. `x` is a rate, a law or another realm; `aim` the province a war is for.</summary>
    public static string RealmAct(string id, double x = 0, int aim = NONE)
    {
        var p = Me();
        if (p.title != 3) return T("You do not rule.");
        var r = R(p.tid); int k = p.tid, to = (int)x;
        switch (id)
        {
            case "tax":
            {
                r.tax = (float)(Limit(x, 0, 0.3)); foreach (int q in CrownLands()) V(q).tax = r.tax;
                return T($"Taxes are set at {Round(r.tax * 100)} in every hundred.");
            }
            case "tol":
            {
                r.tol = Round(Limit(x));
                return r.tol > 65 ? T("All faiths may worship in the open.") : r.tol > 35 ? T("Other faiths are suffered, not welcomed.") : T("Those outside the faith of the realm will be made to feel it.");
            }
            case "law":
            {
                r.law = to; r.stability -= 0.1f;
                return T($"The succession now goes by {LAW[to]}. The great lords grumble.");
            }
            case "serf":
            {
                r.serf = Round(Limit(x)); r.stability -= 0.05f;
                return x < 20 ? T("Bondage will wither in your realm.") : T("The bond of lord and serf is upheld.");
            }
            case "war":
            {
                if (!RealmStands(to) || to == k) return T("There is nobody to fight.");
                if (r.truce[to] > Month()) return T($"You swore a truce until {DateOf(r.truce[to])}.");
                if (AtWarWith(k, to)) return T("You are already at war with them.");
                if (r.treasury < 3000) return T("The treasury cannot feed an army.");
                int g = NONE;
                for (int q = 0; q < Sim.provs.Count && g == NONE; q++) { if (V(q).realm == to) { if (Roads(q).Any(j => V(j).realm == k)) g = q; } }
                if (aim != NONE) g = aim;
                if (g == NONE) return T("Your lands do not touch theirs.");
                bool f1 = V(g).faith != r.faith; Sim.Declare(k, to, V(g).core == k ? 1 : f1 ? 2 : 0, g);
                return T($"Heralds carry your defiance to the {RealmName(to)}. The levies are called.");
            }
            case "peace":
            {
                for (int j = 0; j < Sim.wars.Length; j++)
                {
                    var w = W(j);
                    if (w.active && ((w.att == k && w.def == to) || (w.def == k && w.att == to)))
                    {
                        var mine = w.att == k ? w.score : -w.score;
                        if (mine > 20 || mine < -20 || Rnd() < 0.35 + R(to).exhaust * 0.4)
                        {
                            Sim.Peace(j, Ending.Asked);
                            return mine > 20 ? T("They accept your terms.") : mine < -20 ? T("You accept their terms, and they are hard.") : T("Both sides go home with nothing.");
                        }
                        return T("They will not treat with you yet.");
                    }
                }
                return T("You are not at war with them.");
            }
            case "ally":
            {
                if (AlliedWith(k, to)) return T("You are already allies.");
                var o = R(to).opin[k] + Ability(CHA) * 0.4 + r.prestige * 0.3 + (R(to).faith == r.faith ? 10 : -10);
                if (Try(o + 20, 55)) { Ally(k, to); return T($"The {RealmName(to)} swears to stand with you."); }
                R(to).opin[k] = (int)(R(to).opin[k] + 2);
                return T("Your envoys return with fine words and no treaty.");
            }
            case "envoy":
            {
                Gain(-Math.Min(Money(), Scale() * 10)); R(to).opin[k] = (int)(Limit(R(to).opin[k] + 10, -100, 100));
                return T($"Your gifts are well received in {RealmShort(to)}.");
            }
            case "muster":
            {
                Muster(k, 1.8); r.treasury -= 2000; r.stability -= 0.04f;
                return T($"{Commas(r.armymen)} men stand under your banners.");
            }
            case "draw":
            {
                var c = Math.Min(Math.Max(0, r.treasury) * 0.1, r.treasury); r.treasury -= (float)c; Gain(c); r.stability -= 0.02f;
                return T($"You take {Coin(c)} from the treasury for your own chest.");
            }
            case "fund":
            {
                var c = Money() * 0.25; Gain(-c); r.treasury += (float)c; r.stability = (float)(Math.Min(1, r.stability + 0.02));
                return T($"You put {Coin(c)} of your own into the treasury.");
            }
            case "abdicate":
            {
                var h = Sim.Heir(G.id, r.law);
                if (h == NONE) return T("There is nobody to take the crown.");
                Sim.Crown(k, h);
                return T($"You lay down the crown. {FullName(h)} rules now.");
            }
        }
        return "";
    }

    public static string BuySell(int g, int qty)
    {
        var p = Me(); var v = ProvOf(p); var pr = v.price[g];
        if (qty > 0)
        {
            var can = Math.Min(Math.Min(qty, Floor(Money() / pr / 1.05)), Floor(v.stock[g] * 0.3));
            if (can < 1) return T("You cannot buy any.");
            Gain(-can * pr * 1.05); v.stock[g] = (float)(v.stock[g] - can); G.goods[g] += can;
            return Say(T($"You buy {can} loads of {GOODS[g].ToLower()} for {Coin(can * pr * 1.05)}."), "act");
        }
        var n = Math.Min(-qty, G.goods[g]);
        if (n < 1) return T("You have none to sell.");
        var drop = Math.Min(0.4, (double)n / (v.cons[g] * 6 + 1)); var got = n * pr * (0.95 - drop); Gain(got);
        v.stock[g] = (float)(v.stock[g] + n); G.goods[g] -= n;
        if (Chance(0.2)) Learn("skill", p.occ == MERCHANT ? 1 : 0);
        return Say(T($"You sell {n} loads of {GOODS[g].ToLower()} for {Coin(got)}."), "act");
    }

    public static string GoTo(int s)
    {
        var p = Me();
        if (G.dead != null || G.pending != null) return T("Not now.");
        if (p.Has(JAILED)) return T("You are in gaol.");
        if (BodyAge(p) < 13) return T("You are too young to set out alone.");
        if (p.title >= 2 || (p.title == 1 && s != p.tid)) return T("Your seat is where your land is.");
        if (p.cls < FREE && !p.Has(WANTED)) return T("You are bound to your lord’s land. Buy your freedom, or run.");
        if (G.acts < 1) return T("You have no time left this month.");
        var d = Near(p.sett, s); bool sea = d > 60; G.acts = 0; var c = Scale() * (0.1 + d * 0.012); Gain(-Math.Min(Money(), c));
        Travel(s);
        if (Chance(0.01 + d * 0.00015 + ProvOf(Me()).dev * 0.05))
        {
            var l = Math.Min(Money() * 0.5, Scale() * 20); Gain(-l); Heal(-10);
            Say(T($"Robbers stop you on the way and take {Coin(l)}."), "bad");
        }
        if (Me().occ is FARMER or HERDER or MINER or FISHER or WOODCUTTER && S(s).kind >= 2)
        {
            Say(T($"There is no work here for {A(OCC[Me().occ])}. You hire yourself out by the day.")); Job(LABOURER);
        }
        return T($"You settle in {SNAME[s]}.");
    }
}
