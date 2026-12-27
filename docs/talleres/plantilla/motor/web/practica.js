(() => {
  'use strict';
  const data = JSON.parse(document.getElementById('datos').textContent);
  const sheet = document.getElementById('hoja');
  const list = data.ejercicios;
  let at = -1;
  let results = [];

  const make = (tag, props = {}, ...children) => {
    const e = document.createElement(tag);
    for (const [k, v] of Object.entries(props)) {
      if (k === 'on') e.addEventListener('click', v);
      else if (k in e && k !== 'list') e[k] = v;
      else e.setAttribute(k, v);
    }
    e.append(...children.filter((c) => c !== null && c !== undefined));
    return e;
  };
  const press = (b, on) => b.setAttribute('aria-pressed', String(on));
  const pressed = (b) => b.getAttribute('aria-pressed') === 'true';
  const paper = (d, sentences) => make('article', { className: 'documento' },
    make('p', { className: 'rotulo', textContent: data.rotulo }), make('h3', { textContent: d.titulo }),
    ...(sentences || d.lineas.map((t) => make('p', { textContent: t }))));
  const radio = (options, changed) => {
    const buttons = options.map((o, i) => make('button', { type: 'button', className: 'opcion', 'aria-pressed': 'false', textContent: o.texto || o, on: () => { buttons.forEach((b, j) => press(b, i === j)); changed(i); } }));
    return buttons;
  };
  const freeze = (box) => box.querySelectorAll('button,select').forEach((b) => { b.disabled = true; });

  const kinds = {
    eleccion(x, ready) {
      let chosen = -1;
      const buttons = radio(x.opciones, (i) => { chosen = i; ready(true); });
      return {
        view: make('div', { className: x.documento ? 'dos' : '' }, x.documento ? paper(x.documento) : null, make('div', { role: 'group' }, ...buttons)),
        check() {
          const right = x.opciones.findIndex((o) => o.correcta);
          buttons[right].classList.add('bien');
          if (chosen !== right) buttons[chosen].classList.add('mal');
          return { ok: chosen === right, why: chosen === right ? [x.opciones[right].porque] : [x.opciones[chosen].porque, `Lo correcto: «${x.opciones[right].texto.replace(/\.$/, '')}». ${x.opciones[right].porque}`] };
        },
      };
    },
    decision(x, ready) {
      let verdict = null; let reason = -1;
      const reasons = make('fieldset', { hidden: true });
      const see = () => ready(verdict !== null && reason >= 0);
      const choose = (v) => {
        verdict = v; reason = -1;
        press(yes, v === 'aceptar'); press(no, v === 'rechazar');
        reasons.replaceChildren(make('legend', { textContent: v === 'aceptar' ? '¿Por qué la acepta?' : '¿Qué motivo escribe?' }), ...radio(x.motivos[v].map((m) => m.texto), (i) => { reason = i; see(); }));
        reasons.hidden = false; see();
      };
      const yes = make('button', { type: 'button', className: 'accion', 'aria-pressed': 'false', textContent: '✓ Aceptar', on: () => choose('aceptar') });
      const no = make('button', { type: 'button', className: 'accion', 'aria-pressed': 'false', textContent: '✗ Rechazar', on: () => choose('rechazar') });
      return {
        view: make('div', { className: 'dos' }, paper(x.documento), make('div', {},
          make('div', { className: 'propuesta' }, make('p', { textContent: x.propuesta.que, style: 'margin:0' }), make('p', { className: 'valor', textContent: x.propuesta.valor }), make('p', { textContent: x.propuesta.detalle, style: 'margin:0' })),
          make('div', { className: 'fila', role: 'group', 'aria-label': 'Su decisión' }, yes, no), reasons)),
        check() {
          const good = verdict === x.decision;
          const picked = x.motivos[verdict][reason];
          reasons.querySelectorAll('.opcion').forEach((b, i) => { if (x.motivos[verdict][i].correcta) b.classList.add('bien'); else if (i === reason) b.classList.add('mal'); });
          return { ok: good && !!picked.correcta, half: good && !picked.correcta, why: [picked.porque, x.porque] };
        },
      };
    },
    encuentra(x, ready) {
      const all = [];
      const papers = x.documentos.map((d) => paper(d, d.lineas.map((line) => {
        const b = make('button', { type: 'button', className: 'frase', 'aria-pressed': 'false', textContent: line.texto || line, on: () => { press(b, !pressed(b)); ready(all.some((o) => pressed(o.b))); } });
        all.push({ b, right: !!line.correcta }); return b;
      })));
      return {
        view: make('div', { className: 'dos' }, ...papers),
        check() {
          let ok = true;
          for (const { b, right } of all) { if (right) b.classList.add('bien'); else if (pressed(b)) b.classList.add('mal'); if (right !== pressed(b)) ok = false; }
          return { ok, why: [x.porque] };
        },
      };
    },
    orden(x, ready) {
      const items = x.desorden.map((i) => x.pasos[i - 1]);
      const box = make('ol', { className: 'lista' });
      const draw = (focus) => {
        box.replaceChildren(...items.map((t, i) => {
          const move = (by, sign, label) => make('button', { type: 'button', textContent: sign, 'aria-label': `${label}: ${t}`, disabled: i + by < 0 || i + by >= items.length, on: () => { items.splice(i + by, 0, items.splice(i, 1)[0]); draw([i + by, by]); } });
          return make('li', {}, make('span', { className: 'n', textContent: `${i + 1}.` }), make('span', { textContent: t }), move(-1, '↑', 'Subir'), move(1, '↓', 'Bajar'));
        }));
        if (focus) { const b = box.children[focus[0]].querySelectorAll('button'); (b[focus[1] < 0 ? 0 : 1].disabled ? b[focus[1] < 0 ? 1 : 0] : b[focus[1] < 0 ? 0 : 1]).focus(); }
      };
      draw(); ready(true);
      return { view: box, check() { const ok = items.every((t, i) => t === x.pasos[i]); return { ok, why: ok ? [x.porque] : [`El orden es: ${x.pasos.map((p, i) => `${i + 1}) ${p}`).join(' ')}`, x.porque] }; } };
    },
    pareja(x, ready) {
      const answers = [...new Set(x.pares.map((p) => p.con))].sort((a, b) => a.localeCompare(b, 'es'));
      const rows = x.pares.map((p) => {
        const select = make('select', { 'aria-label': p.esto }, make('option', { value: '', textContent: 'Elija…' }), ...answers.map((a) => make('option', { value: a, textContent: a })));
        select.addEventListener('change', () => ready(rows.every((r) => r.select.value)));
        return { p, select, li: make('li', {}, make('span', { textContent: p.esto, style: 'flex:1 1 320px' }), select) };
      });
      return {
        view: make('ul', { className: 'lista pares' }, ...rows.map((r) => r.li)),
        check() {
          let ok = true;
          for (const r of rows) { const good = r.select.value === r.p.con; ok = ok && good; r.li.append(make('span', { className: 'marca', textContent: good ? `✓ ${r.p.porque}` : `✗ Es «${r.p.con}». ${r.p.porque}` })); }
          return { ok, why: [x.porque] };
        },
      };
    },
  };

  const paint = (...nodes) => { sheet.replaceChildren(...nodes); scrollTo(0, 0); sheet.focus({ preventScroll: true }); };
  const count = () => {
    document.getElementById('cuenta').textContent = at < 0 ? `${list.length} ejercicios` : at < list.length ? `Ejercicio ${at + 1} de ${list.length}` : 'Terminado';
    document.getElementById('avance').value = Math.max(0, at) / list.length;
  };
  const start = () => { at = -1; results = []; count(); paint(make('h2', { textContent: data.saludo }), ...data.entrada.map((t) => make('p', { className: 'entrada', textContent: t })), make('button', { type: 'button', className: 'accion principal', textContent: 'Empezar', on: next })); };
  const next = () => {
    at += 1; count();
    if (at >= list.length) return finish();
    const x = list[at];
    const go = make('button', { type: 'button', className: 'accion principal', textContent: 'Comprobar', disabled: true });
    const kind = kinds[x.tipo](x, (on) => { go.disabled = !on; });
    const told = make('div', { 'aria-live': 'polite' });
    go.addEventListener('click', () => {
      const r = kind.check();
      results[at] = r.ok ? 'bien' : r.half ? 'a medias' : 'para repasar';
      freeze(kind.view); go.hidden = true;
      told.append(make('div', { className: `respuesta ${r.ok ? '' : 'no'}` },
        make('h3', { textContent: r.ok ? '✓ Correcto' : r.half ? '◐ La decisión es buena; el motivo, no' : '✗ No es así' }), ...r.why.map((t) => make('p', { textContent: t }))),
      make('button', { type: 'button', className: 'accion principal', textContent: at + 1 < list.length ? 'Siguiente' : 'Ver el resumen', on: next }));
      told.querySelector('button').focus();
      told.scrollIntoView({ block: 'nearest' });
    });
    paint(make('p', { className: 'tipo', textContent: x.tema }), make('h2', { textContent: x.titulo }), make('p', { className: 'entrada', textContent: x.pide }), kind.view, make('div', { style: 'margin-top:22px' }, go), told);
  };
  const finish = () => {
    const good = results.filter((r) => r === 'bien').length;
    const again = list.filter((_, i) => results[i] !== 'bien');
    paint(make('h2', { textContent: `Ha resuelto bien ${good} de ${list.length}` }),
      make('p', { className: 'entrada', textContent: again.length ? 'Lo que conviene repasar está en la tabla. Esto no es un examen y no queda guardado.' : 'Todo bien. Ahora, con la aplicación.' }),
      make('table', { className: 'resumen' }, make('thead', {}, make('tr', {}, make('th', { textContent: 'Ejercicio' }), make('th', { textContent: 'Resultado' }), make('th', { textContent: 'La idea' }))),
        make('tbody', {}, ...list.map((x, i) => make('tr', {}, make('td', { textContent: x.titulo }), make('td', { textContent: { bien: '✓ Bien', 'a medias': '◐ A medias', 'para repasar': '✗ Para repasar' }[results[i]] }), make('td', { textContent: x.idea }))))),
      make('button', { type: 'button', className: 'accion principal', textContent: 'Empezar de nuevo', on: start }));
  };
  start();
})();
