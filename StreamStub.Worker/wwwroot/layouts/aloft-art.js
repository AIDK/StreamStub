// Aloft layout artwork: everything is painted here, in code. Light always comes from the upper left.
// Wrapped so its short names stay out of the page's globals.
const AloftArt = (() => {
const INK = '#2b1436';
const rng = seed => () => (seed = (seed * 9301 + 49297) % 233280) / 233280;

const SKIES = {
  sundown: { name: 'Sundown', sky: ['#f9cd74', '#f0a060', '#bf6a78', '#6b4a80', '#235468', '#12303f'], cloud: ['#ffe0a0', '#f0a27e', '#b8708c'], far: '#a45f7d', orb: '#fff2c0' },
  wildwood: { name: 'Wildwood', sky: ['#f4e49a', '#b4d090', '#5fa892', '#33777c', '#1f4a5e', '#132c40'], cloud: ['#fbf3bf', '#a8d0a0', '#5f9f94'], far: '#5a9b8c', orb: '#fffbd8' },
  nightfall: { name: 'Nightfall', sky: ['#29235c', '#453683', '#8557a0', '#54498c', '#1d3763', '#101d3c'], cloud: ['#c9a5dc', '#8b6cb8', '#5b4c94'], far: '#5e4a90', orb: '#fdf3d4', stars: true },
  // Holiday skies. They replace the chosen one on 25 December and 1 January, so they are not in the palette list.
  xmas: { name: 'Christmas', sky: ['#14324a', '#1f5260', '#5f8f8c', '#2e5f62', '#143a3c', '#0c2226'], cloud: ['#f4fbff', '#b9d6da', '#6f9a9e'], far: '#4f7f86', orb: '#fffaf0', stars: true, snow: true },
  newyear: { name: 'New Year', sky: ['#0b0d2e', '#1b1a52', '#3d2c72', '#25235a', '#121a40', '#0a0f26'], cloud: ['#f5d98a', '#7d62a8', '#3c3478'], far: '#40367c', orb: '#ffe9a8', stars: true, fireworks: true },
};

function canvas(w, h, scale = 2) {
  const c = document.createElement('canvas');
  c.width = Math.ceil(w * scale); c.height = Math.ceil(h * scale);
  c.style.width = w + 'px'; c.style.height = h + 'px';
  const g = c.getContext('2d');
  g.scale(scale, scale); g.lineJoin = g.lineCap = 'round';
  return [c, g];
}

// A painted shape: flat colour, a violet shadow on the far side, a warm edge on the lit side, an ink line.
function P(g, d, colour, o = {}) {
  const p = d instanceof Path2D ? d : new Path2D(d), { s = 7, l = 3, line = 2.4 } = o;
  g.fillStyle = colour; g.fill(p);
  g.save(); g.clip(p);
  const outside = (dx, dy, c) => { const q = new Path2D(); q.rect(-900, -900, 1800, 1800); q.addPath(p, new DOMMatrix().translate(dx, dy)); g.fillStyle = c; g.fill(q, 'evenodd'); };
  if (s) outside(-s, -s * .6, '#3a145a55');
  if (l) outside(l, l * .8, '#fff0b070');
  g.restore();
  if (line) { g.strokeStyle = INK; g.lineWidth = line; g.stroke(p); }
}
const oval = (x, y, rx, ry = rx, a = 0) => { const p = new Path2D(); p.ellipse(x, y, rx, ry, a, 0, 7); return p; };
const dot = (g, x, y, r, c, ry = r) => { g.fillStyle = c; g.fill(oval(x, y, r, ry)); };
const line = (g, d, c = INK, w = 2.4) => { g.strokeStyle = c; g.lineWidth = w; g.stroke(new Path2D(d)); };
const eyes = (g, x1, x2, y, r = 3) => { for (const x of [x1, x2]) { dot(g, x, y, r, INK, r * 1.35); dot(g, x - r * .3, y - r * .5, r * .38, '#fff'); } };

/* ---------- wanderers: 100 x 124, feet at y 116 ---------- */
const boots = (g, c = '#6b3a3a') => { P(g, 'M34 98h13v16q-9 4-17 0q0-5 4-6z', c); P(g, 'M53 98h13v10q5 1 5 6q-9 4-18 0z', c); };
const GUYS = [
  ['Raincoat frog', g => { boots(g, '#b8433f');
    P(g, 'M32 60Q50 50 68 60L77 102Q50 112 23 102Z', '#f3b32f');
    P(g, 'M70 66q14 6 13 22l-8 2q-2-12-9-14z', '#f3b32f'); P(g, oval(79, 92, 5), '#7db54a', { s: 2 });
    line(g, 'M50 62V106', '#8a4d16', 2); dot(g, 55, 74, 2, '#8a4d16'); dot(g, 55, 88, 2, '#8a4d16');
    P(g, 'M18 44Q18 14 50 14Q82 14 82 44Q82 68 50 68Q18 68 18 44Z', '#f3b32f');
    P(g, 'M26 46Q26 28 50 28Q74 28 74 46Q74 63 50 63Q26 63 26 46Z', '#8cc455', { s: 5 });
    P(g, oval(36, 28, 9), '#8cc455', { s: 3 }); P(g, oval(64, 28, 9), '#8cc455', { s: 3 }); dot(g, 36, 28, 5.6, '#fff8e0'); dot(g, 64, 28, 5.6, '#fff8e0'); eyes(g, 37, 65, 29, 3);
    line(g, 'M36 50Q50 59 64 50'); dot(g, 32, 49, 3.4, '#f08a6a99'); dot(g, 68, 49, 3.4, '#f08a6a99'); }],
  ['Fox courier', g => {
    P(g, 'M66 92Q96 98 92 66Q88 58 82 66Q82 80 64 80Z', '#e87a35'); P(g, 'M92 66Q88 58 82 66L83 74Q90 76 92 66Z', '#fff0d0', { s: 0 });
    boots(g, '#4a3560'); P(g, 'M33 62Q50 54 67 62L72 102H28Z', '#1f8a86');
    P(g, 'M27 62Q50 74 73 62L70 54H30Z', '#f2c14e', { s: 3 });
    line(g, 'M34 62L70 90', '#6b3a22', 4); P(g, 'M58 84h20v17q-10 4-20 0z', '#a8623a'); line(g, 'M58 90h20'); 
    P(g, 'M20 34L18 6Q32 8 40 20Q50 17 60 20Q68 8 82 6L80 34Q84 48 50 64Q16 48 20 34Z', '#ef8a3c');
    P(g, 'M23 40Q36 42 46 50L50 64Q24 54 21 42Z', '#fff0d0', { s: 0, l: 0, line: 0 }); P(g, 'M77 40Q64 42 54 50L50 64Q76 54 79 42Z', '#f0d8c0', { s: 0, l: 0, line: 0 });
    line(g, 'M24 26L24 14L33 21M76 26L76 14L67 21', '#8c3a2a', 2); eyes(g, 37, 63, 38, 3.4); P(g, oval(50, 53, 4.5, 3.4), INK, { s: 0, l: 0 }); }],
  ['Kettle', g => {
    P(g, 'M36 96h8v14h-11q0-5 3-6z', '#7d8290', { s: 3 }); P(g, 'M56 96h8v8q4 1 5 6H56z', '#7d8290', { s: 3 });
    line(g, 'M27 44Q20 8 50 8Q80 8 73 44', INK, 9); line(g, 'M27 44Q20 8 50 8Q80 8 73 44', '#7a4326', 4.5);
    P(g, 'M78 60Q92 58 90 40L99 37Q102 74 78 82Z', '#c9743c');
    P(g, 'M26 46Q50 34 74 46Q88 64 82 86Q74 101 50 101Q26 101 18 86Q12 64 26 46Z', '#dc8a48', { s: 11, l: 5 });
    P(g, 'M26 47Q50 57 74 47Q68 34 50 34Q32 34 26 47Z', '#c9743c'); P(g, oval(50, 32, 6), '#1f8a86', { s: 2 });
    P(g, 'M27 62Q50 56 73 62Q76 74 71 82Q50 88 29 82Q24 74 27 62Z', '#2b2447', { s: 0, l: 0 });
    dot(g, 40, 71, 5, '#ffe37a', 6); dot(g, 60, 71, 5, '#ffe37a', 6); dot(g, 24, 90, 2, INK); dot(g, 76, 90, 2, INK);
    g.fillStyle = '#ffffffb0'; g.fill(oval(94, 26, 5)); g.fill(oval(89, 16, 7)); g.fill(oval(97, 7, 4)); }],
  ['Mushroom', g => { boots(g, '#c49a6a');
    P(g, 'M34 52Q50 48 66 52Q76 84 70 100Q50 110 30 100Q24 84 34 52Z', '#f6dfb8', { s: 9 });
    P(g, 'M29 84Q50 92 71 84L72 101Q50 110 28 101Z', '#5a4a92'); line(g, 'M40 92v8M50 94v9M60 92v8', '#c9b4ea', 2);
    P(g, 'M4 46Q10 6 50 6Q90 6 96 46Q74 60 50 58Q26 60 4 46Z', '#c43f5c', { s: 12, l: 5 });
    for (const [x, y, r] of [[30, 24, 8], [55, 17, 6], [74, 32, 8], [48, 39, 6], [18, 42, 5]]) dot(g, x, y, r, '#ffe9c4', r * .8);
    eyes(g, 41, 59, 69, 3.4); line(g, 'M46 77Q50 81 54 77'); dot(g, 34, 75, 3.6, '#ee8a7a88'); dot(g, 66, 75, 3.6, '#ee8a7a88'); }],
  ['Owl scholar', g => { P(g, 'M38 104l-5 10h12zM60 104l-4 10h12z', '#f0a030', { s: 0 });
    P(g, 'M24 28Q16 14 20 8Q36 16 50 14Q64 16 80 8Q84 14 76 28Q90 70 76 96Q50 114 24 96Q10 70 24 28Z', '#8a5a48', { s: 11, l: 5 });
    P(g, 'M34 62Q50 54 66 62Q74 82 62 98Q50 104 38 98Q26 82 34 62Z', '#ecc890', { s: 5 }); line(g, 'M40 72l4 4 4-4M52 72l4 4 4-4M46 82l4 4 4-4', '#8a5a48', 2);
    P(g, oval(36, 38, 14), '#fff3d0', { s: 3, line: 3.4 }); P(g, oval(64, 38, 14), '#fff3d0', { s: 3, line: 3.4 }); eyes(g, 38, 62, 38, 5); P(g, 'M45 47h10l-5 11z', '#f0a030', { s: 2 });
    P(g, 'M58 76L88 70L92 94L62 100Z', '#2a7f8a'); line(g, 'M66 82L84 78M67 88L80 85', '#ffe9a8', 2); P(g, 'M58 86Q70 78 74 86Q72 96 60 98Z', '#74473a', { s: 3 }); }],
  ['Bucket knight', g => {
    P(g, 'M30 58Q12 84 18 108Q36 100 44 104L64 60Z', '#b23a4e'); boots(g, '#7d8290');
    P(g, 'M34 60h32l6 40q-22 9-44 0z', '#a9b2c0'); P(g, 'M29 86q21 7 42 0l1 8q-22 8-44 0z', '#7a4a2c', { s: 3 });
    line(g, 'M84 104L80 40', INK, 8); line(g, 'M84 104L80 40', '#c08a4e', 4); P(g, oval(79, 28, 10, 14, -.06), '#d49a5a', { s: 4 }); P(g, oval(82, 82, 6), '#a9b2c0', { s: 2 });
    P(g, 'M22 60L28 14Q50 6 72 14L78 60Q50 70 22 60Z', '#8f9bb0', { s: 10, l: 5 }); line(g, 'M28 17Q50 26 72 17', INK, 2); 
    P(g, 'M28 36Q50 43 72 36L73 48Q50 55 27 48Z', '#241a3a', { s: 0, l: 0 }); dot(g, 40, 44, 3.4, '#ffe37a', 4.2); dot(g, 60, 44, 3.4, '#ffe37a', 4.2);
    line(g, 'M23 58Q8 40 27 22', '#59627a', 3); }],
  ['Star cat', g => {
    P(g, 'M70 100Q98 100 90 78Q88 70 94 66Q84 60 80 72Q84 90 66 90Z', '#a58ad0');
    P(g, 'M36 56Q50 50 64 56Q80 84 80 108Q50 118 20 108Q20 84 36 56Z', '#285c8c', { s: 10, l: 4 });
    for (const [x, y] of [[36, 82], [52, 96], [62, 78], [32, 102]]) dot(g, x, y, 2.4, '#ffe37a');
    P(g, 'M20 38L20 8L37 20Q50 16 63 20L80 8L80 38Q82 60 50 62Q18 60 20 38Z', '#b79ce0', { s: 8 });
    line(g, 'M25 24L25 17L31 22M75 24L75 17L69 22', '#e88aa8', 3); eyes(g, 37, 63, 39, 4.4); P(g, 'M47 47h6l-3 4z', '#e86a88', { s: 0, l: 0, line: 1.5 }); line(g, 'M50 51Q46 56 43 53M50 51Q54 56 57 53', INK, 1.8); line(g, 'M14 44l12 2M14 52l12-2M86 44l-12 2M86 52l-12-2', INK, 1.4);
    P(g, 'M34 58Q50 68 66 58L64 66Q50 73 36 66Z', '#f2c14e', { s: 2 }); P(g, oval(50, 69, 4.5), '#ffe37a', { s: 2 }); }],
  ['Lantern ghost', g => {
    P(g, 'M22 52Q20 12 50 12Q80 12 78 52Q80 84 86 104Q78 112 70 103Q62 114 53 105Q44 114 36 104Q26 112 16 106Q22 82 22 52Z', '#d6f0e4', { s: 11, l: 5 });
    P(g, 'M22 34Q50 44 78 34Q76 8 50 6Q24 8 22 34Z', '#4a7f6a'); P(g, 'M16 35Q50 50 84 35Q88 41 82 44Q50 57 18 44Q12 41 16 35Z', '#3a6a58', { s: 4 }); P(g, 'M64 14Q80 0 82 10Q78 20 68 24Z', '#f2c14e', { s: 2 });
    eyes(g, 40, 60, 62, 4.4); P(g, oval(50, 74, 4, 5), '#6a3a5a', { s: 0, l: 0, line: 1.6 }); dot(g, 31, 71, 4, '#f0a0a088'); dot(g, 69, 71, 4, '#f0a0a088');
    dot(g, 14, 92, 19, '#ffdf7040'); line(g, 'M28 74Q14 68 14 80', INK, 3); P(g, 'M6 82h16l2 18H4z', '#ffd35a', { s: 3 }); P(g, 'M4 80q10-9 20 0z', '#7a4326', { s: 2 }); line(g, 'M3 101h22', INK, 4); }],
  ['Cactus gardener', g => { boots(g, '#8c5046');
    P(g, 'M33 68Q14 68 15 48Q19 40 25 46Q24 58 33 58Z', '#5f9e62', { s: 4 }); P(g, 'M67 74Q87 74 85 54Q81 46 75 52Q76 64 67 64Z', '#5f9e62', { s: 4 });
    P(g, 'M32 40Q32 16 50 16Q68 16 68 40V86H32Z', '#6fae6c', { s: 9 }); line(g, 'M41 24v8M59 26v7M38 62v8M62 60v8M50 68v8', '#2f6f46', 2);
    P(g, 'M29 84H71L66 105H34Z', '#c96f45', { s: 8 }); P(g, 'M24 77H76V88H24Z', '#dc8a58', { s: 3 });
    for (let i = 0; i < 5; i++) P(g, oval(68 + Math.cos(i * 1.257) * 7, 20 + Math.sin(i * 1.257) * 7, 5.5), '#f08aa8', { s: 2, line: 1.8 }); dot(g, 68, 20, 4, '#ffe37a');
    eyes(g, 42, 58, 44, 3.4); line(g, 'M45 54Q50 59 55 54'); dot(g, 36, 52, 3.4, '#f08a6a99'); dot(g, 64, 52, 3.4, '#f08a6a99'); }],
  ['Penguin postie', g => {
    P(g, 'M32 104l-9 12h24z', '#f0a030', { s: 0 }); P(g, 'M68 104l9 12H53z', '#f0a030', { s: 0 });
    P(g, 'M50 14Q76 14 77 52Q88 96 70 106Q50 112 30 106Q12 96 23 52Q24 14 50 14Z', '#3b4a74', { s: 10, l: 5 }); P(g, 'M50 36Q68 26 69 52Q78 92 63 102Q50 106 37 102Q22 92 31 52Q32 26 50 36Z', '#fdf3df', { s: 6 });
    eyes(g, 41, 59, 41, 4); P(g, 'M43 48h14l-7 10z', '#f0a030', { s: 2 });
    P(g, 'M26 60Q50 72 74 60L77 69Q50 83 23 69Z', '#c8414f', { s: 3 }); P(g, 'M62 73L76 70L81 93L69 96Z', '#c8414f', { s: 3 });
    P(g, 'M9 76h26v19H9z', '#fff6e0', { s: 3 }); line(g, 'M9 76l13 11 13-11'); dot(g, 22, 87, 3.4, '#c8313f'); }],
  ['Deep diver', g => { boots(g, '#4a4f66');
    P(g, 'M34 62h32l8 40q-24 10-48 0z', '#d2a36a', { s: 9 }); line(g, 'M50 72v32', '#7a4a2c', 2); P(g, 'M30 84h40v8H30z', '#7a4a2c', { s: 2 });
    P(g, oval(25, 86, 6), '#b98a52', { s: 2 }); P(g, oval(75, 86, 6), '#b98a52', { s: 2 });
    P(g, 'M43 3h14v8H43z', '#b9782f', { s: 2 }); P(g, oval(50, 36, 30), '#e2a94a', { s: 11, l: 5 });
    P(g, oval(19, 38, 6, 9), '#c78c36', { s: 2 }); P(g, oval(81, 38, 6, 9), '#c78c36', { s: 2 });
    P(g, 'M28 58h44l5 13H23z', '#c78c36', { s: 4 }); for (const x of [31, 43, 57, 69]) dot(g, x, 65, 2, INK);
    P(g, oval(50, 38, 19), '#c78c36', { s: 3 }); P(g, oval(50, 38, 14), '#1d3b56', { s: 0, l: 0 });
    dot(g, 44, 38, 3.4, '#ffe37a', 4.2); dot(g, 57, 38, 3.4, '#ffe37a', 4.2); line(g, 'M41 31Q45 27 50 27', '#ffffffaa', 2.4);
    g.fillStyle = '#e8fbffcc'; g.fill(oval(86, 16, 5)); g.fill(oval(93, 6, 3.4)); g.fill(oval(90, 27, 2.6)); }],
  ['Hedgehog baker', g => { boots(g, '#7a4a3a');
    P(g, 'M50 12L60 22L73 16L74 30L89 30L82 44L95 53L83 61L93 73L78 77L82 92L66 89L50 100L34 89L18 92L22 77L7 73L17 61L5 53L18 44L11 30L26 30L27 16L40 22Z', '#8c5f46', { s: 9, l: 4 });
    P(g, oval(29, 36, 7), '#e8c090', { s: 2 }); P(g, oval(71, 36, 7), '#e8c090', { s: 2 });
    P(g, 'M28 47Q50 22 72 47Q77 72 50 82Q23 72 28 47Z', '#f6dfb8', { s: 6 }); eyes(g, 40, 60, 52, 3.6); P(g, oval(50, 64, 5, 4), INK, { s: 0, l: 0 }); line(g, 'M50 68v3M44 72Q50 76 56 72', INK, 1.8); dot(g, 34, 63, 3.6, '#ee8a7a88'); dot(g, 66, 63, 3.6, '#ee8a7a88');
    P(g, 'M33 79h34l5 27q-22 8-44 0z', '#fff6e0', { s: 6 }); line(g, 'M40 92h18v9H40z', '#b8905a', 2);
    P(g, 'M58 86q15-15 30 0v9H58z', '#e0a04a', { s: 4 }); line(g, 'M66 83l4 8M74 80l4 9M82 83l3 7', '#8c5a24', 2); }],
];
// Holiday hats. One [x, y, width, tilt] per wanderer, where the brim sits.
const HEADS = [[50, 19, 40, -.08], [50, 24, 34, 0], [50, 30, 30, .06], [50, 11, 40, .1], [50, 17, 38, -.06], [50, 14, 40, .05], [50, 23, 36, 0], [48, 10, 40, -.12], [46, 18, 34, -.08], [50, 18, 36, 0], [50, 10, 38, .08], [50, 24, 36, -.05]];
const HATS = {
  xmas: g => { P(g, 'M-20 0Q-14-26 4-30Q18-30 24-14Q14-20 12-12L20 0Z', '#c8313f', { s: 5 }); P(g, oval(24, -11, 6), '#fffaf0', { s: 2 }); P(g, 'M-23-4Q0-11 23-4L23 4Q0-3-23 4Z', '#fffaf0', { s: 2 }); },
  newyear: g => { P(g, 'M-15 0L0-34L15 0Q0 6-15 0Z', '#f2c14e', { s: 5 }); line(g, 'M-10-8L8-16M-6-20L4-25', '#6d28d9', 3.5); P(g, oval(0, -35, 4.5), '#ff8ab0', { s: 2 }); },
};
// The canvas is 100 x 144 units: 20 above the wanderer for hats.
const HEADROOM = 20;
function guy(i, size, hat) {
  const [c, g] = canvas(size, size * (124 + HEADROOM) / 100);
  g.scale(size / 100, size / 100); g.translate(0, HEADROOM);
  g.save(); GUYS[i][1](g); g.restore();
  if (HATS[hat]) { const [x, y, w, tilt] = HEADS[i]; g.translate(x, y); g.rotate(tilt); g.scale(w / 40, w / 40); HATS[hat](g); }
  return c;
}

/* ---------- ground ---------- */
const LANDS = [
  { top: '#6fae7c', hi: '#b7d47c', lo: '#3f8272', rock: '#8c5f6e', kind: 'grass' },
  { top: '#e0b27a', hi: '#f8d79c', lo: '#b47a62', rock: '#85566c', kind: 'cobble' },
  { top: '#c98452', hi: '#eab072', lo: '#8c5046', rock: '#6f4a68', kind: 'plank' },
  { top: '#d98a94', hi: '#f8bfa8', lo: '#a85a7c', rock: '#6b4a74', kind: 'grass' },
  { top: '#7fb4b4', hi: '#c0e0cc', lo: '#4a8090', rock: '#5c5a80', kind: 'cobble' },
];
const DULL = { top: '#4d7d88', hi: '#79a7a6', lo: '#335d70', rock: '#2f4f66', kind: 'cobble' };

// One tile: diamond top, a lip, then hanging rock down to `drop`. (0,0) is the middle of the top.
function paintTile(g, tw, land, drop, seed) {
  const r = rng(seed), a = tw / 2, b = tw / 4, lip = tw * .13, j = () => (r() - .5) * tw * .035;
  const L = [-a + j(), j()], T = [j(), -b + j()], R = [a + j(), j()], B = [j(), b + j()], tip = (r() - .5) * tw * .2;
  const poly = pts => new Path2D('M' + pts.map(p => p.map(v => v.toFixed(1)).join(' ')).join('L') + 'Z');
  const down = ([x, y], d) => [x, y + d];
  P(g, poly([down(L, lip), [-a * .74, drop * .42], [-a * .5, drop * .5], [-a * .3 + tip, drop * .84], [tip, drop], [a * .3 + tip, drop * .74], [a * .52, drop * .55], [a * .78, drop * .34], down(R, lip), down(B, lip)]), land.rock, { s: 0, l: 0, line: 2 });
  g.save(); g.globalAlpha = .38; g.fillStyle = '#2b1450'; g.fill(poly([down(B, lip), [tip, drop], [a * .3 + tip, drop * .74], [a * .52, drop * .55], [a * .78, drop * .34], down(R, lip)]));
  g.globalAlpha = .35; g.strokeStyle = '#ffc890'; g.lineWidth = 2; for (let i = 0; i < 3; i++) { const x = -a * (.68 - i * .2), y = b * (.6 + i * .3) + lip; g.beginPath(); g.moveTo(x, y); g.lineTo(x + 3, y + tw * .12); g.stroke(); } g.restore();
  P(g, poly([L, B, down(B, lip), down(L, lip)]), land.lo, { s: 0, l: 2, line: 2 }); P(g, poly([B, R, down(R, lip), down(B, lip)]), land.lo, { s: 40, l: 0, line: 2 });
  const top = poly([L, T, R, B]); g.fillStyle = land.top; g.fill(top);
  g.save(); g.clip(top);
  for (let i = 0; i < 26; i++) { g.globalAlpha = .16 + r() * .2; g.fillStyle = r() > .45 ? land.hi : land.lo; g.fill(oval((r() * 2 - 1.15) * a, (r() * 2 - 1) * b, tw * (.05 + r() * .1), tw * .028, -.35)); }
  g.globalAlpha = 1;
  if (land.kind === 'cobble') for (let u = 0; u < 4; u++) for (let v = 0; v < 4; v++) {
    const x = (u - v) * a / 4, y = (u + v - 3) * b / 4; g.globalAlpha = .85; g.fillStyle = r() > .5 ? land.hi : land.top; g.strokeStyle = land.lo; g.lineWidth = 1.3; const o = oval(x + j(), y + j(), tw * .105, tw * .053); g.fill(o); g.stroke(o); }
  if (land.kind === 'plank') { g.strokeStyle = '#6b3444aa'; g.lineWidth = 1.6; for (let i = 1; i < 5; i++) { const k = i / 5; g.beginPath(); g.moveTo(-a + a * k, b * k); g.lineTo(a * k, -b + b * k); g.stroke(); } }
  g.restore();
  g.strokeStyle = INK; g.lineWidth = 2; g.stroke(top); g.strokeStyle = '#fff0b8b0'; g.lineWidth = 1.6; g.beginPath(); g.moveTo(L[0] + 4, L[1]); g.lineTo(T[0], T[1] + 2.4); g.stroke();
  if (land.kind === 'grass') for (let i = 0; i < 9; i++) { const k = r(), s = r() > .5 ? 1 : -1, x = s * a * (1 - k), y = b * k + 1; g.strokeStyle = r() > .5 ? land.hi : land.lo; g.lineWidth = 2; g.beginPath(); g.moveTo(x, y - 3); g.quadraticCurveTo(x + 1, y + 2, x + s * 2, y + 4 + r() * 4); g.stroke(); }
}
function tile(tw, land, drop, seed, scale) { const [c, g] = canvas(tw + 8, tw / 4 + drop + 12, scale); g.translate(tw / 2 + 4, tw / 4 + 5); paintTile(g, tw, land, drop, seed); return c; }

/* ---------- things on the ground: 80 x 110, base at (40, 100) ---------- */
const THINGS = [
  g => { line(g, 'M40 100V38', INK, 8); line(g, 'M40 100V38', '#6b4a68', 4); dot(g, 40, 28, 27, '#ffdc7038'); P(g, 'M30 20h20l3 20H27z', '#ffd35a', { s: 3 }); P(g, 'M25 21q15-17 30 0z', '#4a3560', { s: 3 }); P(g, 'M32 98h16l3 6H29z', '#4a3560', { s: 2 }); },
  g => { line(g, 'M40 102Q36 80 41 56', INK, 12); line(g, 'M40 102Q36 80 41 56', '#8a5248', 7); P(g, 'M12 54Q2 34 20 26Q24 4 44 8Q66 6 66 28Q82 40 66 56Q52 68 40 60Q22 68 12 54Z', '#ee9a68', { s: 11, l: 5 }); for (const [x, y] of [[26, 32], [40, 20], [36, 44], [54, 36]]) dot(g, x, y, 5, '#ffd08a', 3); },
  g => { P(g, 'M16 76L40 66L64 76L40 87Z', '#e0a860', { s: 0 }); P(g, 'M16 76L40 87V106L16 94Z', '#c98452', { s: 0 }); P(g, 'M64 76L40 87V106L64 94Z', '#8c5046', { s: 0, l: 0 }); line(g, 'M18 80L38 101M38 90L18 93', '#7a4326', 2); P(g, 'M28 58L42 52L55 58L42 65Z', '#7fc0b0', { s: 0 }); P(g, 'M28 58L42 65V78L28 71Z', '#3f9490', { s: 0 }); P(g, 'M55 58L42 65V78L55 71Z', '#24606c', { s: 0, l: 0 }); },
  g => { P(g, 'M26 98L29 48L36 40L42 47L50 36L54 50L56 98Q41 106 26 98Z', '#d9c0a0', { s: 9 }); line(g, 'M35 58V94M44 56V97', '#9a7a80', 2); P(g, 'M20 96Q41 90 62 96V104Q41 112 20 104Z', '#c0a290', { s: 5 }); line(g, 'M28 66Q20 72 26 82', '#4a9a7a', 4); },
  g => { line(g, 'M40 102V44', INK, 8); line(g, 'M40 102V44', '#9a6440', 4); P(g, 'M16 42H56L68 51L56 60H16Z', '#e8b868', { s: 4 }); P(g, 'M62 66H28L18 73L28 80H62Z', '#4fa39a', { s: 4 }); },
  g => { for (const [x, y, c] of [[24, 84, '#f2c14e'], [40, 74, '#e0607a'], [54, 86, '#fff0d0']]) { line(g, `M${x} 104Q${x + 3} ${y + 10} ${x} ${y}`, '#2f6f62', 3); for (let i = 0; i < 5; i++) dot(g, x + Math.cos(i * 1.257) * 5, y + Math.sin(i * 1.257) * 5, 4.4, c); dot(g, x, y, 3, INK); } P(g, 'M14 104Q22 88 30 102Q42 90 50 102Q60 90 66 104Q40 112 14 104Z', '#4a9a7a', { s: 4 }); },
];
function thing(i, w) { const [c, g] = canvas(w, w * 1.4); g.scale(w / 80, w / 80); THINGS[i](g); return c; }

// The printer, as the island's monument. 140 x 130, base at (70, 108).
function printer(w) {
  const [c, g] = canvas(w, w * 130 / 140); g.scale(w / 140, w / 140);
  P(g, 'M10 86L70 58L130 86L70 116Z', '#e8c890', { s: 0 }); P(g, 'M10 86L70 116V126L10 95Z', '#c09a80', { s: 0 }); P(g, 'M130 86L70 116V126L130 95Z', '#7d5a74', { s: 0, l: 0 });
  P(g, 'M22 46Q22 42 27 44L70 65V108L26 87Q22 85 22 80Z', '#2f9a94', { s: 0, l: 4 }); P(g, 'M118 46Q118 42 113 44L70 65V108L114 87Q118 85 118 80Z', '#14606c', { s: 0, l: 0 });
  P(g, 'M24 43L66 24Q70 22 74 24L116 43Q120 45 116 47L74 66Q70 68 66 66L24 47Q20 45 24 43Z', '#6cc4b4', { s: 0, l: 4 });
  P(g, 'M44 47L86 28L94 32L52 51Z', INK, { s: 0, l: 0, line: 1 });
  P(g, 'M28 58L64 76V84L28 66Z', '#f2c14e', { s: 0 }); dot(g, 82, 82, 4.5, '#ffe37a', 5.5); dot(g, 94, 76, 4.5, '#ff8a6a', 5.5); line(g, 'M80 97L108 83', '#0b3a48', 4);
  return c;
}

/* ---------- sky ---------- */
// Hundreds of soft brush dabs over a gradient. `stops` are pixel heights for the six sky colours.
function paintSky(cv, W, H, sky, stops, horizon) {
  const k = Math.min(1.5, devicePixelRatio || 1); cv.width = W * k; cv.height = H * k;
  const g = cv.getContext('2d'), r = rng(77); g.scale(k, k);
  const hex = c => [1, 3, 5].map(i => parseInt(c.slice(i, i + 2), 16)), cols = sky.sky.map(hex);
  const at = y => { let i = 0; while (i < 4 && y > stops[i + 1]) i++; const t = Math.max(0, Math.min(1, (y - stops[i]) / (stops[i + 1] - stops[i]))); return cols[i].map((v, n) => v + (cols[i + 1][n] - v) * t); };
  const rgb = (c, d = 0, a = 1) => `rgba(${c.map(v => Math.round(v + d)).join()},${a})`;
  const grad = g.createLinearGradient(0, 0, 0, H); for (let y = 0; y <= 40; y++) grad.addColorStop(y / 40, rgb(at(y / 40 * H))); g.fillStyle = grad; g.fillRect(0, 0, W, H);
  const dabs = (n, fn) => { for (let i = 0; i < n; i++) fn(); };
  dabs(W * H / 420, () => { const x = r() * W, y = r() * H; g.fillStyle = rgb(at(y + (r() - .5) * 110), (r() - .5) * 20, .3); g.fill(oval(x, y, 24 + r() * 70, 5 + r() * 12, -.12 + r() * .1)); });
  const ox = W * .8, oy = Math.min(150, horizon * .3), R = Math.min(70, W * .11);
  const glow = g.createRadialGradient(ox, oy, R * .8, ox, oy, R * 4.4); glow.addColorStop(0, sky.orb + 'a0'); glow.addColorStop(.35, sky.orb + '38'); glow.addColorStop(1, sky.orb + '00');
  g.fillStyle = glow; g.fillRect(0, 0, W, H); g.globalAlpha = .92; dot(g, ox, oy, R, sky.orb); g.globalAlpha = 1;
  const cloud = (cx, cy, w, h, c, a) => dabs(w * h / 130, () => { const t = r() * 2 - 1, u = Math.sqrt(1 - t * t); g.globalAlpha = a * (.4 + r() * .6); g.fillStyle = c; const s = 8 + r() * h * .3; g.fill(oval(cx + t * w / 2, cy + (r() - .72) * h * u, s * 1.8, s * .7, -.08)); });
  // Far islands, paler the further away they are.
  for (const [x, y, s, a] of [[.17, .56, 34, .4], [.42, .46, 26, .3], [.66, .5, 30, .34], [.985, .6, 46, .45]]) {
    g.save(); g.globalAlpha = a; g.translate(x * W, y * horizon); g.scale(s / 40, s / 40); g.fillStyle = sky.far;
    g.fill(new Path2D('M-44 0Q-40-10-28-9Q-34-26-20-30Q-4-32-6-10L4-10V-26L10-34L16-26V-9Q36-12 44 0Q32 6 26 18Q20 16 14 30Q8 46 0 50Q-4 34-12 30Q-18 14-26 14Q-32 4-44 0Z')); g.restore(); }
  const [c1, c2, c3] = sky.cloud;
  for (const [x, y, w, h] of [[.12, .5, .3, 60], [.5, .36, .24, 44], [.88, .3, .3, 54]]) { cloud(x * W, y * horizon, w * W + 90, h, c2, .16); cloud(x * W, y * horizon - 9, w * W * .7 + 50, h * .5, c1, .2); }
  // The cloud sea between those who are up and those who are not.
  for (let i = 0; i < 9; i++) { const x = (i + r() * .7) / 8.4 * W; cloud(x, horizon + r() * 26, W / 5 + 110, 90, c3, .3); }
  for (let i = 0; i < 8; i++) { const x = (i + r()) / 8 * W; cloud(x, horizon - 14 + r() * 26, W / 7 + 80, 48, c2, .22); }
  g.globalAlpha = 1;
  if (sky.stars) dabs(70, () => dot(g, r() * W, r() * horizon * .8, .8 + r() * 1.3, '#fff6d8'));
  if (sky.snow) dabs(W * horizon / 5200, () => dot(g, r() * W, r() * horizon, .9 + r() * 1.8, '#ffffffb0'));
  if (sky.fireworks) for (const [x, y, s, c] of [[.09, .14, 62, '#f5c451'], [.56, .09, 46, '#8ea2ff'], [.93, .34, 54, '#ff8ab0'], [.33, .27, 34, '#fde68a']]) {
    const cx = x * W, cy = y * horizon;
    for (let i = 0; i < 18; i++) { const a = i * Math.PI / 9, far = s * (i % 2 ? .7 : 1);
      g.strokeStyle = c + 'aa'; g.lineWidth = 2; g.beginPath(); g.moveTo(cx + Math.cos(a) * far * .45, cy + Math.sin(a) * far * .45); g.lineTo(cx + Math.cos(a) * far * .85, cy + Math.sin(a) * far * .85); g.stroke();
      dot(g, cx + Math.cos(a) * far, cy + Math.sin(a) * far, 2.6, c); }
  }
}

return { rng, SKIES, LANDS, DULL, THINGS, GUYS, HEADROOM, canvas, dot, oval, paintTile, tile, guy, thing, printer, paintSky };
})();
