// The tutorial: a dozen short lessons told while a real life goes on. Each says one thing, asks for one thing to be tried, and may be skipped.
// Nothing about the life is different from any other, so when the lessons end it simply goes on. Each: tab, title, text, what to try, whether it has been tried.
const noted = k => !!G.flags['l.' + k], LESSONS = [
  ['life', 'This is you', () => $t`You are ${nameOf(G.id)}, ${ageOf(me())}, of ${SNAME[me().sett]}. You were not made for this lesson: ${nameOf(G.id)} was born here, has a family here, and would have gone on without you. The bars on the Life page show how you are. Health at nothing means death. Spirits, strain and renown change what you can manage.`,
    'Press your name at the top of the window and read who you are.', () => noted('me')],
  ['life', 'Time goes by the month', () => $t('Nothing moves until you say so. Month, at the top, lets one month pass for you and for everyone alive. Season and Year let more pass, and stop by themselves when something needs you. Your journal, at the bottom of the Life page, keeps what happened.'),
    'Press Month.', () => month() > G.flags['l.month']],
  ['life', 'Things happen, and you choose', () => $t('Now and then something happens that only you can answer. The number at the right of an answer is its chance of success. It comes from your abilities, skills, renown and health, and the words below the answer say which of them count. Answers without a number always work, but they may cost you something.'),
    'Something lies in the road. Choose an answer.', () => !G.pending],
  ['life', 'Ordinary days', () => $t('Most of a life is ordinary days. On the Life page you choose what yours are spent on. Working hard brings more money and more strain, study makes you cleverer, prayer and rest and company do you other good. You live by what your work pays, less tax and the cost of living, and the line below tells you what is left each month.'),
    'Choose something else for your days. You can change it back at any time.', () => G.routine !== G.flags['l.routine']],
  ['deeds', 'Two deeds a month', () => $t('Besides your ordinary days you have time for two deeds each month. The Deeds page shows only what somebody of your age, rank and place can do, so the list changes as you do. A price and a chance stand at the right.'),
    'Do one of the deeds. “Meet someone new” and “Work through the nights” are safe ones to begin with.', () => G.acts < 2],
  ['folk', 'Everyone is somebody', () => $t('Everyone you meet has a trade, a home, a temper and a history, and remembers how you treated them. The number beside a name is what they feel for you, from deep hatred below nothing to devotion near a hundred. Friends help you when things go wrong. Enemies do not wait for that.'),
    'Open somebody on the People page. What you can do together is listed there, and each thing takes one of your two deeds.', () => noted('person')],
  ['deeds', 'Taking up a trade', () => $t('“Take up a trade” on the Deeds page is how you change your work. It lists the trades of your town, what each pays in a month, and the chance that somebody takes you on, which grows with the right ability and with skill. If they refuse, you have lost one deed and may ask again. Skill grows by doing the work, and better skill is better pay. Land, a business or a title can feed you without any trade.'),
    'Open “Take up a trade” and look. You can close the list without choosing.', () => noted('trade')],
  ['market', 'Buying, selling and leagues', () => $t('Prices follow what a place grows, makes and lacks, so the same sack is dear in one town and cheap in the next. The Trade page shows where. Distances are in leagues. One league is about an hour on foot, so ten leagues are a long day. The farther a place is, the more it costs to carry goods or to move there, and the more can happen on the road.'),
    'Look at the Trade page.', () => noted('market')],
  ['life', 'The map, and moving', () => $t('Every dot on the map is a real place, with its own work, walls, rats and gossip. Drag to look around and use the wheel to come closer. Open a place to see who lives there and what it needs. “Move here” takes you there, and the move takes the whole month. Towns pay better, and are sick more often.'),
    'Press any place on the map.', () => noted('sett')],
  ['life', 'Staying alive', () => $t('Strain comes from hard work, grief and worry, and too much of it makes you ill. Rest, company and a quiet month bring it down. Plague, hunger and war come to whole towns, and a careful person hears of them in time: leave, shut the door, or buy grain before it is dear. You can also borrow, but a debt has a day, and the lender remembers it.'), '', null],
  ['tree', 'Love, children, and who comes after you', () => $t('“Look for a match” under Deeds shows people who might marry you. Get to know them first and the chance grows. Children come of themselves, grow up, and take after both of you. When you die, you go on as one of them, or as a grandchild, niece, nephew, brother or sister, with what you left behind. So a life is short, but a family can be long.'),
    'Look at the Family page.', () => noted('tree')],
  ['life', 'The rest is yours', () => $t`There is no goal but the one you choose. An ambition on the Life page gives you something to work for. You may become a mayor, a bishop, a thief or a grandmother. The Menu saves your world, and it also saves itself while you live. This was never a rehearsal: ${nameOf(G.id)} is really here, and the life goes on from this month.`, '', null],
];
/** The lesson being told, from 1, or 0 for none. */
const lessonNow = () => !G || G.dead ? 0 : G.flags.lesson || 0;
const lessonView = () => { const n = lessonNow(); if (!n) return null; const [tab, title, text, what, tried] = LESSONS[n - 1]; return { n, of: LESSONS.length, tab, title: $t(title), text: text(), what: $t(what), tried: tried ? tried() : true, next: LESSONS[n]?.[0], before: LESSONS[n - 2]?.[0] }; };
const note = k => { if (lessonNow()) G.flags['l.' + k] = 1; };
/** Go to a lesson; past the last one, or at 0, the lessons are over. */
function teach(n) {
  if (G.pending?.id === 'lesson') G.pending = null; for (const k of ['me', 'person', 'trade', 'market', 'sett', 'tree']) delete G.flags['l.' + k];
  G.flags.lesson = n > LESSONS.length ? 0 : n; G.flags['l.month'] = month(); G.flags['l.routine'] = G.routine; if (n === 5) G.acts = 2;
  if (n === 3 && !G.pending) { G.pending = ev($t('A purse in the road'), $t('A purse lies in the road with eleven pence in it and nobody near. It is a good purse. Somebody is going to be sorry.'),
    choice($t('Ask from door to door whose it is'), 'Charm', attr(4), 32, () => { fame(4); mood(6); return $t('The fifth door is the right one. An old woman counts the pence twice and tells the whole street about you.'); }, () => { mood(-1); return $t('Nobody owns up to losing it, and three people own up to it at once. You leave it with the priest.'); }),
    o($t('Leave it at the shrine'), () => { mood(3); return $t('The priest nods. Next week somebody has lit a candle for an honest stranger.'); }),
    o($t('Keep it'), () => { gain(scale() * 0.05); return $t('Eleven pence. The purse is good too, but you will not be able to wear it here.'); }, $t('Nobody saw. Probably.'))); G.pending.id = 'lesson'; }
}
/** Somebody for a first life: young, free, well, unmarried, with a family around them and a trade to outgrow. */
function beginner() {
  let best = NONE, most = -1; for (let t = 0; t < 6 && (best === NONE || t < 2); t++) for (const i of query({ ageMin: 16, ageMax: 19, cls: [2, 3], occ: [1, 2, 22, 23], sort: 0, max: 300 }).ids) {
    const p = P(i); if (p.title || p.spouse !== NONE || p.ill || p.army || has(p, F.JAILED) || p.health < 70) continue;
    const good = (alive(p.mother) ? 2 : 0) + (alive(p.father) ? 2 : 0) + Math.min(3, sibs(i).filter(alive).length) + (S(p.sett).kind ? 2 : 0) + p.health / 50 + Math.random(); if (good > most) { most = good; best = i; }
  }
  return best !== NONE ? best : query({ ageMin: 16, ageMax: 24, sort: 0, max: 1 }).ids[0];
}
