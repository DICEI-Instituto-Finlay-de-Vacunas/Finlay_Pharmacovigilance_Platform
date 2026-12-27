// Walks through the presentation and the practice as a person would, with the network cut.
//   node comprobar.cjs <presentation.html> <practice.html> [folder for screenshots]
// Fails if anything asks for the network, throws, does not fit or cannot be finished.
'use strict';
const path = require('path');
const { chromium } = require('playwright');

const [deck, practice, shots] = process.argv.slice(2);
const wrong = [];
const check = (ok, text) => { if (!ok) wrong.push(text); };

const open = async (browser, file, size) => {
  const context = await browser.newContext({ viewport: size, offline: true });
  const page = await context.newPage();
  page.on('pageerror', (e) => wrong.push(`${path.basename(file)}: ${e.message}`));
  page.on('request', (r) => { if (/^(https?|wss?):/.test(r.url())) wrong.push(`${path.basename(file)} pide a la red ${r.url()}`); });
  await page.goto(`file://${path.resolve(file)}`);
  await page.evaluate(() => document.fonts.ready);
  return page;
};

const spills = (page) => page.evaluate(() => {
  const s = document.querySelector('.lamina.vista');
  const area = s.getBoundingClientRect(); const out = [];
  for (const e of s.querySelectorAll('h1,h2,h3,p,li,button,aside,.dos>div')) {
    const r = e.getBoundingClientRect();
    if (!r.width) continue;
    if (r.bottom > area.bottom + 1 || r.right > area.right + 1 || r.left < area.left - 1 || r.top < area.top - 1) out.push(e.textContent.slice(0, 50) || e.className);
    if (e.scrollWidth > e.clientWidth + 2 && getComputedStyle(e).display !== 'inline' && !e.closest('.pantalla')) out.push(`cortado: ${e.textContent.slice(0, 50)}`);
  }
  const foot = s.querySelector('.pie'); const last = [...s.querySelectorAll('li,.lema')].pop();
  if (foot && last && last.getBoundingClientRect().bottom > foot.getBoundingClientRect().top) out.push('el pie tapa el texto');
  const clock = s.querySelector('.reloj'); const title = s.querySelector('h2');
  if (clock && title && title.getBoundingClientRect().top < clock.getBoundingClientRect().bottom && title.getBoundingClientRect().right > clock.getBoundingClientRect().left && title.scrollWidth > title.clientWidth) out.push('el reloj tapa el título');
  return out;
});

const presentation = async (browser) => {
  const page = await open(browser, deck, { width: 1366, height: 768 });
  const total = await page.locator('.lamina').count();
  const at = () => page.evaluate(() => [...document.querySelectorAll('.lamina')].findIndex((s) => s.classList.contains('vista')));
  const name = () => page.evaluate(() => document.querySelector('.lamina.vista').getAttribute('aria-label'));
  // 1. All of it with the arrow key alone.
  let presses = 0;
  for (let n = 0; n < total; n += 1) {
    check(await at() === n, `la flecha no llega a la diapositiva ${n + 1}`);
    while (await at() === n && presses < 1000) {
      const out = await spills(page);
      check(!out.length, `«${await name()}»: no cabe ${[...new Set(out)].join(' | ')}`);
      if (shots) await page.screenshot({ path: `${shots}/p${String(n + 1).padStart(2, '0')}.png` });
      await page.keyboard.press('ArrowRight'); presses += 1;
      if (n === total - 1 && presses > 1 && !(await page.locator('.lamina.vista .paso:not(.fuera)').count())) break;
    }
  }
  // 2. Back to the start.
  await page.keyboard.press('Home');
  check(await at() === 0, 'Inicio no vuelve a la primera');
  await page.close();
  // 3. Tours and questions with the mouse, in a page nobody has touched.
  const mouse = await open(browser, deck, { width: 1366, height: 768 });
  const kinds = await mouse.locator('.lamina').evaluateAll((all) => all.map((s) => s.className));
  for (const [n, kind] of kinds.entries()) {
    if (!/recorrido|pregunta|ejercicio/.test(kind)) continue;
    const there = () => mouse.evaluate(() => [...document.querySelectorAll('.lamina')].findIndex((s) => s.classList.contains('vista')));
    while (await there() < n) await mouse.keyboard.press('ArrowRight');
    const here = mouse.locator('.lamina.vista');
    if (kind.includes('recorrido')) {
      const steps = await here.locator('.tramo').count();
      for (let s = 1; s <= steps; s += 1) {
        const zone = here.locator('.zona.activa');
        const box = await zone.boundingBox(); const screen = await here.locator('.pantalla').boundingBox();
        const away = box.y > screen.y + screen.height / 2 ? screen.y + 12 : screen.y + screen.height - 12;
        await mouse.mouse.click(screen.x + screen.width / 2, away);
        check((await here.locator('.aviso').textContent()).startsWith('Ahí no'), `recorrido ${n + 1}: un clic fuera no avisa`);
        await mouse.mouse.click(box.x + box.width / 2, box.y + box.height / 2);
        check(await here.locator('.tramo.vista.hecho .explica').isVisible(), `recorrido ${n + 1}, paso ${s}: el clic en la zona no la da por buena`);
        if (s < steps) await mouse.keyboard.press('ArrowRight');
      }
    } else if (kind.includes('pregunta')) {
      const right = +(await here.locator('.cuestion').getAttribute('data-correcta'));
      await here.locator(`.opcion:not([data-n="${right}"])`).first().click();
      check(await here.locator('.opcion.mal').count() === 1 && await here.locator('.opcion.bien').count() === 1, `pregunta ${n + 1}: no marca lo contestado`);
      check(await here.locator('.porque').isVisible(), `pregunta ${n + 1}: no explica el porqué`);
    } else {
      const face = here.locator('.reloj span'); const before = await face.textContent();
      await mouse.keyboard.press('t'); await mouse.waitForTimeout(1400);
      check(await face.textContent() !== before, `ejercicio ${n + 1}: el reloj no anda`);
      await mouse.keyboard.press('t');
    }
  }
  // 4. Notes, help, black, overview, short version.
  const [notes] = await Promise.all([mouse.waitForEvent('popup'), mouse.keyboard.press('n')]);
  check((await notes.locator('#n').textContent()).length > 10, 'la ventana de notas sale vacía');
  await notes.close();
  await mouse.keyboard.press('?'); check(await mouse.locator('#ayuda').isVisible(), 'la ayuda no sale');
  await mouse.keyboard.press('Escape'); check(!await mouse.locator('#ayuda').isVisible(), 'la ayuda no se cierra');
  await mouse.keyboard.press('p'); check(await mouse.locator('#negro').isVisible(), 'la pantalla negra no sale');
  await mouse.keyboard.press('Escape');
  await mouse.keyboard.press('o');
  if (shots) await mouse.screenshot({ path: `${shots}/indice.png` });
  await mouse.locator('.lamina').nth(1).click();
  check(await mouse.evaluate(() => location.hash) === '#2', 'el índice no lleva a la diapositiva pulsada');
  await mouse.keyboard.press('v'); await mouse.keyboard.press('Home');
  const short = await mouse.locator('.lamina[data-corta="1"]').count();
  check((await mouse.locator('#cuenta').textContent()).endsWith(`/ ${short}`), 'la versión corta no cuenta bien');
  await mouse.close();
  console.log(`  presentación: ${total} diapositivas (${short} en la versión corta), ${presses} pulsaciones de principio a fin`);
};

const exercise = async (browser, good) => {
  const page = await open(browser, practice, good ? { width: 1366, height: 768 } : { width: 390, height: 844 });
  const data = await page.evaluate(() => JSON.parse(document.getElementById('datos').textContent));
  await page.getByRole('button', { name: 'Empezar' }).click();
  for (const [n, x] of data.ejercicios.entries()) {
    const go = page.getByRole('button', { name: 'Comprobar', exact: true });
    if (x.tipo !== 'orden') check(await go.isDisabled(), `«${x.titulo}»: deja comprobar sin contestar`);
    if (x.tipo === 'eleccion') {
      await page.locator('.opcion').nth(x.opciones.findIndex((o) => !!o.correcta === good)).click();
    } else if (x.tipo === 'decision') {
      const other = x.decision === 'aceptar' ? 'rechazar' : 'aceptar'; const verdict = good ? x.decision : other;
      await page.locator('.accion', { hasText: verdict === 'aceptar' ? 'Aceptar' : 'Rechazar' }).click();
      await page.locator('fieldset .opcion').nth(good ? x.motivos[verdict].findIndex((m) => m.correcta) : 0).click();
    } else if (x.tipo === 'encuentra') {
      const lines = x.documentos.flatMap((d) => d.lineas);
      for (const [i, l] of lines.entries()) if (!!l.correcta === good) await page.locator('.frase').nth(i).click();
    } else if (x.tipo === 'pareja') {
      const answers = [...new Set(x.pares.map((p) => p.con))];
      for (const [i, p] of x.pares.entries()) await page.locator('select').nth(i).selectOption(good ? p.con : answers.find((a) => a !== p.con));
    } else if (good) {
      for (let i = 0; i < x.pasos.length; i += 1) {
        // The one that goes in this place climbs until it gets there, with the keyboard.
        for (let from = (await page.locator('.lista li > span:nth-child(2)').allTextContents()).indexOf(x.pasos[i]); from > i; from -= 1) {
          await page.locator('.lista li').nth(from).getByRole('button').first().focus(); await page.keyboard.press('Enter');
        }
      }
    }
    if (shots) await page.screenshot({ path: `${shots}/e${n + 1}-${good ? 'bien' : 'mal'}-antes.png`, fullPage: true });
    await go.click();
    const answer = page.locator('.respuesta');
    check((await answer.locator('h3').textContent()).startsWith('✓') === good, `«${x.titulo}»: ${good ? 'da por mala la respuesta buena' : 'da por buena la mala'}`);
    check(await answer.locator('p').count() > 0, `«${x.titulo}»: no explica el porqué`);
    if (shots) await page.screenshot({ path: `${shots}/e${n + 1}-${good ? 'bien' : 'mal'}.png`, fullPage: true });
    const wide = await page.evaluate(() => document.documentElement.scrollWidth - innerWidth);
    check(wide <= 0, `«${x.titulo}»: se sale ${wide} px a lo ancho`);
    await page.getByRole('button', { name: /Siguiente|Ver el resumen/ }).click();
  }
  const end = await page.locator('h2').textContent();
  check(end === `Ha resuelto bien ${good ? data.ejercicios.length : 0} de ${data.ejercicios.length}`, `el resumen dice «${end}»`);
  check(await page.evaluate(() => document.documentElement.scrollWidth <= innerWidth), 'el resumen se sale a lo ancho');
  if (shots) await page.screenshot({ path: `${shots}/e-fin-${good ? 'bien' : 'mal'}.png`, fullPage: true });
  await page.close();
  if (good) console.log(`  práctica: ${data.ejercicios.length} ejercicios, resueltos bien y mal`);
};

(async () => {
  const browser = await chromium.launch();
  await Promise.all([presentation(browser), exercise(browser, true), exercise(browser, false)]);
  await browser.close();
  for (const w of new Set(wrong)) console.error(`  ✗ ${w}`);
  process.exitCode = wrong.length ? 1 : 0;
})().catch((e) => { console.error(e); process.exit(1); });
