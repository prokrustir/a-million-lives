// The twenty faces on the front page. Each is drawn by the game's own portrait code from these numbers, and `say` picks three lines of
// data/details.txt by a few of their words; the Polish comes from the same place in translate/details.pl.
// occ is a trade from engine/Defs.cs, cls the class (0 thrall to 7 noble), cul the colour behind, looks = [hair, eyes, skin].
export const PEOPLE = [
  { n: 'Rusana Staritsa', f: 1, age: 48, occ: 33, cls: 3, cul: 2, seed: 11, looks: [4, 3, 1], job: ['midwife', 'akuszerka'], say: ['fetched at any hour', 'horses look up', 'counts the children at night'] },
  { n: 'Mieszko of Karadala', age: 44, occ: 2, cls: 2, cul: 0, seed: 5, looks: [5, 5, 0], job: ['shepherd', 'pasterz'], say: ['at the speed of sheep', 'proper sheep', 'eats apples'] },
  { n: 'Fernan de Albamora', age: 33, occ: 41, cls: 7, cul: 10, title: 3, seed: 21, looks: [1, 0, 4], job: ['king', 'król'], say: ['signs, listens', 'for one orange', 'someone else has filled'] },
  { n: 'Ghorza', f: 1, age: 29, folk: 'Orc', occ: 15, cls: 2, cul: 15, seed: 8, looks: [0, 7, 3], job: ['tanner', 'garbarka'], say: ['to the knee in the pits', 'hold the ladder', 'would like to be missed'] },
  { n: 'Layla bint Rahim', f: 1, age: 23, occ: 37, cls: 1, cul: 8, seed: 14, looks: [0, 1, 4], job: ['thief', 'złodziejka'], say: ['watching doors', 'back to a door', 'count your fingers'] },

  { n: 'Lorthas', age: 38, folk: 'Elf', occ: 6, cls: 2, cul: 13, seed: 3, looks: [7, 3, 0], job: ['hunter', 'myśliwy'], say: ['platform in the trees', 'an acorn from', 'very slowly'] },
  { n: 'Hanar of Silbergate', age: 57, folk: 'Dwarf', occ: 11, cls: 3, cul: 7, seed: 9, looks: [4, 4, 1], job: ['carpenter', 'stolarz'], say: ['which tree a table', 'keeps every nail', 'same chair'] },
  { n: 'Isolde Holzmeier', f: 1, age: 30, occ: 25, cls: 6, cul: 4, seed: 17, looks: [6, 5, 0], job: ['knight', 'rycerka'], say: ['forty pounds', 'goes first through', 'afraid of hunger'] },
  { n: 'Tomko', age: 8, occ: 0, cls: 1, cul: 14, seed: 6, looks: [3, 0, 2], job: ['child', 'dziecko'], say: ['scabs on both', 'never wash', 'moving furniture'] },
  { n: 'Xene of Hierokastron', f: 1, age: 46, occ: 18, cls: 4, cul: 1, seed: 25, looks: [2, 2, 3], job: ['wool merchant', 'handlarka wełną'], say: ['price of wool', 'turns coins over', 'one glove'] },

  { n: 'Rudolf Holzmeier', age: 61, occ: 29, cls: 5, cul: 3, seed: 31, looks: [2, 4, 1], job: ['bishop', 'biskup'], say: ['beside the bell tower', 'mornings on souls', 'sermons are short'] },
  { n: 'Poppy Thistlekettle', f: 1, age: 36, folk: 'Halfling', occ: 8, cls: 3, cul: 5, seed: 12, looks: [5, 3, 1], job: ['baker', 'piekarka'], say: ['snug hole', 'having for supper', 'opens boxes'] },
  { n: 'Yusuf al-Bahri', age: 35, occ: 21, cls: 2, cul: 9, seed: 19, looks: [0, 0, 5], job: ['sailor', 'żeglarz'], say: ['never learned to swim', 'tattooed for luck', 'parrot'] },
  { n: 'Dobrawa', f: 1, age: 74, occ: 54, cls: 2, cul: 11, seed: 4, looks: [7, 5, 1], job: ['retired weaver', 'dawniej tkaczka'], say: ['falls asleep in company', 'baby shoes', 'except the stairs'] },
  { n: 'Krull', age: 41, folk: 'Orc', occ: 24, cls: 2, cul: 6, seed: 2, looks: [0, 7, 2], job: ['soldier', 'żołnierz'], say: ['voice is lower', 'hums when', 'small mirror'] },

  { n: 'Brannoch', age: 40, occ: 4, cls: 1, cul: 12, seed: 23, looks: [4, 3, 0], job: ['woodcutter', 'drwal'], say: ['fells one big', 'leaves milk out', 'winters used to be'] },
  { n: 'Kassia of Theoarion', f: 1, age: 57, occ: 30, cls: 4, cul: 0, seed: 28, looks: [1, 6, 4], job: ['scholar', 'uczona'], say: ['proved right', 'same question twice', 'washes {p} hands'] },
  { n: 'Perrin', age: 26, occ: 36, cls: 2, cul: 10, seed: 16, looks: [6, 5, 2], job: ['minstrel', 'minstrel'], say: ['stranger sing', 'other people leave the room', 'hums when'] },
  { n: 'Agnes', f: 1, age: 19, occ: 22, cls: 1, cul: 13, seed: 7, looks: [3, 2, 0], job: ['servant', 'służąca'], say: ['hears everything in the house', 'a door of', 'would like to be missed'] },
  { n: 'Goran', age: 31, occ: 55, cls: 1, cul: 14, seed: 27, looks: [2, 1, 2], job: ['outlaw', 'wyjęty spod prawa'], say: ['dry cave', 'moves at dusk', 'back to a door'] },
];
