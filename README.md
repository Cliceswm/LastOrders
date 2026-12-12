# Last Orders – Unity prototype (CA2)

**Last Orders** is a 2D one-button game set in a tall Irish pub. You play as a pint of Guinness and have to get from the bottom of the pub up to the last customer at the top, in as few attempts as you can.

Made for CA2 – Build a 2D Game Prototype, Dorset College Dublin.
Theme: **One Button, Big Challenge**.

| | |
| --- | --- |
| Student | Watson Luiz Rodrigues Melo (75428) |
| Lecturer | Seamus Hickey |
| Engine | Unity 6 (6000.6.2f1) |
| Platform | Windows |

## How to play

Press on the pint, drag back to aim, and let go to launch it. The longer the drag, the stronger the launch. A line of dots shows where it will go.

- The pint can only be launched when it is resting on a surface.
- **Bar tops** are solid, so the pint lands on them.
- **Puddles** are slippery, so the pint slides further.
- **Side walls** are bouncy, so you can bank a shot off a wall to climb higher.
- **Customers** are checkpoints. Reach one and it becomes your new respawn point.
- Fall into the **water** on the floor and the pint goes back to the last customer you served.
- Every launch is one attempt, even if it fails. There is no game over.
- Serve the last customer at the top to finish the order.

### Controls

| Input | Action |
| --- | --- |
| Drag back on the pint and release | Aim and launch |
| Mouse wheel | Look around the pub |
| R | Restart the order |
| Esc | Pause |
| M | Mute |

### Orders and scoring

| Order | Name | Par |
| --- | --- | --- |
| No. 001 | The Snug | 8 |
| No. 002 | The Lounge | 11 |
| No. 003 | Last Call | 14 |

Finish at or under par for 3 stars, up to 5 attempts over par for 2 stars, and anything more for 1 star. Your best result for each order is saved.

## Download and play

1. Download the Windows build (see **Releases** on the right of this page).
2. Unzip it.
3. Run `LastOrders.exe`.

## Open the project in Unity

1. Clone or download this repository.
2. In Unity Hub, click **Add ▸ Add project from disk** and choose the folder that contains `Assets`, `Packages` and `ProjectSettings`.
3. Open it with Unity **6000.6.2f1**. The first open takes a few minutes.
4. Unity creates the scene `Assets/LastOrders/Scenes/LastOrders.unity` automatically. If it doesn't, click **Last Orders ▸ Set Up Game Scene**.
5. Press **Play**.

To make a Windows build, click **Last Orders ▸ Build Windows**. The build goes in `Builds/Windows`.

## Project structure

| Folder | What's in it |
| --- | --- |
| `Assets/LastOrders/Scripts` | Game scripts: the pint and its collision, level building, customers, camera, menus, audio and saving |
| `Assets/LastOrders/Editor` | Scene setup and the one-click Windows build |
| `Assets/LastOrders/Resources/Levels` | The three levels as text maps |
| `Assets/LastOrders/Resources/Sprites` | All the sprites (decorations in `Decor`) |
| `Assets/LastOrders/Resources/Audio` | Music and sound effects |
| `ArtTemplates` | Piskel files for the sprites and the CA1 colour palette |

### Editing a level

Each level is a text file in `Resources/Levels`. Each character is one tile:

| Character | Tile |
| --- | --- |
| `X` | Wall |
| `#` | Bar top |
| `~` | Puddle |
| `W` | Water |
| `S` | Start |
| `1`–`9` | Customers (the highest number is the goal) |
| `.` | Open space |
| `-` | Outside the pub |

## Credits

- **Pixel art:** Watson Melo, made in Piskel
- **Music:** "Achaidh Cheide" by Kevin MacLeod ([incompetech.com](https://incompetech.com)), licensed under [CC BY 4.0](https://creativecommons.org/licenses/by/4.0/)
- **Sound effects** ([Pixabay](https://pixabay.com/sound-effects/)): "Fast Swoosh" and "Level Complete" by Universfield, "Empty Glass Table Foley Slide 9" by floraphonic, "Tiny Splash" and "Glass Clink" by freesound_community, "UI Click Wooden" by Chisper
- **Inspiration:** the drag-and-release climbing idea comes from the browser game Kinda Hard Golf
