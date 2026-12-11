# Last Orders – Unity prototype (CA2)

The game is fully scripted. You add a Unity project, your own art and audio, then build. The game runs even before your art is in: missing sprites show as plain grey-box placeholders, and the Console lists each file you still need to add.

## 1. Open the project (about 5 minutes)

This folder is a complete Unity project for editor **6000.6.2f1**.

1. Unzip it somewhere **outside OneDrive**, for example `C:\Users\watso\LastOrders`.
2. In Unity Hub, click **Add ▸ Add project from disk** and select the `LastOrders` folder. That's the folder that directly contains `Assets`, `Packages` and `ProjectSettings`.
3. Open it. The first open takes a few minutes while Unity creates its Library folder.
4. Unity then sets everything up for you. It creates the scene `Assets/LastOrders/Scenes/LastOrders.unity`, adds it to Build Settings, and sets the window to 1280×720 with the name "Last Orders".
5. Press **Play**.

> If the scene isn't created for some reason, click **Last Orders ▸ Set Up Game Scene** in the top menu.

## 2. Add your own art (required for marks: "fully user created assets")

Open **`ArtTemplates/ART_LIST.md`**. It lists every sprite the game uses, with its size, file name and what to draw. `ArtTemplates/` also has an empty Piskel file for each new sprite at the correct size, and your CA1 palette (`LastOrders_palette.gpl`) to import into Piskel.

Each sprite you export into `Assets/LastOrders/Resources/Sprites/` (decorations go in `Sprites/Decor/`) appears in the game automatically. Anything missing shows as a placeholder, or is skipped if it's a decoration.

Fonts go in `Resources/Fonts/` (Press Start 2P and Pixelify Sans). Audio goes in `Resources/Audio/`: `music`, `launch`, `land`, `splash`, `serve`, `win` and `click`, from Incompetech and Pixabay. Credit them in `Resources/Text/credits.txt`.

## 3. How the game is built

| Script | What it does |
|---|---|
| `GameRoot` | Runs the menus, How to Play, order select, credits, pause and result screens, scoring, saving, the speech bubble over the next customer, and the room-name pop-ups. Kept deliberately minimal: the side panel only shows the order, live stars, attempts with par, and customers served. |
| `Pint` | The one-button mechanic, plus its own grid collision: the hitbox matches the glass, movement goes in small steps (so it never passes through counters), it slides past corners it clips, steps up onto ledges it just reaches, and settles exactly on surfaces. Press **H** to show the hitbox. |
| `LevelBuilder` / `LevelData` | Builds each level from a text map in `Resources/Levels`, and splits it into three rooms: The Snug, The Lounge and The Main Bar. |
| `DecorPlacer` | Puts at most 3 decorations in each room (1 big, 2 small, all different, at least 5 tiles apart), faded so they never compete with the gameplay. |
| `Customer` | Checkpoints and the goal (the last customer). Switches to a "served" sprite when reached. |
| `CameraRig` | Fits the pub's width to the screen, plays a fly-down intro that shows the goal, follows the pint, and lets you look around with the mouse wheel. |
| `AudioManager`, `SaveData`, `UIFactory`, `Palette`, `PlayerInput` | Audio, PlayerPrefs saving, UI built from the CA1 palette and fonts, and input that works with either Input System. |

**Controls:** drag back and release to launch. Mouse wheel looks around, **R** restarts, **Esc** pauses, **M** mutes and **H** shows the hitbox.

**Levels:** there are three orders. No. 001 *The Snug* (par 8), No. 002 *The Lounge* (par 11) and No. 003 *Last Call* (par 14). A simulation of the game's physics checked that each order can be finished and has no spots where the pint gets stuck. With perfect aim the fewest shots are 5, 8 and 8. Expect about 2–4 minutes per order for a new player, which comfortably passes the 5-minute minimum.

**Editing levels:** open a `.txt` file in `Resources/Levels` and edit the grid. Key: `X` wall, `#` bar top, `~` puddle, `W` water, `S` start, `1`–`9` customers (the highest number is the goal), `.` open space, `-` outside the pub. To add an order, add another file such as `order_004.txt`.

**Tuning for playtesting:** change the constants at the top of `Pint.cs` (`MaxSpeed`, `Gravity`, `MaxDragPixels`, `Bounce`, `CornerSlide`, `StepUp`) and each level's `par:` line. Record every change in your playtest notes, because these changes are your evidence of iteration.

**Menu tool:** **Last Orders ▸ Reset Saved Progress** clears bests and unlocks, which is useful before a playtest session.

## 4. Build and host

- **Windows:** File ▸ Build Profiles (Build Settings) ▸ Windows ▸ Build. Zip the output folder.
- **Web:** switch the platform to Web/WebGL ▸ Build, then upload the folder as a zip to itch.io as an HTML5 project. If the page shows a decompression error, set Player Settings ▸ Publishing ▸ Compression Format to *Disabled*.
- **Project:** put it on GitHub with Unity's standard `.gitignore` (included here). Make sure the repository is public, or shared with your lecturer.

## Troubleshooting

- **Sprites look black:** this only happens if you switched the project to URP. Add a 2D light with GameObject ▸ Light ▸ Global Light 2D.
- **Input errors in the Console:** Edit ▸ Project Settings ▸ Player ▸ Active Input Handling. "Both", "New" and "Old" are all supported. Restart Unity after changing it.
- **The pint feels too strong or too weak:** change `MaxSpeed` or `MaxDragPixels` in `Pint.cs`.
