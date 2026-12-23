# Settings

Pause the game in the headset. A **VR** column next to the pause menu changes the main settings at once and saves them: a comfort preset, the streamer view, turn mode (smooth, or snap 30, 45 or 90 degrees), turn speed, UI size, comfort vignette, screen flashes, smooth or instant gravity changes, HUD on the wrist or floating, rumble strength, height offset, recenter view, adaptive triggers, fingers, punch by swing or by button, left handed (takes effect after a restart), and the cheat menu (CHEATS: the sandbox tools and the other cheats, which the game opens with keyboard keys). Point the laser at a button and pull the trigger to move to the next value.

**COMFORT** sets several settings at once. Start with **BEGINNER** if you are new to VR or fast games make you sick, and move up when you feel ready:

| Preset | Turning | Comfort vignette | Screen flashes | Weapon charge shake |
|---|---|---|---|---|
| BEGINNER | snap 45° | on (0.95) | off | none |
| STANDARD (default) | smooth 300°/s | off | reduced | a tenth |
| ULTRAKILL | smooth 360°/s | off | full | the game's |

Changing one of these settings yourself shows CUSTOM. Movement and jump speed are never changed by a preset.

![The comfort vignette darkens the edge of the view while moving fast](images/comfort-vignette.jpg)

All settings are in `BepInEx/config/VRTRAKILL_Config.json`. The mod makes the file at its first start, and moves a settings file from 2.0.5 or older there by itself (in a mod manager, [copy it first](../thunderstore/README.md#settings)). If it cannot read the file, it starts with the default settings and keeps yours as `VRTRAKILL_Config.json.bak` when you change a setting in the headset. Close the game before you edit the file. The ones players ask about most:

| Setting | Default | What it does |
|---|---|---|
| `Start in VR` | `"Auto"` | `"Auto"`: VR when SteamVR is running as the game starts, flat otherwise. `"Always"`: VR every time (the game starts SteamVR). `"Never"`: flat. See [VR or flat](../README.md#vr-or-flat). |
| `Movement multiplier` | `1.0` | Walk speed. 1 is the game's speed. Lower it if fast movement makes you sick; jumps are not affected. |
| `Jump multiplier` | `1.0` | Jump and wall jump power. Below 1 some jumps in the levels cannot be made. |
| `Auto height` | `true` | At the start of each level, your head is put at the game's own eye height, whatever your real height, seated or standing. Crouching and leaning stay real. Press `H` ("Recalibrate height" in the keybinds) to measure again while you play. `false` uses your real height above the floor. |
| `Height offset (meters)` | `0.0` | Moves the view and the hands up (positive) or down (negative), on top of auto height. `BepInEx/LogOutput.log` prints your eye height at the first level. |
| `Enable movement-based punching` | `true` | `true`: hold punch and swing your fist. `false`: the punch button alone punches, like the flat game. |
| `Movement gestures` | all `false` | Optional gestures; every move stays on its button too. GESTURES in the VR column turns all three on or off. `Slam with fists`: in the air, drive both fists down (faster than `Slam fist speed`, 2 m/s) for a ground slam; keep them low after landing for the power slam. `Pull the whiplash by yanking`: once the whiplash has caught something, pull your arm hand back toward you (faster than `Yank speed`, 1.5 m/s) and it pulls, even with the button still held. `Slide by crouching`: crouch for real (`Crouch depth`, 30 cm below standing) to slide, stand up to stop; off when playing seated. |
| `Required speed to punch` | `4.0` | Twice the hand speed in m/s that a swing needs (4 = 2 m/s). Lower it if punches do not register. |
| `Coin follows the throw` | `true` | A coin (Marksman revolver) leaves your arm hand, and one tossed while your arm hand makes a throwing move flies along the throw, harder for a harder throw. A still hand tosses it as the game does. |
| `Parry aim` | `"Eyes"` | Where a parried projectile, cannonball or nail goes. `"Eyes"`: where your eyes look, on PS VR2 with the PSVR2 Toolkit; elsewhere, or when the eyes are not tracked, where your head looks. `"Head"`: where your head looks, like the flat game's camera. An enemy within half a metre of that line is hit. `"Hand"`: along your arm hand. The game's auto-aim still applies on top. |
| `Snap turning` / `Smooth turning speed` | `false` / `300` | Snap or smooth turning on the right stick. |
| `HUD on wrist` | `true` | Health, stamina and the weapon panel sit on your arm-hand forearm, facing you, like a watch. `false` brings back the panel floating low in the view. |
| `UI Size (from 0 to 0.1)` | `0.04` | Size of the menus and the floating HUD: 0.04 spans about 56 degrees of your view. Raise it for bigger text, lower it if the edges are hard to read. "UI size" in the VR column changes it in the headset. |
| `Whiplash aim marker` | `true` | A small blue marker ahead of the arm hand where the whiplash will go, while it is ready to throw. |
| `Left handed` | `false` | Puts the guns in the left hand and the arm in the right hand, and mirrors the buttons (see [Controls](../README.md#controls)). Takes effect the next time VR starts. A layout you made yourself in SteamVR's binding screen still wins; pick the default there to get the mirrored one. |
| `Comfort vignette` | `false` | Darkens the edge of the view while you move fast, dash, slam, fall fast, get launched, or turn with the stick. Turn it on if the game makes you feel sick. `Comfort vignette strength` (0 to 1, default 0.85) sets how dark. |
| `Screen flashes` | `"Reduced"` | The white flash of a parry and the red flash of damage cover the whole view in VR. `"Reduced"` keeps them faint, `"Off"` hides them, `"Full"` shows them as the game draws them. `"Reduced"` and `"Off"` also soften explosions: no white first frame, a fainter sphere, half the light. Fades to black are not changed. |
| `Low health warning` | `true` | Below 30 health, both hands feel a heartbeat that quickens near death, and the edge of the view glows dark red with each beat (not with `"Screen flashes"` off). |
| `Weapon charge shake` | `0.1` | How much of the game's shake a charging weapon keeps, from 0 (steady) to 1 (the game's). The full shake moves the gun up to 2 cm every frame, a rattle in your hand in VR. |
| `Smooth gravity changes` | `false` | `false`: a gravity change, or a portal that turns you over, turns the view over at once. `true`: it turns over smoothly in about half a second, the view turning around your head while your head glides to its new place; `Smooth gravity time (seconds)` (default 0.5) sets about how long. Checkpoints and teleports stay instant. GRAVITY in the VR column switches it. Your body and movement take the new gravity at once either way; the view and your hands ease into it. |
| `Rumble strength` | `1.0` | Scales all controller vibration, from 0 to 2. The game's own rumble setting still applies on top. |
| `Hit and kill rumble` / `Damage rumble` / `Menu rumble` | `true` | The tick when your shot or punch lands, the crack and knock of a parry, and the knock on a kill; the thud when you get hurt; the tick when the menu laser reaches or presses a button. |
| `Parry warning` | `true` | A tick in the arm hand when an enemy projectile you can parry comes within reach of the punch (Feedbacker only): punch now. |
| `Adaptive triggers` | `true` | PS VR2 only, with the PSVR2 Toolkit installed: the gun trigger's resistance follows the weapon and its state (heavier while charging, a hum when charged, stiff while it cannot fire), and the punch trigger the fist. Menus, the shop and pause free both triggers. Without the Toolkit nothing happens. On PS VR2, R2 and L2 act at three quarters of their travel, just past each break, with or without the Toolkit. |
| `Finger tracking` | `false` | The arm hand's fingers follow yours, from the controller's finger sensors. "Fingers" in the VR column switches it at once. |
| `Windows key presses` | `false` | `false`: the VR buttons press a keyboard and mouse that exist only inside the game. `true`: real Windows key presses, like 1.0.x, which need the ULTRAKILL window in front. Use it only if a button does nothing with `false`, and report it. |
| `Mirror fix for VR eyes` | `true` | Draws what mirrors show for each eye's own field of view. The game's mirrors assume a monitor camera, so in a headset each eye saw the reflection in a different place. `false` gives the game's own mirrors back. |
| `Streamer view` › `On` | `false` | What the monitor shows. `false`: the headset mirror (one eye, it moves with every head movement). `true`: the streamer view, a camera at the middle of your eyes with smoothed head turns and a level horizon, made for recording and streaming. `T` ("Toggle streamer view", with the game window in front) or STREAMER VIEW in the VR column switches it. |
| `Field of view (horizontal degrees)` / `Turn smoothing` / `Level horizon (0 to 1)` | `90` / `"Medium"` / `1.0` | The streamer view's field of view; how much head turns are smoothed (`"Off"`, `"Low"`, `"Medium"`, `"High"`; fast turns are always smoothed less, so a quick look stays readable); how level the horizon stays (1 always level, 0 rolls with your head). |
| `Frame rate (0 = headset rate)` / `Height in pixels` | `60` / `1080` | How often the streamer view is drawn and how big: 60 is every second frame on a 120 Hz headset (on 90 Hz, 45 or 90 divide evenly). A picture of 1080 is 1920x1080, letterboxed to the window. Lower values cost the headset less. |
| `HUD` / `Overlay` | `"Medium"` / `"Always"` | Drawn on the streamer view only, never in the headset. `HUD`: health, stamina, the weapon in hand, and the style rank with its freshness and bonus list (`"Off"`, `"Small"`, `"Medium"`, `"Large"`), since in VR they sit on your wrist and at the edge of your view; the game's floating style panel is then left out of the streamer picture. `Overlay` (OVERLAY in the VR column): `"Always"` shows where your eyes look (PS VR2 with the PSVR2 Toolkit), the path of each eye-aimed parry, the parry warning and what the triggers feel like when it changes (R2 CHARGE 2/4, READY, LOCKED); `"Parries"` only around parries; `"Off"` nothing. `Headset comparison` (`Y` or COMPARE in the VR column): `"Corner"` or `"Side by side"` shows the raw headset view next to the streamer view, for videos. |

When you update from an older version, the mod changes the old defaults in your file once (movement multiplier 0.575 to 1.0, punch speed 7.5 to 4.0) and adds the new settings. Values you changed yourself are kept.
