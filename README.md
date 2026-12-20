# Skibidi Madagascar

Windows launcher and graphics mod for Madagascar (2005).

**English** · [Русский](README.ru.md)

[Build status](https://github.com/skebedceo/Skibidi-Madagascar-Mod/actions/workflows/build.yml) · [Report an issue](https://github.com/skebedceo/Skibidi-Madagascar-Mod/issues)

## What is included

- Launcher with display, camera, graphics and controller settings
- Four graphics profiles and a configurable ReShade shader
- Russian and English game selection
- Optional overlay and effects, with keyboard shortcuts
- Build, installation and game import scripts, plus launcher smoke tests

The original game and third-party binaries are not included. Supply a lawful copy of the game.

## Finding the game (2005, Windows)

The [Madagascar page on My Abandonware](https://www.myabandonware.com/game/madagascar-lo8) lists **English** and **Russian** under Windows version. This is a third-party site. The rights holder's permission to distribute the files has not been verified. Check your usage rights and scan files for safety. [GOG Dreamlist](https://www.gog.com/dreamlist/game/madagascar-2005) is a voting page and does not provide a download.

## Windows 11 fix

The MadagascarFix wizard has been restored in v1.1.2.

In the launcher, open **Audio → Windows 11 fix wizard**. The wizard runs the third-party MadagascarFix v2.0 by IvanSemenovVetarion to address startup crashes and audio issues. [Source and limitations](https://github.com/IvanSemenovVetarion/madagascar-2005-win11-fix) · [Author's release](https://github.com/IvanSemenovVetarion/madagascar-2005-win11-fix/releases/tag/v2.0).

1. Install the game, select its language under **Language** and close the game. Back up the game folder and settings.
2. Click the wizard button and confirm the download. The launcher checks the archive's SHA-256 before running it. Internet access is required.
3. Follow the wizard. It may add audio libraries beside GAME.exe and change the resolution in the registry. Check startup and sound.
4. Close the game and wizard. Select the desired resolution in **Graphics** and press **Play** to launch with Skibidi Madagascar settings.

The wizard log is at `Tools\Windows11Fix\madagascar_fix.log` beside the launcher. If needed, inspect the log and restore your backup. Compatibility with every game version is not guaranteed. If DSOAL could not be installed, the wizard's fallback startup patch applies only when the wizard launches the game.

## Quick start

Requirements are Windows, PowerShell and .NET Framework 4.x with the C# compiler.

1. Clone or download this repository.
2. Create a separate installation folder, such as `D:\Games\Skibidi-Madagascar`.
3. Copy the complete game into `Game` for Russian or `GameEnglish` for English. Both versions can coexist. Each folder must contain `GAME.exe`.
4. Build and install from the repository folder.

~~~powershell
New-Item -ItemType Directory -Path "D:\Games\Skibidi-Madagascar" -Force
.\scripts\Import-Game.ps1 -SourceDirectory "D:\Games\Madagascar" -GameRoot "D:\Games\Skibidi-Madagascar" -Language Russian
.\scripts\Build.ps1 -RunSmoke
.\scripts\Install.ps1 -GameRoot "D:\Games\Skibidi-Madagascar"
~~~

For English, use `-Language English` with the English game directory. The import script refuses to overwrite an existing destination. You can also copy the folders manually.

Launch `Skibidi Madagascar.exe` from the installation folder. Select the game language in the launcher and press Play. The launcher reports a missing version if its executable is absent.

## Graphics setup

Install [ReShade](https://reshade.me/) for each `GAME.exe` using Direct3D 9. Place `d3d8.dll` from the official [d3d8to9 releases](https://github.com/crosire/d3d8to9/releases) beside each executable. Back up any existing DLL before replacing it. See the [ReShade guide](https://reshade.me/d3d8to9).

The launcher writes a preset for the selected version and backs up ReShade.ini before changing it. After starting the game, use Graphics > Check ReShade to inspect the log.

## Controls

| Shortcut | Action |
| --- | --- |
| Ctrl+F | Search launcher settings |
| Ctrl+S | Save settings |
| Ctrl+Page Up / Down | Switch visible launcher sections |
| F7 | Toggle the mod indicator |
| F10 | Start a random enabled effect |

Keyboard and controller mappings can be edited in the launcher. PS4 compatibility depends on how Windows detects the controller.

## Graphics limits

The shader processes the rendered frame. It does not implement ray tracing or DLSS. The optional 2x PNG pack affects individual Images files, while textures inside level archives remain unchanged. Texture backups are stored separately in `TextureBackup` and `TextureBackup-EN`. Disable the pack and launch the game to restore originals, or use `TextureBuilder.exe --restore` for the selected version. The overlay may be unavailable in exclusive fullscreen mode.

## Development

| Path | Purpose |
| --- | --- |
| `src/` | C# source |
| `shaders/` | ReShade shader |
| `scripts/` | Build, install and import scripts |
| `tests/` | Launcher smoke tests |

Run `.\scripts\Build.ps1 -RunSmoke` to build and test. Outputs are written to `dist/`. Game files, generated binaries and local backups are excluded from Git.
