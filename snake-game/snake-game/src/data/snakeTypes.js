const SNAKE_TYPES = {
  classic: {
    name: 'Classic', head: 0xf1f2f6, body: 0x9aa7b4, ability: null,
    desc: 'No ability. The plain assignment Snake.',
    howTo: 'No ability. Eat food to grow, and avoid walls and snakes.'
  },
  viper: {
    name: 'Viper', head: 0xb8f7a1, body: 0x2ed573,
    ability: { id: 'venom', name: 'Toxic Trail', duration: 5000, cooldown: 10000 },
    desc: 'Leaves poison tiles behind you. The rival slows down on them.',
    howTo: 'Toxic Trail: every tile you leave behind turns into poison. The rival moves much slower while it is on poison, so lead it into your trail.'
  },
  racer: {
    name: 'Racer', head: 0xaed6ff, body: 0x1e90ff,
    ability: { id: 'dash', name: 'Dash', duration: 1800, cooldown: 8000 },
    desc: 'Short burst of double speed.',
    howTo: 'Dash: you move at double speed. Plan your turns before you press it, because you have less time to react.'
  }
};

function abilityHelp(t) {
  if (!t.ability) return t.howTo;
  return t.howTo + ' Press SPACE to use it. It lasts ' + t.ability.duration / 1000 +
    's and is ready again ' + t.ability.cooldown / 1000 + 's after you press it.';
}