// UniPortal: 6-апта функционалын тексеру және скриншоттар (Playwright).
// Қосымша APP_URL адресінде жұмыс істеп тұруы керек; ADMIN_EMAIL / ADMIN_PASSWORD env арқылы беріледі.
import { chromium } from 'playwright';
import fs from 'node:fs';
import path from 'node:path';
import zlib from 'node:zlib';
import { fileURLToPath } from 'node:url';

const here = path.dirname(fileURLToPath(import.meta.url));
const root = path.resolve(here, '..');
const base = process.env.APP_URL ?? 'http://localhost:5155';
const shots = path.join(root, 'screenshots');
const tmp = path.join(here, 'tmp');
fs.mkdirSync(shots, { recursive: true });
fs.mkdirSync(tmp, { recursive: true });

// --- тест файлдары ---
function crc32(b) { let c, r = ~0; for (const x of b) { c = (r ^ x) & 0xff; for (let k = 0; k < 8; k++) c = c & 1 ? 0xedb88320 ^ (c >>> 1) : c >>> 1; r = (r >>> 8) ^ c; } return ~r >>> 0; }
function chunk(t, d) { const l = Buffer.alloc(4); l.writeUInt32BE(d.length); const td = Buffer.concat([Buffer.from(t), d]); const c = Buffer.alloc(4); c.writeUInt32BE(crc32(td)); return Buffer.concat([l, td, c]); }
function png(w, h, noise) {
  const hd = Buffer.alloc(13); hd.writeUInt32BE(w, 0); hd.writeUInt32BE(h, 4); hd[8] = 8; hd[9] = 2;
  const raw = Buffer.alloc((w * 3 + 1) * h);
  for (let y = 0; y < h; y++) for (let x = 0; x < w; x++) {
    const i = y * (w * 3 + 1) + 1 + x * 3, dx = x - w / 2, dy = y - h * 0.42;
    const face = dx * dx + dy * dy < (w * 0.2) ** 2, body = y > h * 0.66 && Math.abs(dx) < w * 0.33;
    const n = noise ? Math.random() * 40 : 0;
    raw[i] = face || body ? 250 : 120 + (x * 90) / w + n; raw[i + 1] = face || body ? 236 : 70 + n; raw[i + 2] = face || body ? 220 : 150 + (y * 80) / h;
  }
  return Buffer.concat([Buffer.from([0x89, 0x50, 0x4e, 0x47, 0x0d, 0x0a, 0x1a, 0x0a]), chunk('IHDR', hd), chunk('IDAT', zlib.deflateSync(raw, { level: noise ? 0 : 6 })), chunk('IEND', Buffer.alloc(0))]);
}
const F = {
  good: path.join(tmp, 'menin-suretim.png'),
  gif: path.join(tmp, 'animation.gif'),
  pdf: path.join(tmp, 'document.pdf'),
  big: path.join(tmp, 'ulken-foto.jpg'),
  fake: path.join(tmp, 'zhalgan.png'),
};
fs.writeFileSync(F.good, png(400, 400, false));
fs.writeFileSync(F.gif, Buffer.from('GIF89a\x01\x00\x01\x00\x00\x00\x00;', 'binary'));
fs.writeFileSync(F.pdf, '%PDF-1.4\n% test\n');
const big = Buffer.alloc(Math.round(3.4 * 1024 * 1024), 0x2a); big.set([0xff, 0xd8, 0xff, 0xe0]); fs.writeFileSync(F.big, big);
fs.writeFileSync(F.fake, 'бұл мәтін, сурет емес');

const results = [];
const rec = (no, name, expected, actual, ok) => { results.push({ no, name, expected, actual, ok }); console.log(`${ok ? 'OK  ' : 'FAIL'} ${no}. ${name} — ${actual}`); };

const browser = await chromium.launch();
const page = await (await browser.newContext({ viewport: { width: 1280, height: 820 }, locale: 'kk-KZ' })).newPage();
const shot = (n) => page.screenshot({ path: path.join(shots, n), fullPage: true });
const search = async (q, p) => { await page.goto(`${base}/Students?q=${encodeURIComponent(q)}${p ? `&page=${p}` : ''}`); return page.locator('.up-card').count(); };
const submit = async () => { await Promise.all([page.waitForNavigation({ waitUntil: 'networkidle' }), page.click('main form button[type="submit"]')]); };
const avatarError = async () => (await page.locator('[data-test="avatar-error"]').innerText().catch(() => '')).trim();

async function create(last, file) {
  await page.goto(`${base}/Students/Create`);
  await page.fill('input[name="LastName"]', last);
  await page.fill('input[name="FirstName"]', 'Сынақ');
  await page.fill('input[name="Specialty"]', 'Математика');
  await page.fill('input[name="Email"]', `t${Date.now()}@test.kz`);
  if (file) await page.setInputFiles('input[name="Avatar"]', file);
  await submit();
}

try {
  await page.goto(`${base}/auth/signin`);
  await page.fill('input[name="Email"]', process.env.ADMIN_EMAIL);
  await page.fill('input[name="Password"]', process.env.ADMIN_PASSWORD);
  await submit();
  if (!page.url().includes('/Students')) throw new Error('Admin кіре алмады: ' + page.url());

  let n = await search('омарова');
  rec(1, 'Тегі бойынша іздеу: «омарова»', 'Омарова Ләззат табылады', `${n} нәтиже: ${(await page.locator('.up-card a').allInnerTexts()).join(', ')}`, n === 1);
  n = await search('қауіпсіздік');
  await shot('01-izdeu.png');
  rec(2, 'Мамандық бойынша іздеу: «қауіпсіздік»', '3 студент', `${n} нәтиже`, n === 3);
  n = await search('abcxyz');
  await shot('02-bos-natizhe.png');
  rec(3, 'Жоқ сөзбен іздеу: «abcxyz»', '«табылмады» хабары', `${n} нәтиже, хабар: ${(await page.content()).includes('табылмады')}`, n === 0);
  await page.goto(`${base}/Students`);
  const all = (await page.locator('nav[aria-label="pager"] span').innerText()).trim();
  rec(4, 'Бос іздеу жолы', '12 жазба, 3 бет', all, all.includes('12') && all.includes('/ 3'));

  n = await search('ова');
  await shot('03-bet-1.png');
  await Promise.all([page.waitForNavigation({ waitUntil: 'networkidle' }), page.click('nav[aria-label="pager"] a:has-text("Алға")')]);
  const url2 = decodeURIComponent(page.url());
  const q2 = await page.inputValue('input[name="q"]');
  await shot('04-bet-2.png');
  const n2 = await page.locator('.up-card').count();
  rec(5, '«ова» деп іздеп, 2-бетке өту', 'q сақталады, 2-бет', `${url2.replace(base, '')} (1-бет: ${n}, 2-бет: ${n2})`, n === 5 && n2 === 1 && url2.includes('q=ова') && url2.includes('page=2') && q2 === 'ова');

  await page.goto(`${base}/Students?page=0`);
  const p0 = (await page.locator('nav[aria-label="pager"] .btn-primary').innerText()).trim();
  await page.goto(`${base}/Students?page=99`);
  const p99 = (await page.locator('nav[aria-label="pager"] .btn-primary').innerText()).trim();
  rec(6, 'page=0 және page=99', '1-бет және соңғы бет', `page=0 → ${p0}-бет, page=99 → ${p99}-бет`, p0 === '1' && p99 === '3');

  await search('омарова');
  await Promise.all([page.waitForNavigation({ waitUntil: 'networkidle' }), page.click('.up-card a')]);
  const detailsUrl = page.url();
  await page.goto(detailsUrl.replace('/Details/', '/Edit/'));
  await page.setInputFiles('input[name="Avatar"]', F.good);
  await submit();
  await page.goto(detailsUrl);
  const src = await page.locator('main img.up-avatar').getAttribute('src').catch(() => null);
  await shot('05-durys-suret.png');
  rec(7, 'PNG сурет жүктеу', 'Профильде көрінеді, атауы Guid', src ?? 'сурет жоқ', !!src && /^\/media\/avatars\/[0-9a-f]{32}\.png$/.test(src));

  await create('Гифов', F.gif);
  const eGif = await avatarError();
  await shot('06-kate-keneitim.png');
  await create('Пдфов', F.pdf);
  const ePdf = await avatarError();
  const saved8 = (await search('гифов')) + (await search('пдфов'));
  rec(8, '.gif және .pdf файл жүктеу', 'Рұқсат жоқ, жазба сақталмайды', `gif: «${eGif}»; pdf: «${ePdf}»; сақталды: ${saved8}`, eGif.includes('рұқсат жоқ') && ePdf.includes('рұқсат жоқ') && saved8 === 0);

  await create('Үлкенов', F.big);
  const eBig = await avatarError();
  await shot('07-olshem-shegi.png');
  const saved9 = await search('үлкенов');
  rec(9, '3,4 МБ JPG жүктеу', '2 МБ шегі туралы хабар, сақталмайды', `«${eBig}»; сақталды: ${saved9}`, eBig.includes('2 МБ') && saved9 === 0);

  await create('Жалғанов', F.fake);
  const eFake = await avatarError();
  const saved10 = await search('жалғанов');
  rec(10, 'Кеңейтімі .png, мазмұны мәтін', '«ішкі мазмұны сурет емес»', `«${eFake}»; сақталды: ${saved10}`, eFake.includes('сурет емес') && saved10 === 0);

  const planted = path.join(root, 'App_Data', 'uploads', 'avatars', 'xss.html');
  fs.writeFileSync(planted, '<script>alert(1)</script>');
  const res = await page.request.get(`${base}/media/avatars/xss.html`);
  fs.rmSync(planted, { force: true });
  rec(11, 'Аватар бумасындағы .html файлын ашу', '404', `HTTP ${res.status()}`, res.status() === 404);
} catch (e) {
  console.error(e);
  rec(0, 'Скрипт қатесі', '-', String(e.message ?? e).split('\n')[0], false);
} finally {
  await browser.close();
}

const md = ['# Тестілеу нәтижелері (автоматты, Playwright)', '', `Күні: ${new Date().toISOString().slice(0, 16).replace('T', ' ')} UTC`, '',
  '| № | Сценарий | Күтілетін | Нақты | Нәтиже |', '|---|---|---|---|---|',
  ...results.map(r => `| ${r.no} | ${r.name} | ${r.expected} | ${String(r.actual).replace(/\|/g, '/')} | ${r.ok ? 'Өтті' : 'Өтпеді'} |`), ''];
fs.writeFileSync(path.join(root, 'tests', 'results.md'), md.join('\n'));
fs.writeFileSync(path.join(root, 'tests', 'results.json'), JSON.stringify(results, null, 2));
console.log(`Барлығы ${results.length}, өтпеді ${results.filter(r => !r.ok).length}`);
