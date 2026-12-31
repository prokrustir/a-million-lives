# Where it stands (December 2026)

## What was asked for, and is there

- A medieval fantasy world with lands, seas, nations and cities, and up to a million people, each with a character, a family and a history.
- Economy, trade, relations, classes, wars, faiths, sicknesses.
- Playing anyone (search by many criteria, by lot, or a person of one's own making) and going on as a child after death.
- Careers with promotions in every calling, the army and the church included; heads of faiths and reforms.
- Affairs, natural children and making them lawful, bondage and ways out of it.
- Council, offices, declaring war, leading battles as a marshal, a ruler or an appointed commander; elected crowns that the player can win.
- Counts and rulers who found places, hire soldiers, move the capital, rename and recolour the realm. Summaries of battles and wars.
- Cults and other dark things. A god mode with troops, money, plagues and beasts.
- Choosing size, land, realms and folk of a new world. Hair, beard, clothes and headwear at any time.
- Music for everyday life, battles and death.
- English and Polish, and a tutorial whose life can be played on.
- An interface for language models, and playing together with them in one world.

## Not tried yet

- **The Android app has not been run on a real phone** by its makers, only in an emulator.
- **No real model has played.** The interface was tested with random players, a stand-in for a model service and the official MCP client.
- **The app has never been run by its makers on a real Mac**, only exported from Linux. A blank map was once reported on a Mac; since then the processor paints the land there. Whether that cured it has not been confirmed.
- Several players in a world of a million: tested with 9,000 to 30,000 people. A month takes the same time however many play, but each AI has its own hidden window and so costs memory.
- `tools/setup.sh` inside the `box/` image, and the list of packages for pictures in `DEVELOPMENT.md`.

## Known gaps

- The browser version has neither the interface for models, nor several players, nor music.
- Answers of the interface such as "That cannot be done now." are English in the Polish game too; only models read them.
- Some rare happenings were never met by the random players (`folk` and `lives` list them at the end). `folk` puts nearly all of them before somebody once.
- Godot prints warnings about leaked RIDs and textures when a tour ends. They are harmless.
- The keys of AI services are not kept, so they have to be given again after every start.

## Ideas

- Let a real model play for some years, read its journal, and shorten or reword what confuses it.
- A summary of each AI player's year for the human.
- Alliances and treaties agreed between players, not only marriage.
- People over a network, not only models on the same computer. The door listens to one computer only, on purpose; this would need accounts or tokens.
- An official Apple signature, so that the app opens without a detour. An export for Linux.
