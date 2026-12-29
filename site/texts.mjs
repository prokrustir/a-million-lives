// Every word on the page, in both languages. The voice is that of the game: short, plain, no exclamation marks.
const repo = 'https://github.com/prokrustir/a-million-lives';
export const REPO = repo;
export const TEXTS = {
  en: {
    path: '', other: 'pl/', otherName: 'Polski', locale: 'en-GB', title: 'A Million Lives',
    about: 'A medieval world of about a million people, for Mac and Windows. Pick any one of them and live their life.',
    lead: 'A medieval world of about a million people. Each of them is born, works, loves, quarrels and dies on their own account. Pick any one and live their life.',
    get: { mac: 'Download for Mac', windows: 'Download for Windows' }, size: n => `${n} MB`,
    version: (v, d) => `Version ${v}, ${d}. Free, in English and Polish, and it needs no internet.`,
    phone: 'The game runs on a computer, not on a phone.', first: 'How to open it the first time',
    pick: 'Pick a face',
    parts: [
      { picture: 'world', h: 'It goes on without you', p: 'Kings die of illness, rebels win, a realm is swallowed by its neighbour. Nobody arranged it for your sake. The chronicle writes it down whether you had a hand in it or were mending a net.', alt: 'The map with its realms, and beside it the chronicle of the world: wars, sieges and new kings.' },
      { picture: 'lands', h: 'Start with a hut, or with a county', p: 'Work, marry, borrow, steal, pray. Every trade has its own way up, and the army and the church have five steps each. Those who hold land can found villages, raise castles and hire soldiers. Some join a cult and tell nobody.', alt: 'A count’s towns on a wooded coast, and the page of his life with his lands and his secret cult.' },
      { picture: 'crown', h: 'Wear the crown, if you can keep it', p: 'Set the taxes, choose a council, change the law of succession, declare a war and lead it yourself. The treasury runs out sooner than the enemies do.', alt: 'The Empire of Neophalia on the map, and the page from which its ruler governs it.' },
      { picture: 'battle', h: 'Every battle is written down', p: 'Who stood in the field, who led them, who fell. Years later you can still look up the day it went wrong.', alt: 'The account of a battle: two small armies, their losses and their commanders.' },
      { picture: 'family', h: 'Then somebody goes on', p: 'When you die, you go on as a child, a niece or a brother, with whatever you left them. A life is short. A family can be long.', alt: 'A family tree: a dead emperor in grey, his widow, and the daughter who is now played.' },
    ],
    openTitle: 'Opening it the first time', openLead: 'The game has no paid certificate from Apple or Microsoft, so your computer will ask whether you mean it.',
    steps: {
      mac: ['Mac', 'macOS 13, or 12 on an Intel Mac', ['Unpack the file and drag the app to Applications.', 'Open it once. macOS refuses.', 'Go to <b>System Settings &gt; Privacy &amp; Security</b>, scroll down, and press <b>Open Anyway</b> beside its name.']],
      windows: ['Windows', '64-bit Windows', ['Unpack the whole file. What is in it must stay together.', 'Start <b>A Million Lives.exe</b>.', 'If Windows warns you, press <b>More info</b>, then <b>Run anyway</b>.']],
    },
    memory: 'A world of a million people takes about 2 GB of memory. If that is slow, choose 400,000 or 150,000 people.',
    aiTitle: 'Language models can move in', ai: 'Up to six AI players can live in the same world while you live yours. They read the same pages in words and may do what you may. You can write to them, marry them, or go to war with them. The game works just as well without any.', aiLink: 'How to let them in',
    links: [['All versions', repo + '/releases'], ['The code', repo], ['Report a fault', repo + '/issues']],
    music: 'Music by Kevin MacLeod (incompetech.com), CC BY 4.0. Typefaces: Alegreya Sans and Grenze Gotisch, SIL Open Font License.',
  },
  pl: {
    path: 'pl/', other: '../', otherName: 'English', locale: 'pl-PL', title: 'Milion żyć',
    about: 'Średniowieczny świat, w którym żyje około miliona ludzi. Gra na Maca i Windows. Wybierz kogokolwiek i przeżyj jego życie.',
    lead: 'Średniowieczny świat, w którym żyje około miliona ludzi. Każdy rodzi się, pracuje, kocha, kłóci się i umiera po swojemu. Wybierz kogokolwiek i przeżyj jego życie.',
    get: { mac: 'Pobierz na Maca', windows: 'Pobierz na Windows' }, size: n => `${n} MB`,
    version: (v, d) => `Wersja ${v}, ${d}. Za darmo, po polsku i po angielsku, działa bez internetu.`,
    phone: 'Gra działa na komputerze, nie na telefonie.', first: 'Jak otworzyć ją pierwszy raz',
    pick: 'Wybierz twarz',
    parts: [
      { picture: 'world', h: 'Ten świat obywa się bez ciebie', p: 'Królowie umierają na choroby, buntownicy wygrywają, sąsiad połyka całe królestwo. Nikt nie urządził tego dla ciebie. Kronika zapisze wszystko, także to, co działo się w czasie, gdy ktoś taki jak ty łatał sieci.', alt: 'Mapa z krajami, a obok kronika świata: wojny, oblężenia i nowi królowie.' },
      { picture: 'lands', h: 'Zacznij od chaty albo od hrabstwa', p: 'Pracuj, bierz ślub, pożyczaj, kradnij, módl się. W każdym fachu można awansować, a wojsko i duchowieństwo mają po pięć stopni. Kto ma ziemię, może zakładać wsie, wznosić zamki i najmować żołnierzy. Niektórzy wstępują do kultu i nikomu o tym nie mówią.', alt: 'Miasta hrabiego na zalesionym wybrzeżu, a obok strona jego życia z włościami i tajnym kultem.' },
      { picture: 'crown', h: 'Noś koronę, póki ją masz', p: 'Ustal podatki, wybierz radę, zmień prawo dziedziczenia, wypowiedz wojnę i poprowadź ją osobiście. Skarbiec kończy się szybciej niż wrogowie.', alt: 'Cesarstwo na mapie i strona, z której rządzi nim władca.' },
      { picture: 'battle', h: 'Każda bitwa zostaje zapisana', p: 'Kto stał w polu, kto dowodził, kto poległ. Po latach wciąż można sprawdzić, którego dnia wszystko poszło źle.', alt: 'Opis bitwy: dwie małe armie, ich straty i dowódcy.' },
      { picture: 'family', h: 'Potem ktoś żyje dalej', p: 'Po śmierci grasz dalej jako dziecko, bratanica albo brat, z tym, co po tobie zostało. Życie jest krótkie. Rodzina może trwać długo.', alt: 'Drzewo rodziny: zmarły cesarz na szaro, wdowa i córka, którą teraz się gra.' },
    ],
    openTitle: 'Pierwsze otwarcie', openLead: 'Gra nie ma płatnego certyfikatu Apple ani Microsoftu, więc komputer zapyta, czy na pewno chcesz ją otworzyć.',
    steps: {
      mac: ['Mac', 'macOS 13, a na Macu z procesorem Intel 12', ['Rozpakuj plik i przeciągnij aplikację do Aplikacji.', 'Otwórz ją raz. macOS odmówi.', 'Wejdź w <b>Ustawienia systemowe &gt; Prywatność i ochrona</b>, przewiń w dół i obok jej nazwy naciśnij <b>Otwórz mimo to</b>.']],
      windows: ['Windows', 'Windows 64-bitowy', ['Rozpakuj cały plik. Jego zawartość musi zostać razem.', 'Uruchom <b>A Million Lives.exe</b>.', 'Jeśli Windows ostrzega, naciśnij <b>Więcej informacji</b>, a potem <b>Uruchom mimo to</b>.']],
    },
    memory: 'Świat z milionem ludzi zajmuje około 2 GB pamięci. Jeśli działa wolno, wybierz 400 000 albo 150 000 ludzi.',
    aiTitle: 'Modele językowe też mogą tu zamieszkać', ai: 'Nawet sześcioro graczy AI może żyć w tym samym świecie, a ty żyjesz swoim życiem. Czytają te same strony słowami i mogą robić to samo co ty. Możesz do nich pisać, wziąć z nimi ślub albo prowadzić z nimi wojnę. Bez nich gra działa tak samo dobrze.', aiLink: 'Jak je wpuścić (po angielsku)',
    links: [['Wszystkie wersje', repo + '/releases'], ['Kod gry', repo], ['Zgłoś błąd', repo + '/issues']],
    music: 'Muzyka: Kevin MacLeod (incompetech.com), CC BY 4.0. Kroje pisma: Alegreya Sans i Grenze Gotisch, SIL Open Font License.',
  },
};
