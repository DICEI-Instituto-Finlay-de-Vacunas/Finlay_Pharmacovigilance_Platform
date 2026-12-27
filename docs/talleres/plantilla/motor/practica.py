"""The interactive practice: ``practica.yaml`` as one HTML file that corrects itself, without network.

Kinds of exercise (``tipo``):

- ``decision``: a document and what was proposed for it; accept or reject, and choose the reason.
- ``eleccion``: a question with one right option; each option explains itself in ``porque``.
- ``encuentra``: documents side by side; mark the sentences that do not agree.
- ``orden``: put the steps in order.
- ``pareja``: give each thing its pair.
"""

from __future__ import annotations

import html
import json

from .datos import WEB, Workshop


def page(workshop: Workshop) -> str:
    practice = workshop.yaml("practica.yaml")
    for exercise in practice["ejercicios"]:
        if exercise["tipo"] not in ("decision", "eleccion", "encuentra", "orden", "pareja"):
            raise ValueError(f"practica.yaml: no existe el tipo «{exercise['tipo']}»")
    facts = workshop.data["taller"]
    data = json.dumps(practice, ensure_ascii=False).replace("</", "<\\/")
    return f"""<!DOCTYPE html><html lang="es"><head><meta charset="utf-8"><meta name="viewport" content="width=device-width,initial-scale=1">
<title>Práctica · {html.escape(facts['nombre'])}</title><style>{workshop.style('practica.css')}</style></head><body>
<header><img src="{workshop.logo}" alt=""><div><p>{html.escape(facts['nombre'])}</p><h1>{html.escape(practice['titulo'])}</h1></div>
<div class="marcha"><span id="cuenta"></span><progress id="avance" max="1" value="0">0</progress></div></header>
<main id="hoja" tabindex="-1"></main><footer>{html.escape(facts['aviso_largo'])} No se guarda ni se envía nada de lo que usted conteste.</footer>
<script type="application/json" id="datos">{data}</script><script>{(WEB / 'practica.js').read_text(encoding='utf-8')}</script></body></html>"""
