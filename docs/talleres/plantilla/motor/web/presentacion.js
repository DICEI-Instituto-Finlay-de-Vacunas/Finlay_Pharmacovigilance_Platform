(() => {
  'use strict';
  const stage = document.getElementById('escena');
  const all = [...document.querySelectorAll('.lamina')];
  const bar = document.getElementById('barra');
  const help = document.getElementById('ayuda');
  const black = document.getElementById('negro');
  let short = new URLSearchParams(location.search).has('corta');
  let now = Math.max(0, Math.min(all.length - 1, (parseInt(location.hash.slice(1), 10) || 1) - 1));
  let notes = null;
  const began = Date.now();

  const shown = () => all.filter((s) => !short || s.dataset.corta === '1');
  const fit = () => {
    if (document.body.classList.contains('indice')) return;
    const room = innerHeight - (document.fullscreenElement ? 0 : 44);
    const scale = Math.min(innerWidth / 1920, room / 1080);
    stage.style.transform = `translate(${-960 * scale}px,${(room - 1080 * scale) / 2}px) scale(${scale})`;
    bar.hidden = !!document.fullscreenElement;
  };

  // --- a tour: what to press, and why -----------------------------------------------------------
  const tour = (slide) => {
    if (!slide.classList.contains('recorrido')) return null;
    const total = slide.querySelectorAll('.tramo').length;
    const state = slide.tour || (slide.tour = { at: 1, done: false });
    const paint = () => {
      slide.querySelectorAll('.tramo').forEach((t) => {
        t.classList.toggle('vista', +t.dataset.paso === state.at);
        t.classList.toggle('hecho', +t.dataset.paso === state.at && state.done);
      });
      slide.querySelectorAll('.zona').forEach((z) => {
        const here = +z.dataset.paso === state.at;
        z.classList.toggle('activa', here);
        z.classList.toggle('hecha', here && state.done);
        z.setAttribute('aria-label', here && !state.done ? 'Zona que hay que encontrar' : `Zona ${z.dataset.paso}`);
        if (here) slide.querySelectorAll('.pantalla img').forEach((i) => i.classList.toggle('vista', i.dataset.captura === z.dataset.captura));
      });
      slide.querySelector('.aviso').textContent = state.done ? '' : 'Pulse en la pantalla. Con → se enseña.';
    };
    return {
      paint,
      solve() { state.done = true; paint(); },
      forward() { if (!state.done) { state.done = true; } else if (state.at < total) { state.at += 1; state.done = false; } else return false; paint(); return true; },
      back() { if (state.done) state.done = false; else if (state.at > 1) { state.at -= 1; state.done = true; } else return false; paint(); return true; },
      miss() { if (!state.done) slide.querySelector('.aviso').textContent = 'Ahí no. Busque otra vez, o pulse → para verlo.'; },
    };
  };

  // --- a question --------------------------------------------------------------------------------
  const answer = (slide, n) => {
    const box = slide.querySelector('.cuestion');
    if (!box || box.classList.contains('contestada')) return false;
    const right = +box.dataset.correcta;
    box.classList.add('contestada');
    box.querySelectorAll('.opcion').forEach((o) => {
      if (+o.dataset.n === right) o.classList.add('bien');
      else if (+o.dataset.n === n) o.classList.add('mal');
      o.disabled = true;
    });
    return true;
  };

  const show = (index) => {
    now = index;
    all.forEach((s, i) => s.classList.toggle('vista', i === now));
    const list = shown();
    document.getElementById('cuenta').textContent = `${list.indexOf(all[now]) + 1} / ${list.length}`;
    document.getElementById('modo').textContent = short ? 'Versión corta' : '';
    history.replaceState(null, '', `#${now + 1}`);
    const t = tour(all[now]);
    if (t) t.paint();
    tell();
  };
  const jump = (by) => {
    const list = shown();
    let at = list.indexOf(all[now]);
    if (at < 0) at = list.findIndex((s) => all.indexOf(s) > now) - (by > 0 ? 1 : 0);
    const next = list[at + by];
    if (next) show(all.indexOf(next));
  };
  const forward = () => {
    const slide = all[now];
    const hidden = slide.querySelector('.paso:not(.fuera)');
    if (hidden) { hidden.classList.add('fuera'); return tell(); }
    const t = tour(slide);
    if (t && t.forward()) return tell();
    if (answer(slide, 0)) return tell();
    return jump(1);
  };
  const back = () => {
    const out = all[now].querySelectorAll('.paso.fuera');
    if (out.length) { out[out.length - 1].classList.remove('fuera'); return tell(); }
    const t = tour(all[now]);
    if (t && t.back()) return tell();
    return jump(-1);
  };

  // --- the clock of an exercise ------------------------------------------------------------------
  const clock = (slide) => {
    const box = slide.querySelector('.reloj');
    if (!box) return;
    const face = box.querySelector('span'); const button = box.querySelector('button');
    if (box.left === undefined) box.left = box.dataset.minutos * 60;
    if (box.timer) { clearInterval(box.timer); box.timer = 0; button.textContent = 'Seguir'; return; }
    button.textContent = 'Parar';
    let end = Date.now() + box.left * 1000;
    box.timer = setInterval(() => {
      box.left = Math.max(0, Math.round((end - Date.now()) / 1000));
      face.textContent = `${Math.floor(box.left / 60)}:${String(box.left % 60).padStart(2, '0')}`;
      if (!box.left) { clearInterval(box.timer); box.timer = 0; box.classList.add('fin'); button.textContent = 'Tiempo'; button.disabled = true; }
    }, 250);
  };

  // --- the window of the presenter -----------------------------------------------------------------
  const openNotes = () => {
    notes = window.open('', 'notas', 'width=760,height=620');
    if (!notes) { alert('El navegador no dejó abrir la ventana de notas. Permita las ventanas emergentes de este archivo.'); return; }
    notes.document.title = 'Notas';
    notes.document.body.innerHTML = '<style>body{font:22px/1.45 Arial,sans-serif;margin:24px;color:#111}h1{font-size:26px;margin:0 0 4px}#q{color:#444;font-size:18px;margin:0 0 18px}#s{margin-top:22px;border-top:2px solid #999;padding-top:12px;font-size:18px;color:#333}</style><h1 id="t"></h1><p id="q"></p><div id="n"></div><p id="s"></p>';
    notes.document.addEventListener('keydown', key);
    tell();
  };
  const tell = () => {
    if (!notes || notes.closed) return;
    const list = shown(); const next = list[list.indexOf(all[now]) + 1];
    const put = (id, text) => { notes.document.getElementById(id).textContent = text; };
    put('t', all[now].getAttribute('aria-label'));
    notes.document.getElementById('n').innerHTML = all[now].querySelector('.notas').innerHTML;
    put('s', next ? `Después: ${next.getAttribute('aria-label')}` : 'Es la última.');
    put('q', `Diapositiva ${list.indexOf(all[now]) + 1} de ${list.length} · llevamos ${Math.floor((Date.now() - began) / 60000)} minutos`);
  };
  setInterval(tell, 20000);

  const overview = (on) => {
    document.body.classList.toggle('indice', on);
    if (on) { stage.style.transform = ''; all[now].scrollIntoView({ block: 'center' }); } else { scrollTo(0, 0); fit(); }
    all.forEach((s) => { s.hidden = on && short && s.dataset.corta !== '1'; });
  };

  const key = (e) => {
    if (e.ctrlKey || e.metaKey || e.altKey) return;
    const k = e.key.length === 1 ? e.key.toLowerCase() : e.key;
    const slide = all[now];
    if (k === 'Escape') { help.hidden = true; black.hidden = true; overview(false); return; }
    // A button that has the focus is pressed, as anywhere.
    if ((k === ' ' || k === 'Enter') && e.target.closest && e.target.closest('button')) return;
    const letter = 'abcd'.indexOf(k);
    if (letter >= 0 && slide.querySelector('.cuestion:not(.contestada)') && slide.querySelector(`.opcion[data-n="${letter + 1}"]`)) { answer(slide, letter + 1); return; }
    const does = {
      ArrowRight: forward, PageDown: forward, ' ': forward, Enter: forward, ArrowLeft: back, PageUp: back, Backspace: back,
      Home: () => show(all.indexOf(shown()[0])), End: () => show(all.indexOf(shown().at(-1))),
      n: openNotes, o: () => overview(!document.body.classList.contains('indice')), t: () => clock(slide),
      f: () => (document.fullscreenElement ? document.exitFullscreen() : document.documentElement.requestFullscreen()),
      p: () => { black.hidden = !black.hidden; }, v: () => { short = !short; show(shown().includes(slide) ? now : all.indexOf(shown()[0])); },
      '?': () => { help.hidden = !help.hidden; },
    }[k];
    if (does) { e.preventDefault(); does(); }
  };
  document.addEventListener('keydown', key);
  document.addEventListener('click', (e) => {
    const slide = e.target.closest('.lamina');
    if (document.body.classList.contains('indice') && slide) { overview(false); show(all.indexOf(slide)); return; }
    const button = e.target.closest('button');
    if (button && button.dataset.tecla) key(new KeyboardEvent('keydown', { key: button.dataset.tecla }));
    else if (button && button.matches('.opcion')) answer(slide, +button.dataset.n);
    else if (button && button.closest('.reloj')) clock(slide);
    else if (button && button.matches('.zona')) tour(slide).solve();
    else if (e.target.closest('.pantalla')) tour(slide).miss();
    else if (!help.hidden && !e.target.closest('#ayuda')) help.hidden = true;
  });
  addEventListener('resize', fit);
  document.addEventListener('fullscreenchange', fit);
  fit();
  show(now);
})();
