// ===================== MAGIC OBJECTS (mystery orbs) =====================
// A glowing "?" orb appears on the field now and then. When the player's head
// touches it, the player gets ONE random buff from MAGIC.BUFFS.
// This is separate from the snake's own SPACE ability (Toxic Trail / Dash).
// Every number you may want to tweak is in this object.
const MAGIC = {
  SPAWN_MIN: 8000,          // ms: shortest wait before the next orb appears
  SPAWN_MAX: 15000,         // ms: longest wait before the next orb appears
  ORB_LIFETIME: 8000,       // ms: orb vanishes if nobody collects it in this time
  ORB_BLINK: 2000,          // ms: orb blinks during this last part of its life
  ORB_COLOR: 0x7c4dff,
  ORB_GLOW: 0xd1c4e9,

  SPEED_FACTOR: 0.7,        // Speed Surge: player move delay x 0.7 (about 1.4x faster)
  SLOW_FACTOR: 2,           // Slow Motion: rival move delay x 2 (half speed)
  MIN_MOVE_INTERVAL: 40,    // ms: player never moves faster than this (Dash + Speed Surge)
  SCORE_MULT: 2,            // Double Score: points per food
  MAGNET_RANGE: 8,          // Magnet: food closer than this many cells is pulled
  MAGNET_STEP: 200,         // Magnet: ms between each 1-cell pull
  SHRINK_BY: 3,             // Shrink: tail segments removed
  MIN_LENGTH: 2,            // Shrink never makes the snake shorter than this
  FEAST_COUNT: 3,           // Mega Feast: extra food items spawned

  // kind: 'timed'   = lasts `duration` ms (same buff again refreshes the timer)
  //       'shield'  = lasts until it blocks one crash
  //       'instant' = happens once on pickup
  // weight: how likely the buff is to be picked (bigger = more often)
  BUFFS: [
    { id: 'speed',  name: 'Speed Surge',  icon: '»',  color: 0x00e5ff, kind: 'timed',   duration: 5000, weight: 1 },
    { id: 'slow',   name: 'Slow Motion',  icon: '«',  color: 0x448aff, kind: 'timed',   duration: 5000, weight: 1 },
    { id: 'shield', name: 'Shield',       icon: '◆',  color: 0xffd740, kind: 'shield',  duration: 0,    weight: 1 },
    { id: 'ghost',  name: 'Ghost Mode',   icon: 'G',  color: 0xeceff1, kind: 'timed',   duration: 4000, weight: 1 },
    { id: 'double', name: 'Double Score', icon: 'x2', color: 0x76ff03, kind: 'timed',   duration: 8000, weight: 1 },
    { id: 'magnet', name: 'Magnet',       icon: 'U',  color: 0xff4081, kind: 'timed',   duration: 6000, weight: 1 },
    { id: 'shrink', name: 'Shrink',       icon: '-3', color: 0xb0bec5, kind: 'instant', duration: 0,    weight: 1 },
    { id: 'feast',  name: 'Mega Feast',   icon: '+3', color: 0xff5252, kind: 'instant', duration: 0,    weight: 1 }
  ]
};

const toHex = c => '#' + c.toString(16).padStart(6, '0');

// One manager per GameScene. It owns the orb, the active buffs, the extra food
// and the buff HUD panel. GameScene only asks it simple questions.
class MagicOrbManager {
  constructor(scene) {
    this.scene = scene;
    this.orb = null;            // { x, y, expires, view }
    this.nextSpawnAt = null;    // set on the first update (scene time is not known yet)
    this.until = {};            // timed buff id -> time it ends
    this.shield = false;        // Shield has one charge
    this.extraFood = [];        // Mega Feast food: [{ x, y }]
    this.nextPullAt = 0;        // next Magnet pull

    // HUD panel: one graphics layer plus a hidden icon/label pair for each buff that lasts
    this.hud = scene.add.graphics().setDepth(6);
    this.rows = {};
    MAGIC.BUFFS.filter(b => b.kind !== 'instant').forEach(b => {
      this.rows[b.id] = {
        icon: scene.add.text(0, 0, b.icon, { fontFamily: 'Arial', fontSize: '11px', fontStyle: 'bold', color: '#0b1118' })
          .setOrigin(0.5).setDepth(7).setVisible(false),
        label: scene.add.text(0, 0, '', { fontFamily: 'Arial', fontSize: '13px', color: '#ffffff' })
          .setOrigin(0, 0.5).setDepth(7).setVisible(false)
      };
    });
  }

  get now() { return this.scene.now; }

  // ---------- questions GameScene asks ----------
  isOn(id) { return id === 'shield' ? this.shield : this.now < (this.until[id] || 0); }
  playerSpeedFactor() { return this.isOn('speed') ? MAGIC.SPEED_FACTOR : 1; }
  rivalSlowFactor() { return this.isOn('slow') ? MAGIC.SLOW_FACTOR : 1; }
  scoreMultiplier() { return this.isOn('double') ? MAGIC.SCORE_MULT : 1; }
  activeBuffs() { return MAGIC.BUFFS.filter(b => b.kind !== 'instant' && this.isOn(b.id)); }

  // Cells used by the orb or extra food (main food must not spawn there).
  isTaken(x, y) {
    return this.extraFood.some(f => f.x === x && f.y === y) || (!!this.orb && this.orb.x === x && this.orb.y === y);
  }

  // A cell is free if it is on the board and has no snake, food, poison, orb or extra food.
  isFree(x, y) {
    const s = this.scene, f = s.food.pos;
    return x >= 0 && y >= 0 && x < CONFIG.COLS && y < CONFIG.ROWS &&
      !s.player.occupies(x, y) && !(s.rival && s.rival.occupies(x, y)) &&
      !(f.x === x && f.y === y) && !s.poison.some(p => p.x === x && p.y === y) && !this.isTaken(x, y);
  }

  randomFreeCell() {
    const free = [];
    for (let x = 0; x < CONFIG.COLS; x++)
      for (let y = 0; y < CONFIG.ROWS; y++)
        if (this.isFree(x, y)) free.push({ x, y });
    return free.length ? free[Math.floor(Math.random() * free.length)] : null;
  }

  // Removes extra food at (x, y). Returns true if there was one (so it was eaten).
  takeExtraFood(x, y) {
    const i = this.extraFood.findIndex(f => f.x === x && f.y === y);
    if (i < 0) return false;
    this.extraFood.splice(i, 1);
    return true;
  }

  // Called on a crash. Uses up the shield and returns true if we had one.
  useShield() {
    if (!this.shield) return false;
    this.shield = false;
    this.popup('SHIELD BROKE!', 0xffd740);
    this.scene.cameras.main.flash(150, 255, 215, 64);
    return true;
  }

  // ---------- every frame ----------
  update() {
    const now = this.now;
    if (this.nextSpawnAt === null) this.nextSpawnAt = now + this.randomDelay();
    if (!this.orb && now >= this.nextSpawnAt) this.spawnOrb();

    if (this.orb) {
      const left = this.orb.expires - now;
      if (left <= 0) this.removeOrb();                                   // not collected in time
      else this.orb.view.setAlpha(left < MAGIC.ORB_BLINK && Math.floor(now / 125) % 2 ? 0.2 : 1);   // blink
    }

    if (this.isOn('magnet')) this.pullFood();
    this.drawHud();
  }

  randomDelay() { return Phaser.Math.Between(MAGIC.SPAWN_MIN, MAGIC.SPAWN_MAX); }

  // ---------- the orb ----------
  spawnOrb() {
    const cell = this.randomFreeCell();
    if (!cell) { this.nextSpawnAt = this.now + this.randomDelay(); return; }   // board full, try later

    const S = CONFIG.CELL, s = this.scene;
    const glow = s.add.circle(0, 0, S * 0.6, MAGIC.ORB_GLOW, 0.35);
    const core = s.add.circle(0, 0, S * 0.38, MAGIC.ORB_COLOR).setStrokeStyle(2, 0xffffff);
    const mark = s.add.text(0, 0, '?', { fontFamily: 'Arial', fontSize: '18px', fontStyle: 'bold', color: '#ffffff' }).setOrigin(0.5);
    const view = s.add.container(cell.x * S + S / 2, CONFIG.HUD + cell.y * S + S / 2, [glow, core, mark]).setDepth(3);

    // Pop in, then keep the glow pulsing
    view.setScale(0);
    s.tweens.add({ targets: view, scale: 1, duration: 300, ease: 'Back.easeOut' });
    s.tweens.add({ targets: glow, scale: 1.35, alpha: 0.1, duration: 600, yoyo: true, repeat: -1 });

    this.orb = { x: cell.x, y: cell.y, expires: this.now + MAGIC.ORB_LIFETIME, view };
  }

  removeOrb() {
    this.scene.tweens.killTweensOf(this.orb.view.list.concat(this.orb.view));
    this.orb.view.destroy();
    this.orb = null;
    this.nextSpawnAt = this.now + this.randomDelay();   // count down to the next orb
  }

  // Called after every player step with the head position.
  checkPickup(x, y) {
    if (!this.orb || this.orb.x !== x || this.orb.y !== y) return;
    this.removeOrb();
    this.applyBuff(this.pickBuff());
  }

  // Weighted random choice from MAGIC.BUFFS
  pickBuff() {
    let r = Math.random() * MAGIC.BUFFS.reduce((sum, b) => sum + b.weight, 0);
    return MAGIC.BUFFS.find(b => (r -= b.weight) < 0) || MAGIC.BUFFS[0];
  }

  applyBuff(b) {
    if (b.kind === 'timed') this.until[b.id] = this.now + b.duration;   // picking it again refreshes the timer
    else if (b.kind === 'shield') this.shield = true;                   // one charge, does not stack
    else if (b.id === 'shrink') this.scene.player.shrink(MAGIC.SHRINK_BY, MAGIC.MIN_LENGTH);
    else if (b.id === 'feast') {
      for (let i = 0; i < MAGIC.FEAST_COUNT; i++) {
        const c = this.randomFreeCell();
        if (c) this.extraFood.push(c);
      }
    }
    this.popup(b.name.toUpperCase() + '!', b.color);
  }

  // Magnet: every MAGNET_STEP ms move each nearby food one cell toward the head.
  // Food never moves onto a snake, so it stops next to the head and you eat it normally.
  pullFood() {
    if (this.now < this.nextPullAt) return;
    this.nextPullAt = this.now + MAGIC.MAGNET_STEP;
    const h = this.scene.player.head;
    [this.scene.food.pos, ...this.extraFood].forEach(f => {
      const dx = h.x - f.x, dy = h.y - f.y;
      if (Math.abs(dx) + Math.abs(dy) > MAGIC.MAGNET_RANGE) return;
      const sx = { x: Math.sign(dx), y: 0 }, sy = { x: 0, y: Math.sign(dy) };
      const tries = Math.abs(dx) >= Math.abs(dy) ? [sx, sy] : [sy, sx];   // longer axis first
      for (const d of tries) {
        if ((d.x || d.y) && this.isFree(f.x + d.x, f.y + d.y)) { f.x += d.x; f.y += d.y; break; }
      }
    });
  }

  // ---------- drawing ----------
  // Called from GameScene.draw() before the snakes, so the aura sits under the player.
  draw(g) {
    const S = CONFIG.CELL, oy = CONFIG.HUD;
    this.extraFood.forEach(f => {
      const cx = f.x * S + S / 2, cy = oy + f.y * S + S / 2;
      g.fillStyle(CONFIG.COLORS.food, 1).fillCircle(cx, cy, S / 2 - 6);
      g.lineStyle(2, 0xffd740, 1).strokeCircle(cx, cy, S / 2 - 4);
    });

    // Aura: one pulsing ring of colour per active buff
    const list = this.activeBuffs();
    const alpha = 0.16 + 0.08 * Math.sin(this.now / 120);
    for (let k = list.length - 1; k >= 0; k--) {
      g.fillStyle(list[k].color, alpha);
      this.scene.player.body.forEach(seg => g.fillCircle(seg.x * S + S / 2, oy + seg.y * S + S / 2, S / 2 + 3 + 4 * k));
    }
  }

  // Small panel in the top-left of the field: icon, name, seconds left and a countdown bar.
  drawHud() {
    const g = this.hud, list = this.activeBuffs(), x = 8, y = CONFIG.HUD + 8, w = 200, rowH = 26;
    g.clear();
    Object.values(this.rows).forEach(r => { r.icon.setVisible(false); r.label.setVisible(false); });
    if (!list.length) return;

    g.fillStyle(0x000000, 0.55).fillRoundedRect(x, y, w, list.length * rowH + 8, 6);
    list.forEach((b, i) => {
      const cy = y + 4 + i * rowH + rowH / 2, row = this.rows[b.id];
      const left = b.kind === 'shield' ? 1 : (this.until[b.id] - this.now) / b.duration;
      const info = b.kind === 'shield' ? '  (1 hit)' : '  ' + ((this.until[b.id] - this.now) / 1000).toFixed(1) + 's';

      g.fillStyle(b.color, 1).fillCircle(x + 16, cy, 10);
      row.icon.setPosition(x + 16, cy).setVisible(true);
      row.label.setText(b.name + info).setPosition(x + 32, cy - 5).setVisible(true);
      g.fillStyle(0x37474f, 1).fillRect(x + 32, cy + 6, w - 44, 4);
      g.fillStyle(b.color, 1).fillRect(x + 32, cy + 6, (w - 44) * left, 4);
    });
  }

  // Floating text above the player's head, e.g. "SHIELD!"
  popup(text, color) {
    const S = CONFIG.CELL, h = this.scene.player.head;
    const x = Phaser.Math.Clamp(h.x * S + S / 2, 80, CONFIG.WIDTH - 80);
    const y = Phaser.Math.Clamp(CONFIG.HUD + h.y * S, CONFIG.HUD + 30, CONFIG.HEIGHT);
    const t = this.scene.add.text(x, y, text, {
      fontFamily: 'Arial', fontSize: '22px', fontStyle: 'bold', color: toHex(color), stroke: '#000000', strokeThickness: 4
    }).setOrigin(0.5).setDepth(20);
    this.scene.tweens.add({ targets: t, y: y - 40, alpha: 0, duration: 1200, ease: 'Cubic.easeOut', onComplete: () => t.destroy() });
  }
}
