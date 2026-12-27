import { devices, expect, test } from '@playwright/test';
import AxeBuilder from '@axe-core/playwright';
import { api, assign, countOnServer, fillReport, next, offline, phone, readyForOffline, signIn } from './helpers';

const send = 'Enviar';

test('siete respuestas sin tarjeta de vacunación bastan, y nada se inventa', async ({ page }) => {
  const name = `Ficticia ${phone()}`;
  await page.goto('/report');
  await fillReport(page, name);
  await page.getByRole('button', { name: send }).click();
  await expect(page.getByRole('heading', { name: 'Enviado. Gracias.' })).toBeVisible();
  const code = await page.getByTestId('code').innerText();
  expect(code).toMatch(/^[A-Z2-9]{3}-[A-Z2-9]{3}$/);

  // Without a municipality it waits for the administrator. The reviewer sees it as it was told.
  const admin = await api('admin.ficticio');
  const tray = await (await admin.get('/api/Report/unassigned?pageNumber=1&pageSize=200')).json();
  const report = tray.items.find((r: any) => r.notificationNumber === code);
  expect(report).toMatchObject({ patientName: name, ageMonths: 24, gender: 'Female', vaccines: ['No sabe cuál'], events: ['Fiebre'], isUrgent: false });
  const heads = await (await admin.get('/api/SectionResponsible/GetAll?pageNumber=1&pageSize=50')).json();
  await admin.post(`/api/Report/${report.id}/route`, { data: { sectionResponsibleId: heads.items.find((h: any) => h.userName === 'jefe.playa').id } });
  await assign(report.id);
  const detail = await (await (await api('medico1.playa')).get(`/api/Report/reviewer/${report.id}`)).json();
  expect(detail.vaccinations[0]).toMatchObject({ vaccineId: null, administrationDate: null, datePrecision: 'Approximate', lot: null, doseNumber: 'NotReported', site: 'NotReported', center: null });
  expect(detail.events[0]).toMatchObject({ startDate: null, currentStatus: 'Unknown', intensity: 'NotReported', severityLevel: 'NotReported', visitedDoctor: null, wasHospitalized: null, resultedInDeath: null });
  expect(detail.subject).toMatchObject({ identityNumber: null, isPregnant: null, address: null, municipalityId: null });
});

test('cerrar a mitad, volver sin red y esperar más de siete minutos no pierde nada', async ({ page, context }) => {
  await page.clock.install();
  await page.goto('/report');
  await page.clock.runFor(2000);
  await readyForOffline(page);
  await fillReport(page, 'Ficticia que vuelve', 2);
  await page.clock.runFor(9 * 60 * 1000);
  await expect(page.getByLabel('No sé cuál')).toBeChecked();
  await page.close();

  await offline(context, true);
  const back = await context.newPage();
  await back.goto('/report');
  await back.getByRole('button', { name: 'Seguir donde lo dejé' }).click();
  await expect(back.getByLabel('No sé cuál')).toBeChecked();
  await expect(back.getByLabel('Hace unos días')).toBeChecked();
  await back.getByRole('button', { name: 'Atrás' }).click();
  await expect(back.getByLabel('Fiebre')).toBeChecked();
});

test('sin red termina en «Guardado» y se envía una sola vez al volver', async ({ page, context }) => {
  const name = `Ficticia ${phone()}`;
  await page.goto('/report');
  await readyForOffline(page);
  await offline(context, true); // cut before sending
  await fillReport(page, name);
  await page.getByLabel('Municipio donde vive').selectOption({ label: 'Playa' });
  await page.getByRole('button', { name: send }).click();
  await expect(page.getByRole('heading', { name: 'Guardado', exact: true })).toBeVisible();
  await expect(page.getByText('Pendiente de enviar')).toBeVisible();
  await expect(page.getByText('Enviado')).toHaveCount(0);
  await page.close();

  // The phone was switched off and on, still without a connection.
  const back = await context.newPage();
  await back.goto('/track-report');
  await expect(back.getByText('Pendiente de enviar')).toBeVisible();
  await offline(context, false);
  await expect(back.getByText(/Enviado\. Código/)).toBeVisible({ timeout: 20_000 });
  expect(await countOnServer(name)).toBe(1);
});

test('cortar durante el envío, antes de llegar al servidor, deja un solo reporte', async ({ page }) => {
  const name = `Ficticia ${phone()}`;
  let cuts = 0;
  await page.route('**/api/Report/createPublic', (route) => (cuts++ === 0 ? route.abort('connectionreset') : route.continue()));
  await page.goto('/report');
  await fillReport(page, name);
  await page.getByLabel('Municipio donde vive').selectOption({ label: 'Playa' });
  await page.getByRole('button', { name: send }).click();
  await expect(page.getByRole('heading', { name: 'Guardado', exact: true })).toBeVisible();
  await page.getByRole('button', { name: 'Enviar ahora' }).click();
  await expect(page.getByRole('heading', { name: 'Enviado. Gracias.' })).toBeVisible();
  expect(await countOnServer(name)).toBe(1);
});

test('perder la respuesta cuando el servidor ya lo guardó deja un solo reporte', async ({ page }) => {
  const name = `Ficticia ${phone()}`;
  let lost = 0;
  await page.route('**/api/Report/createPublic', async (route) => {
    if (lost++ > 0) return route.continue();
    expect((await route.fetch()).status()).toBe(201); // the server did store it
    await route.abort('connectionreset');
  });
  await page.goto('/report');
  await fillReport(page, name);
  await page.getByLabel('Municipio donde vive').selectOption({ label: 'Playa' });
  await page.getByRole('button', { name: send }).click();
  await expect(page.getByRole('heading', { name: 'Guardado', exact: true })).toBeVisible();
  expect(await countOnServer(name)).toBe(1);
  await page.getByRole('button', { name: 'Enviar ahora' }).click();
  await expect(page.getByTestId('code')).toBeVisible();
  expect(await countOnServer(name)).toBe(1);
});

test('lo que el servidor rechaza se explica y se corrige sin volver a escribir', async ({ page }) => {
  let first = true;
  await page.route('**/api/Report/createPublic', (route) => {
    if (!first) return route.continue();
    first = false;
    return route.fulfill({ status: 400, json: { message: 'Revise el teléfono: solo números.' } });
  });
  await page.goto('/report');
  await fillReport(page, 'Ficticia que corrige');
  await page.getByRole('button', { name: send }).click();
  await expect(page.getByText('Revise el teléfono: solo números.')).toBeVisible();
  await page.getByRole('button', { name: 'Corregir' }).click();
  await expect(page.getByLabel('Fiebre')).toBeChecked();
  await next(page);
  await next(page);
  await expect(page.getByLabel('Nombre o iniciales de la persona vacunada')).toHaveValue('Ficticia que corrige');
  await page.getByRole('button', { name: send }).click();
  await expect(page.getByRole('heading', { name: 'Enviado. Gracias.' })).toBeVisible();
});

test('con señales de alarma, primero dice que busque atención médica', async ({ page }) => {
  await page.goto('/report');
  await page.getByLabel('Le cuesta respirar').check();
  await expect(page.getByRole('alert')).toContainText('Busque atención médica ahora mismo');
  await next(page);
  await expect(page.getByRole('heading', { name: '¿Qué vacuna le pusieron?' })).toBeVisible();
});

test('«Prefiero que me llamen» solo pide un nombre y un teléfono', async ({ page }) => {
  await page.goto('/report');
  await page.getByRole('button', { name: 'Prefiero que me llamen' }).click();
  await page.getByRole('button', { name: send }).click();
  await expect(page.getByText('Ponga un nombre o unas iniciales.')).toBeVisible();
  await page.getByLabel('Nombre o iniciales de la persona vacunada').fill('P. F.');
  await page.getByLabel('¿A qué teléfono le llamamos?').fill(phone());
  await page.getByRole('button', { name: send }).click();
  await expect(page.getByRole('heading', { name: 'Enviado. Gracias.' })).toBeVisible();
});

test('los datos de «un minuto más» se añaden aunque el reporte siga pendiente', async ({ page, context }) => {
  const name = `Ficticia ${phone()}`;
  await page.goto('/report');
  await readyForOffline(page);
  await offline(context, true);
  await fillReport(page, name);
  await page.getByLabel('Municipio donde vive').selectOption({ label: 'Playa' });
  await page.getByRole('button', { name: send }).click();
  await page.getByRole('button', { name: 'Añadir datos' }).click();
  await page.getByLabel('Lote de la vacuna').fill('FICT-LOTE');
  await page.getByLabel('Sí, en consulta').check();
  await page.getByRole('button', { name: 'Guardar estos datos' }).click();
  await expect(page.getByText('Lo añadimos a su reporte')).toBeVisible();
  await offline(context, false);
  await expect(page.getByTestId('code')).toBeVisible({ timeout: 20_000 });

  const head = await api('jefe.playa');
  await expect(async () => {
    const { items } = await (await head.get(`/api/Report/municipal?state=all&search=${encodeURIComponent(name)}&pageNumber=1&pageSize=5`)).json();
    const detail = await (await head.get(`/api/Report/municipal/${items[0].id}`)).json();
    expect(detail.vaccinations[0].lot).toBe('FICT-LOTE');
    expect(detail.events[0].visitedDoctor).toBe(true);
  }).toPass();
});

test('borrar lo guardado deja el teléfono limpio', async ({ page }) => {
  await page.goto('/report');
  await fillReport(page, 'Ficticia que se borra', 2);
  await page.getByRole('link', { name: 'Mis reportes' }).last().click();
  await page.getByRole('button', { name: 'Borrar lo guardado en este teléfono' }).click();
  await page.getByRole('button', { name: 'Sí, borrar' }).click();
  await expect(page.getByText('no queda nada de sus reportes')).toBeVisible();
  await page.goto('/report');
  await expect(page.getByRole('heading', { name: '¿Qué le pasa?' })).toBeVisible();
  await expect(page.getByLabel('Fiebre')).not.toBeChecked();
});

test('la hoja de papel cabe en una cara y pregunta lo mismo en el mismo orden', async ({ browser }) => {
  const page = await browser.newPage({ ...devices['Desktop Chrome'], baseURL: test.info().project.use.baseURL });
  await page.goto('/report/hoja');
  await expect(page.locator('h1')).toBeVisible();
  const text = await page.locator('main').innerText();
  const order = ['¿Qué le pasa?', '¿Qué vacuna le pusieron?', '¿A quién le pasó?'].map((t) => text.indexOf(t));
  expect(order.every((i, n) => i > 0 && (n === 0 || i > order[n - 1]))).toBe(true);
  const sides = async () => (await page.pdf({ preferCSSPageSize: true })).toString('latin1').match(/\/Type\s*\/Page[^s]/g);
  expect(await sides()).toHaveLength(1);
  // Also in a pilot, which prints its notice above.
  await page.evaluate(() => document.querySelector('main')!.insertAdjacentHTML('beforebegin', '<p style="height:6mm">PILOTO</p>'));
  expect(await sides()).toHaveLength(1);
});

for (const path of ['/', '/report', '/como-se-hace', '/track-report', '/report/hoja', '/login'])
  test(`accesibilidad de ${path}`, async ({ page }) => {
    await page.goto(path);
    await expect(page.locator('h1')).toBeVisible();
    const { violations } = await new AxeBuilder({ page }).withTags(['wcag2a', 'wcag2aa', 'wcag21a', 'wcag21aa']).analyze();
    expect(violations.map((v) => `${v.id}: ${v.nodes[0].html}`)).toEqual([]);
    expect(await page.evaluate(() => document.documentElement.scrollWidth - innerWidth)).toBeLessThanOrEqual(0);
  });

test('la consola no recibe nada', async ({ page }) => {
  const lines: string[] = [];
  page.on('console', (m) => lines.push(m.text()));
  await page.goto('/report');
  await fillReport(page, 'Ficticia y callada');
  await page.getByRole('button', { name: send }).click();
  await expect(page.getByTestId('code')).toBeVisible();
  await signIn(page, 'medico1.playa');
  await expect(page.getByRole('heading', { name: 'Mis reportes' })).toBeVisible();
  expect(lines).toEqual([]);
});
