// The browser of the generators. It takes a list of tasks in a JSON file and does them with
// one Chromium, without network: a piece that needed it would fail here and not in the room.
//
//   node navegador.cjs tareas.json
//
// pdf   {html, salida, pie?}                 a document, with page numbers
// lamina {html, salida, ancho, alto}         a page as it is, without margins
// imagen {html, salida, ancho, alto, escala?, transparente?}
const fs = require('fs');
const path = require('path');
const { pathToFileURL } = require('url');
const { chromium } = require('playwright');

const escape = (t) => t.replace(/[&<>]/g, (c) => ({ '&': '&amp;', '<': '&lt;', '>': '&gt;' })[c]);

async function main() {
  const tasks = JSON.parse(fs.readFileSync(process.argv[2], 'utf8'));
  const browser = await chromium.launch();
  const work = async (task) => {
    const context = await browser.newContext({
      viewport: { width: task.ancho || 1000, height: task.alto || 1200 },
      deviceScaleFactor: task.escala || 1,
      offline: true,
    });
    const page = await context.newPage();
    page.on('pageerror', (e) => { throw e; });
    await page.goto(pathToFileURL(path.resolve(task.html)).href + (task.consulta || ''));
    await page.evaluate(() => document.fonts.ready);
    fs.mkdirSync(path.dirname(task.salida), { recursive: true });
    if (task.tipo === 'imagen') {
      await page.screenshot({ path: task.salida, omitBackground: !!task.transparente });
    } else if (task.tipo === 'lamina') {
      await page.pdf({ path: task.salida, width: `${task.ancho}px`, height: `${task.alto}px`, printBackground: true, tagged: true });
    } else {
      await page.pdf({
        path: task.salida, preferCSSPageSize: true, printBackground: true, tagged: true, displayHeaderFooter: true,
        headerTemplate: '<span></span>',
        footerTemplate: `<div style="width:100%;margin:0 16mm;font:7.5pt Arial;color:#333;display:flex;justify-content:space-between"><span>${escape(task.pie || '')}</span><span><span class="pageNumber"></span> de <span class="totalPages"></span></span></div>`,
      });
    }
    await context.close();
  };
  const queue = [...tasks];
  await Promise.all([0, 1, 2].map(async () => { while (queue.length) await work(queue.shift()); }));
  await browser.close();
}
main().catch((e) => { console.error(e); process.exit(1); });
