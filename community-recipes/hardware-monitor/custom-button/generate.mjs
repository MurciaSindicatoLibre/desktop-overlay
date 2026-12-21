import { mkdirSync, readFileSync, writeFileSync } from 'node:fs';
import { randomUUID } from 'node:crypto';
import { join, resolve } from 'node:path';
import { fileURLToPath } from 'node:url';

const keys = ['cpuLoad', 'ramLoad', 'cpuTemp', 'gpuTemp', 'ssd1Temp', 'ssd2Temp'];
export function updateJson(sensorMap) {
  if (!sensorMap || typeof sensorMap !== 'object' || Array.isArray(sensorMap) || Object.keys(sensorMap).some(key => !keys.includes(key))) {
    throw new Error('Use only the six named sensor slots.');
  }
  return '{\n' + keys.map(key => {
    const name = sensorMap[key];
    if (name == null || name === '') return `  "${key}": null`;
    if (typeof name !== 'string' || !/^[a-zA-Z_][a-zA-Z0-9_]*$/.test(name)) throw new Error(`Invalid sensor variable: ${key}`);
    // The host substitutes selected numeric variables. Missing values are explicit JSON null;
    // rounded integer values are locale-independent and remain safe JSON strings.
    return `  "${key}": {% if vars.${name}.state.is_available %}"{{ vars.${name} | round: 0 }}"{% else %}null{% endif %}`;
  }).join(',\n') + '\n}';
}

export function widgetData(layout, initial, channel) {
  if (!/^[A-Za-z0-9_.-]{1,64}$/.test(channel)) throw new Error('Channel must contain 1–64 letters, numbers, dots, underscores or hyphens.');
  return {
    channel, layout, initialValues: JSON.stringify(initial), designPreset: 'xml', wholeButtonInteraction: false
  };
}

if (process.argv[1] && resolve(process.argv[1]) === fileURLToPath(import.meta.url)) {
  const [mapPath, output = 'generated', channel = `hardware-${randomUUID()}`] = process.argv.slice(2);
  if (!mapPath) throw new Error('Usage: node generate.mjs sensor-map.json [output] [unique-channel]');
  const layout = readFileSync(new URL('./hardware-monitor.xml', import.meta.url), 'utf8');
  const initial = JSON.parse(readFileSync(new URL('./initial.json', import.meta.url), 'utf8'));
  const map = JSON.parse(readFileSync(mapPath, 'utf8'));
  mkdirSync(output, { recursive: true });
  writeFileSync(join(output, 'display-update.liquid'), updateJson(map) + '\n');
  writeFileSync(join(output, 'widget-data.json'), JSON.stringify(widgetData(layout, initial, channel), null, 2) + '\n');
}

