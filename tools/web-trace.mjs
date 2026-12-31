// Plays every sample tray with the rules of the web prototype and writes down what the sand looks like every 100 ticks.
// The Unity test PlaysExactlyLikeTheWebPrototype must then find the very same numbers. Run after changing a rule in both places:
//   node tools/web-trace.mjs
import fs from 'node:fs';
const here = p => new URL('../' + p, import.meta.url), page = fs.readFileSync(here('Docs/man-choi.html'), 'utf8');
const RULES = new Function(page.split('<script id="rules">')[1].split('</script>')[0] + '\nreturn RULES;')();

// The same patient player as Rules/CarefulPlayer.cs.
function careful(g) {
  const floor = g.floor(), free = g.choices(); if (!free.length) return null;
  const count = k => g.slots.filter(b => b && b.k === k).length;
  const fit = free.filter(b => floor[b.k] > 3 && count(b.k) < 2 && g.used() < 4).sort((a, b) => floor[b.k] - floor[a.k])[0]; if (fit) return fit;
  if (g.used() >= RULES.SLOTS || g.slots.some(b => b && floor[b.k] > 0)) return null;
  const hidden = g.cols.flat().filter(b => floor[b.k] > 0), far = b => hidden.length ? Math.min(...hidden.map(h => Math.abs(h.col - b.col) + Math.abs(h.row - b.row))) : 99;
  return free.sort((a, b) => far(a) - far(b))[0];
}

const out = [];
RULES.LEVELS.forEach((level, l) => {
  for (let style = 0; style < 2; style++) {
    const g = RULES.create(level); out.push(`level ${l} ${g.cols.flat().map(b => `${b.col}${b.row}${b.k}x${b.cap}`).join(' ')}`);
    while (g.state === 'play' && g.tick < 9000) {
      if (g.tick % 45 === 0) { const c = g.choices(), b = style ? c[g.tick / 45 * 7 % c.length] : careful(g); if (b) g.tap(b); }
      g.step(); g.events.length = 0;
      if (g.tick % 100 === 0) { let h = 7; for (const k of g.grid) h = Math.imul(h, 31) + k >>> 0; out.push(`${g.tick} ${g.left} ${g.used()} ${h}`); }
    }
    out.push(`end ${g.state} ${g.tick} ${g.left}`);
  }
});
fs.writeFileSync(here('unity/Assets/_Project/Tests/web-trace.txt'), out.join('\n') + '\n'); console.log(out.length + ' lines');
