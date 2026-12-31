# A Million Lives

A medieval fantasy world of about a million simulated people. The player picks any one of them and lives their life, month by month, then goes on as an heir. Godot 4.8 (.NET) and C# 12 on .NET 10. The game speaks English and Polish. No network, no packages beyond the Godot SDK.

`README.md` is written for players. For the code read `docs/ARCHITECTURE.md`; for how the world behaves `docs/RULES.md`; for tools, the container, tests and release `docs/DEVELOPMENT.md`; for what exists, what is untested and what could come next `docs/STATUS.md`.

## Commands

```bash
tools/setup.sh                    # once: .NET SDK in your home directory (--godot, --export, --web add more)
dotnet build MillionLives.csproj  # builds without Godot installed
tools/test.sh                     # plays without a screen, about 3 minutes; or name the ones you want: tools/test.sh lives table
tools/dev/tour.sh look 7 9000 pl  # runs the real game unseen and saves pictures to /tmp/shots (needs Godot, xvfb and Mesa)
python3 translate/build.py        # after any change to texts: writes data/polish.txt
python3 translate/gaps.py         # which texts have no Polish yet
python3 tools/quality.py          # has any method become more complex? --update accepts what has (needs the .NET SDK 10)
tools/export-mac.sh               # the Mac app; tools/export-windows.sh and tools/export-android.sh the others. A merge into main releases all three
tools/approve.sh                  # only a person, on a Mac or Windows: tries the branch and posts the answer to its pull request
```

## Rules of the code

- `engine/` knows nothing of the player, `game/` nothing of the screen, and neither may use Godot. The tests compile exactly these two folders without it.
- The engine and the game are static: one world at a time. Several people can play in it, so never keep the state of a player in a static field. Use `Game.G` (their life) and `Game.Here` (their seat), and `Sim.Mine` in the engine. They follow whoever's turn it is.
- A person is a number, an index into `Sim.people`. Numbers can change when the dead are cleared away (`Sim.Renumbered`), so whatever keeps one for longer than a month must renumber it.
- Randomness in the engine comes only from `Sim.rng`, so that a seed always makes the same world and a loaded save goes on as it would have. The game's own dice are `Game.dice`.
- Older saves must still open. `Person` is written to the file as raw memory, so changing its fields breaks them. Put new state of the world into the optional JSON part in `engine/Storage.cs`, and that of a player into `Life`, `Seat` or `Saves.Player`, where a missing field gets a default.
- Every text a player sees goes through `T(...)`, in English, and gets its Polish in `translate/extra.txt`. Never edit `data/polish.txt` or `web/web/polish*.txt` by hand.
- Whatever stands on a page is also read aloud to language models by `ui/Reader.cs`. Build pages from the parts in `ui/Look.cs` and that works by itself. Use a tooltip where a picture alone would say it.
- Long work runs off the main thread through `Main.Work(...)`. Do not touch nodes there.
- `docs/RULES.md` tells players and makers how the world behaves, with its numbers. Whoever changes a rule or one of those numbers changes it there too, in the same pull request.
- New rules of the world get a check in `tests/`; new pages get a look in a tour. Look at the pictures in both languages.

## Style

- Texts are short, concrete and plain, in the voice of somebody who was there. No exclamation marks, no em dashes. Polish must fit both genders.
- The code is dense on purpose: long lines, small functions, a comment that says what a thing is for. Follow the file you are in.

## Leave alone

`box/` holds the scripts of the development container. They run on the host and are read-only inside. Propose changes to them; do not make them.
