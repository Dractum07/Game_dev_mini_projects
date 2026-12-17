# FPS Game

A first-person shooter made in Unity. You walk around, shoot enemies with a gun, and pick up gun attachments. Enemies patrol, chase and attack you.

This project was also made to practise **design patterns** in code:

- **Command pattern** - every player action (move, jump, shoot, reload...) is a separate command, so actions can be undone.
- **Decorator pattern** - gun attachments (scope, silencer, bigger magazine, rapid fire, damage boost) add to the gun's stats.
- **State pattern** - enemies switch between Idle, Patrol, Chase and Attack, and the game switches between playing and game over.

## How to run

1. Install **Unity 6000.3.19f1** (Unity Hub will offer it when you open the project).
2. In Unity Hub, click **Add** and pick this `FPS GAME` folder.
3. Open the scene `Assets/Scenes/GameScene.unity`.
4. Press the **Play** button.

## Controls

| Key / Mouse | What it does |
|-------------|--------------|
| W A S D | Move |
| Mouse | Look around |
| Space | Jump |
| Left mouse button | Shoot |
| Right mouse button | Aim |
| R | Reload |
| E | Pick up an item |
| Q | Drop an item |
| 1 / 2 / 3 / 4 / 5 | Turn on or off: scope / silencer / extended magazine / rapid fire / damage boost |
| Z | Undo the last action |
| P or Esc | Pause |

## Project files

- `Assets/Scripts/` - gun, bullets, enemies, audio and UI
- `Assets/Scripts/Patterns/Command/` - the player action commands
- `Assets/Scripts/Patterns/Decorator/` - the gun attachments
- `Assets/Scripts/Patterns/State/` - enemy and game states
- `Assets/Input/PlayerInput.inputactions` - the key bindings
- `Assets/Scenes/GameScene.unity` - the main level
- `Assets/LowPolyWeapons_LITE/` - the gun models (a third-party asset pack)
