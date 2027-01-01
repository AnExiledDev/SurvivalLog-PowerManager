# Changelog

## 0.6.2

- Less work in the background. Load shedding no longer checks all your devices every few seconds when no device is marked low priority.

## 0.6.1

- Now in Spanish too. This is a machine translation. For Spanish you need Exiled's Toolkit 0.53.1 or later.

## 0.6.0

- The window has a new look, the same as Cooking Hub and Crafting Hub. The battery and the buttons for all generators are on the left, everything that makes power is in the middle, and your devices are on the right.
- Devices are grouped by room, with their pictures. Each room shows how much power it uses and has All off and All on buttons.
- You can search your devices, or show only the ones that are on, low priority, switched off to save the battery or without power.
- Solar panels, wind generators and batteries are listed too, with what they make or hold. A source that makes nothing says why.
- When your home runs out of power, the window says how much you need before it comes back.
- The Power and Fuel tabs show how long the fuel in your storage lasts, and the Fuel tab marks which item is used next. You can search the fuel you can add.
- Needs Exiled's Toolkit 0.51.0 or newer.
- Made for Survival Log 1.3.25706.

## 0.5.11

- Now in Korean, Japanese, Russian and French too. These are machine translations. They need Exiled's Toolkit 0.47.0 or later.
- In English, the panel says "Running now" where it said "Running".

## 0.5.10

- Made for Survival Log 1.2.24806. Needs Exiled's Toolkit 0.48.0 or newer.
- A device you upgrade, such as the Grow Rack from Hydroponics Expanded, keeps its low priority mark.

## 0.5.9

- Made for Survival Log 1.2.24510. Needs Exiled's Toolkit 0.34.0 or newer.
- In Chinese, the battery line in the title bar uses the Chinese comma before the forecast.

## 0.5.8

- Made for Survival Log 1.2.24510. Needs Exiled's Toolkit 0.34.0 or newer.
- Cleaned up how the mod keeps its text, so it can be translated. Nothing you see changes.

## 0.5.7

- **Warning:** needs Exiled's Toolkit 0.25.0 or newer. Update the Toolkit first.
- The SmogOutput description now says it does nothing while Wind Power's UseGameWind setting is on. Wind Power 0.10.0 turns that on by default, and a Clear day has no wind in the game.
- Made for Survival Log 1.2.24402.

## 0.5.6

- Made for Survival Log 1.2.24330.
- The WindMultiplier description now says it doesn't change the game's wind generators.

## 0.5.5

- With NoBlackoutPanic on, the milder Blackout panic you get when your cat keeps you company now clears too.
- Made for Survival Log 1.2.24311.

## 0.5.4

- Mod Manager's Conflicts tab can now see what Power Manager changes in the game, like the battery and generator numbers and the solar panel code it hooks directly, so it can show when another mod changes the same things.
- Now needs Exiled's Toolkit 0.25.0 or newer.
- Made for Survival Log 1.1.21271.

## 0.5.3

- The battery and generator numbers are now written once after the game starts, and again when you change a setting. Before, the mod checked them every two seconds the whole time you played.
- Made for Survival Log 1.1.21271.

## 0.5.2

- Clearer wording in the log.
- Made for Survival Log 1.1.20719.

## 0.5.1

- Clearer wording in the settings and on screen.
- Made for Survival Log 1.1.20719.

## 0.5.0

- With [Wind Power](https://www.nexusmods.com/survivallog/mods/136) 0.9.4 or newer installed, a new `SmogOutput` setting gives Heavy Smog some wind, so the turbines turn and make power there, the way `BadWeatherOutput` does for solar panels in storms. It is a share of a Clear day's wind, takes effect at once, and each world can keep its own. It starts at 0, so nothing changes until you set it.
- Made for Survival Log 1.1.20719.

## 0.4.0

- With [Wind Power](https://www.nexusmods.com/survivallog/mods/136) 0.9.3 or newer installed, a new `WindMultiplier` setting changes how much power its wind turbines make, the way `SolarMultiplier` does for solar panels. It takes effect at once, and each world can keep its own. Without Wind Power the setting does not show.
- Made for Survival Log 1.1.20719.

## 0.3.1

- Now needs Exiled's Toolkit 0.19.0 or newer, because parts of the mod moved into the Toolkit.
- Made for Survival Log 1.1.20719.

## 0.3.0

- Each world can keep its own power settings: every setting in Power and Solar, plus `GeneratorEfficiency` and `FuelBurn`. With Exiled's Toolkit 0.17.0 or newer, pick them for a new world in Customizable Difficulty, or change them for the world you are playing on the Mod Manager's Mods screen. The panel, refuel, shedding and fuel order settings stay the same for every world.
- `BatteryMultiplier` now takes effect at once, without a restart. Lowering it drops any stored power above the new size.
- The Mods screen no longer says the panel key, refuel, shedding and fuel order settings need a restart. They never did.
- Made for Survival Log 1.1.20151.

## 0.2.2

- **Warning:** needs Exiled's Toolkit 0.12.0 or newer. Update the Toolkit first.
- With Game Rules or Machine Speed older than 0.7.0 installed, Power Manager now leaves their power settings to them and a message asks you to update them. Before, both mods applied the same settings, so device power, battery size and generator settings counted twice.
- If a setting carried over from Game Rules or Machine Speed cannot be read, the log now says it was not carried over.
- Made for Survival Log 1.1.20151.

## 0.2.1

- The panel key is now unbound by default; use the HUD button, or set a key in the settings.
- The panel key no longer opens or closes the panel while you type in a text box.
- Exiled's Toolkit 0.12.0 or newer is now required.
- Made for Survival Log 1.1.20151.

## 0.2.0

- The default fuel order no longer burns Scrap Paper, Newspaper, Entertaining Magazine, Wood Chips or Cardboard. It now burns Poor-Quality Alcohol, Common Alcohol and High-Proof Alcohol, weakest first, before Diesel. If you already play with Power Manager, your saved fuel order stays as it is.
- You can now add any item that burns to the fuel order, not only items in your storage. Items already on the fuel order are not offered again.
- An item you remove from the fuel order shows up in the add list right away, so you can add it back without closing the panel.
- Every item on the Fuel tab shows its burn value, so you can see which fuel lasts longest.
- Made for Survival Log 1.1.20151.

## 0.1.0

- First release: one panel for your home's power, on `F2` or a lightning button in the bottom-left corner of the screen.
- Start and stop every fuel generator from the panel, one at a time or all at once, and set each one's auto-start.
- Refuel generators from home storage in a fuel order you set, junk paper first. Items left off the list are never burned.
- Auto-refuel, off by default, tops up a running generator, or one set to auto-start, when its fuel runs low.
- A battery forecast shows how long until the battery is empty or full at the current rate.
- Load shedding: devices you mark low priority switch off when the battery runs low during a power cut, and back on once it recovers.
- The power and solar settings from Game Rules and the generator settings from Machine Speed now live here. Values you changed in those mods are carried over the first time the game starts with Power Manager.
- Made for Survival Log 1.1.19611.
