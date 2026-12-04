# Act Selector (ActSelector)

[中文](README.md)

A Slay the Spire 2 mod that lets you enable or disable candidate acts per act slot on the character select screen. Each run only rolls from the enabled acts.

- Mod ID: `ActSelector` (author: Natsuki)
- Target game version: `0.114.0`
- Single DLL, no dependencies; the release contains only `ActSelector.json` and `ActSelector.dll`
- Every player in a multiplayer lobby must have this mod installed

## Features

At the start of a run, the base game picks one act at random for each act slot, and content mods add more candidates. This mod lets you decide which candidates can be rolled:

- Every act slot (Act 1, 2, 3, …) lists the base-game acts and the modded act variants in the random pool, each with its own toggle.
- At least one act must stay enabled in each slot.
- Other mods can declare their acts: set names, images and default states, or register acts outside the random pool (off by default; rolled only while enabled). See [For mod authors](#for-mod-authors).
- If none of the enabled acts in a slot is unlocked yet, that slot falls back to the base-game rules.
- Settings are saved per profile.
- In multiplayer, the host's settings apply.

## Installation

Place the `ActSelector` folder from the release into the game's `mods` directory:

| Platform | Path |
| --- | --- |
| Windows | `<game folder>/mods/ActSelector/` |
| macOS | `SlayTheSpire2.app/Contents/MacOS/mods/ActSelector/` |

The folder should contain `ActSelector.json` and `ActSelector.dll`. To build from source, see the [development notes](docs/DEVELOPMENT.md) (in Chinese).

## Usage

A small arrow sits at the bottom center of the character select screen. Click it to open the act menu over the character art:

- The bottom row shows the act cards grouped by slot; the backdrop shows the selected act's combat background.
- Click a card to select it, then click it again (or the checkbox on the card or in the status panel) to toggle it. The arrows on either side change the selection.
- Disabled acts are grayed out with a dimmed name. The top left shows the selected act's slot, source, name and bosses; the top right shows its state and how many acts are enabled in that slot.
- While the menu is open, Back closes it, Left/Right change the selection, and Select toggles the selected act (following the game's key bindings). The character select screen's own Back and Embark hotkeys are blocked meanwhile.
- Click the arrow again to close the menu. Pressing Embark closes the menu and hides the arrow; cancelling brings it back.

The UI text is Chinese in Simplified and Traditional Chinese, and English in every other language.

## Multiplayer

- The host's settings apply to the whole lobby. Clients see a read-only menu marked "Set by the host in multiplayer".
- A client asks the host for the settings once after joining; the host sends every change to all clients right away.
- The "Not unlocked yet" hint matches the check at run start, which uses the union of every player's unlocks.

## How acts are rolled

- Only runs started from the character select screen are affected (single player and multiplayer). Custom mode and daily climbs are not.
- The game rolls its acts as usual. If a rolled act is disabled, another one is drawn from the enabled, unlocked acts of the same slot.
- The re-roll uses a separate random stream derived from the run seed: the same seed always gives the same acts on every machine in a lobby, and the game's own act-selection stream (also used for random characters) is left untouched.
- Where the game rolls uniformly (multiplayer, or once every act in the slot has been seen), the enabled acts stay uniform. In single player the game prefers an act you have not seen yet; if that act is enabled, it is kept.
- While a registered act (one outside the game's random pool) is enabled in a slot, that slot is rolled uniformly among its enabled, unlocked acts.

## Compatibility

- By default the menu lists every act in the game's random pool. All BaseLib acts are in it; RitsuLib acts are only in it when their author allows it (`AllowInRandomActList`).
- Acts outside the random pool, or added some other way, can be integrated with a declaration file; see the [integration guide](docs/INTEGRATION.en.md). "Reskin acts" that are not an `ActModel` cannot.
- Mods that take over act selection themselves (such as ActLikeIt2) were not considered.
- Built and tested against `0.114.0` only. Every patch is a non-skipping prefix or postfix: if a game update breaks one, only that feature stops working and the log says so; the base-game flow carries on.
- Saves are not modified. After uninstalling, the settings file stays in the profile folder and does nothing.

## Settings file

One per profile, at `modded/profile<N>/ActSelector/settings.json` in the save folder. On macOS (Steam) that is:
`~/Library/Application Support/SlayTheSpire2/steam/<SteamID>/modded/profile1/ActSelector/settings.json`

```json
{
  "schema_version": 2,
  "disabled_acts": ["OVERGROWTH"],
  "enabled_acts": ["MYMOD_ACT_EXAMPLE_ACT"]
}
```

Only acts that differ from their default are stored: `disabled_acts` holds default-on acts that were switched off, and `enabled_acts` default-off acts that were switched on. Version 1 files (with only `disabled_acts`) still load. If the file was written by a newer version or cannot be parsed, the mod does not write over it.

## FAQ

**An act from some mod is missing from the menu.** By default the menu lists only the acts in the game's random pool. If the act is outside the pool, ask the mod author to add a declaration, or register it yourself with an `act_selector.jsonc` in `mods/ActSelector/`; see the [integration guide](docs/INTEGRATION.en.md). Only acts registered as an `ActModel` whose slot already exists in the random pool (Acts 1–3 in the base game) can be registered.

**A disabled act still appeared.** Check whether none of the enabled acts in that slot is unlocked yet (the menu says "Not unlocked yet"); the base-game rules apply then. In multiplayer, the host's settings are used.

**Where are the logs?** Lines starting with `[ActSelector]` in the game log come from this mod.

## For mod authors

If your act is already in the game's random pool, there is nothing to do. To rename it, give it a picture, make it off by default, or register an act that is not in the random pool, put an `act_selector.jsonc` in your mod folder. No code and no reference to this mod are needed:

```jsonc
{
  "acts": [
    { "id": "MYMOD_ACT_EXAMPLE_ACT", "default": "off", "name": { "zhs": "示例幕", "eng": "Example Act" } }
  ]
}
```

The [integration guide](docs/INTEGRATION.en.md) covers every field, the rules, the reflection-friendly code API and a bridge class to copy.

## License

Code and documentation are released under the [MIT License](LICENSE). The repository contains no game assets: the arrows, checkboxes, fonts and combat backgrounds in the UI are loaded from the game's own resources at runtime and belong to Mega Crit.
