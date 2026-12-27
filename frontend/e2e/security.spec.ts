import { expect, request, test } from '@playwright/test';
import { api, assign, fillReport, offline, phone, readyForOffline, sendReport, signIn } from './helpers';

test('quien olvidó la contraseña pone otra con el enlace que le dan en persona', async ({ page, browser }) => {
  // Una cuenta inventada, para no cambiar la contraseña de las que usan las demás pruebas.
  const n = phone();
  const head = await api('jefe.playa');
  const doctor = { userName: `medica.${n}`, email: `medica.${n}@ejemplo.test`, license: `E2E-${n}` };
  const register = await head.post('/api/MedicalReviewer/register', {
    data: { userName: doctor.userName, email: doctor.email, phoneNumber: '50000000', institution: 'Policlínico ficticio', professionalLicense: doctor.license, identityNumber: `900103${n.slice(3)}` },
  });
  expect(register.ok(), await register.text()).toBeTruthy();
  const { id } = (await (await head.get('/api/MedicalReviewer/summary')).json()).find((r: { fullName: string }) => r.fullName === doctor.userName);
  const { link } = await (await head.post(`/api/MedicalReviewer/${id}/activation-link`)).json();
  await page.goto(new URL(link).pathname + new URL(link).search);
  await page.getByLabel('Número de registro profesional').fill(doctor.license);
  await page.getByLabel('Nueva contraseña').fill('Una Frase Vieja 1.');
  await page.getByLabel('Confirmar contraseña').fill('Una Frase Vieja 1.');
  await page.getByRole('button', { name: 'Completar registro' }).click();
  await expect(page.getByText('Registro completado')).toBeVisible();

  await page.goto('/login');
  await page.getByRole('link', { name: 'Olvidé mi contraseña' }).click();
  await page.getByLabel('Su correo de trabajo').fill(doctor.email);
  await page.getByRole('button', { name: 'Pedir el enlace' }).click();
  await expect(page.getByText('Si ese correo tiene cuenta')).toBeVisible();

  // No le llega el correo: su jefe municipal le da el enlace.
  const boss = await (await browser.newContext()).newPage();
  await signIn(boss, 'jefe.playa');
  await boss.goto('/manage-doctors');
  await boss.getByPlaceholder(/nombre|buscar/i).first().fill(doctor.userName);
  await boss.getByText(doctor.userName).first().click();
  await boss.getByRole('button', { name: 'Dar un enlace para otra contraseña' }).first().click();
  const handed = new URL(await boss.getByLabel('Enlace para la cuenta').inputValue());

  await page.goto(handed.pathname + handed.search);
  await page.getByLabel('Contraseña nueva').fill('Una Frase Nueva 2.');
  await page.getByLabel('Escríbala otra vez').fill('Una Frase Nueva 2.');
  await page.getByRole('button', { name: 'Guardar la contraseña' }).click();
  await expect(page.getByText('Listo. Ya puede entrar')).toBeVisible();

  await page.getByRole('link', { name: 'Ir a la página de entrar' }).click();
  await page.getByLabel('Correo').fill(doctor.email);
  await page.getByLabel('Contraseña').fill('Una Frase Nueva 2.');
  await page.getByRole('button', { name: 'Entrar' }).click();
  await expect(page).toHaveURL(/assigned-reports/);
});

test('salir sin conexión cierra también la sesión del servidor cuando la conexión vuelve', async ({ page, context }) => {
  await signIn(page, 'medico2.playa');
  await readyForOffline(page);
  const cookie = (await context.cookies()).find((c) => c.name === 'refreshToken')!;
  expect(cookie).toMatchObject({ httpOnly: true, sameSite: 'Lax' });

  await offline(context, true);
  await page.getByRole('button', { name: 'Menú' }).click();
  await page.getByRole('button', { name: 'Salir', exact: true }).click();
  await expect(page).toHaveURL(/login/);

  const closed = page.waitForResponse((r) => r.url().endsWith('/Authentication/logout') && r.ok());
  await offline(context, false);
  await closed;
  const copy = await request.newContext({ baseURL: new URL(page.url()).origin, extraHTTPHeaders: { Cookie: `refreshToken=${cookie.value}` } });
  expect((await copy.post('/api/Authentication/refresh')).status()).toBe(401);
});

test('en un equipo compartido, quien entra después no encuentra los reportes del anterior', async ({ page, context }) => {
  const report = await sendReport();
  await assign(report.id, 'medico1.playa');
  await signIn(page, 'medico1.playa');
  await expect(page.getByText(report.code)).toBeVisible();
  const copies = () => page.evaluate(() => new Promise<string[]>((resolve) => {
    const open = indexedDB.open('farmacovigilancia');
    open.onsuccess = () => { open.result.transaction('cache').objectStore('cache').getAllKeys().onsuccess = (e) => resolve((e.target as IDBRequest).result); };
  }));
  const own = (await copies()).filter((k) => k.startsWith('user:'));
  expect(own.length).toBeGreaterThan(0);

  // Se va sin salir y la sesión termina sola.
  await context.clearCookies();
  await page.evaluate(() => localStorage.clear());
  await signIn(page, 'medico2.playa');
  await expect.poll(async () => (await copies()).filter((k) => own.includes(k))).toEqual([]);
});

test('si el servidor pide esperar, la familia sabe que está guardado y se envía solo una vez', async ({ page }) => {
  let refused = 0;
  await page.route('**/api/Report/createPublic', async (route) => {
    if (refused++ === 0) await route.fulfill({ status: 429, headers: { 'Retry-After': '4' }, json: { type: 'RateLimitExceeded', message: 'x' } });
    else await route.continue();
  });
  await page.goto('/report');
  await fillReport(page, `Espera ${phone()}`);
  await page.getByRole('button', { name: 'Enviar', exact: true }).click();
  await expect(page.getByText('Hay mucha gente enviando a la vez')).toBeVisible();
  await expect(page.getByRole('button', { name: 'Enviar ahora' })).toHaveCount(0);
  // La conexión que va y viene no lo apura.
  await page.evaluate(() => window.dispatchEvent(new Event('online')));
  await page.waitForTimeout(1000);
  expect(refused).toBe(1);
  await expect(page.getByTestId('code')).toBeVisible({ timeout: 15_000 });
  expect(refused).toBe(2);
});

test('el administrador ve quién abrió y cambió un reporte', async ({ page }) => {
  const report = await sendReport();
  await assign(report.id);
  await (await api('jefe.playa')).get(`/api/Report/municipal/${report.id}`);
  await signIn(page, 'admin.ficticio');
  await page.goto(`/detail/${report.id}`);
  await page.getByText('Quién vio o cambió este reporte').click();
  const trail = page.locator('details');
  await expect(trail).toContainText('jefe.playa: Abrió el reporte');
  await expect(trail).toContainText('jefe.playa: Añadió la asignación a un médico');
  await expect(trail).toContainText('admin.ficticio: Abrió el reporte');
  await expect(trail).toContainText('La familia o la plataforma: Añadió el reporte');
});

test('la página solo carga lo suyo y no se puede meter dentro de otra', async ({ page }) => {
  const response = (await page.goto('/'))!;
  expect(response.headers()).toMatchObject({ 'x-frame-options': 'DENY', 'x-content-type-options': 'nosniff', 'strict-transport-security': 'max-age=2592000' });
  expect(response.headers().server).toBeUndefined();

  // Código metido en la página: no corre ni saca datos.
  const outcome = await page.evaluate(async () => {
    const script = document.createElement('script');
    script.textContent = 'window.colado = true';
    document.body.append(script);
    const out = await fetch('https://ejemplo.test/robo').then(() => 'salió', () => 'bloqueado');
    return { ran: 'colado' in window, out };
  });
  expect(outcome).toEqual({ ran: false, out: 'bloqueado' });
});

test('un envío enorme se rechaza antes de leerlo', async ({ baseURL }) => {
  const http = await request.newContext({ baseURL });
  const response = await http.post('/api/Report/createPublic', { headers: { 'Idempotency-Key': crypto.randomUUID() }, data: { narrative: 'x'.repeat(400_000), reporter: { phoneNumber: phone() } } });
  expect(response.status()).toBe(413);
});
