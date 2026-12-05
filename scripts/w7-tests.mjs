// 7-апта: функционалдық тестілеу (Playwright).
// MODE=dev   — Development ортасы, толық тест жоспары (T01–T08, T11–T16)
// MODE=prod  — Release жинағы, Production, уақытша /Home/ThrowTest бар (T09)
// MODE=smoke — таза Release жинағы, Production (T10 + негізгі smoke тесттер)
// Қажет env: APP_URL, ADMIN_EMAIL, ADMIN_PASSWORD, (prod үшін) APP_LOG
import { chromium } from 'playwright';
import fs from 'node:fs';
import path from 'node:path';
import zlib from 'node:zlib';
import { fileURLToPath } from 'node:url';

const here = path.dirname(fileURLToPath(import.meta.url));
const root = path.resolve(here, '..');
const MODE = process.env.MODE ?? 'dev';
const base = process.env.APP_URL ?? 'http://localhost:5080';
const shots = path.join(root, 'screenshots');
const outDir = path.join(here, 'out');
const testDir = path.join(outDir, 'files');
for (const d of [shots, outDir, testDir]) fs.mkdirSync(d, { recursive: true });

const adminEmail = process.env.ADMIN_EMAIL;
const adminPassword = process.env.ADMIN_PASSWORD;
if (!adminEmail || !adminPassword) { console.error('ADMIN_EMAIL / ADMIN_PASSWORD жоқ'); process.exit(2); }

// ---------- тест файлдары ----------
function crc32(buf) { let c, crc = 0xffffffff; for (let n = 0; n < buf.length; n++) { c = (crc ^ buf[n]) & 0xff; for (let k = 0; k < 8; k++) c = c & 1 ? 0xedb88320 ^ (c >>> 1) : c >>> 1; crc = (crc >>> 8) ^ c; } return (crc ^ 0xffffffff) >>> 0; }
function chunk(type, data) { const len = Buffer.alloc(4); len.writeUInt32BE(data.length); const td = Buffer.concat([Buffer.from(type), data]); const crc = Buffer.alloc(4); crc.writeUInt32BE(crc32(td)); return Buffer.concat([len, td, crc]); }
function makePng(w, h, hue) {
  const ihdr = Buffer.alloc(13); ihdr.writeUInt32BE(w, 0); ihdr.writeUInt32BE(h, 4); ihdr[8] = 8; ihdr[9] = 2;
  const raw = Buffer.alloc((w * 3 + 1) * h);
  for (let y = 0; y < h; y++) { raw[y * (w * 3 + 1)] = 0; for (let x = 0; x < w; x++) {
    const i = y * (w * 3 + 1) + 1 + x * 3; const dx = x - w / 2, dy = y - h / 2.4;
    const head = dx * dx + dy * dy < (w / 5) ** 2;
    const body = y > h * 0.62 && Math.abs(dx) < (w * 0.36) * Math.sqrt(Math.max(0, 1 - ((y - h) / (h * 0.38)) ** 2));
    if (head || body) { raw[i] = 245; raw[i + 1] = 245; raw[i + 2] = 250; } else { raw[i] = hue; raw[i + 1] = 120 + (y * 60) / h; raw[i + 2] = 160 + (x * 60) / w; } } }
  return Buffer.concat([Buffer.from([0x89, 0x50, 0x4e, 0x47, 0x0d, 0x0a, 0x1a, 0x0a]), chunk('IHDR', ihdr), chunk('IDAT', zlib.deflateSync(raw)), chunk('IEND', Buffer.alloc(0))]);
}
const files = {
  png: path.join(testDir, 'avatar.png'),
  txt: path.join(testDir, 'notes.txt'),
  big3: path.join(testDir, 'photo-3mb.jpg'),
  big6: path.join(testDir, 'photo-6mb.jpg'),
};
fs.writeFileSync(files.png, makePng(256, 256, 90));
fs.writeFileSync(files.txt, 'Бұл сурет емес.');
const jpg = (mb) => { const b = Buffer.alloc(mb * 1024 * 1024, 0x11); b[0] = 0xff; b[1] = 0xd8; b[2] = 0xff; b[3] = 0xe0; return b; };
fs.writeFileSync(files.big3, jpg(3));
fs.writeFileSync(files.big6, jpg(6));

// ---------- нәтижелер ----------
const results = [];
function rec(r) {
  results.push(r);
  console.log(`${r.ok ? 'ӨТТІ  ' : 'ӨТПЕДІ'} ${r.id} ${r.name} — ${r.actual}`);
}

const browser = await chromium.launch();
const stamp = Date.now();
const prefix = MODE === 'smoke' ? 'w7-publish' : 'w7';

async function newPage() {
  const ctx = await browser.newContext({ viewport: { width: 1280, height: 860 }, locale: 'kk-KZ' });
  const page = await ctx.newPage();
  page.shot = (name) => page.screenshot({ path: path.join(shots, `${prefix}-${name}.png`), fullPage: true });
  return page;
}
async function login(page, email, password) {
  await page.goto(`${base}/Account/Login`);
  await page.fill('input[name="Email"]', email);
  await page.fill('input[name="Password"]', password);
  await page.click('main button[type="submit"]');
  await page.waitForLoadState('networkidle');
}
async function register(page, email, password = 'Test1234') {
  await page.goto(`${base}/Account/Register`);
  await page.fill('input[name="Email"]', email);
  await page.fill('input[name="FirstName"]', 'Тест');
  await page.fill('input[name="LastName"]', 'Студент');
  await page.fill('input[name="Password"]', password);
  await page.fill('input[name="ConfirmPassword"]', password);
  await page.click('main button[type="submit"]');
  await page.waitForLoadState('networkidle');
}
async function rows(page) { return page.locator('tbody tr').count(); }
async function search(page, text) {
  await page.goto(`${base}/Students?searchString=${encodeURIComponent(text)}`);
  return rows(page);
}
async function step(fn, id, name) {
  try { await fn(); } catch (e) { rec({ id, name, pre: '-', steps: '-', expected: '-', actual: 'Скрипт қатесі: ' + String(e.message ?? e).split('\n')[0], ok: false }); }
}

// ======================= DEV =======================
if (MODE === 'dev') {
  const studentEmail = `student${stamp}@test.kz`;
  const admin = await newPage();
  await login(admin, adminEmail, adminPassword);

  await step(async () => {
    const p = await newPage();
    await register(p, studentEmail);
    const ok = p.url().includes('/Students') && (await p.content()).includes('Сәлем');
    await p.shot('T01-register');
    rec({ id: 'T01', name: 'Дұрыс деректермен тіркелу', pre: 'Пайдаланушы жүйеге кірмеген', steps: 'Register бетінде email, аты, тегі, Test1234 құпиясөзін енгізу', expected: 'Пайдаланушы құрылады, Student рөлімен кіреді', actual: ok ? `Тіркелді, ${p.url().replace(base, '')} бетіне өтті` : `URL: ${p.url()}`, ok });
    // T03 — сол Student
    await p.goto(`${base}/Students`);
    const detailsHref = await p.locator('a:has-text("Толығырақ")').first().getAttribute('href');
    const id = detailsHref.split('/').pop();
    const resp = await p.goto(`${base}/Students/Delete/${id}`);
    const denied = p.url().includes('/Account/AccessDenied');
    await p.shot('T03-student-denied');
    rec({ id: 'T03', name: 'Student арқылы Admin әрекетін ашу', pre: 'Student рөлімен кірген', steps: `/Students/Delete/${id} адресін қолмен ашу`, expected: 'Қолжетімділік берілмейді: AccessDenied, HTTP 403', actual: denied ? `AccessDenied беті, HTTP ${resp.status()}` : p.url(), ok: denied && resp.status() === 403 });
    const hasButtons = await p.goto(`${base}/Students`).then(() => p.locator('a:has-text("Жою")').count());
    rec({ id: 'T03б', name: 'Student тізімде Жою батырмасын көрмейді', pre: 'Student рөлімен кірген', steps: '/Students бетін ашу', expected: 'Өзгерту/Жою батырмалары жоқ', actual: `Жою батырмасы: ${hasButtons}`, ok: hasButtons === 0 });
  }, 'T01', 'Тіркелу');

  await step(async () => {
    const p = await newPage();
    await login(p, studentEmail, 'Wrong1234');
    const msg = (await p.content()).includes('Email немесе құпиясөз қате');
    const stillLogin = p.url().includes('/Account/Login');
    await p.shot('T02-wrong-password');
    rec({ id: 'T02', name: 'Қате құпиясөзбен кіру', pre: 'T01-де тіркелген пайдаланушы', steps: 'Дұрыс email, қате құпиясөз енгізу', expected: 'Кіруге тыйым салынады', actual: msg && stillLogin ? '«Email немесе құпиясөз қате», Login бетінде қалды' : p.url(), ok: msg && stillLogin });
  }, 'T02', 'Қате құпиясөз');

  await step(async () => {
    const p = await newPage();
    await p.goto(`${base}/Account/Register`);
    await p.click('main button[type="submit"]');
    await p.waitForTimeout(500);
    const errs = await p.locator('.field-validation-error, .input-validation-error').count();
    const stay = p.url().includes('/Account/Register');
    await p.shot('T11-empty-register');
    rec({ id: 'T11', name: 'Бос формамен тіркелу', pre: 'Жүйеге кірмеген', steps: 'Register формасын бос күйінде жіберу', expected: 'Валидация қателері, пайдаланушы құрылмайды', actual: `${errs} өрісте қате, Register бетінде қалды`, ok: errs > 0 && stay });
  }, 'T11', 'Бос форма');

  await step(async () => {
    const email = `lock${stamp}@test.kz`;
    const r = await newPage(); await register(r, email);
    const p = await newPage();
    let lockedAt = 0;
    for (let i = 1; i <= 6; i++) {
      await login(p, email, `Wrong${i}234`);
      if ((await p.content()).includes('құлыпталды')) { lockedAt = i; break; }
    }
    await p.shot('T12-lockout');
    // Дұрыс құпиясөз де құлып кезінде өтпеуі керек
    await login(p, email, 'Test1234');
    const stillLocked = (await p.content()).includes('құлыпталды');
    rec({ id: 'T12', name: 'Lockout: 5 рет қате құпиясөз', pre: 'Жаңа тіркелген пайдаланушы', steps: 'Қате құпиясөзді қатарынан енгізу, содан кейін дұрыс құпиясөз', expected: '5-әрекетте аккаунт 5 минутқа құлыпталады, дұрыс құпиясөз де өтпейді', actual: lockedAt ? `${lockedAt}-әрекетте құлыпталды; дұрыс құпиясөзбен: ${stillLocked ? 'әлі құлыпта' : 'кірді'}` : 'құлыпталмады', ok: lockedAt === 5 && stillLocked });
  }, 'T12', 'Lockout');

  let createdId = null;
  await step(async () => {
    const first = `Тестжан${String(stamp).slice(-4)}`;
    await admin.goto(`${base}/Students/Create`);
    await admin.fill('input[name="FirstName"]', first);
    await admin.fill('input[name="LastName"]', 'Сынақұлы');
    await admin.fill('input[name="Specialty"]', 'Информатика');
    await admin.fill('input[name="Group"]', 'ИСК-241');
    await admin.fill('input[name="Email"]', `new${stamp}@student.kz`);
    await admin.click('form[enctype="multipart/form-data"] button[type="submit"]');
    await admin.waitForLoadState('networkidle');
    const added = (await admin.content()).includes('қосылды');
    await search(admin, first);
    const href = await admin.locator('a:has-text("Өзгерту")').first().getAttribute('href');
    createdId = href.split('/').pop();
    await admin.goto(`${base}/Students/Edit/${createdId}`);
    await admin.fill('input[name="Specialty"]', 'Киберқауіпсіздік');
    await admin.click('form[enctype="multipart/form-data"] button[type="submit"]');
    await admin.waitForLoadState('networkidle');
    await admin.goto(`${base}/Students/Details/${createdId}`);
    const changed = (await admin.locator('main').innerText()).includes('Киберқауіпсіздік');
    await admin.shot('T04-create-edit');
    rec({ id: 'T04', name: 'Студент қосу және өзгерту', pre: 'Admin болып кірген', steps: 'Create формасын толтыру → сақтау → Edit-те мамандықты «Киберқауіпсіздік» деп өзгерту', expected: 'Өзгеріс дерекқорда сақталады', actual: `Қосылды: ${added}, Details-те жаңа мамандық: ${changed} (Id=${createdId})`, ok: added && changed });
  }, 'T04', 'Қосу/өзгерту');

  await step(async () => {
    const byName = await search(admin, 'айдана');
    const bySpec = await search(admin, 'киберқауіпсіздік');
    await admin.shot('T05-search');
    rec({ id: 'T05', name: 'Аты және мамандығы бойынша іздеу', pre: 'Admin, 13+ студент', steps: '«айдана», содан кейін «киберқауіпсіздік» деп іздеу (кіші әріппен)', expected: 'Сәйкес жазбалар көрсетіледі', actual: `аты бойынша: ${byName} жол, мамандығы бойынша: ${bySpec} жол`, ok: byName >= 1 && bySpec >= 1 });
  }, 'T05', 'Іздеу');

  await step(async () => {
    await search(admin, 'ұлы');
    await admin.click('a.page-link:has-text("Келесі")');
    await admin.waitForLoadState('networkidle');
    const url = decodeURIComponent(admin.url());
    const kept = url.includes('searchString=ұлы') && url.includes('pageNumber=2') && (await admin.inputValue('input[name="searchString"]')) === 'ұлы';
    await admin.shot('T06-paging');
    rec({ id: 'T06', name: 'Іздеу шартымен бет ауыстыру', pre: '«ұлы» бойынша 5-тен көп нәтиже', steps: '«ұлы» деп іздеу → «Келесі»', expected: 'Сүзгі сақталады', actual: url.replace(base, ''), ok: kept });
  }, 'T06', 'Пагинация');

  await step(async () => {
    const n = await search(admin, 'zzzqqq');
    const msg = (await admin.content()).includes('Ештеңе табылмады');
    await admin.shot('T15-empty-search');
    rec({ id: 'T15', name: 'Бос іздеу нәтижесі', pre: 'Admin', steps: '«zzzqqq» деп іздеу', expected: '«Ештеңе табылмады» хабары', actual: `${n} жол, хабар: ${msg}`, ok: n === 0 && msg });
  }, 'T15', 'Бос нәтиже');

  let imgSrc = null;
  await step(async () => {
    await admin.goto(`${base}/Students/Edit/${createdId}`);
    await admin.setInputFiles('#ProfileImage', files.png);
    await admin.click('form[enctype="multipart/form-data"] button[type="submit"]');
    await admin.waitForLoadState('networkidle');
    await admin.goto(`${base}/Students/Details/${createdId}`);
    imgSrc = await admin.locator('main img.rounded-circle').first().getAttribute('src').catch(() => null);
    await admin.shot('T07-upload-png');
    rec({ id: 'T07', name: 'PNG сурет жүктеу', pre: 'T04-те қосылған студент', steps: 'Edit → 256×256 PNG таңдау → сақтау → Details', expected: 'Сурет профильде көрінеді', actual: imgSrc ?? 'сурет жоқ', ok: !!imgSrc && /\/uploads\/students\/[0-9a-f]{32}\.png$/.test(imgSrc) });
  }, 'T07', 'PNG');

  async function badUpload(id, name, file, expectText, shotName, steps) {
    await step(async () => {
      const first = `Қате${id}${String(stamp).slice(-3)}`;
      await admin.goto(`${base}/Students/Create`);
      await admin.fill('input[name="FirstName"]', first);
      await admin.fill('input[name="LastName"]', 'Тестұлы');
      await admin.fill('input[name="Specialty"]', 'Информатика');
      await admin.fill('input[name="Group"]', 'ТЕСТ');
      await admin.fill('input[name="Email"]', `bad${id}${stamp}@test.kz`);
      await admin.setInputFiles('#ProfileImage', file);
      const resp = await Promise.all([admin.waitForNavigation({ waitUntil: 'networkidle' }).catch(() => null), admin.click('form[enctype="multipart/form-data"] button[type="submit"]')]).then(r => r[0]);
      const status = resp ? resp.status() : 0;
      const err = (await admin.locator('#profileImageError').innerText().catch(() => '')).trim();
      await admin.shot(shotName);
      const saved = (await search(admin, first)) > 0;
      rec({ id, name, pre: 'Admin болып кірген', steps, expected: `«${expectText}…» хабары, студент сақталмайды`, actual: `HTTP ${status}; хабар: «${err || '—'}»; сақталды: ${saved}`, ok: err.includes(expectText) && !saved });
    }, id, name);
  }
  await badUpload('T08', 'Рұқсат етілмеген файл (.txt)', files.txt, 'Тек .jpg', 'T08-bad-extension', 'Create формасы + notes.txt файлы');
  // T13: серверлік тексеру — браузердегі тексеруді айналып өтіп, сұранысты тікелей жібереміз
  await step(async () => {
    await admin.goto(`${base}/Students/Create`);
    const token = await admin.inputValue('form[enctype="multipart/form-data"] input[name="__RequestVerificationToken"]');
    const first = `ҮлкенФайл${String(stamp).slice(-3)}`;
    const resp = await admin.request.post(`${base}/Students/Create`, { multipart: {
      __RequestVerificationToken: token, FirstName: first, LastName: 'Тестұлы', Specialty: 'Информатика', Group: 'ТЕСТ', Email: `big${stamp}@test.kz`,
      profileImage: { name: 'photo-3mb.jpg', mimeType: 'image/jpeg', buffer: fs.readFileSync(files.big3) } } });
    const html = await resp.text();
    await admin.setContent(html.replace('<head>', `<head><base href="${base}/">`));
    await admin.shot('T13-too-large-server');
    const msg = html.includes('Файл өлшемі 2 МБ-тан аспауы керек.');
    const saved = (await search(admin, first)) > 0;
    rec({ id: 'T13', name: '2 МБ-тан үлкен файл (3 МБ), серверлік тексеру', pre: 'Admin; браузердегі тексеру айналып өтілген (тікелей POST)', steps: 'Create формасының токенімен 3 МБ JPG-ті тікелей POST ету', expected: '«Файл өлшемі 2 МБ-тан аспауы керек», студент сақталмайды', actual: `HTTP ${resp.status()}; серверден хабар: ${msg}; сақталды: ${saved}`, ok: msg && !saved && resp.status() === 200 });
  }, 'T13', '3 МБ сервер');

  async function clientSize(id, name, file, shotName, steps) {
    await step(async () => {
      const first = `Қате${id}${String(stamp).slice(-3)}`;
      await admin.goto(`${base}/Students/Create`);
      await admin.fill('input[name="FirstName"]', first);
      await admin.fill('input[name="LastName"]', 'Тестұлы');
      await admin.fill('input[name="Specialty"]', 'Информатика');
      await admin.fill('input[name="Group"]', 'ТЕСТ');
      await admin.fill('input[name="Email"]', `bad${id}${stamp}@test.kz`);
      await admin.setInputFiles('#ProfileImage', file);
      await admin.click('form[enctype="multipart/form-data"] button[type="submit"]');
      await admin.waitForTimeout(1500);
      const stayed = admin.url().includes('/Students/Create');
      const err = (await admin.locator('#profileImageClientError').innerText().catch(() => '')).trim();
      await admin.shot(shotName);
      const saved = (await search(admin, first)) > 0;
      rec({ id, name, pre: 'Admin болып кірген', steps, expected: '«Файл өлшемі 2 МБ-тан аспауы керек», форма жіберілмейді, студент сақталмайды', actual: `форма бетінде қалды: ${stayed}; хабар: «${err || '—'}»; сақталды: ${saved}`, ok: stayed && err.includes('2 МБ') && !saved });
    }, id, name);
  }
  await clientSize('T13б', '2 МБ-тан үлкен файл (3 МБ), браузерде', files.big3, 'T13-too-large', 'Create формасы + 3 МБ JPG → Сақтау');
  await clientSize('T16', 'Сұраныс шегінен үлкен файл (6 МБ)', files.big6, 'T16-6mb', 'Create формасы + 6 МБ JPG → Сақтау');

  await step(async () => {
    await admin.goto(`${base}/Students/Delete/${createdId}`);
    await admin.shot('T14-delete-confirm');
    await admin.click('form button.btn-danger');
    await admin.waitForLoadState('networkidle');
    const gone = (await admin.goto(`${base}/Students/Details/${createdId}`)).status() === 404;
    const imgGone = imgSrc ? (await admin.request.get(`${base}${imgSrc}`)).status() === 404 : true;
    rec({ id: 'T14', name: 'Студентті жою (Admin)', pre: 'T04/T07 студенті, суреті бар', steps: 'Delete → «Иә, жою»', expected: 'Жазба және оның суреті жойылады', actual: `Details: ${gone ? '404' : 'әлі бар'}; сурет файлы: ${imgGone ? '404 (өшірілді)' : 'әлі бар'}`, ok: gone && imgGone });
  }, 'T14', 'Жою');
}

// ======================= PROD (уақытша ThrowTest) =======================
if (MODE === 'prod') {
  await step(async () => {
    const p = await newPage();
    const resp = await p.goto(`${base}/Home/ThrowTest`);
    const html = await p.content();
    const leaks = ['InvalidOperationException', 'StackTrace', ' at StudentIdentityApp', 'ThrowTestController', '.cs:line'].filter(x => html.includes(x));
    const shortMsg = html.includes('Қате орын алды');
    await p.shot('T09-production-error');
    rec({ id: 'T09', name: 'Production режимінде қате туғызу', pre: 'Release жинағы, ASPNETCORE_ENVIRONMENT=Production, уақытша /Home/ThrowTest', steps: '/Home/ThrowTest ашу, бетті және журналды тексеру', expected: 'Stack Trace көрсетілмейді, қате журналға жазылады', actual: `HTTP ${resp.status()}; қысқа хабар: ${shortMsg}; бетте техникалық мәлімет: ${leaks.length ? leaks.join(', ') : 'жоқ'}`, ok: resp.status() === 500 && shortMsg && leaks.length === 0 });
  }, 'T09', 'Production қате');
}

// ======================= SMOKE (таза Release) =======================
if (MODE === 'smoke') {
  await step(async () => {
    const p = await newPage();
    const resp = await p.goto(`${base}/`);
    await p.shot('home');
    const devPage = (await p.goto(`${base}/Home/ThrowTest`)).status();
    await login(p, adminEmail, adminPassword);
    await p.goto(`${base}/Students`);
    const info = (await p.locator('nav[aria-label="Беттер"]').innerText().catch(() => '')).replace(/\s+/g, ' ');
    await p.shot('students');
    rec({ id: 'T10', name: 'Release жинағын таза ортада іске қосу', pre: 'dotnet publish -c Release, бөлек папка, жаңа дерекқор (миграция қолмен), Production, құпиялар env арқылы', steps: 'Негізгі бетті ашу → Admin болып кіру → /Students', expected: 'Негізгі бет пен дерекқор ашылады', actual: `Басты бет HTTP ${resp.status()}; ${info}; /Home/ThrowTest: HTTP ${devPage} (уақытша код жойылған)`, ok: resp.status() === 200 && info.includes('13') && devPage === 404 });
  }, 'T10', 'Release');

  await step(async () => {
    const p = await newPage();
    await register(p, `smoke${stamp}@test.kz`);
    const ok1 = p.url().includes('/Students');
    rec({ id: 'S-T01', name: 'Smoke: тіркелу (Release)', pre: 'Таза Release', steps: 'Жаңа пайдаланушы тіркеу', expected: 'Тіркеледі', actual: p.url().replace(base, ''), ok: ok1 });
    const href = await p.locator('a:has-text("Толығырақ")').first().getAttribute('href');
    const dResp = await p.goto(`${base}/Students/Delete/${href.split('/').pop()}`);
    const denied = p.url().includes('AccessDenied') && dResp.status() === 403;
    await p.shot('student-denied');
    rec({ id: 'S-T03', name: 'Smoke: Student → Delete', pre: 'Таза Release, Student', steps: '/Students/Delete/{id}', expected: 'AccessDenied, HTTP 403', actual: `${p.url().replace(base, '')} (HTTP ${dResp.status()})`, ok: denied });
  }, 'S-T01', 'Smoke тіркелу');

  await step(async () => {
    const p = await newPage();
    await login(p, adminEmail, adminPassword);
    const n = await search(p, 'ақпараттық');
    await p.shot('search');
    rec({ id: 'S-T05', name: 'Smoke: іздеу (Release)', pre: 'Таза Release, Admin', steps: '«ақпараттық» деп іздеу', expected: 'Нәтиже шығады', actual: `${n} жол`, ok: n > 0 });
    await search(p, 'айдана');
    await p.click('a:has-text("Өзгерту")');
    await p.waitForLoadState('networkidle');
    const editUrl = p.url();
    await p.setInputFiles('#ProfileImage', files.png);
    await p.click('form[enctype="multipart/form-data"] button[type="submit"]');
    await p.waitForLoadState('networkidle');
    await p.goto(editUrl.replace('/Edit/', '/Details/'));
    const src = await p.locator('main img.rounded-circle').first().getAttribute('src').catch(() => null);
    const imgStatus = src ? (await p.request.get(`${base}${src}`)).status() : 0;
    await p.shot('upload');
    rec({ id: 'S-T07', name: 'Smoke: PNG жүктеу (Release)', pre: 'Таза Release, Admin', steps: 'Айдананың профиліне PNG жүктеу', expected: 'Сурет сақталып, ашылады', actual: `${src ?? 'жоқ'} (HTTP ${imgStatus})`, ok: !!src && imgStatus === 200 });
  }, 'S-T05', 'Smoke іздеу');
}

await browser.close();

// ======================= PRODLOG: қосымша тоқтағаннан кейін журналды тексеру =======================
if (MODE === 'prodlog') {
  const f = path.join(outDir, 'results-prod.json');
  const prev = fs.existsSync(f) ? JSON.parse(fs.readFileSync(f, 'utf8')) : [];
  const log = fs.readFileSync(process.env.APP_LOG, 'utf8');
  const t09 = prev.find(r => r.id === 'T09');
  if (t09) {
    const logged = log.includes('InvalidOperationException') && log.includes('/Home/ThrowTest');
    t09.actual += `; журналда exception және жол: ${logged ? 'бар' : 'жоқ'}`;
    t09.ok = t09.ok && logged;
  }
  const noAuto = log.includes('dotnet ef database update');
  prev.push({ id: 'T17', name: 'Production-да миграция автоматты орындалмайды', pre: 'Release, Production, бос дерекқор', steps: 'Қосымшаны миграциясыз іске қосу, журналды тексеру', expected: 'Миграция қолданылмайды, журналда Critical ескерту', actual: noAuto ? 'Журналда Critical: миграция қолданылмаған, «dotnet ef database update» орындау керек' : 'ескерту табылмады', ok: noAuto });
  fs.writeFileSync(f, JSON.stringify(prev, null, 2));
  prev.forEach(r => console.log(`${r.ok ? 'ӨТТІ  ' : 'ӨТПЕДІ'} ${r.id} ${r.name} — ${r.actual}`));
  process.exit(0);
}
fs.writeFileSync(path.join(outDir, `results-${MODE}.json`), JSON.stringify(results, null, 2));
const failed = results.filter(r => !r.ok).length;
console.log(`\n[${MODE}] Барлығы: ${results.length}, өтпеді: ${failed}`);
process.exit(0);
