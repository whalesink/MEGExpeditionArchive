<p align="center">
  <img src="Assets/MEG.png" width="112" height="112" alt="M.E.G. Expedition Archive insignia">
</p>

# M.E.G. Expedition Archive

[简体中文](README.zh-CN.md) · [Privacy policy](PRIVACY.md)

MEGExpeditionArchive is a themed Windows save manager for *Escape the Backrooms*. Manage saves, change level progression, edit inventories, and customize player data offline.

## Inside the archive

> The radio went quiet somewhere past the Hub. The last report lists three explorers, two flashlights, and a door that was supposed to be locked.

In this fan-made M.E.G. archive, each save is an expedition report. The cover shows the team's last known level. Inside, the roster records who made it there, what they carried, and how much sanity they had left. Copy a report to explore another route while keeping the original expedition intact.

## Getting started

1. **Return to the game's main menu before editing.** Open the archive. It checks local Steam libraries and looks for saves in `%LOCALAPPDATA%\EscapeTheBackrooms\Saved\SaveGames`.
2. If your saves are elsewhere, use **Select folder** to choose a game installation or a folder containing a copy of your saves. An installation with its own `EscapeTheBackrooms\Saved\SaveGames\MAINSAVE.sav` takes precedence over the standard location.
3. Open a save card or choose **New save**. Use **Ctrl+F** to search by save or level and **F5** to refresh. Card dates come from file creation times, which can change when files are copied.
4. Save your changes and reload the save in the game. If the changes do not appear, restart the game.

Open the **gear** in the title bar to set the theme and language independently. Both follow Windows by default. Chinese display languages select Simplified Chinese, and all other languages select English. You can also choose **Light** or **Dark** and **English** or **简体中文**. The app remembers both settings locally.

## Editing an expedition

| Tab | What you can change |
| --- | --- |
| General | Rename a save, change difficulty, or choose the current level. Start from the base template or copy an existing save. |
| Players & inventory | Select a known player, adjust sanity, and assign items by name or in-game ID. Use `None` for an empty slot. Leave the player list empty to let the game initialize it. |
| Progress | Edit level completion, Hub access, elapsed time, and MEG flags. |
| Advanced | Edit other save fields as JSON. Remove a key to restore its default. Changing raw `hex:` values can make a save unreadable. |

The base template generates progress when you pick a level. Existing saves and copies keep their progress when you change levels. **Rebuild for current level** replaces completion records, Hub unlocks, times, and dropped items, and adjusts story and MEG flags.

## Backups and recovery

The archive supports UE4 GVAS v2 `MULTIPLAYER_*` and `SINGLEPLAYER_*` saves. It updates display names and the save list in `MAINSAVE.sav`. If the index is missing or unreadable, the archive stays read-only. Let the game create a valid index first.

Before writing, the app checks for external changes and backs up the index and any original save. **Backups** opens `.MEGExpeditionArchive` inside the save folder, or the existing `.ETBSaver` folder for older installations. Each file is replaced separately. Avoid simultaneous writes from the game or a sync service.

To undo the latest edit, return to the main menu and copy the entire current save folder somewhere safe. Move any newly created or renamed save out of the folder, then copy **all files from the same backup** into the save folder. An older index may omit saves created later.

## Build and test

Use Windows and the .NET 10 SDK or later. The desktop app uses WPF and WPF-UI 4.3.0.

```powershell
dotnet build MEGExpeditionArchive.slnx -c Release
dotnet run --project Tests
dotnet run --project MEGExpeditionArchive.csproj
```

Set `ETB_PREVIEWS` to an output directory to run the desktop tests with synthetic saves on an interactive desktop. Set `ETB_SAMPLE_FOLDER` to a folder containing `MAINSAVE.sav` and multiplayer saves to test temporary copies of real files.

## Credits

The [app icon](Assets/MEG.ico) reinterprets the eagle and cube from [The Beginning Of The M.E.G.](https://backrooms-wiki.wikidot.com/the-beginning-of-the-m-e-g). Run `pwsh -STA -File tools/New-Insignia.ps1` to rebuild the Windows icon and README image. See [third-party notices](THIRD-PARTY-NOTICES.txt) for game artwork, level and item data, and the save template.
