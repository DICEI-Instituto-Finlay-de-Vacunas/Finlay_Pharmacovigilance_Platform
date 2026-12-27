// The paper sheet of the application, blank for the back of the guide of the family, and filled in
// as Rosa left it for the exercise 4.   node hojas.cjs datos.json
const fs = require('fs');
const path = require('path');
const { chromium } = require('playwright');

const { direccion, salida, rosa } = JSON.parse(fs.readFileSync(process.argv[2], 'utf8'));

(async () => {
  const browser = await chromium.launch();
  const page = await browser.newPage();
  await page.goto(`${direccion}/report/hoja`, { waitUntil: 'networkidle' });
  const print = async (name) => {
    const pdf = await page.pdf({ path: path.join(salida, name), preferCSSPageSize: true, printBackground: true });
    const sides = pdf.toString('latin1').match(/\/Type\s*\/Page[^s]/g).length;
    if (sides !== 1) throw new Error(`${name}: ocupa ${sides} caras y tiene que ocupar una`);
  };

  // Handed out to real families, so without the notice of the practice.
  await page.addStyleTag({ content: '[data-testid=pilot]{display:none!important}' });
  await print('hoja-en-blanco.pdf');

  await page.reload({ waitUntil: 'networkidle' });
  const missing = await page.evaluate((r) => {
    const main = document.querySelector('main'); const wrong = [];
    const hand = 'font:italic 700 13pt Arial;color:#111;white-space:nowrap;line-height:1';
    const mark = (text) => {
      const box = [...main.querySelectorAll('span')].find((s) => s.children.length === 1 && s.textContent.trim() === text);
      if (!box) return wrong.push(text);
      box.firstElementChild.style.cssText = `${hand};text-align:center;line-height:.95`; box.firstElementChild.textContent = 'X';
    };
    const write = (label, text) => {
      const at = [...main.querySelectorAll('span')].find((s) => !s.children.length && s.textContent.trim() === label);
      if (!at) return wrong.push(label);
      at.nextElementSibling.style.cssText = hand; at.nextElementSibling.textContent = text;
    };
    for (const s of [...r.sintomas, r.cuando, r.sexo]) mark(s);
    write('Vacuna:', r.vacuna); write('Nombre o iniciales:', r.persona); write('Edad:', `${r.edad}`);
    write('Teléfono:', '(el de su tarjeta)'); write('Municipio donde vive (si quiere):', '(el de su tarjeta)');
    const line = [...main.querySelectorAll('p')].find((p) => p.textContent.startsWith('Cuéntelo con sus palabras')).nextElementSibling;
    line.style.cssText = `${hand};padding-top:6px`; line.textContent = r.relato;
    return wrong;
  }, rosa);
  if (missing.length) throw new Error(`La hoja no tiene: ${missing.join(', ')}`);
  await print('hoja-de-rosa.pdf');
  await browser.close();
})().catch((e) => { console.error(e.message); process.exit(1); });
