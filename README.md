# Ascension Select

A Slay the Spire 2 mod that adds each ascension level as its own Custom Run modifier, so you can play with exactly the ascensions you want. For example, you can play Double Boss without Scarcity.

- The ten tickboxes sit at the bottom of the Custom Run modifier list. They use the game's own ascension names and descriptions in every language.
- **The ticked levels add to the ascension selector.** Ascension 5 plus a ticked Double Boss gives levels 1–5 and 10.
- **Levels don't stack.** Any level the selector already includes is shown ticked and greyed out, and is never applied twice. If you lower the selector, those boxes return to how you had them.
- Every level can be ticked whatever ascension you have unlocked. The game doesn't count Custom Runs towards ascension unlocks, epochs or achievements.
- **Randomize** never ticks ascension levels, and it clears them like every other modifier.
- The tickboxes are hidden in Dread mode, which always plays at Ascension 10.
- Neow still offers the normal blessings when only ascension modifiers are selected. The game still drops them for any run with other modifiers. A run with only ascension ticks plays like the unmodded game at that ascension.

## Multiplayer

The manifest sets `affects_gameplay: true`, so every player needs the mod. The game stops players with different gameplay mods from joining each other. The host's ticks are sent to every player, the same way as the other modifiers. To join an unmodded lobby, turn the mod off in the game's Mods menu.

## How it works

- `Modifiers.cs`: one `ModifierModel` per ascension level. The game registers mod model classes itself, which gives them save and network IDs. The class names are those IDs, so never rename them.
- `RunPatches.cs`: when a run starts or loads, adds the ticked levels to the run's `AscensionManager`. Every ascension check in the game reads that list.
- `NeowPatches.cs`: makes Neow leave ascension modifiers out when it counts the run's modifiers.
- `UiPatches.cs`: adds the tickboxes and their labels, and keeps them in step with the ascension selector.

## Build and install

Requires the .NET 9 SDK.

```
dotnet build -c Release
```

The build assumes the repo is cloned at `<game folder>\mods_src\AscensionSelect`. If it's somewhere else, pass `-p:GameDir="<game folder>"`. The build copies only `AscensionSelect.dll` and `AscensionSelect.json` into `<game folder>\mods\AscensionSelect\`. Copy only those files: the game treats every `.json` file in a mod folder as a mod manifest.

## Publishing to the Steam Workshop

`tools/WorkshopUploader` uploads through your running Steam client, using the Steamworks.NET and `steam_api64.dll` that ship with the game. It doesn't need SteamCMD or your Steam password.

1. Run `dotnet build -c Release`. The uploader refuses to run if any source file is newer than the built DLL.
2. Check that `workshop/preview.png` (square, under 1 MB) and `workshop/description.txt` (Steam BBCode) are up to date.
3. With Steam running and signed in to the account that owns the game, run:

```
dotnet run --project tools/WorkshopUploader -- --dry-run
dotnet run --project tools/WorkshopUploader -- --note "What changed"
```

The first upload creates the item as **private** and writes its ID to `workshop/published_id.txt`; commit that file so later uploads update the same item. When you're ready, run the uploader with `--visibility public`. On later uploads, visibility only changes when you pass `--visibility` (private, friends, unlisted or public). The item title and version come from `AscensionSelect.json`, so bump `version` there and `<Version>` in `AscensionSelect.csproj` for each release.
