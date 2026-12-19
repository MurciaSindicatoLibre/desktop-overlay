import { readFileSync } from 'node:fs';
import { test } from 'node:test';
import assert from 'node:assert/strict';
import { build } from './generate.mjs';

test('six independent labels with four temperature colors', () => {
  const sensors = JSON.parse(readFileSync(new URL('./sensors.example.json', import.meta.url), 'utf8'));
  const { widget, colors } = build(sensors, 'sample');
  assert.equal(widget.extraLabels.length, 5);
  assert.equal(colors.length, 4);
  assert.equal(widget.labelColor, '#e5e7eb');
  assert.equal(widget.extraLabels[1].labelColor, '{{ vars.sample_temperature_3 | color }}');
  assert.equal(widget.extraLabels.at(-1).labelX, 95);
  assert.match(colors[0].template, /state\.is_not_available/);
  assert.equal(widget.flows, '[]');
});

test('rejects invalid sensor and threshold assignments', () => {
  assert.throws(() => build([{ variable: '{{ unsafe }}', label: 'CPU' }], 'sample'));
  assert.throws(() => build([{ variable: 'cpu', label: 'CPU', warm: 90, hot: 70 }], 'sample'));
});

