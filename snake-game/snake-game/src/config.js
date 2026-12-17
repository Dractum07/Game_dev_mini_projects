// Everything you can tweak lives here.
const CONFIG = {
  CELL: 28,             // size of one grid cell in pixels
  COLS: 25,             // field width in cells
  ROWS: 18,             // field height in cells
  HUD: 56,              // height of the score bar at the top
  START_LENGTH: 3,

  BASE_DELAY: 140,      // ms between moves (lower = faster)
  MIN_DELAY: 70,        // fastest the game can get
  SPEEDUP_EVERY: 3,     // speed up after this many foods
  SPEEDUP_STEP: 6,      // ms removed from the delay each time

  RIVAL: true,          // set to false for the pure assignment Snake (no bot)
  RIVAL_DELAY: 170,     // rival move delay in ms
  RIVAL_MAX_LENGTH: 12,
  POISON_LIFETIME: 6000,
  POISON_SLOW: 2.2,     // rival moves this many times slower on poison

  COLORS: {
    field: 0x101923, grid: 0x172433, food: 0xff5252,
    poison: 0xa55eea, rival: 0xffa726, rivalHead: 0xffcc80
  }
};
CONFIG.WIDTH = CONFIG.COLS * CONFIG.CELL;
CONFIG.HEIGHT = CONFIG.ROWS * CONFIG.CELL + CONFIG.HUD;
