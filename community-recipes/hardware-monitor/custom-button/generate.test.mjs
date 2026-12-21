import assert from 'node:assert/strict';
import { readFileSync } from 'node:fs';
import { test } from 'node:test';
import { updateJson, widgetData } from './generate.mjs';

const layout = readFileSync(new URL('./hardware-monitor.xml', import.meta.url), 'utf8');
const initial = JSON.parse(readFileSync(new URL('./initial.json', import.meta.url), 'utf8'));
const mapping = JSON.parse(readFileSync(new URL('./sensor-map.example.json', import.meta.url), 'utf8'));

test('drawing data is separate from the six-reading native action payload', () => {
  const widget = widgetData(layout, initial, 'test-panel');
  assert.equal(widget.wholeButtonInteraction, false);
  assert.equal(widget.channel, 'test-panel');
  assert.equal(widget.layout, layout);
  assert.equal(widget.flows, undefined);
  assert.equal(updateJson(mapping).match(/state\.is_available/g).length, 6);
  assert.equal(Object.keys(mapping).length, 6);
  assert.equal(JSON.parse(widget.initialValues).cpuLoad, null);
});

test('unassigned sensors use null and invalid names/channels are rejected', () => {
  const data = updateJson({cpuLoad: 'total_load'});
  assert.match(data, /"ssd2Temp": null/);
  assert.match(data, /vars\.total_load\.state\.is_available/);
  assert.throws(() => updateJson({cpuLoad: 'bad " name'}));
  assert.throws(() => updateJson({unknown: 'sensor'}));
  assert.throws(() => widgetData(layout, initial, 'with space'));
});

