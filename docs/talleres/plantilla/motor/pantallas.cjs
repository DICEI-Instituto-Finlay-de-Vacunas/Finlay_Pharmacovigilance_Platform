// Works on the application a workshop is about: takes its screens, with the place of the zones
// that are pressed in the presentation, and records its videos. `pantallas.py` calls it.
//
//   node pantallas.cjs trabajo.json
//
// The steps are data, not code, so that whoever knows the screens can write them:
//   {ir: '/ruta'}  {pulsa: sel}  {escribe: {en: sel, texto}}  {elige: {en: sel, opcion}}
//   {archivo: {en: sel, ruta}}  {espera: ms}  {espera_a: sel}  {hasta_que_no: sel}  {muestra: sel}
//   {red: false}  {red: true}   the connection goes and comes back
//   {cierra: true}   closes the page and opens another, as who closes the browser;  {otra_persona: true}  another device
//   {lista_sin_red: true}   waits until the application can open without a connection
//   {descarga: {pulsa: sel, como: fichero}}  {senala: sel}   (this one only in a video: the pointer goes there, and presses nothing)
// A selector is one of Playwright's: role=button[name="Aprobar"], text=..., css.
const fs = require('fs');
const os = require('os');
const path = require('path');
const { chromium } = require('playwright');

const job = JSON.parse(fs.readFileSync(process.argv[2], 'utf8'));

// The value of the option called `name`, or the first that has it when it is written /name/.
async function option(select, name) {
  const inside = /^\/(.+)\/$/.exec(name);
  if (!inside) return { label: name };
  return select.evaluate((e, text) => [...e.options].find((o) => o.label.includes(text)).value, inside[1]);
}

async function step(tab, action, pointer) {
  const { page } = tab;
  const [[what, how]] = Object.entries(action);
  const at = (selector) => page.locator(selector).first();
  const go = async (selector) => { if (pointer) await pointer(at(selector)); };
  switch (what) {
    case 'ir': await page.goto(job.direccion + how); await page.waitForLoadState('networkidle'); break;
    case 'pulsa': await go(how); await at(how).click(); await page.waitForTimeout(350); break;
    case 'escribe':
      await go(how.en);
      if (pointer) { await at(how.en).fill(''); await pointer.type(at(how.en), how.texto); } else await at(how.en).fill(how.texto);
      break;
    case 'elige': await go(how.en); await at(how.en).selectOption(await option(at(how.en), how.opcion)); await page.waitForTimeout(250); break;
    case 'archivo': await page.locator(how.en).setInputFiles(path.resolve(job.carpeta, how.ruta)); await page.waitForTimeout(300); break;
    case 'espera': await page.waitForTimeout(how); break;
    case 'espera_a': await at(how).waitFor(); await page.waitForTimeout(300); break;
    case 'hasta_que_no': await at(how).waitFor({ state: 'hidden', timeout: 20000 }); break;
    case 'muestra': await at(how).evaluate((e) => e.scrollIntoView({ block: 'center' })); await page.waitForTimeout(250); break;
    case 'senala': await go(how); break;
    case 'red': await tab.context.setOffline(!how); await page.waitForTimeout(300); break;
    case 'cierra': await page.close(); await tab.open(); break;
    case 'otra_persona': await tab.context.close(); tab.context = null; await tab.open(); break;
    case 'lista_sin_red': await page.waitForFunction(async () => !!navigator.serviceWorker.controller && (await caches.keys()).length > 0); await page.waitForTimeout(3000); break;
    case 'descarga': {
      const [download] = await Promise.all([page.waitForEvent('download'), at(how.pulsa).click()]);
      await download.saveAs(path.join(job.salida, how.como)); break;
    }
    default: throw new Error(`No existe la acción «${what}»`);
  }
}

// What the screen showed when a step failed: the folder of the job is deleted, this is not.
async function failure(page, name) {
  const file = path.join(os.tmpdir(), `taller-fallo-${name}.png`);
  await page.screenshot({ path: file });
  return `La pantalla en ese momento: ${file}`;
}

// The page in use and its browser. Some steps change them, so everybody asks here for `page`.
async function newTab(browser) {
  const { ancho, alto, escala } = job.tamano;
  const tab = {
    async open() {
      this.context ||= await browser.newContext({ viewport: { width: ancho, height: alto }, deviceScaleFactor: escala, locale: job.idioma, timezoneId: job.zona_horaria || undefined, storageState: job.sesion || undefined });
      // What the workshop does not want in the picture, such as the notice of a test copy.
      if (job.oculta && !this.context.pages().length) await this.context.addInitScript((sel) => addEventListener('DOMContentLoaded', () => { const s = document.createElement('style'); s.textContent = `${sel}{display:none!important}`; document.head.append(s); }), job.oculta);
      this.page = await this.context.newPage();
      this.page.setDefaultTimeout(12000);
    },
  };
  await tab.open();
  return tab;
}

async function captures(browser) {
  const { ancho, alto } = job.tamano;
  const tab = await newTab(browser);
  const places = {};
  for (const shot of job.capturas) {
    try {
      for (const action of shot.acciones || []) await step(tab, action);
      const { page } = tab;
      if (job.avisos) await page.locator(job.avisos).first().waitFor({ state: 'hidden', timeout: 20000 });
      await page.mouse.move(0, 0);
      await page.waitForTimeout(200);
      await page.screenshot({ path: path.join(job.salida, `${shot.nombre}.png`) });
      const zones = {};
      for (const [name, selector] of Object.entries(shot.zonas || {})) {
        const box = await page.locator(selector).first().boundingBox();
        if (!box || box.x < 0 || box.y < 0 || box.x + box.width > ancho + 1 || box.y + box.height > alto + 1) throw new Error(`La zona «${name}» no se ve en la captura`);
        zones[name] = { x: box.x / ancho, y: box.y / alto, w: box.width / ancho, h: box.height / alto };
      }
      places[shot.nombre] = zones;
      console.log(`  ${shot.nombre}`);
    } catch (error) {
      throw new Error(`Captura «${shot.nombre}»: ${error.message}\n${await failure(tab.page, shot.nombre)}`);
    }
  }
  fs.writeFileSync(path.join(job.salida, 'zonas.json'), JSON.stringify(places, null, 1) + '\n');
}

// --- videos -------------------------------------------------------------------------------------

const POINTER = `<svg xmlns="http://www.w3.org/2000/svg" width="34" height="34" viewBox="0 0 24 24"><path d="M4 2l15 11.5-6.6.9 3.8 7-2.9 1.5-3.7-7.1L4 20.6z" fill="#fff" stroke="#000" stroke-width="1.6" stroke-linejoin="round"/></svg>`;

// On a phone there is no arrow: a dot where the finger is.
const FINGER = '<svg xmlns="http://www.w3.org/2000/svg" width="26" height="26" style="margin:-10px 0 0 -8px"><circle cx="13" cy="13" r="11" fill="#0008" stroke="#fff" stroke-width="2.5"/></svg>';

async function video(browser, film) {
  const { ancho, alto } = job.tamano;
  const FPS = 25;
  const frames = path.join(job.salida, film.nombre);
  fs.mkdirSync(frames, { recursive: true });
  const list = []; // [file, seconds]
  const scenes = [];
  let clock = 0; let count = 0; let at = [ancho / 2, alto / 2];

  const tab = await newTab(browser);

  const draw = (pressed) => tab.page.evaluate(([svg, x, y, down, color]) => {
    let p = document.getElementById('taller-puntero');
    if (!p) { p = document.createElement('div'); p.id = 'taller-puntero'; p.setAttribute('aria-hidden', 'true'); p.style.cssText = 'position:fixed;left:0;top:0;z-index:2147483647;pointer-events:none'; p.innerHTML = svg + '<i></i>'; }
    if (p.parentNode !== document.body || p !== document.body.lastElementChild) document.body.appendChild(p);
    p.style.transform = `translate(${x - 5}px,${y - 3}px)`;
    p.querySelector('i').style.cssText = down ? `position:absolute;left:-17px;top:-19px;width:44px;height:44px;border-radius:50%;border:4px solid ${color};background:${color}33` : '';
  }, [film.formato === 'vertical' ? FINGER : POINTER, at[0], at[1], !!pressed, job.color]).catch(() => {});
  const take = async (seconds, pressed) => {
    await draw(pressed);
    const file = path.join(frames, `${String(count++).padStart(5, '0')}.jpg`);
    await tab.page.screenshot({ path: file, type: 'jpeg', quality: 92 });
    list.push([file, seconds]); clock += seconds;
  };
  const move = async (locator, press = true) => {
    await locator.waitFor();
    const seen = await locator.evaluate((e) => { const r = e.getBoundingClientRect(); return r.top >= 70 && r.bottom <= innerHeight - 8; });
    if (!seen) { await take(0.3); await locator.evaluate((e) => e.scrollIntoView({ block: 'center' })); await tab.page.waitForTimeout(250); await take(0.5); }
    const box = await locator.boundingBox();
    const to = [box.x + Math.min(box.width / 2, 160), box.y + box.height / 2];
    const from = at; const distance = Math.hypot(to[0] - from[0], to[1] - from[1]);
    const steps = Math.max(4, Math.min(18, Math.round(distance / 38)));
    for (let i = 1; i <= steps; i++) {
      const t = i / steps; const e = t < 0.5 ? 2 * t * t : 1 - (2 - 2 * t) ** 2 / 2;
      at = [from[0] + (to[0] - from[0]) * e, from[1] + (to[1] - from[1]) * e];
      await take(1 / FPS);
    }
    await tab.page.mouse.move(at[0], at[1]);
    await take(0.25);
    if (press) await take(0.35, true);
  };
  move.type = async (locator, text) => {
    await locator.evaluate((e) => { e.spellcheck = false; });
    const pieces = text.match(/.{1,4}/gs);
    for (const piece of pieces) { await locator.pressSequentially(piece); await take(0.12); }
  };

  for (const scene of film.escenas) {
    const start = clock;
    try {
      for (const action of scene.antes || []) await step(tab, action); // not filmed
      if (scene.antes) await take(0.8);
      for (const action of scene.acciones || []) {
        await step(tab, action, action.senala ? (l) => move(l, false) : move);
        await take('senala' in action ? 0.8 : 0.45);
      }
    } catch (error) {
      throw new Error(`Vídeo «${film.nombre}», escena «${scene.dice}»: ${error.message}\n${await failure(tab.page, film.nombre)}`);
    }
    const missing = scene.segundos - (clock - start);
    if (missing > 0) await take(missing);
    // A notice of this scene does not stay over the next one.
    if (job.avisos) await tab.page.locator(job.avisos).first().waitFor({ state: 'hidden', timeout: 20000 });
    scenes.push({ desde: start, hasta: clock, dice: scene.dice });
  }
  const concat = list.map(([f, s]) => `file '${f}'\nduration ${s.toFixed(3)}`).join('\n') + `\nfile '${list[list.length - 1][0]}'\n`;
  fs.writeFileSync(path.join(frames, 'lista.txt'), concat);
  fs.writeFileSync(path.join(frames, 'escenas.json'), JSON.stringify({ segundos: clock, escenas: scenes }));
  console.log(`  ${film.nombre}: ${Math.round(clock)} s, ${list.length} imágenes`);
}

(async () => {
  // The whole browser, not its small headless version: only this one draws a PDF inside a page.
  const browser = await chromium.launch({ channel: 'chromium', args: [`--lang=${job.idioma}`], env: { ...process.env, LANGUAGE: 'es' } });
  if (job.capturas) await captures(browser);
  if (job.video) await video(browser, job.video);
  await browser.close();
})().catch((error) => { console.error(error.message); process.exit(1); });
