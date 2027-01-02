# How it is built

```
engine/     the world: land, people, prices, faith, realms, war        class Lives.Engine.Sim
game/       a life in it: happenings, deeds, careers, saves, AI        class Lives.Play.Game
ui/         the window, in Godot                                       class Main
data/       plain texts and drawings read at the start
music/      recordings, and the list of them with authors and licences
tests/      programs that play without a screen
translate/  where the Polish comes from
tools/      setup, tests, export; tools/dev for trying things out
web/        an older sister: the same world in Rust and JavaScript, for the browser
box/        the development container
```

Each layer sees only those above it. `Sim`, `Game` and `Main` are partial classes spread over many files, one subject to a file.

## The engine

What the rules are, with their numbers, stands in [RULES.md](RULES.md); this is where they live.

`Sim.Create(seed, people, …)` makes land, realms, towns and everybody in them. `Sim.Tick()` passes one month for everybody. `game/` calls it, once a month, whether anybody is played or not.

| File | Subject |
| --- | --- |
| `Defs.cs` | Every number that shapes the world: callings, classes, flags, illnesses, prices. Start here to change the balance. |
| `Geo.cs` | Heights, rivers, biomes, provinces. |
| `World.cs` | Creation. |
| `People.cs`, `Society.cs` | Illness, love, birth, crime, moving, death; company, courtship, choice of a trade, birthdays. |
| `Economy.cs` | Harvests, workshops, markets, trade routes, wages. |
| `Politics.cs`, `Council.cs`, `Election.cs`, `War.cs`, `Annals.cs` | Lords and succession, great offices, elected crowns, armies and sieges, the record of battles. |
| `Faiths.cs`, `Dark.cs`, `Wonders.cs` | Teachings and reforms, secret cults, plagues and beasts. |
| `Estate.cs` | Founding places, hired soldiers, buildings, capitals. |
| `Hands.cs` | Who is played by somebody, and what the engine must ask them: armies they lead, battles that wait, votes. |
| `Storage.cs` | Writing the world and reading it back. |

A `Person` is a small struct in one big array, so a million fit in about 2 GB with everything else. `Game.P(i)` gives the raw person, `Game.S(i)` a settlement, `Game.V(i)` a province; `Soul` is a friendlier view of a person.

## The game

- `Life.cs`: one life, with the numbers that only a played person has. `Core.cs`: the vocabulary the rest is written in.
- `Months.cs`: a month of the player: `BeforeMonth`, the world's tick, `AfterMonth`.
- **Happenings** come to the player: `Happenings.cs`, `Ages.cs`, `Careers.cs`, `Fortunes.cs`, `Towns.cs`, `Bonds.cs`, `Bondage.cs`, `Court.cs`, `Votes.cs`, `Dark.cs`. Those in `data/scenes.txt` need no code (`Own.cs` reads them; the file explains its form). README shows how to write one.
- **Deeds** are what the player chooses: `Deeds.cs`, registered by name with a condition, a chance and an effect.
- `Saves.cs`: a heading, the player, the others at the table, the world.
- `Speech.cs`: `T(...)` and the grammar of the Polish texts.

## Several players, some of them language models

- `Sim.hands` lists the players. The first is the human at the screen. `Sim.For(hand, act)` does something in another's name; it is carried by an `AsyncLocal`, so it follows awaits.
- `Players.cs` keeps a `Seat` for each hand: life, journal, the journals of earlier lives (`lived`, never cut; `LivesPlayed` lists them for World, *Your lives*), followed people, how many months they agreed to let pass (`left`), whether anybody is playing (`idle`). It also has what players do to each other: messages, news of deeds, marriage as a question.
- `Table.cs` gives every AI a **booth**: a second `Main` in a hidden viewport, with the seat of its own. It uses the same pages and buttons as the human, so an AI can do exactly what a human can.
- Time is shared. The clock in `Main._Process` (`Table.cs`) passes a month when the human has asked for it and every other seat is ready. *Do not wait* skips the slow. A program silent for five minutes, a paused model, and a model that has made more than sixty moves in one month are not waited for. An idle person's happenings are answered by dice (`ByHabit`).
- If players lead both sides of a battle, the earlier in `Sim.hands` gives the orders, so the human first.

### How a model sees and acts

`Reader.cs` walks the page and turns it into words with numbered controls. Seven tools use it: `look`, `open`, `press`, `set`, `wait`, `map`, `screenshot`.

- `Door.cs` is a small HTTP server on `127.0.0.1:7707`: MCP (Streamable HTTP) at `/mcp`, plain calls at `/call/<tool>`, and `/1/mcp`, `/2/call/look`… for the other seats. It refuses foreign `Origin` and `Host` headers, so a web page cannot reach it. Off until the player allows it.
- `Guest.cs` is the player that is built in: a loop over any service with the chat completions interface. The key stays in memory.
- A god's powers and saves are refused until the player allows them.

## The window

- `Main.cs` is the frame, menu and tours; `Pages.cs`, `Extras.cs`, `Court.cs`, `Lands.cs`, `Mirror.cs` the pages; `Look.cs` the colours, typefaces and parts that all pages are made of.
- `WorldMap.cs` is the map, with `Slate.cs`, `Ground.cs`, `Scenery.cs` and `Units.cs`. The land is painted either by the shader `data/land.txt` or by the processor (`Ground.cs`, the same thing line for line). On macOS it is the processor, because the shader left the land blank there. **Change both together**, and `web/web/land.glsl` too.
- `Music.cs` plays what `music/list.txt` names. `Main.MoodNow` decides which kind: a scene with two hosts is a battle, a dead player a death, anything else everyday life. Hidden windows of AI players make no sound.
- `Portrait.cs` draws faces as SVG from the hair, clothes and headwear in `data/styles.txt`.

## The browser version

`web/` is a separate program with the same idea: the engine in Rust (`web/src`), compiled to WebAssembly, the game in JavaScript (`web/web`), all packed into one `web/dist/index.html` by `web/build.sh`. Rules were kept the same by hand, up to the arrival of the AI players, which it does not have. `details.txt`, `scenes.txt`, `styles.txt`, `units.txt` and `land.glsl` in `web/web` are copies of those in `data/`, where the last is called `land.txt`: Godot takes a file that ends in .glsl for another kind of shader and reports an error. `web/styles.py` writes the hair and clothes: it writes the copy in `web/web`, which then goes to `data/`.
