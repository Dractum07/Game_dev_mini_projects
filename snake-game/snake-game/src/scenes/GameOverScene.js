class GameOverScene extends Phaser.Scene {
  constructor() { super('GameOverScene'); }

  init(data) { this.result = data || { score: 0, best: 0, typeKey: 'classic' }; }

  create() {
    const W = CONFIG.WIDTH, H = CONFIG.HEIGHT, r = this.result;
    const t = (y, s, size, color) => this.add.text(W / 2, y, s, {
      fontFamily: 'Arial', fontSize: size + 'px', color: color || '#ffffff'
    }).setOrigin(0.5);

    t(H * 0.25, 'GAME OVER', 56, '#ff6b6b');
    t(H * 0.42, 'Score: ' + r.score, 32);
    t(H * 0.52, 'Best: ' + r.best, 22, '#ffd54f');
    t(H * 0.62, 'Snake: ' + SNAKE_TYPES[r.typeKey].name, 18, '#9fb3c8');
    t(H * 0.78, 'ENTER: play again      M: menu', 20, '#cfd8dc');

    const again = () => this.scene.start('GameScene', { typeKey: r.typeKey });
    this.input.keyboard.on('keydown-ENTER', again);
    this.input.keyboard.on('keydown-M', () => this.scene.start('MenuScene'));
    this.input.once('pointerdown', again);
  }
}
