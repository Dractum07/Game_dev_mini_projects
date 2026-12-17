// A snake knows nothing about Phaser or the scene, so you can create many of them.
class Snake {
  constructor(x, y, dir, length) {
    this.dir = dir;          // current direction {x, y}
    this.queued = null;      // next direction, applied on the next step
    this.pendingGrowth = 0;
    this.body = [];          // body[0] is the head
    for (let i = 0; i < length; i++) this.body.push({ x: x - dir.x * i, y: y - dir.y * i });
  }

  get head() { return this.body[0]; }

  queueDirection(d) {
    const ref = this.queued || this.dir;
    if (d.x === -ref.x && d.y === -ref.y) return;   // block 180 degree reverse
    if (d.x === ref.x && d.y === ref.y) return;
    this.queued = d;
  }

  step() {
    if (this.queued) { this.dir = this.queued; this.queued = null; }
    this.body.unshift({ x: this.head.x + this.dir.x, y: this.head.y + this.dir.y });
    this.lastTail = null;    // remembered so undoStep() can put it back
    if (this.pendingGrowth > 0) this.pendingGrowth--; else this.lastTail = this.body.pop();
  }

  // Take back the last step (used when a Shield saves us from a crash).
  undoStep() {
    this.body.shift();
    if (this.lastTail) this.body.push(this.lastTail); else this.pendingGrowth++;
    this.lastTail = null;
  }

  // Remove n tail segments, but never go below minLength (Shrink buff).
  shrink(n, minLength) {
    const remove = Math.max(0, Math.min(n, this.body.length - minLength));
    this.body.splice(this.body.length - remove, remove);
  }

  grow(n = 1) { this.pendingGrowth += n; }

  occupies(x, y) { return this.body.some(s => s.x === x && s.y === y); }

  hitsSelf() {
    const h = this.head;
    return this.body.slice(1).some(s => s.x === h.x && s.y === h.y);
  }
}
