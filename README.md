# Skibidi Madagascar

An English-language launcher and graphics mod for the Windows version of Madagascar (2005). The repository contains the launcher, overlay, controller tools and shader source. Game files are not included.

## Build

Install .NET Framework 4.x with the C# compiler, then run

~~~powershell
.\scripts\Build.ps1
~~~

Add -RunSmoke to check the launcher layout and graphics profiles. Build outputs are in dist.

## Install

Place your own game versions in the mod root using either or both directories.

- Game\GAME.exe — Russian version, with its complete game files.
- GameEnglish\GAME.exe — English version, with its complete game files.

Then run

~~~powershell
.\scripts\Install.ps1 -GameRoot "D:\Games\Skibidi-Madagascar"
~~~

The installer backs up files it replaces. Launch Skibidi Madagascar.exe from the target folder. The Language section selects the version launched by Play. If a version is missing, the launcher explains where to place it.

## Graphics

Install [ReShade](https://reshade.me/) for each game executable using Direct3D 9. Place d3d8.dll from the official [d3d8to9 releases](https://github.com/crosire/d3d8to9/releases) beside each executable. Back up existing DLLs before replacing them. See the [ReShade guide](https://reshade.me/d3d8to9).

The launcher writes a separate SkibidiPreset.ini for the selected version. ReShade.ini is backed up as ReShade.ini.skibidi-backup before it is changed. Use Graphics > Check ReShade after starting the game to inspect the log.

## Controls

- Ctrl+F searches launcher sections and settings. Ctrl+S saves. Ctrl+Page Up/Down moves between visible sections.
- F7 toggles the mod indicator.
- F10 starts a random enabled effect.
- Keyboard and controller mappings can be edited in the launcher. PS4 compatibility depends on how Windows detects the controller.

## Features and limits

The launcher includes four image profiles, display and camera settings, shader controls, controller mapping and an experimental 2x PNG pack. Texture backups are separate for each version, in TextureBackup and TextureBackup-EN. To restore originals, disable the pack and launch the game, or run TextureBuilder.exe --restore for the selected version.

The shader processes the rendered frame. It does not implement ray tracing or DLSS. The PNG pack affects individual Images files, while textures inside level archives remain unchanged. The overlay may be unavailable in exclusive fullscreen mode.

## Project layout

- src/ — C# source
- shaders/ — ReShade shader
- scripts/ — build and installation scripts
- tests/ — launcher smoke tests

Use your own lawful copies of the game. Game assets and third-party binaries are distributed separately.