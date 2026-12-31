# A Million Lives

A medieval world of about a million people, each of whom is born, works, loves, quarrels and dies on their own account. Pick any of them and live their life.

It is an ordinary Godot 4 project written in C#. Nothing in it needs the internet.

## Language and tutorial

The game speaks English and Polish. It starts in the language of your system; change it on the start screen or in the Menu. **Learn to play** on the start screen gives you a young person and twelve short lessons, and the same life goes on afterwards. The Menu can start the lessons in a life you are already living.

## What you decide

- **The world.** On the start screen: its size, how much of it is land, how many realms it begins with, and which folk live there.
- **The person.** Search for anyone, draw by lot, or make your own: name, looks, abilities, character, people, faith, rank, work and parents.
- **The career.** The bar on the Life page fills as you work, faster when your days go to hard work. The army and the church have five steps each.
- **The faith.** Whoever rises to the top of the clergy may be chosen to lead it, and can change what it teaches. A ruler can press for changes too, or found a church of the realm.
- **Blood and bondage.** Secret affairs, natural children who can be owned, made lawful or raised to the nobility, marriage into a noble house, and lives in bondage with several ways out.
- **Your lands.** A count or a ruler can found villages, towns and castles, give a village town rights, and hire professional soldiers: spearmen, archers, crossbowmen, light and heavy horse, engineers. A new count moves to the largest town of the province. A ruler can also move the capital, and give the realm a new name and colour.
- **War.** Every battle and every finished war leaves a summary, and all of them can be read later from the World page.
- **Dark things.** Secret cults, worse plagues, the restless dead and other horrors.
- **The hand of god.** An optional window beside the map: send plagues, monsters, famine or plenty anywhere, and give any person money, soldiers, health or a crown.
- **The map.** Zoom in and every city, town and village is drawn with houses in number to its people.

## Playing on a Mac

1. Take the newest `mac` file from [Releases](https://github.com/prokrustir/a-million-lives/releases), unpack it and drag the app to Applications.
2. The app is not signed with a paid Apple certificate, so the first time macOS will refuse to open it. Open **System Settings > Privacy & Security**, scroll down, and press **Open Anyway** beside its name.

A world of a million people needs about 2 GB of memory. If that is slow, choose 400,000 or 150,000 people.

Saved worlds are in `~/Library/Application Support/Godot/app_userdata/A Million Lives/saves`.

## Playing on Windows

1. Take the newest `windows` file from [Releases](https://github.com/prokrustir/a-million-lives/releases) and unpack all of it. The files must stay together.
2. Start `A Million Lives.exe`. The game is not signed, so Windows may warn you the first time: press **More info**, then **Run anyway**.

Saved worlds are in `%APPDATA%\Godot\app_userdata\A Million Lives\saves`.

## Playing on Android

1. On the phone, take the newest `android` file from [Releases](https://github.com/prokrustir/a-million-lives/releases) and open it. The phone must be a 64-bit one, with Android 7 or newer.
2. The game is not in the Play Store, so Android asks whether your browser may install apps. Allow it. If Play Protect warns you, press **More details**, then **Install anyway**.

The page fills the screen, with the buttons for time and the tabs below it. **Map** is the first tab: one finger moves it, two bring it closer, and whatever you press opens in the lower half. Turn the phone on its side to see the map wide; if your phone is kept from turning, press **Turn the map**. A world of 150,000 people is the usual size there. The game saves itself every few minutes and whenever you leave it. Playing together with AI is not in this version.

## Playing together with AI

Language models can live other people's lives in your world while you live yours. Open **Menu → Play together with AI**, or press *Let an AI play this person* on anybody's page. Up to six others can play at once.

* **Who plays.** A model through a service (Ollama or LM Studio on this computer, or one on the internet), played by the game itself, or another program on this computer. Each person given to another program gets an address of its own, such as `http://127.0.0.1:7707/1/mcp`.
* **Time is shared.** A month passes when everybody is ready. The top bar says who is still thinking, and *Do not wait* goes on without them. A program that is silent for five minutes, or a model that has been paused, is no longer waited for: its person lives by habit.
* **Between players.** You can write to each other on the Life page. What one does to another stands in the other's journal, and an offer of marriage is a question that the other player answers. If players lead both sides of a battle, the human gives the orders.
* **Death.** Whoever dies goes on as an heir, the same as you.
* **Saving.** The others are saved with the world. After opening it they rest until you wake them.

A model can also play your own person while you watch: *Let it play for me*, on the same page.

## The interface for models

Any model can play, through one common interface. It reads every page in words and may do whatever a player may.

* **From another program.** Tick *Let programs on this computer play*. The game then listens on `http://127.0.0.1:7707`, for this computer only.
  * Programs that know the Model Context Protocol use `http://127.0.0.1:7707/mcp` (Streamable HTTP). For Claude Code: `claude mcp add --transport http million-lives http://127.0.0.1:7707/mcp`
  * Scripts use plain HTTP: `GET /` explains, `GET /tools` lists the tools as function definitions, `POST /call/<tool>` uses one with a JSON body.
* **By itself.** Under *Which AI*, choose a service (Ollama or LM Studio on this computer, or one on the internet), the name of the model and a key, and press *Let it live this life beside mine* or *Let it play for me*. The model must be able to use tools. The key is kept in memory only and is never saved.

The tools are `look`, `open`, `press`, `set`, `wait`, `map` and `screenshot`. Everything on the screen that can be pressed or set has a number, so new pages need no extra work: `ui/Reader.cs` reads whatever stands there. `game/Door.cs` is the server, and `game/Guest.cs` the player that is built in.

Two things are kept from a model until you allow them: a god's powers, and saving, opening and making worlds. The language, the size of the text and these permissions themselves are always yours alone.

## Music

Lutes and pipes in everyday life, drums and brass while you lead a battle, and a lament when you die. The Menu and the start screen have a switch and a slider for it.

All of it is by Kevin MacLeod (incompetech.com), licensed under [Creative Commons Attribution 4.0](https://creativecommons.org/licenses/by/4.0/): Teller of the Tales, Village Consort, Suonatore di Liuto, Pippin the Hunchback, Midnight Tale, Lord of the Land, Five Armies, Death and Axes, Heavy Heart. The recordings were made equally loud for the game. To add a tune, put an `.ogg` file into `music/` and a line into `music/list.txt`, which says how.

## Changing it

You need two free programs:

- **Godot 4.8, .NET version** (also called mono), from https://github.com/godotengine/godot/releases/tag/4.8-stable. The standard version cannot run C#: it says that `ui/Main.cs` is a missing dependency, and it changes `project.godot` for its own version.
- **.NET SDK 10** or newer, from https://dotnet.microsoft.com/download

Open Godot, choose Import, pick `project.godot`, and press the play button. To make a new app, use Project > Export > macOS.

| Folder | What is in it |
| --- | --- |
| `engine/` | The world itself: land, people, work, prices, illness, faith, realms and wars. It knows nothing about the player or the screen. `Defs.cs` holds the numbers that shape it. |
| `game/` | The player's life: happenings, deeds, careers, saving. `Happenings.cs`, `Ages.cs`, `Careers.cs` and `Fortunes.cs` hold the scenes. |
| `ui/` | The screens. `Main.cs` is the window, `Pages.cs` the pages, `WorldMap.cs` the map, `Portrait.cs` the faces. |
| `data/details.txt` | The small true things about people. It is plain text: add a line and it is in the game. |
| `data/scenes.txt` | Happenings that grow out of one person's own fear, hope or keepsake. Also plain text. |
| `data/polish.txt` | The Polish version, one text to a line. Also plain text. |
| `tests/` | Programs that play without a screen and report faults. |

### Adding a happening

A happening is a chance, a scene, and the answers. This one comes to farmers in August, at most once in two years:

```csharp
Happening("storm", () => Me().occ == FARMER && Month() % 12 == 7 ? 4 : 0,
    () => Scene("The sky turns green", "The barley is cut but not in. You have an hour.",
        Option("Call the neighbours", () => { Mood(4); return "It is in by the first drop. You owe eleven people a drink."; }),
        Test("Do it alone", "Strength", Ability(STR), 55,
            () => { Fame(3); return "Nobody believes you did. The barn is full."; },
            () => { Gain(-Scale()); return "Half of it sprouts where it lies."; })), once: 24);
```

Happenings can also be written without code, in `data/scenes.txt`: a key that begins with a star makes one that can come to anyone whom the words before the bar fit.

The council, command in war and battles are in `engine/Council.cs` and `game/Court.cs`, elections in `engine/Election.cs` and `game/Votes.cs`, hair, beards, clothes and headwear in `data/styles.txt` and `ui/Mirror.cs`.

Founding, hired soldiers and the record of battles are in `game/Estate.cs`, cults and the acts of god in `game/Dark.cs`, and their pages in `ui/Lands.cs`.

### The tests

`tools/test.sh` runs them all. `docs/DEVELOPMENT.md` describes them, and everything else about building, pictures, the Polish texts and the Mac app. `docs/ARCHITECTURE.md` describes the code, and `docs/RULES.md` the rules of the world with their numbers.

The typefaces in `fonts/` are Alegreya Sans and Grenze Gotisch, under the SIL Open Font License.
