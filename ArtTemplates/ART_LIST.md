# Last Orders – Piskel art list

Every sprite in the game is drawn by you in Piskel. The game loads each PNG automatically when it's in the right folder with the right name. Until then it shows a plain placeholder, so you can draw in any order and press Play to check after each one.

## How to use these files

1. **Palette:** in Piskel, open the palette menu (right side) ▸ **Import** ▸ `LastOrders_palette.gpl`. These are your CA1 colours plus Irish green, Irish orange, stone and fire.
2. **Start a sprite:** in Piskel, choose **Open** ▸ pick a template from this folder. Each one is an empty canvas at the correct size.
3. **Export:** go to Export ▸ PNG ▸ *Download PNG*, and keep the file name the same as the template.
4. **Save into the project:**
   - Character, tile and UI sprites go in `Assets/LastOrders/Resources/Sprites/`
   - Decorations go in `Assets/LastOrders/Resources/Sprites/Decor/`
   - Exports at 1× or 4× both work. The game scales them to fit.
5. **Background:** keep it **transparent** unless the notes below say otherwise.

Take a screenshot of Piskel while you draw each one. Screenshots like that are good evidence for your submission document.

---

## 1. Already drawn in CA1 (reuse your asset pack)

| File | Size | Notes |
|---|---|---|
| `pint.png` | 16×16 | The player |
| `bar_top.png` | 16×16 | Counter tile. Left and right edges must tile seamlessly |
| `wall.png` | 16×16 | Wall tile. Also used, tinted, for room colours until you draw the room walls |
| `puddle.png` | 16×16 | A spill sitting on top of a counter. Draw it in the top few rows only |
| `water.png` | 16×16 | Floor water |
| `customer_1.png`, `customer_2.png`, `customer_3.png` | 16×16 | Customer 3 is the goal. Make it the most eye-catching (gold) |

## 2. Needed for the game (draw these first)

| File | Size | What to draw |
|---|---|---|
| `star.png` | 16×16 | A simple five-point star in **white** or very light cream. The game colours it gold or dark, so keep it light. Used on the side panel and result screen |

## 3. Recommended (these make the biggest visual difference)

| File | Size | What to draw |
|---|---|---|
| `customer_1_served.png` | 16×16 | Customer 1 smiling and holding a pint. Shown after they're served and on the side panel |
| `customer_2_served.png` | 16×16 | Same for customer 2 |
| `customer_3_served.png` | 16×16 | Same for customer 3 |
| `bubble.png` | 16×16 | A speech bubble with a tiny pint inside and a small tail at the bottom. Draw it in **white or cream**, because the game tints it gold for the goal customer |
| `stone.png` | 16×16 | Stone wall for the solid outer walls of the pub. Must tile on all four sides. Keep it dark and low contrast |
| `wainscot.png` | 16×16 | Dark wood panelling, shown just above each counter. Must tile left and right |

## 4. The three rooms (optional)

If you skip these, the game tints `wall.png` red, green and brown instead. All of them must tile on all four sides. Keep them **dark and quiet** so the pint and counters stand out.

| File | Size | Room | Idea |
|---|---|---|---|
| `wall_snug.png` | 16×16 | The Snug (bottom third) | Deep red wallpaper with a very subtle pattern |
| `wall_lounge.png` | 16×16 | The Lounge (middle) | Dark green wallpaper |
| `wall_bar.png` | 16×16 | The Main Bar (top) | Dark brown wood boards |

## 5. Decorations (optional, in the `Decor` folder)

The game places **at most 3 per room**: 1 big piece and 2 small ones, all different and spaced at least 5 tiles apart. It draws them at 55% opacity so they stay in the background. Only decorations you've drawn are used, so you can draw a few or all of them.

| File | Size | Room | Idea |
|---|---|---|---|
| `fireplace.png` | 48×48 | Snug (big, stands on a counter) | Stone fireplace with a wooden mantel and a turf fire |
| `booth.png` | 48×32 | Snug (big, stands on a counter) | High-backed wooden booth with red cushions and a small table |
| `stained_glass.png` | 32×32 | Snug / Lounge | Arched window with green, gold and red panes |
| `irish_flag.png` | 32×16 | Lounge | Tricolour on a short pole: green, white, orange (colours are in the palette) |
| `bodhran.png` | 16×16 | Lounge | Round frame drum with a simple Celtic knot |
| `fiddle.png` | 16×16 | Lounge | Fiddle hanging on the wall |
| `back_bar.png` | 64×48 | Main Bar (big, stands on a counter) | Shelves of bottles either side of a gold-framed mirror, with a cabinet below |
| `harp.png` | 16×16 | Main Bar | Gold harp emblem |
| `clock.png` | 16×16 | Snug / Main Bar | Pub clock showing five to eleven (last orders!) |
| `lamp.png` | 16×16 | Any | Green hanging lamp with a warm bulb |

**Tip:** for the big pieces, draw at 16 pixels per tile. A 3×3-tile fireplace is 48×48, which matches the pixel size of your tiles. Use 1–2 shades per colour, and avoid fine detail that turns to noise at game size.

## 6. Main menu background (optional)

| File | Size | What to draw |
|---|---|---|
| `menu_background.png` | 320×180 | The pub's shopfront at night: green front, gold sign (leave the middle clear, because the game writes LAST ORDERS and the buttons on top), glowing windows and a red door. This one is **not** transparent. If you skip it, the pub interior pans behind the menu |

---

## Not art, but still needed

- **Fonts** go in `Resources/Fonts/`. Download Press Start 2P and Pixelify Sans from Google Fonts.
- **Audio** goes in `Resources/Audio/`, from the approved sources: music by Kevin MacLeod (Incompetech), and launch, land, splash, serve, win and click sounds from Pixabay. Credit them in `Resources/Text/credits.txt`.

## Suggested order (about 4–6 hours in total)

1. `star`, then press Play to check
2. The three `customer_X_served` sprites and `bubble`
3. `stone`, `wainscot`, then the three room walls
4. One decoration per room: `fireplace`, `irish_flag`, `back_bar`
5. The rest of the decorations and `menu_background`, if you have time
