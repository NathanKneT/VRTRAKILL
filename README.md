# VRTRAKILL

[![Version 2.0.6](https://img.shields.io/badge/version-2.0.6-blue)](https://github.com/NathanKneT/VRTRAKILL/releases/latest)
[![On Thunderstore](https://img.shields.io/badge/Thunderstore-VRTRAKILL-23FFB0)](https://thunderstore.io/c/ultrakill/p/NathanKneT/VRTRAKILL/)

Play ULTRAKILL in VR on the current Steam version. No downgrade needed.

![Shooting a crowd of husks in VR while the style rank climbs to SSShitstorm (streamer view)](docs/images/combat.gif)

**Install:** download the [latest full zip](https://github.com/NathanKneT/VRTRAKILL/releases/latest), extract it anywhere, double-click `INSTALL VRTRAKILL.bat`, then start SteamVR and the game. It's also [on Thunderstore](https://thunderstore.io/c/ultrakill/p/NathanKneT/VRTRAKILL/) for r2modman and Gale. There's also a [1-minute video](https://youtu.be/ZgKfePrmWSs).

You aim with your hands, punch by swinging your fist, throw coins for real and read your health on your wrist. It runs through SteamVR. I play on PS VR2, and players have run it on Quest 3 and the Steam Frame.

Still an early version. If something breaks, open an [issue](https://github.com/NathanKneT/VRTRAKILL/issues). If you like it, a star helps other people find it. My other VR mods are on [my GitHub profile](https://github.com/NathanKneT).

| | |
|---|---|
| ![A coin thrown with the hand, then shot](docs/images/coin-toss.gif) | ![The whiplash pulled by yanking the arm back](docs/images/whiplash-yank.gif) |
| Throw the coin with your hand, then shoot it. | Yank your arm back to pull the whiplash (optional gesture). |
| ![The trigger label of the streamer view going from CHARGE 1/4 to READY](docs/images/adaptive-triggers.gif) | ![A ground slam made by driving both fists down](docs/images/ground-slam.gif) |
| PS VR2: the trigger follows the charge. The streamer view shows what your finger feels. | Slam by driving both fists down (optional gesture). |
| ![The VR column next to the main menu](docs/images/comfort-settings.gif) | ![The shotgun in the gun hand and the Feedbacker in the other, seen from the headset](docs/images/shotgun.jpg) |
| The VR column: comfort presets, turning, vignette, flashes, HUD. | Seen from the headset. |

The clips come from the streamer view, recorded with a PS VR2.

## Features

- **Your hands are the weapons.** Guns shoot where you point, with the crosshair on the real shot line. The Feedbacker, Knuckleblaster and whiplash are in your other hand, and a coin flies along your throw.
- **HUD on your wrist.** Health and stamina sit on your arm like a watch, or float in the view. The game's prompts name your controller's buttons.
- **Comfort.** Snap or smooth turning, a comfort vignette, softer screen flashes and comfort presets. Play seated or standing.
- **Settings in the headset.** A VR column next to the pause menu. Every setting is explained in [docs/SETTINGS.md](docs/SETTINGS.md).
- **PS VR2 extras.** With the [PSVR2 Toolkit](https://github.com/BnuuySolutions/PSVR2Toolkit), each weapon has its own adaptive trigger feel, and [parried projectiles fly where you look](docs/images/eye-aimed-parry.gif).
- **VR or flat from one install.** Without SteamVR running, the game starts flat like the unmodded game. A streamer view (`T`) puts a steady camera on the monitor for recording ([docs/STREAMING.md](docs/STREAMING.md)).

The full list of changes is in [CHANGELOG.md](CHANGELOG.md).

## Install

You need ULTRAKILL on Steam, build 22957324 (the current one), and SteamVR. The mod uses OpenVR only, so every headset goes through SteamVR; the active OpenXR runtime does not matter. It was built and tested on that game build: if Steam updates the game, the mod can break until it gets an update.

### In one click

1. Download `VRTRAKILL-<version>-full.zip` from the [Releases page](../../releases) and extract it anywhere (your Downloads folder is fine).
2. Double-click `INSTALL VRTRAKILL.bat` in the extracted folder.

Extract the zip before you run the installer: from inside the zip, it can't install anything. Windows may warn about an unknown publisher, because the file isn't signed. Choose Run, or More info and then Run anyway, or [install by hand](#by-hand).

The installer finds ULTRAKILL through Steam, on any drive, and copies the mod into the game folder; if it cannot find the game, it asks for the folder. Your VRTRAKILL settings are kept when you update. It changes nothing outside the game folder and downloads nothing; the steps are in `VRTRAKILL-install.ps1`, a plain text file next to it. Then play: start SteamVR first for VR, or just start ULTRAKILL to play flat ([VR or flat](#vr-or-flat)).

### With a mod manager (r2modman, Gale)

VRTRAKILL is [on Thunderstore](https://thunderstore.io/c/ultrakill/p/NathanKneT/VRTRAKILL/). Search for "VRTRAKILL" in the mod manager's ULTRAKILL profile and install it, start SteamVR, then start the game with "Start modded". The steps and the files the mod copies into the game folder are in [thunderstore/README.md](thunderstore/README.md).

### By hand

Get the latest release from the [Releases page](../../releases). There are two zips:

- `VRTRAKILL-<version>-full.zip`: the mod plus BepInEx 5.4.23.5 (x64) and the one-click installer. Use this one if you have never installed BepInEx.
- `VRTRAKILL-<version>-modonly.zip`: the mod only, for players who already have BepInEx 5.4.23.5.

1. Close ULTRAKILL.
2. In Steam, right-click ULTRAKILL, then Manage > Browse local files. This opens the folder that has `ULTRAKILL.exe`.
3. Extract the zip into that folder. If Windows asks to replace or merge files, say yes.
4. Start SteamVR and connect your headset.
5. Start ULTRAKILL from Steam (or from your Steam library inside VR).

The same Play button does VR and flat: if SteamVR is running when ULTRAKILL starts, the game starts in VR; if not, it starts flat on the monitor, as if the mod were not there, and says so at the top of the screen for a few seconds. See [VR or flat](#vr-or-flat).

On the first start, `BepInEx/patchers/VRPatcher.dll` edits `ULTRAKILL_Data/globalgamemanagers` to turn on VR. It keeps the original as `globalgamemanagers.vrtrakill.bak`. When a game update replaces that file, the patcher patches the new one on the next start.

If you downgraded the game for an older VRTRAKILL, switch it back to the current version first: right-click ULTRAKILL > Properties > Betas, and select None.

## Headsets

| Headset | Status |
|---|---|
| PlayStation VR2 (PC adapter) | Played: my headset |
| Meta Quest | Played by players, over Virtual Desktop and Steam Link (a Quest 3 among them) |
| Steam Frame | Played by a player ([#7](https://github.com/NathanKneT/VRTRAKILL/issues/7)) |
| Valve Index, Pico 4 and 4 Ultra, HTC Vive and Vive Pro, Windows Mixed Reality | Default layout, no player report yet. Testers wanted |
| HTC Vive Cosmos controllers, Logitech VR Ink, hand tracking | Not supported |

A default layout covers every game action and was checked against the SteamVR driver's input profile. If you play on one of the headsets nobody has reported yet, an [issue](https://github.com/NathanKneT/VRTRAKILL/issues/new/choose) saying how it went helps a lot, even if everything works.

How to connect each headset (PS VR2 adapter, Quest Link, Virtual Desktop, Steam Link, PICO Connect) and the button map of every controller are in [docs/HEADSETS.md](docs/HEADSETS.md).

## Controls

(R) is the right controller, (L) is the left controller. The game's own prompts and hints name the button on your controller, so you can also follow them. Other controllers are in [docs/HEADSETS.md](docs/HEADSETS.md#button-maps). You can change any binding in SteamVR > Settings > Controllers > Manage Controller Bindings > ULTRAKILL.

| Action | PS VR2 Sense | Quest Touch (and Pico) |
|---|---|---|
| Move | (L) stick | (L) stick |
| Turn | (R) stick left or right | (R) stick left or right |
| Jump | (R) Cross | (R) A |
| Slide / slam | (R) stick click | (R) stick click |
| Dash | (L) stick click | (L) stick click |
| Shoot | (R) R2 | (R) trigger |
| Alternate fire | (R) R1 | (R) grip |
| Punch | Hold (L) L2 and swing your fist | Hold (L) trigger and swing your fist |
| Whiplash | (L) L1 | (L) grip |
| Change fist (Feedbacker / Knuckleblaster) | (L) Square | (L) X |
| Change weapon variation | (L) Triangle | (L) Y |
| Next / previous weapon | Push (R) stick up / down | Push (R) stick up / down |
| Last used weapon (quick swap) | Tap (R) Circle | Tap (R) B |
| Weapon wheel | Hold (R) Circle, aim with the (L) stick, let go to switch | Hold (R) B, aim with the (L) stick, let go to switch |
| Pause | (R) Options, or double tap (R) Circle | Double tap (R) B |
| Menu: select | Point a controller and pull its trigger, or (R) Cross on the highlighted item | Point a controller and pull its trigger, or (R) A on the highlighted item |
| Menu: move the highlight | (L) stick | (L) stick |
| Menu: scroll | (R) stick up or down | (R) stick up or down |
| Menu: back | Press (R) Circle once | Press (R) B once |

- To punch with the button alone, like the flat game, set PUNCH to BUTTON in the VR column.
- Push the right stick firmly up or down for the next or previous weapon. It follows the game's mouse wheel options (weapons, variations, reversed). Left or right turns, and a slide (stick click) never switches weapons.
- In play, a tap of (R) Circle or (R) B switches back to your last weapon, and a double tap pauses without changing your weapon. In a menu, one press goes back one page.
- In menus the select buttons do not jump, shoot or punch, also when the menu closes while you hold them. In a shop, the jump button on a shop button clicks it.
- PS VR2: (L) Create is not used, SteamVR takes it for screenshots. Quest: the (L) menu button opens the SteamVR menu, games cannot use it.
- With `Left handed` on, every button and stick swaps sides: you shoot with the left trigger, move with the right stick and turn with the left. On PS VR2, Cross becomes Square, Circle becomes Triangle and Options becomes Create. On Quest, A becomes X and B becomes Y. The prompts follow.

If the buttons act like an older version, pick the default layout again: SteamVR > Settings > Controllers > Manage Controller Bindings > ULTRAKILL > Default.

## Settings

Pause the game in the headset. A **VR** column next to the pause menu changes the main settings at once and saves them: comfort preset, turning, vignette, screen flashes, gravity, HUD, rumble, height, punch mode, left handed, the streamer view and more. Point the laser at a button and pull the trigger to change it.

New to VR, or fast games make you sick? Start with the **BEGINNER** comfort preset.

Every setting, the comfort presets and the config file (`BepInEx/config/VRTRAKILL_Config.json`) are explained in [docs/SETTINGS.md](docs/SETTINGS.md).

## Troubleshooting

While VR is not running, a box at the top of the game window on your monitor says why. If a game update broke something, the monitor says so while VR runs too, and most of the time the main menu in the headset:

- "SteamVR was not running, so ULTRAKILL started without VR": with `"Start in VR"` on `"Auto"` (the default) the game starts flat when SteamVR is not running. Start SteamVR first, then the game. To have the game start SteamVR itself instead, set `"Start in VR"` to `"Always"`.
- "SteamVR is not running" (with `"Always"`): start SteamVR (PS VR2: start the PlayStation VR2 App). If SteamVR is not running when the game starts, the game starts it itself, like any VR game.
- "SteamVR sees the headset. Starting VR in a few seconds...": SteamVR has just started; VR waits a moment so SteamVR's own apps (Home, Room Setup) do not take it away.
- "SteamVR stopped VR for ULTRAKILL": another VR app started or SteamVR closed. Restart ULTRAKILL.
- "SteamVR is not answering": SteamVR is stuck, often on "Unexpected SteamVR Error" because the headset is not connected. Connect and turn on the headset, then restart SteamVR; the game keeps waiting.
- "SteamVR does not see a headset": turn the headset on. For PS VR2, start the PlayStation VR2 App and wait until it shows the headset as connected.
- "ULTRAKILL was updated (build ...)": the game build is not the one this release was tested on. The mod still starts, but some VR features may not work.
- "Some VR features do not work with this version of ULTRAKILL", "VRTRAKILL does not work with this version of ULTRAKILL", "could not set up VR in this version of ULTRAKILL": a game update changed something this release needs. Look for a newer one on the [releases page](https://github.com/NathanKneT/VRTRAKILL/releases/latest).
- "VRTRAKILL could not change some game files": close other programs that use the ULTRAKILL folder and start the game again. If it stays, check that the folder is not read-only and that the disk is not full.

VR starts by itself as soon as SteamVR sees the headset; you do not need to restart the game.

Other problems:

- Buttons do nothing: check that `BepInEx/LogOutput.log` says "VR buttons go to a virtual keyboard and mouse inside the game". If you turned on `Windows key presses`, click the ULTRAKILL window on your monitor so it has focus.
- Buttons act like an old layout: SteamVR > Settings > Controllers > Manage Controller Bindings > ULTRAKILL > Default.
- You want an action on another button: VR buttons are set in SteamVR, not in the game's Controls menu, which only listens to the keyboard, mouse and gamepad. SteamVR > Settings > Controllers > Manage Controller Bindings > ULTRAKILL > Custom > Edit. Actions with no button by default, like "Previous Weapon Variation", are in the list too.
- No movement with SteamVR's gamepad mode: that mode makes the controllers act as a gamepad, so the mod gets no VR input. Use the normal mode.
- Punches do not register: lower `Required speed to punch`, or set `Enable movement-based punching` to `false` to punch with the button alone.
- A hand drifts or flies away (PS VR2): the headset's cameras lost the controller. The mod keeps that hand near you until it is found again. If it happens often, see the tracking tips in [docs/HEADSETS.md](docs/HEADSETS.md#known-issues).
- You feel too tall or too short: stand or sit as you play and use "Recenter view" in the VR column of the pause menu (or press `H`), or change the height offset there.

### Reporting a bug

Open an [issue](../../issues/new/choose) with the mod and game versions, your headset and how it connects to the PC, and what happened. Attach these two logs, from the session where the problem happened:

- `BepInEx/LogOutput.log` in the game folder (in a mod manager: the profile folder).
- `%USERPROFILE%\AppData\LocalLow\Hakita\ULTRAKILL\Player.log`

## Updating

Double-click `INSTALL VRTRAKILL.bat` from the new full zip, extract the new zip over the old install, or update in your mod manager. Your settings are kept, except when a mod manager updates from 2.0.5 or older (see [thunderstore/README.md](thunderstore/README.md#settings)). Files from older versions can stay. If SteamVR keeps an old layout, pick the default layout again (see [Controls](#controls)).

Once per game start, the mod asks GitHub whether a newer VRTRAKILL release exists and shows a notice in the main menu if so. It sends one plain request with no personal data, and downloads nothing unless you set `"Auto update"` to `"Download"`; `"Off"` turns the check off. What the check sends and how a signed update is installed are in [docs/UPDATER.md](docs/UPDATER.md). The Thunderstore version has no update check at all: the mod manager updates it.

## VR or flat

You do not need to uninstall the mod to play on the monitor. `"Start in VR"` in `VRTRAKILL_Config.json` decides, when the game starts:

| `"Start in VR"` | The game starts |
|---|---|
| `"Auto"` (default) | in VR when SteamVR is running (started first, or the game launched from inside VR); flat otherwise, with a short notice at the top of the screen |
| `"Always"` | in VR every time: it starts SteamVR itself if needed and waits for the headset (the behavior before 2.0.0) |
| `"Never"` | flat every time |

A flat start applies nothing of the mod: no patches and no SteamVR, as if it were not installed (`BepInEx/LogOutput.log` says which way it went). The game's launch options win over the setting: `--novr` always starts flat and `--vr` always starts in VR (in Steam: right-click ULTRAKILL > Properties > General > Launch options).

## Uninstall

In one click: double-click `UNINSTALL VRTRAKILL.bat` from the full zip and answer Y. It removes the mod and its settings, puts back the game's original `globalgamemanagers` (while it is still the one the mod patched), and removes BepInEx only if no other mod uses it.

By hand:

1. Close ULTRAKILL.
2. If no other mods use BepInEx, delete the `BepInEx` folder and the doorstop files `winhttp.dll`, `doorstop_config.ini` and `.doorstop_version` from the game folder. If you have other BepInEx mods, keep those and delete only `BepInEx/plugins/VRTRAKILL/`, this mod's settings `BepInEx/config/VRTRAKILL_Config.json` and its three files in `BepInEx/patchers/` (`VRPatcher.dll`, `AssetsTools.NET.dll`, `classdata.tpk`). Also delete `BepInEx/VRTRAKILL_update/` if it exists.
3. In Steam, right-click ULTRAKILL > Properties > Installed Files > Verify integrity of game files. This restores the original `globalgamemanagers`, which turns VR off.

The other files the zip added under `ULTRAKILL_Data` can stay. Only the mod starts OpenVR, so without it they are not used. For a mod manager install, see [thunderstore/README.md](thunderstore/README.md#uninstall).

## Building from source

You need a .NET SDK (7.0.400 or later) and ULTRAKILL build 22957324 with BepInEx 5.4.23.5 installed. The game's DLLs are not in this repository; the build reads them from your game folder.

```
pwsh tools/setup-dev.ps1 -ULTRAKILLDir "<game folder>"
dotnet build VRTRAKILL.sln -c Release -p:ULTRAKILLDir="<game folder>"
```

Setup, testing in the game, the in-game test hooks, the left-handed layout generator and packaging are in [docs/BUILDING.md](docs/BUILDING.md).

## AI use

Version 2.0 was made with the help of an AI assistant: Anthropic's Claude wrote and refactored much of the new code, the tests and the documentation, under the maintainer's direction. The changes were reviewed and tested in game, with automated in-game checks and by playing with a PS VR2. The code of earlier versions comes from the authors listed under Credits. As Thunderstore asks of mods made with AI, the mod's DLLs also say so in their assembly metadata (`AI_Assisted_Creation`, `AI_Model_Vendor`).

## Credits

- whateverusername0 created VRTRAKILL ([original repo](https://github.com/whateverusername0/VRTRAKILL)). The original README put development on indefinite hold and pointed players to forks for newer game versions. This is one of those forks.
- Squaresweets (Matthew Collier) made the [VRTRAKILL_FRAUD](https://github.com/Squaresweets/VRTRAKILL_FRAUD) fork. This version builds on it.
- Guillaume-Lechevallier: thank you for your [VRTRAKILL_FRAUD fork](https://github.com/Guillaume-Lechevallier/VRTRAKILL_FRAUD), which did the groundwork for the current game build (the Unity 2022.3 VRPatcher, the OpenVR start-up and the portal overlay). Our weapon wheel, desktop view, 4-S and Clash camera, late HUD conversion and opt-in VR body are based on your work, and your notes pointed us at the shop preview problem.
- Graze, Rokic, Party Wumpus and NavaShield contributed to the original mod.
- Raicuparta: the globalgamemanagers patcher approach comes from Two Forks VR (MIT).
- BnuuySolutions: the [PSVR2 Toolkit](https://github.com/BnuuySolutions/PSVR2Toolkit) (MIT) opens the PS VR2 Sense adaptive triggers and the headset's eye tracking on PC; the mod sends its trigger effects to it and reads the gaze from it.
- Motaweh updated the mod for build 22957324 (1.0.x).
- NathanKneT made version 2.0.0: the fixes for the problems players reported most, buttons inside the game, controller layouts and button prompts, left-handed play, controller feedback, settings in the headset and the comfort vignette, comfort presets, PS VR2 adaptive triggers and eye-aimed parries, the streamer view, the VR-or-flat start and the one-click installer.

## License

AGPL-3.0. See [LICENSE.md](LICENSE.md). Modified by Motaweh and NathanKneT, 2026.

Third-party files (BepInEx, UnityDoorstop, SteamVR plugin, OpenVR, Unity XR packages, AssetsTools.NET, Newtonsoft.Json and others) keep their own licenses. See [THIRD_PARTY_NOTICES.md](THIRD_PARTY_NOTICES.md).

This is a fan project. It is not made by or connected to New Blood. You need your own copy of ULTRAKILL.
