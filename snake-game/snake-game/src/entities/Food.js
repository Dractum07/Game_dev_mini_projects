class Food {
  constructor() { this.pos = { x: 0, y: 0 }; }

  // isBlocked(x, y) tells us which cells are taken. Food only lands on empty cells.
  respawn(isBlocked) {
    const free = [];
    for (let x = 0; x < CONFIG.COLS; x++)
      for (let y = 0; y < CONFIG.ROWS; y++)
        if (!isBlocked(x, y)) free.push({ x, y });
    if (!free.length) return false;          // board is full
    this.pos = free[Math.floor(Math.random() * free.length)];
    return true;
  }
}
