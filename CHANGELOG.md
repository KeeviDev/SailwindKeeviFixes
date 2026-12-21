# Changelog

## [1.3.1] - 2026-12-21

### Changed

- "Fix moored boats coming loose" is now "Fix moorings" and keeps the value you set; it now mainly fixes mooring lines that don't hold the boat, which still happens in the game, and also repairs mooring lines broken in saves made with older versions of the game or the mod

### Fixed

- Mooring lines no longer get much longer after loading a save since the Sailwind v1.0.5 update, letting moored boats drift ("Fix mooring line length")

## [1.3.0] - 2026-12-19

Supports Sailwind 1.0.3 and newer

### Removed

- Reading of legacy mooring line lengths from a game save field

### Fixed

- Items on a sunk boat are no longer lost when you save and load before recovering it (caused by "Fix failed loads" and "Fix items falling out of crates")
- Other fixes related to recovering a sunk boat
- Save repair warning UI works again on Sailwind v1.0.3 and newer; it now slides in with the same animation as the game's menu
- Controls hints no longer name the wrong action while you hold an item (new "Fix held item hints" option)

## [1.2.0] - 2026-12-08

Supports Sailwind 1.0 and newer

### Added

- Save repair warning: when loading removes saved objects that can't be loaded, the game pauses and shows what was removed, so you can keep playing, keep playing with saving suppressed to investigate what happened in game, or quit without saving
  - "Skip repair dialog" option to show only a notification instead of the warning

### Changed

- More informative save repair notice, and much more detail about removed objects in the BepInEx log
- The knife settings are now "Fix boat shaking" and "Fix piece placement" in the new "Cutting and Chopping" section, and also work for the hatchet; the values you set are kept
- "Fix throwing" now covers more cases and is in the "All Items" section; the value you set is kept
- "Fix boat shaking" now covers only shelves and drying racks; since v1.0 the game itself keeps other items from shaking the boat
- "Fix warehouse yard" now also takes goods you load into the cart off the warehouse yard's list, so the trade book and mods that list the yard's goods no longer show them after you take them out elsewhere
- "Fix rotation center" now uses a new way to decide which items it affects
- "Fix failed saves and loads" is split into "Fix failed saves" and "Fix failed loads"; "Fix failed loads" keeps the value you set for the old setting

### Removed

- "Fix reaching into crates": since v0.41 the game itself keeps items in a closed crate out of reach
- "Fix sound direction": since v1.0 fixed in the game

### Fixed

- On a moving boat, the items you look at are no longer missed for a moment or swapped for the item next to them ("Fix aiming on moving boats" in "All Items")
  - If aiming still misses with the default "Ray correction" mode, try "Body correction", which costs a little more performance
- The throw button no longer does nothing while you look at something you can use, such as a table, a winch or a hook ("Fix throwing" in "All Items")
- The item you hold no longer falls when you click a button in a menu, e.g. the inventory or the trade book ("Fix dropping in menus" in "All Items")
- New v1.0 game bug where goods placed in the warehouse yard may not be listed in the trade book in some cases ("Fix warehouse yard" in "Trade")
- New v1.0 game bug where goods may be sold in the trade book even after you moved them onto your boat using the cart at some ports ("Fix warehouse yard" in "Trade")
- Pots and kettles hung above a stove no longer end up on it while you sleep, or show on their hook while they can only be picked up on the stove ("Fix stoves taking hung items" in "Hooks")
- Items no longer jitter when you place them on furniture ("Fix placement jitter" in "Furniture")
- The item you hold no longer turns or moves when you scroll in a menu or the map view, such as the charting kit while you zoom the map ("Fix held item turning in menus" in "Interface")

## [1.1.0] - 2026-11-09

### Changed

- "Fix rotation center" now also shows the name and controls hint of big items at their middle instead of at their base or edge
- "Fix reaching behind furniture" now also needs "Fix items falling out of crates" turned on
- A fix that runs into an error now turns itself off until you restart the game and writes the error to the log, instead of breaking what the game was doing
- "Fix moored boats coming loose" and "Fix mooring line length" are no longer turned off when Mooring Line Fix is installed

### Fixed

- Footsteps and other sounds near you no longer come from one side (can be turned off with the new "Fix sound direction" setting)
- On a moving boat, the preview of items that attach to walls no longer jitters, and the items no longer land away from where it shows ("Fix preview mismatch")
- Items that attach to walls are no longer refused on a free spot of a wall when the item in your hand touches something ("Fix blocked attachment")
- Items that attach to walls are no longer hung on a wall when you press the throw button ("Fix throwing")
- Fishing rods on hooks or lying around no longer swing out of place when a fish bites; they now stay put and bend toward the fish ("Fix fishing rods turning")
- Food, pipes, pots and kettles no longer give off a puff of smoke when they appear, such as in shops or after loading a save ("Fix smoke on item spawn")
- Barrels taken from the cart, or right-clicked before you pick them up, are no longer held like small items ("Fix barrels from the cart")
- Items stored in a crate no longer end up outside it or go missing from it after loading a save or coming back to your boat ("Fix items falling out of crates")
- Food and firewood in an open crate are no longer pulled into a nearby stove or smoker ("Fix stoves taking crate items")
- Items in your inventory no longer vanish when you sail away from an island where you picked them up ("Fix inventory items vanishing")
- The trade book no longer shows the wrong goods in the warehouse yard or fails when you sell them ("Fix warehouse yard")
- Buying or selling through the trade book no longer only changes the price ("Fix trade book trading")
- Big items no longer occasionally vanish while you carry them ("Fix carried items vanishing")
- The game no longer stops saving, gets stuck loading or duplicates items when an item or boat can't be saved or loaded, such as one from a mod you removed ("Fix failed saves and loads")
- The controls hint of the item you hold, or of the last thing you looked at, no longer shows on a ladder, door or anything else you look at ("Fix leftover controls hint")
- The islands shown in the main menu no longer stay loaded while a save loads; the end of loading is lighter and no longer plays sounds you can't hear ("Fix menu islands staying loaded")
- Fixed a bug in "Fix mooring line length": mooring lines keep their length after loading a save also when "Fix moored boats coming loose" is turned off
- Fixed a bug in "Fix moored boats coming loose": the ropes of moored boats no longer take several seconds longer to appear after loading a save
- Fixed a bug in "Fix rotation center": big items with a part attached to their model, such as a stove's chimney, now turn around the middle of their base instead of the middle of the entire item

## [1.0.4] - 2026-11-04

### Changed

- Mooring line lengths are now saved apart from the game's own data, so a future game update can't overwrite them; saves from earlier versions keep their lengths

### Fixed

- Fixed a bug in "Fix moored boats coming loose": mooring lines no longer disappear after loading a save, leaving the boat loose

## [1.0.3] - 2026-11-04

### Fixed

- Updated "Fix moored boats coming loose" for Sailwind 0.40.1
- Fixed a bug in "Fix reaching through walls": items stuck in boat walls, decks or floors can be picked up again

## [1.0.2] - 2026-10-11

### Fixed

- Fixed a bug in "Fix boat shaking when cutting": new games with Sailwind Difficulty no longer start without the starter supplies

## [1.0.1] - 2026-10-10

### Changed

- Shorter setting names

## [1.0.0] - 2026-10-10

### Initial release

- Big items rotate around their centre instead of a point at their base or edge
- Items picked up in front of others can be dropped or thrown right away
- Held items are kept when climbing a ladder or using other items and buttons
- No picking up or using items through boat walls, decks and ceilings
- No taking items out of a closed crate without opening it
- Barrels are held like barrels again after drinking from them
- Small items behind or under nailed furniture can be picked up
- The charting kit can be placed on tables and other furniture
- Hung items stay on their hooks after loading a save or coming back to the boat
- Hung items no longer slowly spin while the boat rocks in waves
- Cutting items no longer shakes the boat
- Cut pieces land side by side instead of falling through the deck or flying apart
- Drawings no longer disappear from maps after loading
- Pausing no longer breaks the bilge pump handle
- Moored boats stay tied after loading a save or coming back to them
- Mooring lines keep the length you gave them
- The click that brings the game window back no longer acts in the game
- The map and other items no longer stay selected after charting or menus
- Every fix has its own switch in the config, grouped into sections

[1.3.1]: https://github.com/KeeviDev/SailwindKeeviFixes/releases/tag/v1.3.1
[1.3.0]: https://github.com/KeeviDev/SailwindKeeviFixes/releases/tag/v1.3.0
[1.2.0]: https://github.com/KeeviDev/SailwindKeeviFixes/releases/tag/v1.2.0
[1.1.0]: https://github.com/KeeviDev/SailwindKeeviFixes/releases/tag/v1.1.0
[1.0.4]: https://github.com/KeeviDev/SailwindKeeviFixes/releases/tag/v1.0.4
[1.0.3]: https://github.com/KeeviDev/SailwindKeeviFixes/releases/tag/v1.0.3
[1.0.2]: https://github.com/KeeviDev/SailwindKeeviFixes/releases/tag/v1.0.2
[1.0.1]: https://github.com/KeeviDev/SailwindKeeviFixes/releases/tag/v1.0.1
[1.0.0]: https://github.com/KeeviDev/SailwindKeeviFixes/releases/tag/v1.0.0
