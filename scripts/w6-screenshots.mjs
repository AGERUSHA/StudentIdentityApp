// 6-апта: функционалды тестілеу және скриншоттар (Playwright).
// Іске қосу: scripts/week6.ps1 өзі шақырады. Қолмен: node w6-screenshots.mjs
// Қажет: қосымша http://localhost:5080 адресінде жұмыс істеп тұруы, ADMIN_EMAIL / ADMIN_PASSWORD env.
import { chromium } from 'playwright';
import fs from 'node:fs';
import path from 'node:path';
import zlib from 'node:zlib';
import { fileURLToPath } from 'node:url';

const here = path.dirname(fileURLToPath(import.meta.url));
const root = path.resolve(here, '..');
const base = process.env.APP_URL ?? 'http://localhost:5080';
const shots = path.join(root, 'screenshots');
const testDir = path.join(here, 'test-files');
fs.mkdirSync(shots, { recursive: true });
fs.mkdirSync(testDir, { recursive: true });

const email = process.env.ADMIN_EMAIL;
const password = process.env.ADMIN_PASSWORD;
if (!email || !password) {
  console.error('ADMIN_EMAIL / ADMIN_PASSWORD берілмеген (user-secrets).');
  process.exit(2);
}

// ---------- Тест файлдары ----------
function crc32(buf) {
  let c, crc = 0xffffffff;
  for (let n = 0; n < buf.length; n++) {
    c = (crc ^ buf[n]) & 0xff;
    for (let k = 0; k < 8; k++) c = c & 1 ? 0xedb88320 ^ (c >>> 1) : c >>> 1;
    crc = (crc >>> 8) ^ c;
  }
  return (crc ^ 0xffffffff) >>> 0;
}
function chunk(type, data) {
  const len = Buffer.alloc(4); len.writeUInt32BE(data.length);
  const td = Buffer.concat([Buffer.from(type), data]);
  const crc = Buffer.alloc(4); crc.writeUInt32BE(crc32(td));
  return Buffer.concat([len, td, crc]);
}
// Дұрыс PNG: 256x256, градиент фон + ортасында дөңгелек
function makePng(w, h) {
  const ihdr = Buffer.alloc(13);
  ihdr.writeUInt32BE(w, 0); ihdr.writeUInt32BE(h, 4);
  ihdr[8] = 8; ihdr[9] = 2; ihdr[10] = 0; ihdr[11] = 0; ihdr[12] = 0;
  const raw = Buffer.alloc((w * 3 + 1) * h);
  for (let y = 0; y < h; y++) {
    raw[y * (w * 3 + 1)] = 0;
    for (let x = 0; x < w; x++) {
      const i = y * (w * 3 + 1) + 1 + x * 3;
      const dx = x - w / 2, dy = y - h / 2.4;
      const inHead = dx * dx + dy * dy < (w / 5) ** 2;
      const inBody = y > h * 0.62 && Math.abs(dx) < (w * 0.36) * Math.sqrt(Math.max(0, 1 - ((y - h) / (h * 0.38)) ** 2));
      if (inHead || inBody) { raw[i] = 245; raw[i + 1] = 245; raw[i + 2] = 250; }
      else { raw[i] = 60 + (x * 80) / w; raw[i + 1] = 110 + (y * 60) / h; raw[i + 2] = 200; }
    }
  }
  return Buffer.concat([
    Buffer.from([0x89, 0x50, 0x4e, 0x47, 0x0d, 0x0a, 0x1a, 0x0a]),
    chunk('IHDR', ihdr), chunk('IDAT', zlib.deflateSync(raw)), chunk('IEND', Buffer.alloc(0)),
  ]);
}
const goodPng = path.join(testDir, 'avatar.png');
fs.writeFileSync(goodPng, makePng(256, 256));
// 3 МБ "jpg": JPEG басы бар, бірақ өлшемі 2 МБ-тан үлкен
const bigJpg = path.join(testDir, 'big-photo.jpg');
const big = Buffer.alloc(3 * 1024 * 1024, 0x11); big[0] = 0xff; big[1] = 0xd8; big[2] = 0xff; big[3] = 0xe0;
fs.writeFileSync(bigJpg, big);
const badTxt = path.join(testDir, 'notes.txt');
fs.writeFileSync(badTxt, 'Бұл сурет емес, мәтіндік файл.');
const fakePng = path.join(testDir, 'fake.png');
fs.writeFileSync(fakePng, 'MZ... бұл .png деп аталған, бірақ сурет емес');

// ---------- Тест нәтижелері ----------
const results = [];
function record(id, name, expected, ok, note = '') {
  results.push({ id, name, expected, ok, note });
  console.log(`${ok ? 'ӨТТІ  ' : 'ӨТПЕДІ'} ${id} ${name}${note ? ' — ' + note : ''}`);
}

const browser = await chromium.launch();
const page = await browser.newPage({ viewport: { width: 1280, height: 860 }, locale: 'kk-KZ' });
const shot = (name) => page.screenshot({ path: path.join(shots, name), fullPage: true });

try {
  // Кіру (Admin)
  await page.goto(`${base}/Account/Login`);
  await page.fill('input[name="Email"]', email);
  await page.fill('input[name="Password"]', password);
  await page.click('button[type="submit"]');
  await page.waitForLoadState('networkidle');
  record('W6-00', 'Admin болып кіру', 'Students бетіне өтеді', page.url().includes('/Students'), page.url());

  // 1) Іздеу (кіші әріппен — регистрге тәуелсіздікті тексеру)
  await page.goto(`${base}/Students`);
  await page.fill('input[name="searchString"]', 'ақпараттық');
  await page.click('form[method="get"] button[type="submit"]');
  await page.waitForLoadState('networkidle');
  const searchRows = await page.locator('tbody tr').count();
  record('W6-01', 'Мамандығы бойынша іздеу ("ақпараттық", кіші әріппен)', '«Ақпараттық жүйелер» студенттері шығады',
    searchRows > 0 && (await page.locator('tbody').innerText()).includes('Ақпараттық жүйелер'), `${searchRows} жол`);
  await shot('w6-search.png');

  // 2) Бос нәтиже
  await page.fill('input[name="searchString"]', 'zzzqqq');
  await page.click('form[method="get"] button[type="submit"]');
  await page.waitForLoadState('networkidle');
  record('W6-02', 'Бос нәтиже', '«Ештеңе табылмады» хабары',
    (await page.content()).includes('Ештеңе табылмады'));
  await shot('w6-empty.png');

  // 3) Бос іздеу — толық тізім, 1-бет
  await page.goto(`${base}/Students?searchString=`);
  const allText = await page.locator('nav[aria-label="Беттер"]').innerText();
  record('W6-03', 'Бос іздеу → толық тізім, бетте 5 жазба', '5 жол, бірнеше бет',
    (await page.locator('tbody tr').count()) === 5, allText.replace(/\s+/g, ' '));

  // 4) Іздеу шартымен екі бет ("ұлы" → тегі бойынша 6 студент → 2 бет)
  await page.fill('input[name="searchString"]', 'ұлы');
  await page.click('form[method="get"] button[type="submit"]');
  await page.waitForLoadState('networkidle');
  const p1Rows = await page.locator('tbody tr').count();
  await shot('w6-page1.png');
  await page.click('a.page-link:has-text("Келесі")');
  await page.waitForLoadState('networkidle');
  const p2Url = decodeURIComponent(page.url());
  const p2Search = await page.inputValue('input[name="searchString"]');
  record('W6-04', 'Іздеу шартымен келесі бетке өту', 'searchString сақталады, 2-бет',
    p1Rows === 5 && p2Url.includes('searchString=ұлы') && p2Url.includes('pageNumber=2') && p2Search === 'ұлы', p2Url.replace(base, ''));
  await shot('w6-page2.png');

  // 5) Бет нөмірі 1-ден кем болмайды
  await page.goto(`${base}/Students?pageNumber=-3`);
  record('W6-05', 'pageNumber=-3', '1-бет көрсетіледі',
    (await page.locator('li.page-item.active').innerText()).trim() === '1');

  // 6) Дұрыс сурет (PNG) — Айдананың профиліне
  await page.goto(`${base}/Students?searchString=Айдана`);
  await page.click('tbody tr >> a:has-text("Өзгерту")');
  await page.waitForLoadState('networkidle');
  const editUrl = page.url();
  await page.setInputFiles('#ProfileImage', goodPng);
  await page.click('form[enctype="multipart/form-data"] button[type="submit"]');
  await page.waitForLoadState('networkidle');
  await page.goto(editUrl.replace('/Edit/', '/Details/'));
  const imgSrc = await page.locator('img.rounded-circle').first().getAttribute('src').catch(() => null);
  record('W6-06', 'Дұрыс PNG жүктеу', 'Сурет профильде көрінеді, атауы Guid',
    !!imgSrc && /^\/uploads\/students\/[0-9a-f]{32}\.png$/.test(imgSrc), imgSrc ?? 'сурет жоқ');
  await shot('w6-valid-image.png');
  // Тізімдегі аватарлар
  await page.goto(`${base}/Students`);
  await shot('w6-list-avatars.png');

  // Create формасын толтыру
  async function fillCreate(first) {
    await page.goto(`${base}/Students/Create`);
    await page.fill('input[name="FirstName"]', first);
    await page.fill('input[name="LastName"]', 'Тестұлы');
    await page.fill('input[name="Specialty"]', 'Информатика');
    await page.fill('input[name="Group"]', 'ТЕСТ-1');
    await page.fill('input[name="Email"]', `test${Date.now()}@test.kz`);
  }
  async function existsByName(first) {
    await page.goto(`${base}/Students?searchString=${encodeURIComponent(first)}`);
    return (await page.locator('tbody tr').count()) > 0;
  }

  // 7) Рұқсат етілмеген кеңейтім (.txt) — accept атрибутын Playwright айналып өтеді, тексеруді сервер жасайды
  await fillCreate('Кеңейтім');
  await page.setInputFiles('#ProfileImage', badTxt);
  await page.click('form[enctype="multipart/form-data"] button[type="submit"]');
  await page.waitForLoadState('networkidle');
  const extErr = (await page.locator('#profileImageError').innerText().catch(() => '')).trim();
  await shot('w6-bad-extension.png');
  record('W6-07', '.txt файлын жүктеу', 'Қате хабары, студент сақталмайды',
    extErr.includes('.jpg') && !(await existsByName('Кеңейтім')), extErr);

  // 8) Тым үлкен файл (3 МБ)
  await fillCreate('Өлшем');
  await page.setInputFiles('#ProfileImage', bigJpg);
  await page.click('form[enctype="multipart/form-data"] button[type="submit"]');
  await page.waitForLoadState('networkidle');
  const sizeErr = (await page.locator('#profileImageError').innerText().catch(() => '')).trim();
  await shot('w6-too-large.png');
  record('W6-08', '3 МБ JPG жүктеу', '«2 МБ-тан аспауы керек», студент сақталмайды',
    sizeErr.includes('2 МБ') && !(await existsByName('Өлшем')), sizeErr);

  // 9) Жалған PNG (мазмұны сурет емес)
  await fillCreate('Жалған');
  await page.setInputFiles('#ProfileImage', fakePng);
  await page.click('form[enctype="multipart/form-data"] button[type="submit"]');
  await page.waitForLoadState('networkidle');
  const fakeErr = (await page.locator('#profileImageError').innerText().catch(() => '')).trim();
  record('W6-09', 'Атауы .png, бірақ мазмұны сурет емес', 'Қабылданбайды (magic bytes)',
    fakeErr.length > 0 && !(await existsByName('Жалған')), fakeErr);

  // 10) uploads бумасындағы скрипт файлы ашылмайды
  const planted = path.join(root, 'wwwroot', 'uploads', 'students', 'test-script.html');
  fs.writeFileSync(planted, '<script>alert(1)</script>');
  const res = await page.request.get(`${base}/uploads/students/test-script.html`);
  fs.rmSync(planted, { force: true });
  record('W6-10', 'uploads ішіндегі .html файлын ашу', '404', res.status() === 404, `HTTP ${res.status()}`);
} catch (e) {
  console.error(e);
  record('W6-ERR', 'Скрипт қатесі', '-', false, String(e.message ?? e));
} finally {
  await browser.close();
}

// Нәтижелерді docs/ ішіне жазу
const docs = path.join(root, 'docs');
fs.mkdirSync(docs, { recursive: true });
const md = [
  '# 6-апта: тестілеу нәтижелері',
  '',
  `Күні: ${new Date().toLocaleString('kk-KZ')}`,
  '',
  '| ID | Сценарий | Күтілетін нәтиже | Мәртебе | Ескерту |',
  '|---|---|---|---|---|',
  ...results.map(r => `| ${r.id} | ${r.name} | ${r.expected} | ${r.ok ? '✅ Өтті' : '❌ Өтпеді'} | ${String(r.note).replace(/\|/g, '/')} |`),
  '',
].join('\n');
fs.writeFileSync(path.join(docs, 'w6-test-results.md'), md);
const failed = results.filter(r => !r.ok).length;
console.log(`\nБарлығы: ${results.length}, өтпеді: ${failed}`);
process.exit(failed ? 1 : 0);
