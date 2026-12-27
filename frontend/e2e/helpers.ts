import { expect, request, type BrowserContext, type Page } from '@playwright/test';

export const PASSWORD = process.env.E2E_PASSWORD ?? 'Ficticia-2027!';
const BASE = process.env.E2E_URL ?? 'http://localhost:8080';

let n = Date.now() % 1_000_000;
/**
 * Invented and different each time, so that no report looks like a repetition of another. The first
 * digit is the browser that runs the test: two at once must not invent the same person.
 */
export const phone = () => `5${Number(process.env.TEST_PARALLEL_INDEX ?? 0) % 10}${String(++n % 1_000_000).padStart(6, '0')}`;

export const api = async (user: string) => {
  const anonymous = await request.newContext({ baseURL: BASE });
  const login = await anonymous.post('/api/Authentication/login', { data: { email: `${user}@ejemplo.test`, password: PASSWORD } });
  expect(login.ok(), await login.text()).toBeTruthy();
  const { accessToken } = await login.json();
  return request.newContext({ baseURL: BASE, extraHTTPHeaders: { Authorization: `Bearer ${accessToken}` } });
};

export const signIn = async (page: Page, user: string, open = true) => {
  if (open) await page.goto('/login');
  await page.getByLabel('Correo').fill(`${user}@ejemplo.test`);
  await page.getByLabel('Contraseña').fill(PASSWORD);
  await page.getByRole('button', { name: 'Entrar' }).click();
  await expect(page).not.toHaveURL(/login/);
};

/** Sends a report directly to the server. Municipality 10 is Playa, which has a municipal head. */
export const sendReport = async (options: { name?: string; events?: string[]; municipalityId?: number | null; warning?: boolean; contact?: string; narrative?: string } = {}) => {
  const { name = `Ficticia ${phone()}`, events = ['Fiebre'], municipalityId = 10, warning = false, contact = phone(), narrative = 'Texto inventado para la prueba.' } = options;
  const key = crypto.randomUUID();
  const http = await request.newContext({ baseURL: BASE });
  const response = await http.post('/api/Report/createPublic', {
    headers: { 'Idempotency-Key': key },
    data: {
      narrative,
      vaccinatedSubject: { fullName: name, ageMonths: 26, gender: 'Female', municipalityId },
      vaccinations: [{ reportedVaccine: 'No sabe cuál', datePrecision: 'NotReported' }],
      adverseEvents: events.map((reportedAs) => ({ reportedAs, isWarningSign: warning })),
      reporter: { phoneNumber: contact },
    },
  });
  expect(response.ok(), await response.text()).toBeTruthy();
  const { data } = await response.json();
  return { id: data.id as string, code: data.notificationNumber as string, name, key };
};

export const assign = async (reportId: string, reviewer = 'medico1.playa', head = 'jefe.playa') => {
  const http = await api(head);
  const reviewers: { id: string; fullName: string }[] = await (await http.get('/api/MedicalReviewer/summary')).json();
  const response = await http.post('/api/MedicalReviewAssignment/create', {
    data: { aefiReportId: reportId, medicalReviewerId: reviewers.find((r) => r.fullName === reviewer)!.id },
  });
  expect(response.ok(), await response.text()).toBeTruthy();
};

/** How many reports of that person are on the server, looked up as the municipal head would. */
export const countOnServer = async (name: string) => {
  const http = await api('jefe.playa');
  const { totalCount } = await (await http.get(`/api/Report/municipal?state=all&search=${encodeURIComponent(name)}&pageNumber=1&pageSize=10`)).json();
  return totalCount as number;
};

/** Waits until the app can open without a connection. */
export const readyForOffline = async (page: Page) => {
  await page.waitForFunction(async () => !!navigator.serviceWorker.controller && (await caches.keys()).length > 0);
  // Playwright's offline emulation skips the service worker during its first seconds of life. With
  // the server really switched off the page opens from the first moment.
  await page.waitForTimeout(3000);
};

export const offline = (context: BrowserContext, value: boolean) => context.setOffline(value);

export const next = (page: Page) => page.getByRole('button', { name: 'Siguiente' }).click();

/** The seven answers, without the vaccination card. */
export const fillReport = async (page: Page, name: string, upTo: 1 | 2 | 3 = 3) => {
  await page.getByLabel('Fiebre').check();
  if (upTo === 1) return;
  await next(page);
  await page.getByLabel('No sé cuál').check();
  await page.getByLabel('Hace unos días').check();
  if (upTo === 2) return;
  await next(page);
  await page.getByLabel('Nombre o iniciales de la persona vacunada').fill(name);
  await page.getByLabel('Edad', { exact: true }).fill('2');
  await page.getByLabel('Mujer').check();
  await page.getByLabel('¿A qué teléfono le llamamos?').fill(phone());
};
