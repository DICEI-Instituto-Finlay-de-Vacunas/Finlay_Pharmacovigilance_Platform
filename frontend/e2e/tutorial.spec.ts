import { expect, test } from '@playwright/test';
import { offline, readyForOffline } from './helpers';

const report = 'Reportar ya';

test('el tutorial es opcional: ni la portada ni el reporte obligan a verlo, y no tapa el botón de reportar', async ({ page }) => {
  await page.goto('/');
  const button = page.getByRole('link', { name: 'Reportar lo que pasó' });
  const help = page.getByRole('link', { name: /Ver cómo se hace/ });
  const [first, second] = [await button.boundingBox(), await help.boundingBox()];
  expect(second!.y).toBeGreaterThan(first!.y + first!.height); // under the button, never over it
  await button.click(); // Playwright fails if something covers it
  await expect(page.getByRole('heading', { name: '¿Qué le pasa?' })).toBeVisible();
  await expect(page.getByRole('link', { name: report })).toHaveCount(0);
});

test('en cada paso del tutorial se salta con un toque', async ({ page }) => {
  await page.goto('/como-se-hace');
  const steps = Number((await page.getByText(/^1 de \d$/).innerText()).split(' ').pop());
  for (let step = 1; step <= steps; step++) {
    await page.goto('/como-se-hace');
    for (let n = 1; n < step; n++) await page.getByRole('button', { name: 'Siguiente' }).click();
    await expect(page.getByText(`${step} de ${steps}`)).toBeVisible();
    await expect(page.getByRole('link', { name: report })).toBeInViewport({ ratio: 1 });
    await page.getByRole('link', { name: report }).click();
    await expect(page.getByRole('heading', { name: '¿Qué le pasa?' })).toBeVisible();
  }
});

test('el tutorial se lee en menos de un minuto', async ({ page }) => {
  await page.goto('/como-se-hace');
  const steps = page.getByRole('region', { name: 'Cómo se hace' });
  let words = 0;
  for (let more = true; more;) {
    words += (await steps.innerText()).split(/\s+/).length;
    const next = page.getByRole('button', { name: 'Siguiente' });
    more = !!(await next.count());
    if (more) await next.click();
  }
  // 130 words a minute is somebody who reads slowly; two seconds more for each tap.
  expect((words / 130) * 60 + 4 * 2).toBeLessThan(60);
});

test('el tutorial se abre sin conexión, y del tutorial se pasa al reporte', async ({ page, context }) => {
  await page.goto('/');
  await readyForOffline(page);
  await offline(context, true);
  await page.goto('/como-se-hace');
  await page.getByRole('button', { name: 'Siguiente' }).click();
  await expect(page.getByRole('heading', { name: '¿No lo sabe? También vale' })).toBeFocused();
  await page.getByRole('link', { name: report }).click();
  await expect(page.getByRole('heading', { name: '¿Qué le pasa?' })).toBeVisible();
});
