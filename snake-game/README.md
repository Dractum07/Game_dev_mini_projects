# Snake Game

A Snake game that runs in your web browser. It is built with JavaScript and the Phaser 3 game library. You steer a snake, eat food to grow, and try not to hit the walls or another snake. A rival snake also plays on the board.

You can pick a snake before you start:

- **Classic** - no special power.
- **Viper** - leaves poison behind it. The rival moves slowly on poison.
- **Racer** - can dash at double speed for a short time.

Glowing **"?" orbs** appear sometimes. Touch one to get a random bonus, such as more speed, double score, a shield, or extra food.

## How to run

The game is inside the inner `snake-game` folder.

1. Open `snake-game/index.html` in a browser (Chrome or Edge works well).
2. You need an internet connection, because Phaser is loaded from the web.

If the browser blocks something, start a small local server instead:

```
cd snake-game
python -m http.server 8000
```

Then open http://localhost:8000 in your browser.

## Controls

| Key | What it does |
|-----|--------------|
| Arrow keys or W A S D | Turn the snake |
| Space | Use your snake's power (Viper / Racer) |
| Left / Right (A / D) in the menu | Choose a snake |
| Enter | Start, or play again |
| M | Back to the menu (on the game over screen) |

## Project files

- `snake-game/index.html` - the page that loads the game
- `snake-game/src/scenes/` - menu, game and game over screens
- `snake-game/src/entities/` - the snake and the food
- `snake-game/src/systems/MagicOrbs.js` - the bonus orbs
- `snake-game/src/data/snakeTypes.js` - the snake types and their powers
- `snake-game/src/config.js` - game settings you can change
- `snake-game/SnakeUnite_Report_03.docx` - the assignment report
