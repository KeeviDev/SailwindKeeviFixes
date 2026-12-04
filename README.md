<p align="left"><img src="https://github.com/user-attachments/assets/8f60be5d-ecd3-42e9-867f-2d999a3a4101" width="192" alt="Keevi Fixes logo"></p>

# Keevi Fixes

**Keevi Fixes** is a collection of fixes for bugs and rough edges in the base game of Sailwind. Every fix is enabled by default and can be turned off separately in the settings; some fixes cover several related bugs.

## What it fixes

- Lines drawn on some maps disappeared after loading.
- Moored boats came loose and drifted away after loading a save away from them, or after coming back to them.
- Mooring lines were tightened or loosened to wherever the boat happened to be after loading, pausing or coming back to the boat.
- After loading a save, footsteps and other sounds near the player could come from one side.
- An item picked up directly in front of another item could not be dropped or thrown until the player looked away.
- Climbing a boat ladder, or releasing any other button after it stopped being targeted, dropped the held item.
- On a moving boat, the preview of items that attach to walls jittered, and the items landed away from where it showed.
- On a moving boat, it could be hard to aim the look ray at the right item: it could miss the item or pick the wrong one.
- Items that attach to walls could not be put on a free spot of a wall when the item in hand touched something.
- Items that attach to walls were hung on a wall instead of thrown when pressing the throw button.
- Items could be picked up and used through boat walls, decks and ceilings.
- Big items rotated around a point at their base or edge instead of their centre.
- Cutting or chopping an item that had been lying on the boat for a while shook the boat with a thud.
- Cut pieces and chopped firewood appeared at one end or at the bottom of the item, so they could fall through the deck or push each other apart.
- When a fish bit, a fishing rod on a hook or lying on the deck swung out of its place, its handle left the hook, and picking it up still meant aiming at where it had been.
- Saving stopped when an item could not be saved.
- Loading got stuck or duplicated items when an item or boat in the save could not be loaded.
- Items hung on ceiling hooks, such as pots or Windicators anemometers, fell off after loading a save or returning to the boat.
- Hung items slowly rotated relative to the boat while it rocked in waves.
- Pots and kettles hung above a stove ended up on it after sleeping, or were shown on their hook but could only be picked up on the stove.
- Small items that fell behind or under nailed furniture, such as a table or a bed, could not be picked up.
- Items jittered in some cases when placed on furniture, because the look ray hit their parts.
- Items stored in a crate ended up outside it or went missing from it after loading a save or coming back to the boat.
- Food and firewood in an open crate could be pulled into a nearby stove or smoker.
- Items picked up on an island vanished from the inventory after sailing away.
- The trade book could show the wrong goods in the warehouse yard and fail when selling them.
- Buying or selling through the trade book at some ports only changed the price.
- A barrel taken from the cart, or right-clicked before being picked up, was held like a small item.
- After drinking from a barrel, it stayed held like a small item.
- The click that switched to the game window from another window was registered in the game, for example dropping the held item.
- Food, pipes, pots and kettles gave off a puff of smoke when they appeared, such as in shops or after loading a save.
- After charting, the map stayed selected: it remained outlined through walls and opened again when the charting kit was placed next to it. Other items and buttons could stay selected after menus as well, such as a winch after a pause.
- The charting kit could not be placed on tables and other furniture.
- Big items may vanish in some cases while being carried.
- The controls hint of the held item, or of the last thing looked at, showed on a ladder, door or anything else looked at.
- Scrolling in a menu or the map view turned or moved the held item, such as the charting kit while zooming the map.
- The islands shown in the main menu stayed loaded while a save loaded, adding work and sounds no one could hear to the end of loading.
- Pausing while operating the bilge pump knocked its handle off its axis.

## Save repair

While a save loads, Keevi Fixes repairs corrupted data and removes from it what the game can't load: items, boats and some other saved things that no longer exist in the game, such as after removing a mod, items that fail to load, and second copies of the same item. It also repairs broken price data.

When something is removed for good, the game pauses and a warning shows a short summary of what was removed. You can then:

- **continue** playing;
- **suppress saving and continue**: the game won't save until you restart it, so you can safely look around in the game;
- **quit without saving**.

Repairs alone, and everything when "Skip repair dialog" is on, are shown in a notification instead. You can find more details on what was removed in the BepInEx log.

> **Important:** seeing the warning once after removing a mod is expected, but if it shows up after every load, this may indicate that some mod is breaking or duplicating items in the save.

## Rotation around the centre of big items

In the base game, rotating a crate, barrel or piece of furniture swings it around a point at its base or edge, so it lurches across your view instead of turning in place. With Keevi Fixes it turns around its own middle, just like you'd expect.

Pair it with **[Deft Hands](https://github.com/KeeviDev/SailwindDeftHands)** and rotating items becomes a different game.

## Installation

**With a mod manager:** grab Keevi Fixes from Thunderstore with r2modman or Thunderstore Mod Manager — BepInEx comes along automatically.

**By hand:**

1. Install [BepInEx 5](https://github.com/BepInEx/BepInEx/releases).
2. Extract the release zip into `Sailwind/BepInEx/plugins`.
3. Set sail.

## Settings

Every fix is on by default and can be switched off on its own. Change them in `BepInEx/config/com.keevi.fixes.cfg`, or in-game with [Configuration Manager](https://github.com/BepInEx/BepInEx.ConfigurationManager).

| Section | Setting | What it fixes |
|---|---|---|
| All Items | Fix aiming on moving boats | On a moving boat, the item you look at stays selected. |
| All Items | Fix dropping after pickup | Items picked up in front of others can be dropped right away. |
| All Items | Fix dropping while interacting | Climbing a ladder or pressing a button no longer drops what you hold. |
| All Items | Fix reaching through walls | No picking up or using items through boat walls, decks and ceilings. |
| Big Items | Fix barrels after drinking | Barrels behave like big items again after drinking. |
| Big Items | Fix barrels from the cart | Barrels from the cart behave like big items. |
| Big Items | Fix carried items vanishing ² | Big items no longer vanish while you carry them. |
| Big Items | Fix rotation center | Big items turn around their middle, and their name and controls hint show there. |
| Boats | Fix bilge pump handle | Pausing no longer breaks the bilge pump handle. |
| Boats | Fix moored boats coming loose ³ | Moored boats stay tied after loading or coming back. |
| Boats | Fix mooring line length | Mooring lines keep the length you gave them. |
| Crates | Fix items falling out of crates | Items stay in their crate after loading or coming back. |
| Crates | Fix stoves taking crate items | Stoves no longer take food and firewood from an open crate. |
| Cutting and Chopping | Fix boat shaking | Cutting or chopping no longer shakes the boat. |
| Cutting and Chopping | Fix piece placement | Cut pieces no longer fly apart or fall through the deck, and chopped firewood lies in a neat pile. |
| Fishing | Fix fishing rods turning | Rods on hooks or the deck stay in place when a fish bites. |
| Furniture | Fix charting kit placement | The charting kit goes on tables and other furniture. |
| Furniture | Fix placement jitter | Items no longer jitter when you place them on furniture. |
| Furniture | Fix reaching behind furniture ¹ | Small items behind or under furniture can be picked up. |
| Hooks | Fix hung item facing | Hung items stop slowly spinning in waves. |
| Hooks | Fix hung items falling | Hung items stay on their hooks after loading or coming back. |
| Hooks | Fix stoves taking hung items | Pots and kettles hung above a stove no longer end up on it unexpectedly. |
| Interface | Fix focus click | Clicking into the game window no longer drops or uses what you hold. |
| Interface | Fix held item turning in menus | Scrolling in a menu or the map view no longer turns or moves the item you hold. |
| Interface | Fix leftover controls hint | A ladder, door or button no longer shows the controls hint of the item you hold, or of the last thing you looked at. |
| Interface | Fix stuck clicks | The map and other items no longer stay selected after charting or menus. |
| Maps | Fix map drawings disappearing | Drawings no longer disappear from maps. |
| Saving and Loading | Fix failed loads | Loading keeps working when an item or boat in the save can't be loaded. |
| Saving and Loading | Fix failed saves | Saving keeps working when an item can't be saved. |
| Saving and Loading | Fix menu islands staying loaded | Lighter end of loading, without sounds no one can hear. |
| Saving and Loading | Skip repair dialog ⁴ | Shows what loading removed in a notification instead of the warning. |
| Small Items | Fix inventory items vanishing | Items in your inventory no longer vanish after sailing away. |
| Small Items | Fix smoke on item spawn | Food, pipes, pots and kettles no longer puff smoke when they appear. |
| Sound | Fix sound direction ² | Footsteps and other sounds no longer come from one side after loading. |
| Trade | Fix trade book trading | Buying or selling in the trade book no longer does nothing but change the price. |
| Trade | Fix warehouse yard | The trade book counts only goods that really exist in the warehouse yard. |
| Wall Attachment | Fix blocked attachment | Items that attach to walls go on a free spot of a wall even when the item in your hand touches something. |
| Wall Attachment | Fix preview mismatch | On a moving boat, the preview of items that attach to walls stays steady, and they land where it shows. |
| Wall Attachment | Fix throwing | Items that attach to walls are thrown, not hung on a wall, when you press the throw button. |

¹ "Fix reaching behind furniture" requires "Fix items falling out of crates" to be enabled.

² Changes to "Fix carried items vanishing" and "Fix sound direction" take effect when the game starts.

³ "Fix moored boats coming loose" can't tie back boats that already came loose and were saved that way. Moor them again, and the fix keeps them tied from then on while it is on.

⁴ "Skip repair dialog" is off by default, and works only while "Fix failed loads" is on.
