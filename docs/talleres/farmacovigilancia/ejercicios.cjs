// Does the five exercises on the practice copy as the sheet says, with the names of taller.yaml, and
// stops if the screen does not end as «resultado» and «solucion» say.   node ejercicios.cjs datos.json
//
// The connection is cut in the browser (as with the plane mode) or, with "servidor", by stopping the
// web of the practice, which is what the facilitator does when it is on the same computer.
const fs = require('fs');
const os = require('os');
const path = require('path');
const { execSync } = require('child_process');
const { chromium, devices } = require('playwright');

const { datos: d, pareja: n, servidor, compose, municipio } = JSON.parse(fs.readFileSync(process.argv[2], 'utf8'));
const { botones: b, letreros: l, menu, pestanas: p, fichas: f, practica } = d;
const phone = (last) => `5000${String(n).padStart(2, '0')}${String(last).padStart(2, '0')}`;
const ok = (condition, text) => { if (!condition) throw new Error(text); };

let browser;
(async () => {
  browser = await chromium.launch();
  const person = async (options = {}) => {
    const context = await browser.newContext({ viewport: { width: 1366, height: 768 }, locale: 'es-CU', ...options });
    context.setDefaultTimeout(20000);
    return { context, page: await context.newPage() };
  };
  const connection = async (context, on) => {
    if (servidor) execSync(`docker compose -f ${compose} ${on ? 'start' : 'stop -t 1'} web`, { stdio: 'ignore' });
    else await context.setOffline(!on);
  };
  const ready = async (page) => { await page.waitForFunction(async () => !!navigator.serviceWorker.controller && (await caches.keys()).length > 0); await page.waitForTimeout(3000); };
  const button = (page, name) => page.getByRole('button', { name, exact: true });
  const sees = (page, text) => page.getByText(text).first().waitFor();
  const tab = (page, name) => page.getByRole('button', { name: new RegExp(`^${name.replace(/[?¿]/g, '.')}`) });
  const count = async (page, name) => Number((await tab(page, name).textContent()).match(/\((\d+)\)/)[1]);
  const signIn = async (page, user) => {
    await page.goto(`${practica.direccion}/login`);
    await page.getByLabel('Correo').fill(`${user}@${practica.correo}`);
    await page.getByLabel('Contraseña').fill(practica.clave);
    await button(page, menu.entrar).click();
    await page.waitForURL((u) => !u.pathname.includes('login'));
  };
  const next = (page) => button(page, b.siguiente).click();
  const evaluate = async (page) => { await page.getByLabel('Posible', { exact: true }).check(); await page.getByLabel('Evento esperado').check(); await button(page, b.cerrar).click(); };
  const done = (number, text) => console.log(`  ejercicio ${number}: ${text}`);

  // 1. Report without a connection, close everything, open and send.
  {
    const { context, page } = await person({ ...devices['Moto G4'] });
    await page.goto(practica.direccion);
    await sees(page, practica.rotulo);
    await ready(page);
    await connection(context, false);
    await page.getByRole('link', { name: b.reportar }).click();
    for (const s of f.pablo.sintomas) await page.getByLabel(s).check();
    await next(page);
    await page.getByLabel(l.no_se).check(); await page.getByLabel(l.dias).check();
    await next(page);
    await page.getByLabel('Nombre o iniciales').fill(f.pablo.persona);
    await page.getByLabel('Edad', { exact: true }).fill(String(f.pablo.edad));
    await page.getByLabel(f.pablo.sexo).check();
    await page.getByLabel('¿A qué teléfono le llamamos?').fill(phone(8));
    await page.getByLabel('Municipio donde vive').selectOption({ label: municipio });
    await button(page, b.enviar).click();
    await page.getByRole('heading', { name: l.guardado, exact: true }).waitFor();
    await sees(page, l.pendiente);
    ok(!(await page.getByText('Enviado').count()), 'Sin conexión dice «Enviado»');
    await page.close(); // the whole browser is closed and opened again, still without a connection
    const back = await context.newPage();
    await back.goto(practica.direccion);
    await button(back, 'Menú').click();
    await back.getByRole('link', { name: menu.mis_reportes }).click();
    await sees(back, l.pendiente);
    await connection(context, true);
    if (await button(back, b.enviar_ahora).count()) await button(back, b.enviar_ahora).click().catch(() => {});
    await sees(back, /Enviado\. Código/);
    done(1, `«${l.guardado}» y, después, ${await back.locator('li strong').first().textContent()}`);
    await context.close();
  }

  const doctor = await person();
  // 2. Review with missing data.
  {
    const { context, page } = doctor;
    await signIn(page, `medico${n}`);
    await sees(page, f.lucia.persona);
    ok(await count(page, p.por_revisar) === d.cifras.por_revisar, `No hay ${d.cifras.por_revisar} reportes: esta pareja ya se usó. Empiece de cero.`);
    ok((await page.getByRole('listitem').filter({ hasText: 'Ejemplo' }).first().textContent()).includes(f.mateo.persona), 'El grave no está primero');
    await ready(page);
    await page.getByRole('link', { name: new RegExp(f.lucia.persona) }).click();
    await sees(page, l.contado);
    await connection(context, false);
    const fill = (field) => page.getByLabel(`Completar: ${field}`).first();
    await fill('vaccineId').selectOption({ label: 'Vacuna ficticia B' });
    await fill('lot').fill('FICT-B-01');
    await fill('administrationDate').fill(new Date(Date.now() - 3 * 86400000).toISOString().slice(0, 10));
    await fill('site').selectOption({ label: 'Muslo izquierdo' });
    await fill('allergies').fill('Ninguna conocida');
    await fill('currentStatus').selectOption({ label: 'Mejorando' });
    await evaluate(page);
    await sees(page, l.evaluado);
    await connection(context, true);
    await page.getByText(l.evaluado).waitFor({ state: 'detached', timeout: 40000 });
    await tab(page, p.cerrados).click();
    await page.getByRole('link', { name: new RegExp(f.lucia.persona) }).click();
    await sees(page, 'Datos añadidos después');
    const text = await page.locator('main').textContent();
    ok(text.includes('Lote: FICT-B-01') && text.includes(`medico${n}`), 'No dice quién aportó el lote');
    const dose = await page.locator('div:has(> dt:text-is("Dosis")) dd').textContent();
    ok(dose === l.no_informado, `La dosis dice «${dose}»`);
    done(2, `completado y cerrado; la dosis, «${dose}»`);
  }

  // 3. A serious case and a possible repetition.
  {
    const { context, page } = doctor;
    await page.goto(`${practica.direccion}/assigned-reports`);
    await sees(page, f.mateo.persona);
    await page.waitForTimeout(1500); // what the list leaves on the device
    await connection(context, false);
    await page.getByRole('link', { name: new RegExp(f.mateo.persona) }).click();
    await sees(page, l.contado);
    await page.getByText(l.consecuencias).first().click();
    await page.getByLabel('Completar: wentToEmergencyRoom').first().selectOption({ label: 'Sí' });
    await evaluate(page);
    await sees(page, l.evaluado);
    await connection(context, true);
    await page.getByText(l.evaluado).waitFor({ state: 'detached', timeout: 40000 });
    await button(page, menu.salir).click();
    await page.waitForURL(/login/);
    await signIn(page, `jefe${n}`);
    await sees(page, 'Daniela Ejemplo');
    for (const [name, value] of [[p.sin_asignar, d.cifras.sin_asignar], [p.atrasados, d.cifras.atrasados], [p.repetidos, d.cifras.repetidos]])
      if (name !== p.sin_asignar) ok(await count(page, name) === value, `${name} no dice ${value}`);
    await tab(page, p.repetidos).click();
    for (const i of [0, 1]) {
      const link = page.getByText(b.leer).nth(i); await link.click();
      await sees(page, d.casos.cases[2 + i].narrative); await page.goBack();
    }
    await button(page, b.mismo).click();
    await sees(page, 'Anotado: era el mismo caso.');
    await tab(page, p.sin_asignar).click();
    await sees(page, 'Daniela Ejemplo');
    ok(await page.getByRole('listitem').filter({ hasText: 'Daniela Ejemplo' }).count() === 1, 'Daniela tiene que quedar una sola vez');
    done(3, 'el grave, primero y cerrado sin conexión; los dos de Daniela, un solo caso');
  }

  // 4. A paper sheet.
  {
    const { context, page } = await person();
    await signIn(page, `medico${n}`);
    await sees(page, menu.mis_reportes);
    await ready(page);
    await page.getByRole('link', { name: menu.pasar }).click();
    await page.getByLabel('En papel').check();
    for (const s of f.rosa.sintomas) await page.getByLabel(s, { exact: true }).check();
    await page.getByLabel('Cuéntelo con sus palabras').fill(f.rosa.relato);
    await next(page);
    await page.getByLabel(f.rosa.vacuna).check(); await page.getByLabel(f.rosa.cuando, { exact: true }).check();
    await next(page);
    await page.getByLabel('Nombre o iniciales').fill(f.rosa.persona);
    await page.getByLabel('Edad', { exact: true }).fill(String(f.rosa.edad));
    await page.getByLabel(f.rosa.sexo).check();
    await page.getByLabel('Teléfono de la familia').fill(phone(9));
    await page.getByLabel('Municipio donde vive').selectOption({ label: municipio });
    await connection(context, false);
    await button(page, b.enviar).click();
    await sees(page, l.pendiente);
    await connection(context, true);
    if (await button(page, b.enviar_ahora).count()) await button(page, b.enviar_ahora).first().click().catch(() => {});
    const code = await page.getByTestId('code').textContent();
    done(4, `pasada, con el código ${code}`);
    await context.close();
  }

  // 5. A late report changes hands.
  {
    const { context, page } = doctor;
    await page.goto(`${practica.direccion}/manage-reports`);
    await sees(page, 'En papel'); // the sheet of the exercise 4, as the head sees it
    await tab(page, p.atrasados).click();
    const late = page.getByRole('listitem').filter({ hasText: 'Andrés Ejemplo' });
    await late.getByText(`colega${n}`).first().waitFor();
    await connection(context, false);
    await late.getByRole('combobox').selectOption({ label: `medico${n}` });
    await late.getByRole('button', { name: b.reasignar }).click();
    await late.getByRole('alert').waitFor();
    const told = await late.getByRole('alert').textContent();
    await connection(context, true);
    await late.getByRole('button', { name: b.reasignar }).click();
    await sees(page, new RegExp(`es ahora de medico${n}`));
    while (await tab(page, p.sin_asignar).click(), await page.getByText('No hay reportes por asignar.').or(page.getByRole('combobox').first()).first().waitFor(), await page.getByRole('combobox').count()) {
      const code = (await page.getByRole('combobox').first().getAttribute('aria-label')).split(' ').pop();
      await page.getByRole('combobox').first().selectOption({ label: `medico${n}` });
      await button(page, b.asignar).first().click();
      await sees(page, `${code} es ahora de medico${n}.`);
    }
    ok(await count(page, p.atrasados) === 0 && await count(page, p.sin_asignar) === 0, 'Queda algo pendiente');
    done(5, `sin conexión avisa («${told}») y no cambia nada; después, reasignado y nada pendiente`);
  }
  await browser.close();
})().catch(async (e) => {
  console.error(`  ✗ ${e.message}`);
  const seen = path.join(os.tmpdir(), 'taller-fallo-ejercicio.png');
  await browser.contexts().at(-1)?.pages().at(-1)?.screenshot({ path: seen }).then(() => console.error(`  La pantalla en ese momento: ${seen}`), () => {});
  if (servidor) execSync(`docker compose -f ${compose} start web`, { stdio: 'ignore' }); process.exit(1);
});
