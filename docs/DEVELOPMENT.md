# Working on it

## In the container (`box/`)

`./box/start.sh` on the host opens a shell in Debian 12 as the user `node`, without root, with the project at `/workspace`. Then:

```bash
tools/setup.sh            # .NET SDK 10, into ~/.dotnet
. ~/.million-lives-env
tools/test.sh
```

Your home is a volume, so this is needed once. The image as it stands is enough to build and test. `tools/setup.sh --godot` adds Godot; with it `godot --headless` works.

**Pictures of the running game** need a display that nobody sees and a software renderer. Those are system packages, so they belong in `box/Dockerfile`, in the first `apt-get install` list, followed by `./box/start.sh --rebuild` on the host:

```
xvfb xauth libgl1 libgl1-mesa-dri libglx-mesa0 libx11-6 libxcursor1 libxext6 libxi6 libxinerama1 libxkbcommon0 libxrandr2 libxrender1 libfontconfig1 libasound2 libicu72 python3-pil zip unzip
```

`zip` and `unzip` are also what `tools/sign-mac.sh` needs. This list was put together from what Godot loads, and has not yet been tried in this image. The scripts themselves were tried on Ubuntu 24.04, x86-64; on a Mac with Apple silicon the container is arm64, and `setup.sh` then takes the arm64 builds.

**Playing** is easiest on the Mac itself: install Godot 4.8 (.NET) and the .NET SDK 10, open `project.godot`, press play. Not the standard Godot: it cannot run C#. `.godot/`, `bin/` and `obj/` are shared between the Mac and the container through the folder, and each side writes its own paths into them. If a build complains about files or packages that cannot be found, delete these three (also under `tests/*/`) and build again.

A program in the container cannot reach the game on the Mac: the game listens on the Mac's own `127.0.0.1` and refuses other host names. To let Claude Code play, run it on the Mac, or run the game in the container with a `door` tour.

## Tests

`tools/test.sh` builds the game and runs these. Each prints what happened and ends with `0 kinds of faults`.

| Test | What it does | Arguments |
| --- | --- | --- |
| `lives` | Lives many lives with random answers and deeds, then the heirs. | seed, lives, people, seconds |
| `folk` | Reads life stories, puts every happening before somebody, saves and loads. | seed, people |
| `court` | Rulers, councillors, commanders, elections, battles. | seed, people, `wise`, `pl` |
| `estate` | Founding, hired soldiers, cults, acts of god, the record of wars. | seed, people |
| `table` | Several random players in one world. | seed, people, years |
| `wars` | Not a check: prints the wars of a saved game, what moved the score of each and why it ended. | the `.life` file, part of a realm's name |
| `world` | Not a check but a table of the world over the years. | seed, years, people, every |

They only find what breaks: exceptions, broken numbers, holes in texts. Whether the world is sensible, judge from `world`; whether a page looks right, from pictures.

GitHub runs them after every push, on Linux, Windows and macOS, and a `look` and a `phone` tour in both languages on Linux (`.github/workflows/test.yml`). The pictures are kept with the run, under Artifacts. The tour paints the land as the Mac does (`LIVES_SLATE=1`), but a Mac's own graphics are not tried there.

**Before a merge into `main`** the branch is also tried by hand on a real Mac and a real Windows machine, because the repository is public and GitHub must not run strangers' code on ours:

```bash
gh pr checkout 15 && tools/approve.sh      # in Git Bash on Windows; --dry tries it without posting
```

It runs the tests, plays the game in a window in both languages (on the Mac the exported app itself), shows you the pictures and asks whether they look right. The answer goes to the pull request as the status `by hand: macOS` or `by hand: Windows`, for that one commit: after another push, run it again. It refuses when something is not committed or pushed, when `main` has moved on, and for a pull request from a fork, unless you have read its code and say `--fork`. Whoever may write to the repository could also post such a status without running anything: it guards against forgetting, not against bad will.

## Code quality

`python3 tools/quality.py` builds the game and measures every method with the analyzers of the .NET SDK: complexity, maintainability and coupling. GitHub does the same for every pull request and for `main`. It needs the .NET SDK 10, as `MillionLives.csproj` does now.

The limits are in `tools/quality/CodeMetricsConfig.txt`. Methods that were already beyond them are in `tools/quality/baseline.json`, and the check fails only when one of them gets worse or a new one joins them. The long `Register…` methods grow with every happening or deed written in code, so they will ask too. If the change is worth it, run `python3 tools/quality.py --update` and commit the baseline with it, where everybody can see what grew.

## Tours: the real game, unseen

`tools/dev/tour.sh` says at its top which tours there are. For the interface for models:

```bash
LIMIT=400 tools/dev/tour.sh door 7 9000 en &        # wait until /tmp/run.txt says "door open"
python3 tools/dev/bot.py 1 90                        # presses anything for 90 seconds, and counts refusals
python3 tools/dev/king.py 1 90                       # a ruler who starts wars; war.py: one battle; life.py: a life and its heir
python3 tools/dev/mcp-client.py                      # the official client: pip install mcp
touch /tmp/shots/stop
```

For several players: start `python3 tools/dev/fake-model.py &` (a stand-in for a model, on port 7799), then the `table` tour, and `touch /tmp/shots/month`, `shot`, `hurry`, `save`…

`tools/dev/sheet.py out.jpg a b c d` puts four pictures of `/tmp/shots` on one sheet. It needs Pillow.

## Texts and Polish

1. Write the English in the code inside `T(...)`, or `T($"…{gap}…")`.
2. `python3 translate/gaps.py` lists what is missing. The list always holds some names, tool descriptions and addresses that stay English on purpose.
3. Add `English => Polish` lines to `translate/extra.txt`. Gaps are `{0}`, with cases and genders as described at the top of `game/Speech.cs`.
4. `python3 translate/build.py` writes `data/polish.txt` and the copies for the browser version.

`data/scenes.txt` and `data/details.txt` have their Polish in `translate/scenes.pl` and `translate/details.pl`, **line for line**: add a line in both, at the same place. (`t1`–`t4`, `ids.json`, `nouns.txt` and `web.txt` are earlier parts of the dictionary; what stands in `extra.txt` wins over them.)

## The Mac app

```bash
tools/setup.sh --export
RCODESIGN=/path/to/rcodesign tools/export-mac.sh     # build/A Million Lives.zip
```

Godot's own signer, on Linux, writes a signature that new versions of macOS refuse, so the app is signed again with `rcodesign`. It is still not notarised: players must allow it once in System Settings.

## The Windows app

`tools/export-windows.sh` makes `build/A Million Lives for Windows.zip`, also on Linux, after the same `tools/setup.sh --export`. It is not signed.

## The Android app

```bash
tools/setup.sh --android      # needs a JDK 17 or newer
export GODOT_ANDROID_KEYSTORE_RELEASE_PATH=/path/to/million-lives.keystore GODOT_ANDROID_KEYSTORE_RELEASE_USER=millionlives GODOT_ANDROID_KEYSTORE_RELEASE_PASSWORD=...
tools/export-android.sh       # build/A Million Lives.apk
```

If Godot was used here before, the paths of the JDK and of the Android SDK must stand in its Editor Settings, under Export > Android. Otherwise it takes `JAVA_HOME` and `ANDROID_HOME`.

**The key** must never change or get lost: phones take an update only when it is signed with the same one. It is not in the repository. GitHub has it in two secrets, `ANDROID_KEYSTORE` (the file in base64) and `ANDROID_KEYSTORE_PASSWORD`; `release.yml` knows its certificate and refuses another. Without the secrets a pull request is tried with a key made up for that run, and a release stops.

```bash
base64 < million-lives.keystore | gh secret set ANDROID_KEYSTORE
gh secret set ANDROID_KEYSTORE_PASSWORD      # asks for it
```

Everything that differs on a phone hangs on `Look.Phone` and is mostly in `ui/Phone.cs`. To see it on a computer, set `LIVES_PHONE=2`, or run `tools/dev/tour.sh phone 7 9000 pl`, which also tries touches and says which page is too wide; GitHub does that after every push. The processor paints the land there, as on the Mac. The app asks for no permissions, not even the internet, so playing together with AI is left out.

`tools/export-android.sh --try` makes the same app for the emulator on a PC, and `tools/dev/try-android.sh` lets it play a tour there. The app for ARM phones itself is never started on GitHub, which has no emulator for it.

From 2027 Google wants to know the maker of every app that is installed on phones with its services, also of those from outside the Play Store. Until the game is registered in the Android Developer Console, installing it may become harder there.

## Releases

A merge into `main` that changes the game publishes the next build by itself (`.github/workflows/release.yml`): it builds the three apps on Linux, signs those for the Mac and for Android, starts each on its own system (Android in an emulator) for a `look` tour, and only then makes the release and its tag. What only changes docs, tests, the website or the browser version releases nothing. Builds are numbered one after another: the tag is `build-4`, then `build-5`. The first three releases were still called v1.0.0 to v1.0.2. The apps carry the same number, and Android's `version/code` is 1000000 more, because it may never become smaller. The numbers in `export_presets.cfg` are only for apps exported by hand. When merges follow each other quickly, one release may hold several of them.

**A small change without a release:** begin the title of the squashed commit with `[no release]`, for example `[no release] Straighten a comma (#40)`. `[no-release]` does the same. Only the very beginning of the title counts. The change goes out with the next release; to release it without waiting, open Actions, *release*, *Run workflow* on `main`. GitHub suggests the title of the pull request if it has several commits, but that of the commit if it has only one, so look at the title before you press *Confirm squash and merge*.

A pull request that touches the build runs everything but the publishing; its apps and pictures are kept with the run, under Artifacts.

## The website

`site/` is million-lives.eu: plain HTML with Bootstrap, English in `index.html` and Polish in `pl/index.html`. A change of one belongs in the other too. There is nothing to build. A branch that changes nothing else does not try the game on GitHub (`tools/only-site.sh`). It is hosted outside GitHub, and every release copies the folder there (`.github/workflows/website.yml`, `tools/upload-site.sh`). For a change of the website alone: Actions, *website*, *Run workflow* on `main`. Files that were removed here stay on the server until somebody deletes them there.

The copying goes over SFTP and needs five secrets in the settings of the repository, under *Secrets and variables*, *Actions*: `FTP_HOST` (at OVH `ftp.clusterNNN.hosting.ovh.net`; with `:port` if it is not 22), `FTP_USER`, `FTP_PASSWORD`, `FTP_FOLDER` (the folder that holds `index.html`, such as `www`) and `FTP_HOSTKEY`, by which the server is known: `ssh-keyscan HOST | gh secret set FTP_HOSTKEY`, from your own computer. SFTP must be switched on for the user in the control panel. The server has no encrypted FTP, and plain FTP would send the password for all to read. Afterwards it compares the website with what was copied. If it fails, the release stands, and *Re-run failed jobs* tries the copying again.

The download buttons lead to `releases/latest/download/A-Million-Lives-mac.zip`, `-windows.zip` and `-android.apk`, which GitHub sends on to the newest release. So a release needs no new page, but its files must keep these names; `release.yml` checks the links after publishing. The number and the date of the newest build below the buttons come from GitHub's API each time the page is opened (`page.js`), so they follow a release by themselves. GitHub answers 60 times an hour for each address; without an answer the line is not shown.

`faces/` was drawn once by `web/web/portrait.js`, and what is said of the people is from `data/details.txt` and its Polish. The pictures are from the tours `all` and `lands`, with seed 7 and 150,000 people; take them again when the game looks different. The typefaces are those of the game, cut to Latin letters with `pyftsubset`.

## The browser version

```bash
tools/setup.sh --web && web/build.sh       # web/dist/index.html
node web/test/lives.js 3 5 20000 30        # like the test of the same name; other tests in web/test drive a browser
```

The browser tests need `npm install playwright` and its browser, or `CHROME=/path/to/chrome`. Some save pictures to `/tmp/s`.
