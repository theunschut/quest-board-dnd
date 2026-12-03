// WCAG 2.x contrast with alpha compositing over an opaque board colour (source-over, sRGB).
// Run directly, the self-test below prints known pairs against their expected ratios.
export const parse = (c) => {
  c = c.trim().toLowerCase();
  let m = c.match(/^#([0-9a-f]{3,8})$/);
  if (m) {
    let h = m[1];
    if (h.length <= 4) h = [...h].map(x => x + x).join('');
    return { r: parseInt(h.slice(0, 2), 16), g: parseInt(h.slice(2, 4), 16), b: parseInt(h.slice(4, 6), 16),
             a: h.length === 8 ? parseInt(h.slice(6, 8), 16) / 255 : 1 };
  }
  m = c.match(/^rgba?\(\s*([\d.]+)[ ,]+([\d.]+)[ ,]+([\d.]+)(?:\s*[,/]\s*([\d.]+%?))?\s*\)$/);
  if (m) {
    const a = m[4] === undefined ? 1 : m[4].endsWith('%') ? parseFloat(m[4]) / 100 : parseFloat(m[4]);
    return { r: +m[1], g: +m[2], b: +m[3], a };
  }
  // A computed color-mix() value arrives as color(srgb r g b / a) with channels in 0..1.
  m = c.match(/^color\(srgb\s+([\d.e-]+)\s+([\d.e-]+)\s+([\d.e-]+)(?:\s*\/\s*([\d.e-]+%?))?\s*\)$/);
  if (m) {
    const a = m[4] === undefined ? 1 : m[4].endsWith('%') ? parseFloat(m[4]) / 100 : parseFloat(m[4]);
    return { r: +m[1] * 255, g: +m[2] * 255, b: +m[3] * 255, a };
  }
  if (c === 'transparent') return { r: 0, g: 0, b: 0, a: 0 };
  throw new Error('unparsed colour: ' + c);
};
export const over = (fg, bg) => ({
  r: fg.r * fg.a + bg.r * (1 - fg.a), g: fg.g * fg.a + bg.g * (1 - fg.a), b: fg.b * fg.a + bg.b * (1 - fg.a), a: 1,
});
const lin = (v) => { v /= 255; return v <= 0.04045 ? v / 12.92 : ((v + 0.055) / 1.055) ** 2.4; };
export const lum = ({ r, g, b }) => 0.2126 * lin(r) + 0.7152 * lin(g) + 0.0722 * lin(b);
export const ratio = (a, b) => { const l1 = lum(a), l2 = lum(b); return (Math.max(l1, l2) + 0.05) / (Math.min(l1, l2) + 0.05); };
// layers painted bottom-up over an opaque board colour
export const textOn = (text, layers, board) => {
  const surface = layers.reduce((under, l) => over(parse(l), under), parse(board));
  return ratio(over(parse(text), surface), surface);
};

// Reference boards: B-med and B-99 are the darker blocking boards, B-max the brightest blocking board,
// B-hi a brighter report-only board.
export const BOARDS = { 'B-med': '#4D2108', 'B-99': '#6F3D14', 'B-max': '#794317', 'B-hi': '#835121' };
export const BLOCKING_BOARDS = ['B-med', 'B-99', 'B-max'];

if (process.argv[1] && import.meta.url === new URL('file://' + process.argv[1]).href) {
  const t = (n, v, want) => console.log(`${n}: ${v.toFixed(2)} (want ${want})`);
  t('parchment on glass @B-max', textOn('#F4E4BC', ['rgba(255,255,255,0.15)'], '#794317'), 4.34);
  t('amber on glass @B-max', textOn('#ffc107', ['rgba(255,255,255,0.15)'], '#794317'), 3.36);
  t('white on #8B4513', ratio(parse('#ffffff'), parse('#8B4513')), 7.10);
  t('white on #dc3545', ratio(parse('#ffffff'), parse('#dc3545')), 4.53);
  t('#1a0f08 on #ffc107', ratio(parse('#1a0f08'), parse('#ffc107')), 11.55);
}
