// Тест нәтижелерін (scripts/out/results-*.json) docs/Test-josparы.md кестесіне жинайды.
import fs from 'node:fs';
import path from 'node:path';
import { fileURLToPath } from 'node:url';
const here = path.dirname(fileURLToPath(import.meta.url));
const root = path.resolve(here, '..');
const out = path.join(here, 'out');
const load = (m) => { const f = path.join(out, `results-${m}.json`); return fs.existsSync(f) ? JSON.parse(fs.readFileSync(f, 'utf8')) : []; };
const order = (id) => { const m = id.match(/T(\d+)/); return (id.startsWith('S-') ? 100 : 0) + (m ? +m[1] : 99) + (id.endsWith('б') ? 0.5 : 0); };
const all = [...load('dev'), ...load('prod'), ...load('smoke')].sort((a, b) => order(a.id) - order(b.id));
const esc = (s) => String(s ?? '').replace(/\|/g, '/').replace(/\n/g, ' ');
const passed = all.filter(r => r.ok).length;
const md = [
  '# 7-апта: тест жоспары және нәтижелері', '',
  `Күні: ${new Date().toLocaleString('kk-KZ')}  `,
  `Барлығы: **${all.length}**, өтті: **${passed}**, өтпеді: **${all.length - passed}**`, '',
  'Тесттер Playwright арқылы автоматты орындалды (`scripts/w7-tests.mjs`). T01–T08, T11–T16 — Development ортасында;',
  'T09, T17 — Release жинағы, Production (уақытша /Home/ThrowTest қосылған); T10 және S-* — таза Release жинағы, Production.', '',
  '| ID | Сценарий | Бастапқы шарт | Қадамдар | Күтілетін | Нақты | Мәртебе |',
  '|---|---|---|---|---|---|---|',
  ...all.map(r => `| ${r.id} | ${esc(r.name)} | ${esc(r.pre)} | ${esc(r.steps)} | ${esc(r.expected)} | ${esc(r.actual)} | ${r.ok ? 'Өтті' : 'Өтпеді'} |`),
  '',
];
fs.mkdirSync(path.join(root, 'docs'), { recursive: true });
fs.writeFileSync(path.join(root, 'docs', 'Test-josparы.md'), md.join('\n'));
console.log(`Test-josparы.md: ${all.length} тест, өтті ${passed}`);
