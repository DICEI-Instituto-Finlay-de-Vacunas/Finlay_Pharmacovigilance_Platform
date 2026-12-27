import { expect, test, type Page } from '@playwright/test';
import AxeBuilder from '@axe-core/playwright';
import { api, assign, offline, phone, readyForOffline, sendReport, signIn } from './helpers';

const close = async (page: Page) => {
  await page.getByLabel('Posible', { exact: true }).check();
  await page.getByLabel('Evento esperado').check();
  await page.getByRole('button', { name: 'Cerrar el reporte' }).click();
};

test('enviar, asignar, revisar con dos síntomas y cerrar', async ({ page, browser }) => {
  const report = await sendReport({ events: ['Fiebre', 'Tos rara'] });

  await signIn(page, 'jefe.playa');
  const card = page.getByRole('listitem').filter({ hasText: report.code });
  await page.getByLabel('Buscar').fill(report.code);
  await page.getByRole('button', { name: 'Buscar' }).click();
  await card.getByRole('combobox').selectOption({ label: 'medico1.playa' });
  await card.getByRole('button', { name: 'Asignar' }).click();
  await expect(page.getByText(`${report.code} es ahora de medico1.playa.`)).toBeVisible();

  const other = await browser.newContext();
  const doctor = await other.newPage();
  await signIn(doctor, 'medico1.playa');
  await expect(doctor).toHaveURL(/assigned-reports/); // straight to the work
  await doctor.getByLabel('Buscar').fill(report.code);
  await doctor.getByRole('button', { name: 'Buscar' }).click();
  await doctor.getByRole('link', { name: new RegExp(report.code) }).click();
  await expect(doctor.getByRole('heading', { name: 'Síntoma 1 de 2' })).toBeVisible();
  await expect(doctor.getByRole('heading', { name: 'Síntoma 2 de 2' })).toBeVisible();
  await doctor.getByLabel('Completar: lot').fill('FICT-9');
  await doctor.getByLabel('Completar: severityLevel').nth(1).selectOption({ label: 'No grave' });
  await close(doctor);
  await expect(doctor).toHaveURL(/assigned-reports$/);

  await expect(async () => {
    const detail = await (await (await api('medico1.playa')).get(`/api/Report/reviewer/${report.id}`)).json();
    expect(detail.status).toBe('Approved');
    expect(detail.vaccinations[0].lot).toBe('FICT-9');
    expect(detail.contributions.every((c: any) => c.by === 'medico1.playa')).toBe(true);
  }).toPass();
  await page.goto('/track-report');
  await page.getByLabel('Código del reporte').fill(report.code.toLowerCase());
  await page.getByRole('button', { name: 'Ver cómo va' }).first().click();
  await expect(page.getByText('Un médico ya lo revisó y lo cerró.')).toBeVisible();
  await other.close();
});

test('el médico llega al reporte número 21 y lo revisa', async ({ page }) => {
  const reports = [];
  for (let i = 0; i < 21; i++) reports.push(await sendReport({ municipalityId: 11 }));
  for (const r of reports) await assign(r.id, 'medico1.matanzas', 'jefe.matanzas');
  const last = reports[20];

  await signIn(page, 'medico1.matanzas');
  await expect(page.getByText(/Página 1 de/)).toBeVisible();
  const card = page.getByRole('link', { name: new RegExp(last.code) });
  for (let n = 2; !(await card.count()); n++) {
    await page.getByRole('button', { name: 'Siguiente' }).click();
    await expect(page.getByText(`Página ${n} de`)).toBeVisible();
  }
  await card.click();
  await page.reload(); // each report has its own address
  await expect(page.getByRole('heading', { name: `Reporte ${last.code}` })).toBeVisible();
  await page.goBack();
  await expect(page).toHaveURL(/pagina=\d/);
});

test('cerrar el navegador a mitad de una revisión y abrirlo sin red conserva lo escrito', async ({ page, context }) => {
  const report = await sendReport({ name: `Ficticia ${phone()}` });
  await assign(report.id, 'medico2.playa');
  await signIn(page, 'medico2.playa');
  await readyForOffline(page);
  await page.goto(`/assigned-reports/${report.id}`);
  await page.getByLabel('Completar: allergies').fill('Ninguna conocida');
  await page.getByLabel('Probable', { exact: true }).check();
  await page.close();

  await offline(context, true);
  const back = await context.newPage();
  await back.goto(`/assigned-reports/${report.id}`);
  await expect(back.getByLabel('Completar: allergies')).toHaveValue('Ninguna conocida');
  await expect(back.getByLabel('Probable', { exact: true })).toBeChecked();
  await expect(back.getByText('Texto inventado para la prueba.')).toBeVisible();

  // It is finished without a connection and leaves by itself afterwards.
  await back.getByLabel('Evento esperado').check();
  await back.getByRole('button', { name: 'Cerrar el reporte' }).click();
  await expect(back.getByText('Evaluado. Pendiente de enviar')).toBeVisible();
  await offline(context, false);
  await expect(back.getByText('Evaluado. Pendiente de enviar')).toHaveCount(0, { timeout: 25_000 });
  const detail = await (await (await api('medico2.playa')).get(`/api/Report/reviewer/${report.id}`)).json();
  expect(detail.review.causality).toBe('Probable');
  expect(detail.subject.allergies).toBe('Ninguna conocida');
});

test('si el reporte cambió entretanto se avisa y no se pisa nada', async ({ page, context }) => {
  const report = await sendReport();
  await assign(report.id, 'medico2.playa');
  await signIn(page, 'medico2.playa');
  await readyForOffline(page);
  await page.goto(`/assigned-reports/${report.id}`);
  await expect(page.getByRole('heading', { name: 'Su evaluación' })).toBeVisible();
  await offline(context, true);
  await page.getByLabel('Completar: address').fill('Calle inventada');
  await close(page);
  await expect(page.getByText('Evaluado. Pendiente de enviar')).toBeVisible();

  // Meanwhile the family adds something from its phone.
  const http = await api('jefe.playa');
  const added = await http.post('/api/Report/complement', { headers: { 'Idempotency-Key': report.key }, data: { fields: [{ target: 'subject', field: 'allergies', value: 'Penicilina' }] } });
  expect(added.status()).toBe(204);

  await offline(context, false);
  await expect(page.getByText('Hay que revisarlo otra vez')).toBeVisible({ timeout: 25_000 });
  await page.getByRole('link', { name: new RegExp(report.code) }).click();
  await page.getByRole('button', { name: 'Ver los datos nuevos y seguir' }).click();
  await expect(page.getByText(/Alergias: Penicilina \(la familia/)).toBeVisible();
  await expect(page.getByLabel('Completar: address')).toHaveValue('Calle inventada');
  await page.getByRole('button', { name: 'Cerrar el reporte' }).click();
  await expect(async () => {
    const detail = await (await (await api('medico2.playa')).get(`/api/Report/reviewer/${report.id}`)).json();
    expect(detail.status).toBe('Approved');
    expect(detail.subject).toMatchObject({ allergies: 'Penicilina', address: 'Calle inventada' });
  }).toPass();
});

test('un reporte de un municipio sin jefe se ve y se envía a quien toca', async ({ page }) => {
  const report = await sendReport({ municipalityId: 1, warning: true });
  await signIn(page, 'admin.ficticio');
  const card = page.getByRole('listitem').filter({ hasText: report.code });
  await expect(page.getByRole('listitem').getByRole('button', { name: 'Enviar' }).first()).toBeVisible();
  for (let n = 2; !(await card.count()); n++) {
    await page.getByRole('button', { name: 'Siguiente' }).click();
    await expect(page.getByText(`Página ${n} de`)).toBeVisible();
    await page.waitForLoadState('networkidle');
  }
  await expect(card).toContainText('Pinar del Río');
  await card.getByRole('combobox').selectOption({ label: 'Playa, La Habana (jefe.playa)' });
  await card.getByRole('button', { name: 'Enviar' }).click();
  await expect(page.getByText(`${report.code} enviado a Playa`)).toBeVisible();
  const { totalCount } = await (await (await api('jefe.playa')).get(`/api/Report/municipal?state=unassigned&search=${report.code}&pageNumber=1&pageSize=5`)).json();
  expect(totalCount).toBe(1);
});

test('el jefe municipal pasa a otro médico un reporte', async ({ page }) => {
  const report = await sendReport();
  await assign(report.id);
  await signIn(page, 'jefe.playa');
  await page.goto(`/manage-reports?ver=asignados&buscar=${report.code}`);
  const card = page.getByRole('listitem').filter({ hasText: report.code });
  await expect(card).toContainText('Lo tiene medico1.playa');
  await card.getByRole('combobox').selectOption({ label: 'medico2.playa' });
  await card.getByRole('button', { name: 'Reasignar' }).click();
  await expect(card).toContainText('Lo tiene medico2.playa');
});

test('quien entra después de otra persona llega a su propio trabajo', async ({ page, browser }) => {
  await page.goto('/assigned-reports?ver=cerrados'); // the page of a reviewer asks to sign in
  await expect(page).toHaveURL(/login/);
  await signIn(page, 'jefe.playa', false);
  await expect(page).toHaveURL(/manage-reports/);

  const owner = await browser.newPage(); // and the owner of the page, to the page
  await owner.goto('/assigned-reports?ver=cerrados');
  await signIn(owner, 'medico1.playa', false);
  await expect(owner).toHaveURL(/assigned-reports\?ver=cerrados/);
  await owner.close();
});

for (const [user, tab] of [['jefe.playa', /^Sin asignar/], ['medico1.playa', /^Por revisar/]] as const)
  test(`pulsar la pestaña abierta o buscar lo mismo dos veces no deja a ${user} esperando`, async ({ page }) => {
    const report = await sendReport();
    if (user !== 'jefe.playa') await assign(report.id);
    await signIn(page, user);
    const list = page.getByRole('listitem').filter({ hasText: report.code });
    await page.getByLabel('Buscar').fill(report.code);
    for (const again of [1, 2]) {
      await page.getByRole('button', { name: 'Buscar' }).click();
      await expect(list, `búsqueda ${again}`).toBeVisible();
      await page.getByRole('button', { name: tab }).click();
      await expect(list, `pestaña ${again}`).toBeVisible();
      await expect(page.getByText('Cargando…')).toHaveCount(0);
    }
  });

test('ante un posible repetido, el jefe municipal lee los dos reportes antes de decidir', async ({ page }) => {
  const same = { name: `Ficticia ${phone()}`, contact: phone() };
  const first = await sendReport({ ...same, narrative: 'Lo cuento por primera vez.' });
  const second = await sendReport({ ...same, narrative: 'No sé si el otro llegó.' });
  await signIn(page, 'jefe.playa');
  await page.goto('/manage-reports?ver=repetidos');
  const pair = page.getByRole('listitem').filter({ hasText: first.code });
  await pair.getByRole('link', { name: `Ver el reporte ${second.code}` }).click();
  await expect(page.getByText('No sé si el otro llegó.')).toBeVisible();
  await page.goBack();
  await pair.getByRole('link', { name: `Ver el reporte ${first.code}` }).click();
  await expect(page.getByText('Lo cuento por primera vez.')).toBeVisible();
  await page.goBack();
  await pair.getByRole('button', { name: 'Es el mismo caso' }).click();
  await expect(page.getByText('Anotado: era el mismo caso.')).toBeVisible();
  await expect(pair).toHaveCount(0);
});

test('el médico pasa a la plataforma un reporte en papel', async ({ page }) => {
  const name = `Ficticia ${phone()}`;
  await signIn(page, 'medico1.playa');
  await page.goto('/staff-report');
  await page.getByLabel('En papel').check();
  await page.getByLabel('Vómitos').check();
  await page.getByRole('button', { name: 'Siguiente' }).click();
  await page.getByLabel('No sé cuál').check();
  await page.getByLabel('Ayer').check();
  await page.getByRole('button', { name: 'Siguiente' }).click();
  await page.getByLabel('Nombre o iniciales de la persona vacunada').fill(name);
  await page.getByLabel('Edad', { exact: true }).fill('7');
  await page.getByLabel('Hombre').check();
  await page.getByLabel('Teléfono de la familia').fill(phone());
  await page.getByRole('button', { name: 'Enviar' }).click();
  await expect(page.getByTestId('code')).toBeVisible();
  const { items } = await (await (await api('jefe.playa')).get(`/api/Report/municipal?state=all&search=${encodeURIComponent(name)}&pageNumber=1&pageSize=5`)).json();
  expect(items[0]).toMatchObject({ source: 'Paper', events: ['Vómitos'] });
});

test('salir borra los datos de este equipo y avisa si hay algo sin enviar', async ({ page, context }) => {
  const report = await sendReport();
  await assign(report.id, 'medico2.playa');
  await signIn(page, 'medico2.playa');
  await readyForOffline(page);
  await page.goto(`/assigned-reports/${report.id}`);
  await expect(page.getByRole('heading', { name: 'Su evaluación' })).toBeVisible();
  await offline(context, true);
  await close(page);
  await expect(page.getByText('Evaluado. Pendiente de enviar')).toBeVisible();
  await page.getByRole('button', { name: 'Menú' }).click();
  await page.getByRole('button', { name: 'Salir', exact: true }).click();
  await expect(page.getByRole('alertdialog')).toContainText('se borra y se pierde');
  await page.getByRole('button', { name: 'Salir y borrar' }).click();
  await expect(page).toHaveURL(/login/);
  const left = await page.evaluate(() => new Promise<number>((resolve) => {
    const open = indexedDB.open('farmacovigilancia');
    open.onsuccess = () => {
      const tx = open.result.transaction(['drafts', 'outbox', 'cache']);
      let total = 0;
      for (const s of ['drafts', 'outbox', 'cache']) tx.objectStore(s).getAllKeys().onsuccess = (e) => { total += (e.target as IDBRequest).result.filter((k: string) => !k.startsWith('public:')).length; };
      tx.oncomplete = () => resolve(total);
    };
  }));
  expect(left).toBe(0);
  expect(await page.evaluate(() => localStorage.length)).toBe(0);
});

const PAGES: Record<string, string[]> = {
  'medico1.playa': ['/assigned-reports', '/staff-report'],
  'jefe.playa': ['/manage-reports', '/manage-reports?ver=atrasados', '/manage-reports?ver=repetidos', '/manage-doctors', '/section-manager-dashboard'],
  'admin.ficticio': ['/unassigned-reports', '/consultation', '/admin-dashboard', '/manage-catalog', '/manage-section-responsible'],
};
for (const [user, paths] of Object.entries(PAGES))
  test(`las pantallas de ${user} se abren sin fallos y caben en el móvil`, async ({ page }) => {
    const errors: string[] = [];
    page.on('pageerror', (e) => errors.push(e.message));
    page.on('console', (m) => { if (m.text().includes('Content Security Policy')) errors.push(m.text()); });
    page.on('response', (r) => { if (r.status() >= 400 && r.url().includes('/api/')) errors.push(`${r.status()} ${r.url()}`); });
    await signIn(page, user);
    for (const path of paths) {
      await page.goto(path, { waitUntil: 'networkidle' });
      await expect(page.locator('h1')).toBeVisible();
      expect(await page.evaluate(() => document.documentElement.scrollWidth - innerWidth), path).toBeLessThanOrEqual(0);
    }
    expect(errors).toEqual([]);
  });

test('accesibilidad de la revisión', async ({ page }) => {
  const report = await sendReport({ warning: true });
  await assign(report.id);
  await signIn(page, 'medico1.playa');
  await page.goto(`/assigned-reports/${report.id}`);
  await expect(page.getByRole('heading', { name: 'Su evaluación' })).toBeVisible();
  const { violations } = await new AxeBuilder({ page }).withTags(['wcag2a', 'wcag2aa', 'wcag21a', 'wcag21aa']).analyze();
  expect(violations.map((v) => `${v.id}: ${v.nodes[0].html}`)).toEqual([]);
});
