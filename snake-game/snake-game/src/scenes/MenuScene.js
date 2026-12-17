class MenuScene extends Phaser.Scene {
  constructor() { super('MenuScene'); }

  create() {
    const W = CONFIG.WIDTH, H = CONFIG.HEIGHT;
    this.keys = Object.keys(SNAKE_TYPES);
    this.index = Math.max(0, this.keys.indexOf(this.registry.get('typeKey')));

    const txt = (x, y, s, size, color, wrap) => this.add.text(x, y, s, {
      fontFamily: 'Arial', fontSize: size + 'px', color: color || '#ffffff', align: 'center',
      wordWrap: wrap ? { width: wrap } : undefined
    }).setOrigin(0.5);

    txt(W / 2, 60, 'SNAKE UNITE', 52, '#7bed9f');
    txt(W / 2, 108, 'Choose your snake', 20, '#9fb3c8');

    const cw = 200, gap = 20, total = this.keys.length * cw + (this.keys.length - 1) * gap;
    this.cards = [];
    this.keys.forEach((k, i) => {
      const t = SNAKE_TYPES[k];
      const cx = W / 2 - total / 2 + cw / 2 + i * (cw + gap), cy = 250;
      const card = this.add.rectangle(cx, cy, cw, 230, 0x1b2735).setInteractive({ useHandCursor: true });
      card.on('pointerdown', () => { this.index = i; this.refresh(); });
      [t.body, t.body, t.head].forEach((c, n) => this.add.rectangle(cx - 30 + n * 30, cy - 80, 24, 24, c));
      txt(cx, cy - 40, t.name, 26);
      txt(cx, cy + 15, t.desc, 14, '#b0bec5', cw - 24);
      txt(cx, cy + 85, t.ability ? 'SPACE: ' + t.ability.name : 'No ability', 15, '#ffd54f');
      this.cards.push(card);
    });

        this.help = txt(W / 2, 405, '', 17, '#ffd54f', 620);
    txt(W / 2, 462, 'Move: arrow keys or WASD   |   Choose: left/right or click   |   Start: Enter', 15, '#9fb3c8');
    this.add.text(W / 2, 515, '  Start game  ', {
      fontFamily: 'Arial', fontSize: '28px', color: '#08130c', backgroundColor: '#2ed573', padding: { y: 8 }
    }).setOrigin(0.5).setInteractive({ useHandCursor: true }).on('pointerdown', () => this.start());

    const kb = this.input.keyboard;
    ['LEFT', 'A'].forEach(k => kb.on('keydown-' + k, () => this.move(-1)));
    ['RIGHT', 'D'].forEach(k => kb.on('keydown-' + k, () => this.move(1)));
    kb.on('keydown-ENTER', () => this.start());
    this.refresh();
  }

  move(d) { this.index = (this.index + d + this.keys.length) % this.keys.length; this.refresh(); }

  refresh() {
    this.cards.forEach((c, i) => c.setStrokeStyle(4, i === this.index ? 0xffd54f : 0x2c3e50));
    this.help.setText(abilityHelp(SNAKE_TYPES[this.keys[this.index]]));
  }

  start() {
    const k = this.keys[this.index];
    this.registry.set('typeKey', k);
    this.scene.start('GameScene', { typeKey: k });
  }
}
