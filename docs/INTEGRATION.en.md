# Integration guide (for mod authors)

[中文](INTEGRATION.md) · [README](../README.en.md)

ActSelector lists the candidate acts of each act slot on the character select screen. If your mod adds acts, choose the integration that fits:

| Approach | When to use |
| --- | --- |
| Nothing | Your act is already in the game's random act pool |
| Declaration file `act_selector.jsonc` | Rename it, give it a picture, make it off by default, keep it out of the menu, or register an act that is not in the random pool |
| Code API `ActSelectorApi` | Declare conditionally, or read the player's toggle settings |

If you do not need to declare conditionally, the declaration file is enough: it has no load-order issues and needs no reference to this mod's DLL.

## Default support

By default the menu lists every act in the game's random pool (`ModelDb.ActsByIndex`), enabled:

- **BaseLib**: every `CustomActModel` is added to the random pool, so they all show up.
- **RitsuLib**: only acts whose author allows them in the random pool (`IModActRandomListPolicy.AllowInRandomActList` is `true`) are in it. `ModActTemplate` does not allow it by default; register such acts with a declaration.
- **Mods that add acts to `ModelDb.Acts` directly**: they show up as long as the act ends up in the random pool.

Acts outside the random pool (such as an act reached only through an event, or an extra act 4) do not show up on their own.

## Declaration file

Create `act_selector.jsonc` in your mod folder, next to your manifest `<ModId>.json`:

```jsonc
{
  "acts": [
    {
      // The act's Id.Entry (required)
      "id": "MYMOD_ACT_EXAMPLE_ACT",
      // "on" or "off"; when omitted, acts in the random pool default to on, others to off
      "default": "off",
      // Name shown in the menu; a plain string also works
      "name": { "zhs": "示例幕", "eng": "Example Act" },
      // Replaces the mod name on the card and next to the title
      "source": { "zhs": "示例模组", "eng": "Example Mod" },
      // A res:// path or a path relative to this file; 16:9 fits best
      "image": "art/example_act.png"
    },
    {
      // Not listed in the menu: an act in the random pool still follows "default", and players cannot change it
      "id": "MYMOD_ACT_EVENT_ONLY_ACT",
      "hidden": true,
      "default": "off"
    }
  ]
}
```

The extension must be `.jsonc`, not `.json`: the game parses every `.json` file in a mod folder (subfolders included) as a mod manifest. One with comments logs an error, and one with a top-level `id` is registered as a mod. The game never reads `.jsonc` files, so comments and trailing commas are fine.

The file can hold `{"acts": [...]}`, a plain array `[...]`, or a single entry `{...}`.

| Field | Required | Description |
| --- | --- | --- |
| `id` | Yes | The act's `Id.Entry`, i.e. `ModelDb.GetId<YourAct>().Entry` |
| `default` | No | `"on"` or `"off"` (`true` / `false` also work). When omitted, acts in the random pool default to on, others to off |
| `hidden` | No | When `true`, the act is not listed and players cannot change it. An act in the random pool takes part in rolls according to `default`; for an act outside the pool, the declaration has no effect |
| `name` | No | Name shown in the menu: a string, or an object of language code → name (`zhs`, `zht`, `eng`, `jpn`, `kor` and so on, as the game uses them; case-insensitive) |
| `source` | No | Source shown on the card and next to the title instead of the mod name; same format as `name` |
| `image` | No | Card and backdrop picture: a `res://` path (an image imported into your PCK), or an image file (PNG, JPG, …) relative to the declaration file. It is scaled to cover and cropped, so 16:9 fits best; the backdrop fills the screen, so 1920×1080 is a good size. When an image is given, the backdrop shows it as a still instead of rendering the combat background |

`name` and `source` are looked up as current language → plain string → `eng` → the first one; blank text counts as missing. Without `name` the act's own localized title is used; without `source`, the mod name.

## Rules

- **Only registered acts count.** `id` must be an `ActModel` registered in `ModelDb`. Unknown ids are ignored with a warning in the log.
- **The act slot comes from the act's `Index`** (`0` is Act 1). It must be a slot the random pool already has (three in the base game); anything beyond is ignored.
- **Registered acts are off by default** (unless you write `"default": "on"`). They can only be rolled after the player enables them.
- **Rolling with registered acts.** While a registered act is enabled in a slot, that slot is rolled uniformly among all enabled, unlocked acts; the game's single-player preference for an act you have not seen yet no longer applies there. Without enabled registered acts, the slot follows the random pool exactly as the base game does.
- **Unlocks** use each act's own `IsUnlocked`, and in multiplayer the union of every player's unlocks. If none of the enabled acts in a slot is unlocked, that slot falls back to the base-game rules.
- **At least one listed act stays on.** Players cannot switch off every act a slot lists in the menu; acts that are not listed do not count, even when enabled.
- **Several declarations for the same act** are merged with the files in mod load order, followed by declarations from the code API. A later one only overrides the fields it sets. Repeated code-API declarations for the same act are applied in call order (a bridge's deferred retry comes last), which need not match the mod load order; use a declaration file when the override order matters.
- **When declarations are read.** Declaration files are read the first time they are needed (when the character select screen opens). Call the code API from your mod initializer; declarations made after the character select screen has opened show up in the menu the next time it opens.
- **Multiplayer.** The host sends the full list of acts it has enabled, and clients roll from that list. Everyone in a lobby needs the same mods anyway.

Players can write declarations too: an `act_selector.jsonc` in the folder of any loaded mod (for example `mods/ActSelector/`) works the same way.

## Code API

`ActSelector.ActSelectorApi` is a public static class. Parameters and return values are primitive types only, so you can call it through reflection without referencing this mod's DLL:

| Member | Description |
| --- | --- |
| `const int Version` | API version. It only goes up, by one whenever methods are added. Currently `1` |
| `int Declare(string json, string? imageBaseDir)` | Registers declarations in the same format as the file. `imageBaseDir` is where relative image paths start, usually your mod folder; with `null`, only `res://` images work and relative paths are not read. Returns how many entries were registered, or `0` (and logs a warning) if the JSON is malformed |
| `bool IsCandidate(string actId)` | Whether the act is a candidate (in the random pool, or registered) |
| `bool IsEnabled(string actId)` | Whether the act is enabled in the current settings (clients see the host's list). `false` for acts that are not candidates |

`IsCandidate` and `IsEnabled` return `false` until the game has built its model database (that is, during mod initialization); query them once the main menu is up. `IsEnabled` reports the setting, not the outcome of a run: to know which acts a run has, look at the run's act list.

### Bridge

Copy this class into your mod (the same code is in [`examples/ActSelectorBridge.cs`](../examples/ActSelectorBridge.cs); this mod's self-test compiles and calls it):

```csharp
using System;
using System.Linq;
using System.Reflection;
using Godot;

internal static class ActSelectorBridge
{
	private const string ApiType = "ActSelector.ActSelectorApi";

	private static Type? _api;

	public static void Declare(string json, string? imageBaseDir)
	{
		if (!TryDeclare(json, imageBaseDir))
		{
			Callable.From(() => { TryDeclare(json, imageBaseDir); }).CallDeferred();
		}
	}

	public static bool? IsEnabled(string actId) =>
		Find("IsEnabled", typeof(string))?.Invoke(null, new object[] { actId }) as bool?;

	private static bool TryDeclare(string json, string? imageBaseDir) =>
		Find("Declare", typeof(string), typeof(string)) is { } declare
		&& declare.Invoke(null, new object?[] { json, imageBaseDir }) is int;

	private static MethodInfo? Find(string name, params Type[] parameters)
	{
		_api ??= AppDomain.CurrentDomain.GetAssemblies()
			.Select(assembly => assembly.GetType(ApiType, throwOnError: false))
			.FirstOrDefault(type => type != null);
		return _api?.GetMethod(name, BindingFlags.Public | BindingFlags.Static, null, parameters, null);
	}
}
```

Call it from your mod initializer:

```csharp
string folder = Path.GetDirectoryName(typeof(MyMod).Assembly.Location)!;
ActSelectorBridge.Declare("""{ "acts": [{ "id": "MYMOD_ACT_EXAMPLE_ACT", "default": "off" }] }""", folder);
```

The game loads mods one by one and has no "all mods loaded" event. ActSelector may load after your mod, so when the bridge cannot find it, it retries with `CallDeferred` once every mod has loaded.

## Limits

- "Reskin acts" that are not an `ActModel` (mods that only swap backgrounds or enemies without registering a new act) cannot be integrated.
- Mods that take over act selection themselves (such as ActLikeIt2) were not considered.
- Only runs started from the character select screen are affected; custom mode and daily climbs are not.

## Debugging

Lines starting with `[ActSelector]` in the game log:

- `Read <N> act declaration(s) from <ModId>.`: a declaration file was read.
- `Registered <N> act declaration(s) through the API.`: the code API accepted declarations.
- `Candidates: act 1 [...]; act 2 [...]`: the candidate list each time it is built. `added` marks registered acts, `off` acts that are off by default, `hidden` acts kept out of the menu.
- `Act declaration from <source>: ...; ignored.`: that declaration had no effect, followed by the reason.
- `Image for <act> not found: <path>`: the declared picture could not be read; the combat background is used instead.
