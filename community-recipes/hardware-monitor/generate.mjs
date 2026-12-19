import { mkdirSync, readFileSync, writeFileSync } from 'node:fs';
import { join, resolve } from 'node:path';
import { fileURLToPath } from 'node:url';

export function build(sensors, prefix = 'hw_panel') {
  if (!/^[a-z][a-z0-9_]{0,40}$/.test(prefix)) throw new Error('Invalid variable prefix');
  if (!Array.isArray(sensors) || sensors.length < 1 || sensors.length > 6) throw new Error('Use one to six sensors');
  const colors = [];
  const labels = sensors.map((sensor, index) => {
    const name = sensor.variable;
    if (typeof name !== 'string' || !/^[a-zA-Z_][a-zA-Z0-9_]*$/.test(name)) throw new Error(`Invalid variable name: ${name}`);
    const caption = `${sensor.icon ?? ''} ${sensor.label}`.trim();
    const unit = sensor.unit ?? '';
    if (/[{}\r\n]/.test(caption + unit)) throw new Error('Captions and units must be plain single-line text');
    const value = `vars.${name}`;
    const label = `${caption}  {% if ${value}.state.is_available %}{{ ${value} | round: 0 }} ${unit}{% else %}—{% endif %}`;
    let color = '#e5e7eb';
    if ('warm' in sensor || 'hot' in sensor) {
      const { warm, hot } = sensor;
      if (!Number.isFinite(warm) || !Number.isFinite(hot) || warm >= hot) throw new Error('Thresholds must be increasing numbers');
      const colorName = `${prefix}_temperature_${index + 1}`;
      const template = `{% if ${value}.state.is_not_available %}#d1d5db{% elsif ${value} >= ${hot} %}#fca5a5{% elsif ${value} >= ${warm} %}#fcd34d{% else %}#86efac{% endif %}`;
      colors.push({ name: colorName, type: 'Color', template });
      color = `{{ vars.${colorName} | color }}`;
    }
    return { id: `hardware-reading-${index + 1}`, label, fontSize: 12,
      labelX: index < 3 ? 5 : 95, labelY: [28, 50, 72][index % 3], labelColor: color };
  });
  const { id, ...first } = labels[0];
  const widget = { ...first, stateMode: false, labelShadow: true, border: { style: 'off' },
    backgroundColor: '#1a1a1a', extraLabels: labels.slice(1), flows: '[]' };
  return { widget, colors };
}

if (process.argv[1] && resolve(process.argv[1]) === fileURLToPath(import.meta.url)) {
  const [sensorMap, output = 'generated', prefix = 'hw_panel'] = process.argv.slice(2);
  if (!sensorMap) throw new Error('Usage: node generate.mjs sensors.json [output] [prefix]');
  const { widget, colors } = build(JSON.parse(readFileSync(sensorMap, 'utf8')), prefix);
  mkdirSync(output, { recursive: true });
  writeFileSync(join(output, 'widget-data.json'), JSON.stringify(widget, null, 2) + '\n');
  writeFileSync(join(output, 'color-variables.json'), JSON.stringify(colors, null, 2) + '\n');
}

