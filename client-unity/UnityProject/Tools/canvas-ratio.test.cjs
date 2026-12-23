'use strict';
// P-WORLD-SHARP-1: the page tells Unity how many real pixels to draw. That number follows the window and the screen.
const test = require('node:test');
const assert = require('node:assert/strict');
const fs = require('node:fs');
const path = require('node:path');
const vm = require('node:vm');

const PAGE = path.join(__dirname, '../Assets/WebGLTemplates/Roguehalla/index.html');
const MOST = 2560 * 1440;

function script() {
  const html = fs.readFileSync(PAGE, 'utf8');
  const code = html.slice(html.lastIndexOf('<script>') + 8, html.lastIndexOf('</script>'));
  return code.replace(/^#.*$/gm, '').replace(/\{\{\{\s*JSON\.stringify\([^)]*\)\s*\}\}\}/g, '"x"').replace(/\{\{\{.*?\}\}\}/g, 'x');
}

// A browser window with only what the page touches. Events reach `window` and the matchMedia queries, as in a browser.
function open({ width, height, ratio }) {
  const listeners = {}; const queries = []; let made = null; let ready = null;
  const listen = (type, f) => { (listeners[type] ||= []).push(f); };
  const element = () => ({ style: {}, classList: { add() {}, remove() {} }, setAttribute() {}, removeAttribute() {}, addEventListener() {},
    appendChild() {}, getBoundingClientRect: () => ({ width: window.innerWidth, height: window.innerHeight }) });
  const loader = element();
  const document = { querySelector: element, getElementById: element, createElement: () => loader, body: element(), documentElement: element(), addEventListener() {} };
  const holds = q => { const m = /([\d.]+)dppx/.exec(q); return !!m && Math.abs(Number(m[1]) - window.devicePixelRatio) < 1e-6; };
  const window = {
    innerWidth: width, innerHeight: height, devicePixelRatio: ratio, document, addEventListener: listen, removeEventListener() {},
    matchMedia(q) {
      const calls = []; const m = { media: q, matches: holds(q), onchange: null, calls,
        addEventListener: (_, f) => calls.push(f), removeEventListener: (_, f) => { const i = calls.indexOf(f); if (i >= 0) calls.splice(i, 1); },
        addListener: f => calls.push(f), removeListener() {} };
      queries.push(m); return m;
    },
  };
  const createUnityInstance = (canvas, config) => {
    // As Unity's loader does: the settings are copied once, and the engine reads Module.devicePixelRatio every frame.
    made = { Module: Object.assign({}, config) };
    return new Promise(done => { ready = () => done(made); });
  };
  const quiet = { log() {}, warn() {}, error() {} };
  const run = f => { f(); return new Promise(done => setImmediate(done)); };
  vm.runInNewContext(script(), { window, document, console: quiet, createUnityInstance, setTimeout, clearTimeout,
    requestAnimationFrame: f => setImmediate(f), matchMedia: q => window.matchMedia(q), addEventListener: listen });
  loader.onload();
  return {
    ratio: () => made.Module.devicePixelRatio,
    start: () => run(() => ready()),
    resize: (w, h) => run(() => { window.innerWidth = w; window.innerHeight = h; (listeners.resize || []).forEach(f => f({ type: 'resize' })); }),
    // The window moves to another screen, or the page is zoomed: no resize event, only the media query changes.
    screen: r => run(() => {
      window.devicePixelRatio = r;
      for (const m of [...queries]) if (m.matches !== holds(m.media)) {
        m.matches = !m.matches; const e = { type: 'change', matches: m.matches };
        [...m.calls, ...(m.onchange ? [m.onchange] : [])].forEach(f => f.call(m, e));
      }
    }),
  };
}
const near = (a, b, why) => assert.ok(Math.abs(a - b) < 1e-3, `${why}: ${a}, expected ${b}`);

test('the first ratio keeps to the screen, to 2 and to the pixel cap', () => {
  near(open({ width: 1920, height: 1080, ratio: 1 }).ratio(), 1, 'a plain 1080p screen');
  near(open({ width: 390, height: 844, ratio: 3 }).ratio(), 2, 'a phone');
  near(open({ width: 1512, height: 982, ratio: 2 }).ratio(), Math.sqrt(MOST / (1512 * 982)), 'a Retina laptop');
});

test('a resized window gets a new ratio, and never more pixels than the cap', async () => {
  const page = open({ width: 1512, height: 982, ratio: 2 }); await page.start();
  await page.resize(800, 600);
  near(page.ratio(), 2, 'a small window is drawn at the full ratio');
  await page.resize(2560, 1440);
  near(page.ratio(), 1, 'a large window');
  await page.resize(3440, 1440);
  near(page.ratio(), Math.sqrt(MOST / (3440 * 1440)), 'a window larger than the cap');
  assert.ok(3440 * 1440 * page.ratio() ** 2 <= MOST * 1.0001, 'the cap holds');
});

test('a changed device ratio gets a new ratio every time, without a resize', async () => {
  const page = open({ width: 1000, height: 700, ratio: 1 }); await page.start();
  near(page.ratio(), 1, 'before');
  await page.screen(2); near(page.ratio(), 2, 'on the sharper screen');
  await page.screen(1.5); near(page.ratio(), 1.5, 'zoomed out: the second change counts too');
  await page.screen(1); near(page.ratio(), 1, 'back again');
});

test('a window resized while the game loads is right when the game starts', async () => {
  const page = open({ width: 1512, height: 982, ratio: 2 });
  await page.resize(800, 600); await page.start();
  near(page.ratio(), 2, 'the size at the start of play');
});
