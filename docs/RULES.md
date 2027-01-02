# The rules of the world

How the world behaves, with the numbers it uses. This describes what the code does today, not what it ought to do. If the game does something else than is written here, one of the two is wrong. A change to a rule changes this file in the same pull request.

Each section names where its rules live, so that they can be checked. Most numbers that shape the world are in `engine/Defs.cs`. What stands under *The player* holds only for a life that is played (`game/`); everything else holds for everybody. The player's own body, work, pregnancies and choices are handled in `game/Months.cs`, with numbers close to those of the others but not always the same.

## Words and measures

- **Time** passes by the month. Month 0 is a January. A chance "a month" is thrown every month, a chance "a year" on a person's birthday.
- **Money** is counted in pence, 100 to a crown. For the player most prices follow the *monthly wage* of the province, at least 20 pence (`Game.Scale`).
- **Abilities** run from 1 to 100, and 50 is ordinary. Health, mood, skill, arms and learning run to 100, renown from -100 to 100.
- **The age of the body.** After 18, dwarves age at 0.62 of the human speed, elves at 0.42, halflings at 0.88 and orcs at 1.2. Every age below is that of the body (`Person.Body`).
- **Standing**, from below: thrall, serf, free, townsfolk, patrician, clergy, gentry, nobility. "Of rank" means gentry or nobility.
- **The player's odds.** Where an ability is tried against a difficulty, equal numbers mean 50%, 11 points more 73%, 22 points more 88%. It is never below 3% or above 97% (`Game.Odds`).

## Family

`engine/People.cs`, `engine/Society.cs`; the player: `game/Bonds.cs`, `game/Months.cs`

### Marriage

- Women look for a husband from three years before the usual age of their people (16 to 21 for most humans, `Defs.CULT`) until 46. Before the usual age they seldom do. Widows do so less than half as often. Good empty land brings more weddings, hunger fewer.
- He must be at least 17, unmarried, of the same folk, under no vow, not in gaol, and no closer kin than a second cousin. Rank more than one step apart, another faith, poverty and a large gap in age all stand in the way.
- Lovers who are both free may marry whatever their rank.
- The wife takes the standing of the household. Her money goes to her husband, with 8% of what her living father has. She moves to him, unless her title is the higher.

### Conception and birth

- A woman can conceive from 15½ to 47, at the earliest 12 months after the last birth, and only while her husband lives in the same place and is neither at war nor in gaol. An unmarried woman can conceive by her lover, much less often.
- The chance is 5.9% a month before it is changed by age, health, folk, hunger and empty land.
- The child comes after nine months. 3.5% are stillborn, 1.2% are twins, and 1.2% of mothers die, twice as many if their health is below 40.
- Abilities come partly from both parents and partly from chance.

### Who the father is

- **The father is settled at conception.** It does not matter if he dies or leaves before the birth (`Conceive`, `FatherOfUnborn`).
- If the mother has married another man meanwhile, that man takes the child for his own, and it is lawful. The exception is a child of her late husband, which stays his.
- A married woman's child by a lover counts as her husband's, unless somebody says otherwise.

*A played mother* is the exception to the last two: her child keeps the father it was conceived by, and if he was not her husband it is a natural child, until she persuades her husband that it is his.

### Lawful and natural children

- A child is **lawful** if its parents were married when it was conceived, or are at its birth. Any other is a **bastard**.
- A lawful child takes the father's surname and standing. A bastard takes the mother's, but if she is of rank it is only born free. Children of the clergy count as townsfolk.
- **A bastard inherits nothing**, neither a title nor money nor land, until it is made lawful. Its descendants are passed over for titles with it. This holds for children, brothers, sisters, aunts and uncles alike (`Lawful`).
- A lord or ruler over 40 whose living children are all natural may make the eldest lawful: 20% each August (`SonsOutOfWedlock`).

*The player* may own a natural child (it gets the name, but inherits nothing), have it made lawful (name, rank and a place among the heirs), or marry the other parent, which makes their children lawful at once. A meeting with a lover leads to a child in 14% of cases where it can. If either is married, 11% of meetings are found out.

### What the dead leave

`Bequeath` in `engine/People.cs`

| Who is left | Money | Land |
| --- | --- | --- |
| Husband or wife, no children | all to them | all to them |
| Husband or wife, and children | 34% to them, the rest to the children | to the children |
| Children only | to the children | to the children |
| Neither | the eldest living lawful brother or sister on the father's side, or else on the mother's | the same |
| Nobody | half to the crown, half is lost | lost |

- **Of rank:** the first heir, the eldest son or without sons the eldest child, gets all the land and 60% of the children's money. The other 40% is shared equally by all children, the first heir among them.
- **Everybody else:** the money is shared equally by all children, the land by the sons. Daughters share the land if there are no sons. Sons under vows do not count as sons here.
- Only lawful children count here, also when no others are left.

An orphan under 14 goes to the home of a grown brother, sister, aunt or uncle.

### Going on as an heir

*The player* chooses among the living children, natural ones too. Without any it is the grandchildren, and without those brothers, sisters, nephews and nieces (`HeirsOf`). Choosing somebody does not give them the title: that follows the law of succession. A natural child who was not made lawful goes on without the title and without the money and land.

The family page keeps the player's parents, grandparents, spouse and children, and whoever the children were had with, however long they are dead. Others are forgotten in time, to save memory (`Compact`).

## Life and death

`HealthMonth` and `Contagion` in `engine/People.cs`, `engine/Wonders.cs`; the player: `BodyMonth`

- Health moves every month towards a level set by constitution, age (falling after 45), lasting injuries, standing and wages. Hunger pulls it down fast.
- Ordinary deaths a year, for fairly good health (about 65): 15.5% before the first birthday, 5.5% in the second year, 0.4 to 0.6% between 5 and 14, 0.6% at 25, 1.5% at 50, 6.7% at 70, 15.2% at 80. The best health halves this, bad health multiplies it.

| Illness | Kills, of an ordinary case | Can one get it again? |
| --- | --- | --- |
| Plague | 46% | hardly ever |
| Greywither | 38% | no |
| Smallpox | 15% | no |
| Typhus | 15% | after some years |
| Flux | 7% | after a year or two |
| Measles | 3% | no |
| Influenza | 0.7% | after two or three years |

- These are per case at health 50. Good health helps. Smallpox is worse for the smallest, measles and flux are more than twice as bad under 5 and half as bad after, and everything is worse after 50.
- Illness spreads within a place and along roads and sea lanes. Towns are worse than villages. A hospital and clean streets help. A clever lord shuts the gates against the plague.
- Plague comes on average fifty years after the last one ended, and stays about in the world for two and a half to six and a half years. Three in ten of these are great ones.

## Work, money and hunger

`engine/Economy.cs`; trades: `Needs`, `PickWork`, `Yearly` in `engine/Society.cs`

- **Harvest.** Each March decides the weather of the year for every province, and August brings the grain in. It depends on land, farm work, weather and war damage. A far volcano can spoil a summer everywhere, and once in a lifetime rain ruins two or three in one region.
- **Prices** follow what is in store: between 0.3 and 9 times the ordinary price, moving 30% of the way each month. Goods flow to where they are dearer, never between realms at war with each other.
- **Hunger** begins when a province has less food than it needs. The great feel it last. Below 80% it is called a famine.
- **Pay** follows what the work fetches. A serf keeps 72% of it and a thrall 25%, a played one 30%.
- **Tax** is the rate of the realm and 5% more, taken from everything earned. A ruler who is not played keeps the rate between 4% and 22%, the player may set 0 to 30%.
- **The town council.** Every month a town pays its council's chest one wage for every 1,500 people, up to 60% less after a sack, and 15% more under a mayor. A great fair raises the trade of the province by half, and what merchants, pedlars and innkeepers earn by up to a quarter; half of that is gone after three to five months, nearly all after a year (`Fair`, `TownDues`).
- **Trades** are chosen at 14, by what the place needs, what pays, and what the parent of the same sex did (three and a half times as likely). Poverty makes people look again.
- **Moving.** Hunger, war, unrest and crowding drive people off, room and wages draw them. A serf who gets away is free.

## Rank, land and bondage

`RiseOrFall` in `engine/Society.cs`; the player: `game/Bondage.cs`, `game/Deeds.cs`

What may change on a birthday, for those who hold no title:

| From | To | When |
| --- | --- | --- |
| Thrall | free | 1% |
| Serf | free | seldom, more often where hands are few and the realm's serfdom is weak; or 25% with more than 900 pence. Either way it costs 40% of the purse |
| Free | serf | 2%, outside towns, with less than 6 pence, where serfdom is above 20. The land is lost |
| Free | townsfolk | 12% in a town |
| Townsfolk | free | 20% in a village |
| Townsfolk | patrician | 12% with more than 5,500 in money and land |
| Patrician | townsfolk | 20% with less than 1,800 in money and land |
| Patrician | gentry | 2% with more than 60,000 pence |
| Gentry | free | 12% with less than 250 pence and land worth less than 2,500 |

*The player* in bondage may

- buy freedom for 14 monthly wages,
- run away: agility and secrets against 48. It makes them free, but wanted,
- as a thrall, ask the owner, at most every 11 months. The bond between them counts most,
- raise the unfree of the place. If it fails, 35% are hanged and the others go to gaol.

A played debtor who cannot pay loses what they have. Below patrician, one in four is then given to the creditor as a thrall; of the others, 40% go to gaol.

Other steps up for *the player*: a petition for arms (90 monthly wages in money and land, with favour and renown), then a village from the ruler (favour, renown, arms), then the county (favour and renown, against 74). Ranks within a calling ask for skill and renown: 30 and 0, 46 and 10, 60 and 22, 72 and 36.

## Titles and who inherits them

`Heir`, `Line`, `Succession` in `engine/Politics.cs`, `engine/Election.cs`

There are three: lord of a village, lord of a county, ruler. A county comes with its chief town. The county of the capital belongs to the ruler.

**Laws of succession**

| Law | Who comes first |
| --- | --- |
| Eldest son first | sons by age, then daughters |
| Eldest child first | children by age |
| Eldest daughter first | daughters by age, then sons |
| Eldest man of the house | the oldest living man among brothers, children and their lines |
| Election | the lords vote, see below |

- A child who died is represented by its own children, before the next brother or sister.
- After the direct line come brothers, sisters, and their lines, then aunts, uncles and cousins.
- Bastards, those under vows and the disowned are passed over, wherever in the family they stand.
- **Villages** always go to the eldest son first. **Counties** follow the law of the realm, or the eldest son where the crown is elective. An heir who already holds as much is passed over, unless played, and then somebody of standing from the place is chosen.
- **Crowns.** If the heir already wears one, the two realms become one. If the heir is a child of the dead and over 16, the realm loses 0.05 of its stability and the new ruler starts with a legitimacy of 0.85. Otherwise it is 0.25 and 0.5.

**Elections** are held where the law says so, in merchant republics and holy sees, and wherever a ruler leaves no heir. Each province has one vote, that of its lord. The five weightiest lords stand, and so does the heir, who has an advantage, but not in republics and holy sees. Voters go by the candidate's charm, ambition, renown, wealth and faith, by kinship, and by how well they get on. If a player has a part in it, the vote waits a month.

**The great offices** (marshal, chancellor, treasurer, spymaster, chief justice, chaplain) make the realm better or worse at what they do. An empty seat does harm (`engine/Council.cs`).

## Unrest and rebellion

`Unrest`, `Revolt`, `Fealty` in `engine/Politics.cs`

- The unrest of a province moves 5% a month towards a level made of foreign rule (0.20), foreign people (0.10), another faith (up to about 0.18), tax above 9%, hunger, low stability, war damage, a realm of more than 12 provinces and an empty throne (0.30). A good spymaster lowers it.
- Above 0.33 the province may break away, more likely the higher it is, and less where there are many realms already. The capital, occupied land and realms of one or two provinces do not rebel.
- Unquiet neighbours, or those of the rebels' people, may join, up to five provinces together. A war of rebellion begins at once.
- A realm of one or two provinces that is at peace and at least six years old may join a strong neighbour of the same people or faith: 7% or 3% a year.

## War

`engine/War.cs`, `SeekWar` in `engine/Politics.cs`; battles that are played: `game/Court.cs`

### How it begins

- A ruler who is not played looks for a war only when at peace, not worn out, and with more than 8,000 pence in the treasury. Ambition and courage make it likelier.
- What tempts them: a disliked and smaller neighbour, land that was once theirs, land of their own people, land of another faith if their own is zealous, and an enemy who is already at war.
- A war has one **goal**, a province, and a cause: border land, an old claim, faith, rebellion, the union of a people, or an alliance.
- Allies of the attacked join with 55%, if they are at peace themselves, can reach the attacker and are not ruled by a player.
- *The player* needs 3,000 pence in the treasury, no truce, and a common border.

### The armies

- A realm can call up 2.1% of its people, the attacked a quarter more, allies 0.7 of that. Men from 16 to 50 who are fit are taken, soldiers and knights first. Every six months some of the losses are made up.
- Strength counts arms, with much more for knights and mages, and hired soldiers. The commander makes it 0.82 to 1.18 times as much. An empty treasury costs 30%.

### Each month

1. **Who presses.** The stronger side marches into the other's land, with some luck. The attacker usually does so from about 80% of the other's strength.
2. **Where.** Into a neighbouring province not yet taken: the goal first, or else the one closest to falling.
3. **Battle.** 22% a month from March to October, if both sides have more than 20 men. The defender fights 12% better and more with fortresses. Both sides have a large share of luck.
4. **Siege.** It advances by 0.10 + 0.09 × how many times stronger the besieger is (3 at most), in winter at 40% of that. A province falls when it passes 0.55 + 0.42 × fortress + 0.09 × the walls of its town.
5. **Taking back.** The side that presses may free its own occupied provinces, about 12% a month each, more if it is stronger.

A player who leads an army changes this by their orders: keeping back means fewer battles and slow sieges, laying siege means faster ones, seeking battle many battles, and plunder brings money while sieges hardly move.

### The score

It is positive when the attacker is ahead. The diary of every war keeps each change and its reason (`Weigh`).

| What happens | Points for whoever did it |
| --- | --- |
| A battle is won | 11 to 21, the more the clearer it is |
| A province falls | 11, a capital 24 |
| Own land is freed | 7 |
| Nowhere to advance, and nobody holds any land of the other | the score shrinks by 3% a month |
| All land within reach is held (see below) | raised to 26, if it was less |
| The whole realm is occupied | 100 |

A battle fought by the player counts 9 to 20, or 4 for slipping away beforehand.

### How it ends

| Reason | Between others | If a ruler is played |
| --- | --- | --- |
| Every province of the losing side is taken | at once | at once |
| The score is decided | above 62 | above 95 |
| Both are tired | after 14 months, if their weariness together is above 0.55: 7% a month | never |
| It has lasted too long | after 60 months | after 120 months |
| All land within reach is held | after 6 quiet months | after 6 quiet months |
| Nowhere to advance | after 20 months, the last 6 of them quiet | the same |
| Neither can reach the other | after 6 quiet months | after 6 quiet months |

"Nowhere to advance" means that the side that presses has no land of the enemy beside its own or beside what it has taken. Armies cross the sea where a sea route joins two provinces.

If that side is ahead, holds some land of the enemy and has lost none of its own, it has taken **all land within reach**. After half a year in which no battle was fought and no province changed hands it gets its peace, and keeps at least one province (`Stuck`). Until then the other side can still strike back.

*The player* may ask for peace. It is always accepted when either side leads by more than 20. Otherwise the chance is 35%, and more if the other side is weary.

### What peace brings

- **Up to 25 points:** nobody has won, and no land changes hands.
- **Above 25:** the winner keeps one occupied province, above 55 three, above 85 five. The goal goes first and the capital last. The last province of a realm is only taken from 90 points on.
- The loser also pays 40% of the treasury, and loses 0.12 of stability and 0.10 of legitimacy.
- A truce of 5 to 11½ years follows.

## Faith

`engine/Faiths.cs`, `RealmFaiths` in `engine/Politics.cs`, `WitchHunt` and `NewTeaching` in `engine/Wonders.cs`

How the faiths stand when a world begins. Reforms change them.

| Faith | Tolerance | Clergy may marry | Women priests | Zeal for war | Witch hunts |
| --- | --- | --- | --- | --- | --- |
| The Old Hearth | 0.80 | yes | yes | 0.3 | 0.1 |
| The Radiant Throne | 0.35 | no | no | 0.8 | 1.0 |
| The Green Rite | 0.90 | yes | yes | 0.1 | none |
| The Sevenfold Mystery | 0.50 | yes | no | 0.5 | 0.6 |
| The Path of the Lantern | 0.55 | yes | no | 0.7 | 0.4 |
| The Endless Sky | 0.95 | yes | yes | 0.2 | 0.1 |
| The Ancestors' Table | 0.85 | yes | yes | 0.2 | 0.2 |
| The Deep Forge | 0.70 | yes | yes | 0.3 | 0.2 |
| The Red Maw | 0.30 | yes | yes | 0.9 | none |

- **People** drift towards the faith of their neighbours, and more slowly towards that of the realm, faster where the realm is strict and slower if they are devout.
- **Realms** take up another faith when more than 60% of the people live in provinces that follow it: 12% a year, if the ruler is not played.
- **The head of a faith** is chosen from its clergy by office, renown, learning, piety and charm. In a holy see the ruler and the head are one person.
- **Reforms.** A head who is not played changes something in 2% of years. *The player* may try once in twelve months, as head or as a ruler of that faith. A ruler may also break away and found a church.
- **New teachings** arise about once in fifty years. There is room for three.
- **Witch hunts** come more often with hunger and sickness, and where the faith allows them. They take the gifted, hedge witches, some midwives and some old women.

## The dark

`engine/Dark.cs`; the player: `game/Dark.cs`

- **Cults** begin where there is unrest, hunger, war or sickness. A province has one at most. Its god is the Pale Mother (sickness), the Red King (blood), the Hollow Night (the dead) or the Golden Worm (greed).
- They win over people who are neither devout nor happy. Members and killings bring **power**; power and killings bring **heat**, which is what others have noticed.
- With more heat, and in a faith that hunts witches, a cult is likelier to be found. Its leader and 45% of the members then burn, but no player among them does.
- At 100 power comes **the hour**, by itself, or when a player who leads the cult calls it. The Pale Mother brings greywither to the province, the Red King killing and revolt, the Hollow Night the risen dead, the Golden Worm takes 40% of the treasury. After it the power falls to 35.
- *The player* earns favour below and can spend it: 25 for a gift, 20 to set the god on an enemy.
- **Beasts** come to villages, at most 14 at a time. Most are gone after two and a half to four years, or when somebody kills them. A dragon is the strongest, then the host of the dead and the troll.
- **The acts of god** are for a player who switches on god mode. They reach a place, a province, a realm or the world, in three strengths, and follow none of the rules above (`ActOfGod`).
