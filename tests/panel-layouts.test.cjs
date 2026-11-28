const { test } = require('node:test');
const assert = require('node:assert/strict');
const layouts = require('../src/DesktopOverlay.Window/Scripts/panel-layouts.js');
const placement = { x: .25, y: .75, scale: .8 };
const memory = () => {
  const values = new Map();
  return { getItem: key => values.get(key) ?? null, setItem: (key, value) => values.set(key, value) };
};

test('named layouts and lock survive reopening without altering the separate web-client placement', () => {
  const storage = memory(); storage.setItem('macrodeck-transparent-prototype-placement-v2', 'untouched');
  const first = layouts.createStore(storage, () => 'work');
  first.add('Trabajo', placement); first.setLocked(true);
  assert.deepEqual(layouts.createStore(storage).snapshot(), {
    version: 1, locked: true, layouts: [{ id: 'work', name: 'Trabajo', placement }],
  });
  assert.equal(storage.getItem('macrodeck-transparent-prototype-placement-v2'), 'untouched');
});

test('edge positions adapt to a different viewport while keeping the complete group visible', () => {
  const rightBottom = layouts.capture({ left: 676, top: 1616, width: 400, height: 300 }, 1080, 1920, .8);
  assert.deepEqual(rightBottom, { x: 1, y: 1, scale: .8 });
  assert.deepEqual(layouts.resolve(rightBottom, { width: 400, height: 300 }, 800, 600), { left: 396, top: 296 });
  assert.deepEqual(layouts.resolve(rightBottom, { width: 400, height: 300 }, 320, 240), { left: 4, top: 4 });
});

test('invalid old data is ignored and duplicate names cannot silently replace a saved layout', () => {
  const storage = memory(); storage.setItem('desktop-overlay-layouts-v1', '{broken');
  const store = layouts.createStore(storage, () => 'one');
  assert.equal(store.snapshot().layouts.length, 0);
  store.add(' Música ', placement);
  assert.throws(() => store.add('música', { ...placement, scale: 2 }), { code: 'duplicate' });
  assert.throws(() => store.add('Bad', { ...placement, x: Infinity }), { code: 'placement' });
  assert.equal(store.snapshot().layouts[0].placement.scale, .8);
});

test('a failed storage write preserves both the saved layout and lock state', () => {
  const storage = memory(), store = layouts.createStore(storage, () => 'one');
  store.add('Trabajo', placement);
  storage.setItem = () => { throw new Error('quota'); };
  assert.throws(() => store.replace('one', { ...placement, scale: 2 }), { code: 'storage' });
  assert.throws(() => store.setLocked(true), { code: 'storage' });
  assert.equal(store.snapshot().layouts[0].placement.scale, .8);
  assert.equal(store.snapshot().locked, false);
});

test('explicit update and removal address only the selected layout and preserve the lock', () => {
  let id = 0;
  const store = layouts.createStore(memory(), () => String(++id));
  store.add('Trabajo', placement); store.add('Juegos', { x: 1, y: 0, scale: 1 }); store.setLocked(true);
  store.replace('1', { x: 0, y: 0, scale: 2 }); store.remove('2');
  const state = store.snapshot();
  assert.equal(state.locked, true); assert.equal(state.layouts.length, 1);
  assert.equal(state.layouts[0].name, 'Trabajo'); assert.equal(state.layouts[0].placement.scale, 2);
  state.layouts[0].name = 'external mutation';
  assert.equal(store.snapshot().layouts[0].name, 'Trabajo');
});
