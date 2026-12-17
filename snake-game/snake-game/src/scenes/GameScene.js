class GameScene extends Phaser.Scene {
  constructor() { super('GameScene'); }

  init(data) {
    this.typeKey = (data && data.typeKey) || 'classic';
    this.type = SNAKE_TYPES[this.typeKey];
  }

  create() {
    const C = CONFIG;
    this.over = false;
    this.now = 0;
    this.score = 0;
    this.eaten = 0;                         // food eaten (speed-up uses this, not score, because of Double Score)
    this.rivalScore = 0;
    this.best = this.loadBest();
    this.delay = C.BASE_DELAY;
    this.acc = 0;
    this.rivalAcc = 0;
    this.poison = [];                       // {x, y, expires}
    this.ability = { activeUntil: 0, readyAt: 0 };
    this.magic = new MagicOrbManager(this); // mystery orbs + random buffs (src/systems/MagicOrbs.js)

    this.player = new Snake(Math.floor(C.COLS / 4), Math.floor(C.ROWS / 2), { x: 1, y: 0 }, C.START_LENGTH);
    this.rival = null;
    this.food = new Food();
    this.placeFood();
    this.spawnRival();

    this.gfx = this.add.graphics();
    const small = { fontFamily: 'Arial', fontSize: '14px', color: '#9fb3c8' };
    this.scoreText = this.add.text(14, 8, '', { fontFamily: 'Arial', fontSize: '18px', color: '#ffffff' });
    this.bestText = this.add.text(14, 30, '', small);
    this.abilityText = this.add.text(C.WIDTH - 14, 8, '', { fontFamily: 'Arial', fontSize: '18px', color: '#ffd54f' }).setOrigin(1, 0);
    this.rivalText = this.add.text(C.WIDTH - 14, 30, '', { ...small, color: '#ffcc80' }).setOrigin(1, 0);
    this.tip = this.add.text(C.WIDTH / 2, C.HEIGHT - 10, abilityHelp(this.type), {
      fontFamily: 'Arial', fontSize: '16px', color: '#ffffff', align: 'center',
      backgroundColor: 'rgba(0,0,0,0.65)', padding: { x: 10, y: 6 }, wordWrap: { width: C.WIDTH - 60 }
    }).setOrigin(0.5, 1).setDepth(10);
    this.tweens.add({ targets: this.tip, alpha: 0, delay: 6000, duration: 800 });
    this.bindKeys();
  }

  bindKeys() {
    this.input.keyboard.addCapture('UP,DOWN,LEFT,RIGHT,SPACE');   // stop the page scrolling
    const U = { x: 0, y: -1 }, D = { x: 0, y: 1 }, L = { x: -1, y: 0 }, R = { x: 1, y: 0 };
    const dirs = { ArrowUp: U, KeyW: U, ArrowDown: D, KeyS: D, ArrowLeft: L, KeyA: L, ArrowRight: R, KeyD: R };
    this.input.keyboard.on('keydown', (e) => {
      if (dirs[e.code]) this.player.queueDirection(dirs[e.code]);
      else if (e.code === 'Space') this.useAbility();
    });
  }

  // ---------- game loop ----------
  update(time, delta) {
    if (this.over) return;
    this.now = time;
    delta = Math.min(delta, 250);           // avoid a huge jump after switching tabs

    this.acc += delta;
    // Dash halves the delay, Speed Surge multiplies it again; the floor keeps it playable.
    // We still move exactly one cell per tick, so grid movement and collisions stay correct.
    const dash = this.isActive('dash') ? 0.5 : 1;
    const interval = Math.max(MAGIC.MIN_MOVE_INTERVAL, this.delay * dash * this.magic.playerSpeedFactor());
    while (this.acc >= interval && !this.over) {
      this.acc -= interval;
      this.tickPlayer();
    }

    if (CONFIG.RIVAL && !this.over) {
      if (!this.rival) this.spawnRival();
      else {
        this.rivalAcc += delta;
        const h = this.rival.head;
        const onPoison = this.poison.some(p => p.x === h.x && p.y === h.y);
        const slow = (onPoison ? CONFIG.POISON_SLOW : 1) * this.magic.rivalSlowFactor();   // poison and Slow Motion stack
        if (this.rivalAcc >= CONFIG.RIVAL_DELAY * slow) {
          this.rivalAcc = 0;
          this.tickRival();
        }
      }
    }

    this.poison = this.poison.filter(p => p.expires > this.now);
    if (!this.over) this.magic.update();    // orb spawn/expiry, Magnet, buff HUD
    this.draw();
    this.updateHud();
  }

  tickPlayer() {
    const C = CONFIG, p = this.player;
    p.step();
    const h = p.head;

    const hitWall = h.x < 0 || h.y < 0 || h.x >= C.COLS || h.y >= C.ROWS;               // wall
    const hitSelf = !hitWall && p.hitsSelf() && !this.magic.isOn('ghost');            // own body (Ghost Mode passes through)
    const hitRival = !hitWall && this.rival && this.rival.occupies(h.x, h.y);         // rival body
    if (hitWall || hitSelf || hitRival) {
      if (this.magic.useShield()) return this.shieldBounce();                         // Shield: survive one crash
      return this.endGame();
    }

    if (this.isActive('venom')) {           // Viper ability: poison the tile we just left
      const prev = p.body[1];
      this.poison.push({ x: prev.x, y: prev.y, expires: this.now + C.POISON_LIFETIME });
    }

    const ateMain = h.x === this.food.pos.x && h.y === this.food.pos.y;
    if (ateMain || this.magic.takeExtraFood(h.x, h.y)) {   // eat (main food or Mega Feast food)
      p.grow();
      this.eaten++;
      this.score += this.magic.scoreMultiplier();          // 2 points during Double Score
      this.delay = Math.max(C.MIN_DELAY, C.BASE_DELAY - Math.floor(this.eaten / C.SPEEDUP_EVERY) * C.SPEEDUP_STEP);
      if (ateMain) this.placeFood();
    }

    this.magic.checkPickup(h.x, h.y);       // touched a mystery orb?
  }

  // Shield saved us: take back the crash step and turn left or right onto a safe cell.
  shieldBounce() {
    const C = CONFIG, p = this.player;
    p.undoStep();
    const turns = [{ x: p.dir.y, y: p.dir.x }, { x: -p.dir.y, y: -p.dir.x }].filter(d => {
      const x = p.head.x + d.x, y = p.head.y + d.y;
      return x >= 0 && y >= 0 && x < C.COLS && y < C.ROWS && !p.occupies(x, y) && !(this.rival && this.rival.occupies(x, y));
    });
    if (turns.length) p.dir = turns[Math.floor(Math.random() * turns.length)];
    p.queued = null;
  }

  // Simple bot: head toward the food, never step into walls or snakes.
  tickRival() {
    const C = CONFIG, r = this.rival, f = this.food.pos;
    const dirs = [{ x: 1, y: 0 }, { x: -1, y: 0 }, { x: 0, y: 1 }, { x: 0, y: -1 }];
    const safe = dirs.filter(d => {
      if (d.x === -r.dir.x && d.y === -r.dir.y) return false;
      const x = r.head.x + d.x, y = r.head.y + d.y;
      return x >= 0 && y >= 0 && x < C.COLS && y < C.ROWS && !r.occupies(x, y) && !this.player.occupies(x, y);
    });
    if (!safe.length) { this.rival = null; return; }           // trapped: respawn elsewhere
    const dist = d => Math.abs(r.head.x + d.x - f.x) + Math.abs(r.head.y + d.y - f.y);
    safe.sort((a, b) => dist(a) - dist(b));
    r.queueDirection(Math.random() < 0.1 ? safe[Math.floor(Math.random() * safe.length)] : safe[0]);
    r.step();
    if (r.head.x === f.x && r.head.y === f.y) {
      if (r.body.length < C.RIVAL_MAX_LENGTH) r.grow();
      this.rivalScore++;
      this.placeFood();
    } else if (this.magic.takeExtraFood(r.head.x, r.head.y)) {   // rival can steal Mega Feast food too
      if (r.body.length < C.RIVAL_MAX_LENGTH) r.grow();
      this.rivalScore++;
    }
  }

  spawnRival() {
    const C = CONFIG;
    if (!C.RIVAL) return;
    const dirs = [{ x: 1, y: 0 }, { x: -1, y: 0 }, { x: 0, y: 1 }, { x: 0, y: -1 }];
    for (let i = 0; i < 80; i++) {
      const d = dirs[Math.floor(Math.random() * 4)];
      const x = Math.floor(Math.random() * C.COLS), y = Math.floor(Math.random() * C.ROWS);
      const cells = [0, 1, 2].map(k => ({ x: x - d.x * k, y: y - d.y * k }));
      const farFromPlayer = Math.abs(x - this.player.head.x) + Math.abs(y - this.player.head.y) > 6;
      const ok = farFromPlayer && cells.every(c =>
        c.x >= 0 && c.y >= 0 && c.x < C.COLS && c.y < C.ROWS &&
        !this.player.occupies(c.x, c.y) && !(c.x === this.food.pos.x && c.y === this.food.pos.y));
      if (ok) { this.rival = new Snake(x, y, d, 3); this.rivalAcc = 0; return; }
    }
  }

  placeFood() {
    const ok = this.food.respawn((x, y) =>
      this.player.occupies(x, y) || (this.rival && this.rival.occupies(x, y)) || this.magic.isTaken(x, y));
    if (!ok) this.endGame();                // board completely full
  }

  // ---------- abilities ----------
  isActive(id) {
    const a = this.type.ability;
    return !!a && a.id === id && this.now < this.ability.activeUntil;
  }

  useAbility() {
    const a = this.type.ability;
    if (!a || this.over || this.now < this.ability.readyAt) return;
    this.ability.activeUntil = this.now + a.duration;
    this.ability.readyAt = this.now + a.cooldown;
  }

  // ---------- drawing ----------
  draw() {
    const C = CONFIG, g = this.gfx, S = C.CELL, oy = C.HUD;
    g.clear();
    g.fillStyle(C.COLORS.field, 1).fillRect(0, oy, C.WIDTH, C.ROWS * S);
    g.lineStyle(1, C.COLORS.grid, 1);
    for (let x = 0; x <= C.COLS; x++) g.lineBetween(x * S, oy, x * S, oy + C.ROWS * S);
    for (let y = 0; y <= C.ROWS; y++) g.lineBetween(0, oy + y * S, C.WIDTH, oy + y * S);

    this.poison.forEach(p => {
      const fade = Math.min(1, (p.expires - this.now) / 1500);
      g.fillStyle(C.COLORS.poison, 0.2 + 0.4 * fade).fillRect(p.x * S + 2, oy + p.y * S + 2, S - 4, S - 4);
    });

    g.fillStyle(C.COLORS.food, 1).fillCircle(this.food.pos.x * S + S / 2, oy + this.food.pos.y * S + S / 2, S / 2 - 4);
    this.magic.draw(g);                     // Mega Feast food + buff aura (under the snakes)
    if (this.rival) this.drawSnake(this.rival, C.COLORS.rival, C.COLORS.rivalHead);
    this.drawSnake(this.player, this.type.body, this.type.head, this.magic.isOn('ghost') ? 0.45 : 1);
  }

  drawSnake(s, body, head, alpha = 1) {
    const S = CONFIG.CELL, oy = CONFIG.HUD;
    s.body.forEach((seg, i) => {
      this.gfx.fillStyle(i === 0 ? head : body, alpha)
        .fillRoundedRect(seg.x * S + 1, oy + seg.y * S + 1, S - 2, S - 2, 6);
    });
  }

  updateHud() {
    const a = this.type.ability;
    let t = 'No ability';
    if (a) {
      if (this.now < this.ability.activeUntil) t = a.name + ' active ' + ((this.ability.activeUntil - this.now) / 1000).toFixed(1) + 's';
      else if (this.now < this.ability.readyAt) t = a.name + ' ready in ' + Math.ceil((this.ability.readyAt - this.now) / 1000) + 's';
      else t = 'SPACE: ' + a.name + ' ready';
    }
    this.scoreText.setText('Score: ' + this.score);
    this.bestText.setText('Best: ' + Math.max(this.best, this.score) + '   |   ' + this.type.name);
    this.abilityText.setText(t);
    this.rivalText.setText(CONFIG.RIVAL ? 'Rival: ' + this.rivalScore : '');
  }

  // ---------- end of game ----------
  loadBest() { try { return Number(localStorage.getItem('snakeBest')) || 0; } catch (e) { return 0; } }

  endGame() {
    if (this.over) return;
    this.over = true;
    if (this.score > this.best) {
      this.best = this.score;
      try { localStorage.setItem('snakeBest', String(this.best)); } catch (e) { /* ignore */ }
    }
    this.cameras.main.shake(200, 0.01);
    this.time.delayedCall(500, () => this.scene.start('GameOverScene',
      { score: this.score, best: this.best, typeKey: this.typeKey }));
  }
}
