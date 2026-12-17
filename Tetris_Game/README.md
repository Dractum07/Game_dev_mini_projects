# Tetris Game

A Tetris game made in Unity (2D). Blocks fall from the top. Move and turn them to fill complete rows. A full row disappears and gives you points. If the blocks reach the top, the game is over.

Besides normal Tetris, this version has a few extra powers: **Morph**, **Chrono** (slow time) and **Tidal Blast**.

## How to run

1. Install **Unity 6000.3.19f1** (Unity Hub will offer it when you open the project).
2. In Unity Hub, click **Add** and pick this `Tetris_Game` folder.
3. Open the scene `Assets/Scenes/Tetris.unity`.
4. Press the **Play** button.

## Controls

| Key | What it does |
|-----|--------------|
| Left / Right arrow or A / D | Move the piece sideways |
| Down arrow or S | Make the piece fall faster |
| Up arrow, W or X | Turn the piece clockwise |
| Z | Turn the piece the other way |
| Space | Drop the piece to the bottom at once (also starts the game) |
| Q / E | Morph: change the falling piece into the previous / next shape |
| Hold Shift | Chrono: slow down time (uses up your Flow bar) |
| C | Tidal Blast: clears the bottom rows |
| P | Pause |
| R | Restart |
| M | Mute / unmute sound |

## Project files

- `Assets/Scripts/GameController.cs` - the main game rules and input
- `Assets/Scripts/GridView.cs` - draws the board
- `Assets/Scripts/TetrominoDefs.cs` - the shapes of the blocks
- `Assets/Scripts/Fx.cs`, `Sfx.cs`, `UiKit.cs` - effects, sound and menus
- `Word/` - the assignment report
