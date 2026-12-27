"""The interactive presentation: ``presentacion.yaml`` as one HTML file that opens without network.

Kinds of slide (``tipo``): portada, seccion, puntos, comparacion, recorrido,
pregunta, ejercicio and cierre. All take ``titulo``, ``notas`` (what the
presenter says) and ``corta: true`` if they are also in the short version.
"""

from __future__ import annotations

import html
import json
import re
from pathlib import Path
from typing import Any

from .datos import WEB, Workshop, data_uri

Slide = dict[str, Any]


def joined(text: str) -> str:
    """A number never leaves its unit in the next line."""
    return re.sub(r"(\d) (?=%|°C|min\b)", "\\1\u00a0", str(text))


def inline(text: str) -> str:
    """Escaped text, with ``**strong**`` as the only markup."""
    return re.sub(r"\*\*(.+?)\*\*", r"<strong>\1</strong>", html.escape(joined(text)))


def plain(text: str) -> str:
    return str(text).replace("**", "")


def _list(items: list[str], *, step: bool = True) -> str:
    kind = ' class="paso"' if step else ""
    return "<ul>" + "".join(f"<li{kind}>{inline(i)}</li>" for i in items) + "</ul>"


class Deck:
    def __init__(self, workshop: Workshop) -> None:
        self.workshop = workshop
        self.slides: list[Slide] = workshop.yaml("presentacion.yaml")
        zones = workshop.folder / "capturas" / "zonas.json"
        self.zones: dict[str, Any] = json.loads(zones.read_text(encoding="utf-8")) if zones.exists() else {}

    def capture(self, name: str) -> Path:
        return self.workshop.folder / "capturas" / f"{name}.webp"

    def steps(self, slide: Slide) -> list[dict[str, Any]]:
        """The steps of a tour, each with its screen and the place to press."""
        found = []
        for step in slide["pasos"]:
            screen = step.get("captura", slide.get("captura"))
            found.append({**step, "captura": screen, "lugar": self.zones[screen][step["zona"]]})
        return found

    def _body(self, s: Slide) -> str:
        facts = self.workshop.data["taller"]
        title = f"<h2>{inline(s['titulo'])}</h2>" if s.get("titulo") else ""
        match s["tipo"]:
            case "portada":
                return (f'<img class="logo" src="{self.workshop.logo}" alt=""><h1>{inline(s["titulo"])}</h1>'
                        f'<p class="lema">{inline(s["texto"])}</p><p class="pie">{inline(facts["organizacion"])}'
                        f'<br>{inline(facts["aviso_largo"])}</p>')
            case "seccion":
                return f'<p class="num">{inline(s["numero"])}</p>{title}<p class="lema">{inline(s.get("texto", ""))}</p>'
            case "puntos":
                last = f'<p class="clave paso">{inline(s["clave"])}</p>' if s.get("clave") else ""
                return title + _list(s["puntos"]) + last
            case "comparacion":
                sides = "".join(
                    f'<div class="paso"><h3>{inline(side["titulo"])}</h3>{_list(side["puntos"], step=False)}</div>'
                    for side in (s["izquierda"], s["derecha"]))
                last = f'<p class="clave paso">{inline(s["clave"])}</p>' if s.get("clave") else ""
                return f'{title}<div class="dos">{sides}</div>{last}'
            case "recorrido":
                return self._tour(s, title)
            case "pregunta":
                return self._question(s)
            case "ejercicio":
                steps = "".join(f"<li>{inline(p)}</li>" for p in s["pasos"])
                return (f'<div class="reloj" data-minutos="{s["minutos"]}"><span>{s["minutos"]}:00</span>'
                        f'<button type="button">Empezar</button></div><p class="num">Ejercicio {s["numero"]}</p>{title}'
                        f'<ol>{steps}</ol><p class="clave">{inline(s["resultado"])}</p>')
            case "cierre":
                return f'{title}{_list(s["puntos"])}<p class="pie">{inline(facts["aviso_largo"])}</p>'
        raise ValueError(f"presentacion.yaml: no existe el tipo «{s['tipo']}»")

    def _tour(self, s: Slide, title: str) -> str:
        steps = self.steps(s)
        shown, screens, panel = [], [], []
        for position, step in enumerate(steps, 1):
            n = step.get("n", position)
            if step["captura"] not in shown:
                shown.append(step["captura"])
            z = step["lugar"]
            place = ";".join(f"{k}:{z[v] * 100:.2f}%" for k, v in (("left", "x"), ("top", "y"), ("width", "w"), ("height", "h")))
            side = " izq" if z["x"] > 0.06 else ""
            screens.append(f'<button type="button" class="zona{side}" data-paso="{n}" data-captura="{step["captura"]}" '
                           f'style="{place}" aria-label="Zona {n}"><b>{n}</b></button>')
            panel.append(f'<div class="tramo" data-paso="{n}"><p class="pide"><b>{n}</b> {inline(step["pide"])}</p>'
                         f'<p class="explica">{inline(step["explica"])}</p></div>')
        images = "".join(f'<img data-captura="{name}" src="{data_uri(self.capture(name))}" alt="Pantalla «{name}»">' for name in shown)
        # On paper every screen of the tour has its own page.
        return (f'{title}<div class="tour"><div class="pantalla">{images}{"".join(screens)}</div>'
                f'<div class="panel">{"".join(panel)}<p class="aviso" aria-live="polite"></p></div></div>')

    def _question(self, s: Slide) -> str:
        document = ""
        if d := s.get("documento"):
            lines = "".join(f"<p>{inline(line)}</p>" for line in d["lineas"])
            document = f'<aside><h3>{inline(d["titulo"])}</h3>{lines}</aside>'
        options = "".join(
            f'<button type="button" class="opcion" data-n="{n}"><b>{"ABCD"[n - 1]}</b><span>{inline(o)}</span><i></i></button>'
            for n, o in enumerate(s["opciones"], 1))
        return (f'<h2>{inline(s["pregunta"])}</h2><div class="cuestion{" con" if document else ""}" data-correcta="{s["correcta"]}">'
                f'{document}<div class="opciones">{options}<p class="porque" aria-live="polite">{inline(s["porque"])}</p></div></div>')

    def pages(self) -> list[Slide]:
        """The slides, with each tour split by screen: how they are printed."""
        found: list[Slide] = []
        for s in self.slides:
            if s["tipo"] != "recorrido":
                found.append(s)
                continue
            by_screen: dict[str, list[dict[str, Any]]] = {}
            for n, step in enumerate(s["pasos"], 1):
                by_screen.setdefault(step.get("captura", s.get("captura")), []).append({**step, "n": n})
            found += [{**s, "captura": screen, "pasos": steps, "parte": i}
                      for i, (screen, steps) in enumerate(by_screen.items())]
        return found

    def html(self, *, printed: bool = False) -> str:
        slides = self.pages() if printed else self.slides
        sections = "".join(
            f'<section class="lamina {s["tipo"]}" data-corta="{int(bool(s.get("corta")))}" '
            f'aria-label="{html.escape(plain(s.get("titulo") or s.get("pregunta")), quote=True)}">'
            f'{self._body(s)}<template class="notas">{inline(s["notas"])}</template></section>'
            for s in slides)
        name = html.escape(self.workshop.name)
        script = "" if printed else f"<script>{(WEB / 'presentacion.js').read_text(encoding='utf-8')}</script>"
        return f"""<!DOCTYPE html><html lang="es"><head><meta charset="utf-8"><meta name="viewport" content="width=device-width,initial-scale=1">
<title>{name}</title><style>{self.workshop.style('presentacion.css')}</style></head>
<body class="{'impreso' if printed else ''}"><main id="escena">{sections}</main>
<footer id="barra"><span class="taller">{name} · {html.escape(self.workshop.data['taller']['aviso'])}</span><span id="modo"></span>
<nav><button type="button" data-tecla="ArrowLeft" aria-label="Anterior">←</button><span id="cuenta"></span>
<button type="button" data-tecla="ArrowRight" aria-label="Siguiente">→</button><button type="button" data-tecla="?" aria-label="Ayuda">?</button></nav></footer>
<div id="ayuda" role="dialog" aria-label="Teclas" hidden><h2>Teclas</h2><dl>
<dt>→ o espacio</dt><dd>Siguiente</dd><dt>←</dt><dd>Anterior</dd><dt>A, B, C, D</dt><dd>Contestar una pregunta (con un clic también)</dd>
<dt>N</dt><dd>Notas del presentador, en otra ventana</dd><dt>O</dt><dd>Todas las diapositivas</dd><dt>F</dt><dd>Pantalla completa</dd>
<dt>T</dt><dd>Reloj del ejercicio: empezar y parar</dd><dt>P</dt><dd>Pantalla en negro</dd><dt>V</dt><dd>Versión corta o completa</dd></dl><p>Pulse Esc para cerrar.</p></div>
<div id="negro" hidden></div>{script}</body></html>"""
