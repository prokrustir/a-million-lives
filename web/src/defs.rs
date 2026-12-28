//! Shared definitions. `rec!` structs are laid out as in C and described to JavaScript by name.
#[macro_export]
macro_rules! rec {
    ($n:ident { $($f:ident : $t:ty),* $(,)? }) => {
        #[derive(Clone, Copy)] #[repr(C)] pub struct $n { $(pub $f: $t),* }
        impl $n {
            pub const fn zero() -> Self { unsafe { std::mem::zeroed() } }
            pub fn layout() -> String {
                let mut s = format!("\"{}\":{{\"size\":{}", stringify!($n), std::mem::size_of::<$n>());
                $( s += &format!(",\"{}\":[{},\"{}\"]", stringify!($f), std::mem::offset_of!($n, $f), stringify!($t).replace(' ', "")); )*
                s + "}"
            }
        }
    };
}
pub const NONE: u32 = u32::MAX;
rec!(Person {
    mother: u32, father: u32, spouse: u32, child: u32, sibf: u32, sibm: u32, friend: u32, rival: u32, lover: u32,
    wealth: f32, land: f32, traits: u32,
    birth: i16, death: i16, sett: u16, home: u16, name: u16, surname: u16, flags: u16, looks: u16,
    attr: [u8; 12],
    occ: u8, class: u8, faith: u8, culture: u8, cond: u8, immune: u8, ill: u8, illm: u8,
    health: u8, mood: u8, rep: i8, skill: u8, arms: u8, learn: u8, preg: u8, kids: u8,
    cause: u8, title: u8, tid: u16, lastb: i16, army: u8, folk: u8,
    mem: [u32; 6],
});
rec!(Sett {
    cell: u32, lord: u32, pop: u32, bld: u32, cap: f32, unrest: f32, dev: f32, wealth: f32,
    risk: [f32; 8], inf: [u32; 8], occn: [u32; 64], work: [f32; 64], faithn: [u32; 12],
    prov: u16, name: u16, founded: i16, link: u16, kind: u8, spec: u8, walls: u8, faith: u8, culture: u8, menace: u8, menm: u8, anyrisk: u8,
});
rec!(Prov {
    lord: u32, pop: u32, x: f32, y: f32, land: f32, weather: f32, ration: f32, siege: f32, fort: f32, unrest: f32, dev: f32, tax: f32, foodcost: f32, wage: f32, trade: f32, harvest: f32, farmlab: f32,
    stock: [f32; 12], price: [f32; 12], prod: [f32; 12], cons: [f32; 12], endow: [f32; 12], inc: [f32; 64],
    town: u16, s0: u16, s1: u16, name: u16, realm: u8, core: u8, occup: u8, faith: u8, culture: u8, port: u8, biome: u8, monthsheld: u8,
});
rec!(Realm {
    ruler: u32, color: u32, treasury: f32, tax: f32, income: f32, upkeep: f32, prestige: f32, stability: f32, exhaust: f32, menlost: f32, legit: f32,
    war: u64, ally: u64, truce: [i16; 48], opin: [i8; 48],
    capital: u16, name: u16, founded: i16, armyprov: u16, armymen: u32, manpower: u32, pop: u32, provs: u32,
    alive: u8, gov: u8, law: u8, culture: u8, faith: u8, player: u8, policy: u8, moved: u8, serf: u8, tol: u8,
});
rec!(War { start: i16, goal: u16, score: f32, lossa: u32, lossd: u32, att: u8, def: u8, cause: u8, active: u8, battles: u16, sieges: u16 });
rec!(Ev { month: i16, kind: u8, imp: u8, a: u32, b: u32, c: u32, d: u32 });
rec!(Year { year: i16, realms: u16, wars: u16, plague: u16, pop: u32, births: u32, deaths: u32, weds: u32, cause: [u32; 32],
    grain: f32, wage: f32, gini: f32, urban: f32, lit: f32, wealth: f32, temp: f32, output: f32, kids: u32, moves: u32, trade: f32, faiths: [u32; 12], classes: [u32; 8], folks: [u32; 5] });

// What a person remembers: six entries, oldest first, each packed as kind (5 bits), month (13 bits) and a detail (14 bits).
pub const M_MOVE: u32 = 1; pub const M_WORK: u32 = 2; pub const M_WED: u32 = 3; pub const M_WIDOW: u32 = 4; pub const M_CHILD: u32 = 5; pub const M_ILL: u32 = 6; pub const M_LOVE: u32 = 7; pub const M_HEART: u32 = 8; pub const M_FRIEND: u32 = 9; pub const M_ENEMY: u32 = 10;
pub const M_RISE: u32 = 11; pub const M_FALL: u32 = 12; pub const M_BATTLE: u32 = 13; pub const M_SACK: u32 = 14; pub const M_HUNGER: u32 = 15; pub const M_PARENT: u32 = 16; pub const M_TITLE: u32 = 17; pub const M_HURT: u32 = 18; pub const M_READ: u32 = 19; pub const M_BEAST: u32 = 20; pub const M_KILL: u32 = 21; pub const M_ORPHAN: u32 = 22; pub const M_COURT: u32 = 23; pub const M_FAITH: u32 = 24; pub const M_STILL: u32 = 25; pub const M_THEFT: u32 = 26; pub const M_GRIEF: u32 = 27; pub const M_LEVY: u32 = 28;
/// How long each kind of memory lasts against newer ones.
pub const M_WEIGHT: [u8; 32] = [0, 2, 3, 6, 7, 5, 3, 3, 4, 2, 4, 6, 6, 6, 7, 5, 3, 9, 6, 3, 9, 8, 7, 7, 4, 4, 3, 3, 4, 0, 0, 0];
// person flags
pub const ALIVE: u16 = 1; pub const FEMALE: u16 = 2; pub const GIFTED: u16 = 4; pub const LITERATE: u16 = 8;
pub const BASTARD: u16 = 16; pub const WIDOWED: u16 = 32; pub const LEVY: u16 = 64; pub const PINNED: u16 = 128;
pub const PLAYER: u16 = 256; pub const VOW: u16 = 512; pub const JAILED: u16 = 1024; pub const WANTED: u16 = 2048;
pub const HERO: u16 = 4096; pub const EXILE: u16 = 8192; pub const ORPHAN: u16 = 16384; pub const CULT: u16 = 32768;
// lasting conditions
pub const MAIMED: u8 = 1; pub const BLIND: u8 = 2; pub const LAME: u8 = 4; pub const LEPER: u8 = 8;
pub const CONSUMPTIVE: u8 = 16; pub const BARREN: u8 = 32; pub const MAD: u8 = 64; pub const SCARRED: u8 = 128;
// attributes
pub const STR: usize = 0; pub const CON: usize = 1; pub const AGI: usize = 2; pub const INT: usize = 3; pub const CHA: usize = 4; pub const BRA: usize = 5;
pub const PIE: usize = 6; pub const AMB: usize = 7; pub const HON: usize = 8; pub const KIN: usize = 9; pub const TEM: usize = 10; pub const DIL: usize = 11;
// classes
pub const THRALL: u8 = 0; pub const SERF: u8 = 1; pub const FREE: u8 = 2; pub const TOWN: u8 = 3; pub const PATRICIAN: u8 = 4; pub const CLERGY: u8 = 5; pub const GENTRY: u8 = 6; pub const NOBLE: u8 = 7;
// occupations
pub const CHILD: u8 = 0; pub const FARMER: u8 = 1; pub const HERDER: u8 = 2; pub const FISHER: u8 = 3; pub const WOODCUTTER: u8 = 4; pub const MINER: u8 = 5; pub const HUNTER: u8 = 6;
pub const MILLER: u8 = 7; pub const BAKER: u8 = 8; pub const BREWER: u8 = 9; pub const SMITH: u8 = 10; pub const CARPENTER: u8 = 11; pub const MASON: u8 = 12; pub const WEAVER: u8 = 13;
pub const TAILOR: u8 = 14; pub const TANNER: u8 = 15; pub const POTTER: u8 = 16; pub const BUTCHER: u8 = 17; pub const MERCHANT: u8 = 18; pub const PEDLAR: u8 = 19; pub const INNKEEPER: u8 = 20;
pub const SAILOR: u8 = 21; pub const SERVANT: u8 = 22; pub const LABOURER: u8 = 23; pub const SOLDIER: u8 = 24; pub const KNIGHT: u8 = 25; pub const GUARD: u8 = 26; pub const PRIEST: u8 = 27;
pub const MONK: u8 = 28; pub const BISHOP: u8 = 29; pub const SCHOLAR: u8 = 30; pub const SCRIBE: u8 = 31; pub const PHYSICIAN: u8 = 32; pub const MIDWIFE: u8 = 33; pub const MAGE: u8 = 34;
pub const HEDGE: u8 = 35; pub const MINSTREL: u8 = 36; pub const THIEF: u8 = 37; pub const BEGGAR: u8 = 38; pub const STEWARD: u8 = 39; pub const LORD: u8 = 40; pub const RULER: u8 = 41;
pub const COURTIER: u8 = 42; pub const HOMEMAKER: u8 = 43; pub const THRALLW: u8 = 44; pub const JEWELLER: u8 = 45; pub const ARMOURER: u8 = 46; pub const BANKER: u8 = 47; pub const ADVENTURER: u8 = 48;
pub const GRAVEDIGGER: u8 = 49; pub const EXECUTIONER: u8 = 50; pub const SHIPWRIGHT: u8 = 51; pub const SALTER: u8 = 52; pub const APOTHECARY: u8 = 53; pub const RETIRED: u8 = 54; pub const OUTLAW: u8 = 55; pub const SQUIRE: u8 = 56;
pub const NOCC: usize = 57;
// goods
pub const GRAIN: usize = 0; pub const MEAT: usize = 1; pub const FISH: usize = 2; pub const SALT: usize = 3; pub const TIMBER: usize = 4; pub const WOOL: usize = 5; pub const IRON: usize = 6;
pub const CLOTH: usize = 7; pub const TOOLS: usize = 8; pub const ARMS: usize = 9; pub const ALE: usize = 10; pub const LUX: usize = 11;
pub const BASE: [f32; 12] = [10., 17., 14., 3., 7., 12., 15., 42., 45., 120., 4., 220.];
pub const NEED: [f32; 12] = [0.75, 0.15, 0.10, 0.15, 0.20, 0.0, 0.0, 0.05, 0.02, 0.0008, 0.5, 0.0025];
/// what one worker makes in a month
pub const YIELD: [f32; 12] = [2.1, 2.4, 5.2, 16., 9., 2.0, 4.0, 1.5, 1.4, 0.55, 26., 0.35];
// illnesses: 1-7 spread from person to person, the rest do not
pub const PLAGUE: u8 = 1; pub const SMALLPOX: u8 = 2; pub const MEASLES: u8 = 3; pub const FLUX: u8 = 4; pub const TYPHUS: u8 = 5; pub const FLU: u8 = 6; pub const GREY: u8 = 7;
pub const AGUE: u8 = 8; pub const WOUND: u8 = 9; pub const FEVER: u8 = 10;
// causes of death; 1-10 are the illnesses above
pub const C_AGE: u8 = 11; pub const C_INFANT: u8 = 12; pub const C_BIRTH: u8 = 13; pub const C_HUNGER: u8 = 14; pub const C_BATTLE: u8 = 15; pub const C_SACK: u8 = 16; pub const C_MURDER: u8 = 17;
pub const C_ACCIDENT: u8 = 18; pub const C_EXEC: u8 = 19; pub const C_BEAST: u8 = 20; pub const C_CONSUMP: u8 = 21; pub const C_LEPER: u8 = 22; pub const C_ILL: u8 = 23; pub const C_DUEL: u8 = 24; pub const C_WITCH: u8 = 25;
pub const C_MAGIC: u8 = 26; pub const C_DROWN: u8 = 27; pub const C_GRIEF: u8 = 28; pub const C_RITE: u8 = 29; pub const C_WRATH: u8 = 30;
// buildings
pub const B_CHURCH: u32 = 1; pub const B_MARKET: u32 = 2; pub const B_SCHOOL: u32 = 4; pub const B_HOSPITAL: u32 = 8; pub const B_CASTLE: u32 = 16; pub const B_PORT: u32 = 32; pub const B_MINE: u32 = 64;
pub const B_ABBEY: u32 = 128; pub const B_CATHEDRAL: u32 = 256; pub const B_TOWER: u32 = 512; pub const B_MILL: u32 = 1024; pub const B_GUILD: u32 = 2048; pub const B_ARENA: u32 = 4096;
// events
pub const E_FOUND: u8 = 1; pub const E_WAR: u8 = 2; pub const E_PEACE: u8 = 3; pub const E_BATTLE: u8 = 4; pub const E_SIEGE: u8 = 5; pub const E_RULER: u8 = 6; pub const E_REVOLT: u8 = 7; pub const E_FALL: u8 = 8;
pub const E_EPIDEMIC: u8 = 9; pub const E_FAMINE: u8 = 10; pub const E_BEAST: u8 = 11; pub const E_SLAIN: u8 = 12; pub const E_WED: u8 = 13; pub const E_ALLY: u8 = 14; pub const E_HERESY: u8 = 15; pub const E_CONVERT: u8 = 16;
pub const E_WITCH: u8 = 17; pub const E_BUILD: u8 = 18; pub const E_LORD: u8 = 19; pub const E_DEATH: u8 = 20; pub const E_VOLCANO: u8 = 21; pub const E_MURDER: u8 = 22; pub const E_SACK: u8 = 23; pub const E_ENNOBLE: u8 = 24; pub const E_UNION: u8 = 25; pub const E_MIRACLE: u8 = 26; pub const E_CAPITAL: u8 = 27; pub const E_RAIN: u8 = 28; pub const E_HEAD: u8 = 29; pub const E_REFORM: u8 = 30; pub const E_SEAT: u8 = 31; pub const E_PLACE: u8 = 32; pub const E_CULT: u8 = 33; pub const E_DOOM: u8 = 34; pub const E_ACT: u8 = 35;

pub const NFAITH: usize = 12;
pub const MAXR: usize = 48;
/// how each culture lives: (folk, coldest-to-hottest home 0..1, dryness liked, serfdom 0..1, women's work, marrying age of women, faith)
pub struct Cult { pub folk: u8, pub warm: f32, pub dry: f32, pub like: u8, pub serf: f32, pub women: f32, pub wed: f32, pub faith: u8, pub gov: u8, pub law: u8 }
const fn c(folk: u8, warm: f32, dry: f32, like: u8, serf: f32, women: f32, wed: f32, faith: u8, gov: u8, law: u8) -> Cult { Cult { folk, warm, dry, like, serf, women, wed, faith, gov, law } }
// gov: 0 kingdom, 1 elective kingdom, 2 merchant republic, 3 holy see, 4 clan chiefdom / khanate, 5 empire
// law: 0 eldest son first, 1 eldest child, 2 election, 3 eldest of the house, 4 eldest daughter first
pub const CULTS: [Cult; 16] = [
    c(0, 0.12, 0.3, TAIGA_, 0.15, 0.6, 20.0, 0, 4, 1), // Hrafnar, northern seafarers
    c(0, 0.25, 0.4, 5, 0.65, 0.4, 18.0, 1, 1, 0),      // Velichi, forest river folk
    c(0, 0.38, 0.4, 6, 0.50, 0.4, 21.0, 1, 0, 0),      // Aldmark, central lowlands
    c(0, 0.36, 0.2, 5, 0.25, 0.5, 20.0, 2, 4, 3),      // Cairnech, wet western hills
    c(0, 0.50, 0.4, 6, 0.55, 0.35, 20.0, 1, 0, 0),     // Montrevin, chivalric heartland
    c(0, 0.66, 0.5, 8, 0.25, 0.3, 18.0, 1, 2, 0),      // Serravi, southern city folk
    c(0, 0.74, 0.55, 8, 0.35, 0.3, 17.0, 3, 5, 0),     // Kallithean, old empire
    c(0, 0.70, 0.7, 8, 0.35, 0.3, 17.0, 1, 0, 0),      // Castrel, dry highlands
    c(0, 0.88, 0.95, 9, 0.15, 0.15, 16.0, 4, 0, 3),    // Qasirah, desert and oasis
    c(0, 0.48, 0.85, 7, 0.10, 0.5, 17.0, 5, 4, 2),     // Tumen, steppe riders
    c(0, 0.92, 0.4, 6, 0.30, 0.45, 16.0, 6, 0, 4),     // Imbasa, hot south
    c(1, 0.35, 0.4, 12, 0.05, 0.6, 32.0, 7, 0, 1),     // Khazgrim dwarves
    c(1, 0.65, 0.5, 11, 0.10, 0.6, 32.0, 7, 1, 2),     // Durnholt dwarves
    c(2, 0.50, 0.2, 13, 0.00, 0.9, 45.0, 2, 1, 4),     // Sylvaren elves
    c(3, 0.55, 0.8, 14, 0.20, 0.7, 16.0, 8, 4, 2),     // Gorrakh orcs
    c(4, 0.48, 0.3, 11, 0.00, 0.6, 24.0, 6, 2, 1),     // Bramblefoot halflings
];
const TAIGA_: u8 = 4;
/// ageing speed after 18 (years of human ageing per year)
pub const AGEING: [f32; 5] = [1.0, 0.62, 0.42, 1.2, 0.88];
pub const FOLKFERT: [f32; 5] = [1.0, 0.62, 0.42, 1.25, 0.95];
/// attribute offsets per folk
pub const FOLKATTR: [[i32; 12]; 5] = [
    [0; 12], [8, 15, -8, 3, -5, 6, 0, 4, 6, -4, 2, 12], [-6, 4, 14, 10, 10, 0, 0, -8, 3, 3, -8, 2], [16, 10, 2, -8, -8, 14, -5, 8, -6, -8, 16, -4], [-12, 6, 10, 2, 8, -8, 0, -12, 6, 12, -10, 4],
];
/// faiths: tolerance, celibate clergy, holy war zeal, witch hunting, women priests, charity
#[derive(Clone, Copy)]
pub struct Creed { pub tol: f32, pub celib: bool, pub zeal: f32, pub witch: f32, pub women: bool, pub charity: f32 }
const fn f(tol: f32, celib: bool, zeal: f32, witch: f32, women: bool, charity: f32) -> Creed { Creed { tol, celib, zeal, witch, women, charity } }
pub const FIRST_CREEDS: [Creed; 12] = [
    f(0.8, false, 0.3, 0.1, true, 0.3),  // 0 the Old Hearth (many gods of the north)
    f(0.35, true, 0.8, 1.0, false, 0.8), // 1 the Radiant Throne (one sun god, strong church)
    f(0.9, false, 0.1, 0.0, true, 0.5),  // 2 the Green Rite (groves and seasons)
    f(0.5, false, 0.5, 0.6, false, 0.7), // 3 the Sevenfold Mystery (icons, old empire)
    f(0.55, false, 0.7, 0.4, false, 0.9),// 4 the Path of the Lantern (law and pilgrimage)
    f(0.95, false, 0.2, 0.1, true, 0.2), // 5 the Endless Sky (steppe heaven)
    f(0.85, false, 0.2, 0.2, true, 0.6), // 6 the Ancestors' Table
    f(0.7, false, 0.3, 0.2, true, 0.4),  // 7 the Deep Forge
    f(0.3, false, 0.9, 0.0, true, 0.1),  // 8 the Red Maw
    f(0.6, false, 0.6, 0.7, true, 0.9),  // 9.. reform movements that may arise
    f(0.4, false, 0.9, 0.9, true, 0.8),
    f(0.9, false, 0.1, 0.0, true, 1.0),
];
/// What each faith teaches now. Its head can change it.
static mut CREED: [Creed; 12] = FIRST_CREEDS;
#[inline(always)] pub fn creed(f: usize) -> &'static mut Creed { unsafe { &mut CREED[f] } }

/// Set on a town whose gates are closed against the pestilence.
pub const B_SHUT: u32 = 1 << 20;
pub const B_CLEAN: u32 = 1 << 21;
