"""The printed pieces: each ``documentos/*.md`` of a workshop becomes a PDF.

A document starts with what it is::

    ---
    salida: 5-para-participantes/Ejercicios.pdf
    titulo: Ejercicios
    subtitulo: ...
    clase: guia        # optional: «guia» is a page dense in text, «hoja» has room to write
    paginas: 1         # optional: the pages it must have, exactly
    sobretitulo: Otro  # optional: instead of the name of the workshop, for what is used out of it
    pie: Otro texto    # optional: instead of the notice of the workshop at the foot of the page
    dorso: capturas/x.pdf  # optional: a PDF that goes on the back of this one
    cuerpo: ../X.md    # optional: a file from outside, printed as it is after the text of this one
    ---

and goes on in Markdown. ``!!! decir "Qué decir"`` makes a box; ``--- salto ---``
on a line of its own starts a page.
"""

from __future__ import annotations

import html
import re
from dataclasses import dataclass
from pathlib import Path
from typing import Any

import markdown
import yaml

from .datos import Workshop

EXTENSIONS = ["tables", "attr_list", "admonition", "md_in_html", "def_list", "sane_lists", "fenced_code"]
BREAK = re.compile(r"^--- salto ---$", re.M)


@dataclass
class Document:
    source: str
    output: str
    title: str
    pages: int | None
    html: str
    footer: str
    back: Path | None = None


def to_html(text: str) -> str:
    return markdown.markdown(text, extensions=EXTENSIONS, output_format="html")


def read(workshop: Workshop, path: Path) -> Document:
    text = workshop.text(path.relative_to(workshop.folder).as_posix())
    _, head, body = text.split("---\n", 2)
    about: dict[str, Any] = yaml.safe_load(head)
    if "cuerpo" in about:
        body += "\n\n" + (workshop.folder / about["cuerpo"]).read_text(encoding="utf-8")
    body = BREAK.sub('<div class="salto"></div>', body)
    facts = workshop.data["taller"]
    above = about.get("sobretitulo", facts["nombre"])
    page = f"""<!DOCTYPE html><html lang="es"><head><meta charset="utf-8"><title>{html.escape(about['titulo'])}</title>
<style>{workshop.style('documento.css')}</style></head><body class="{about.get('clase', '')}">
<header><img src="{workshop.logo}" alt=""><div><p class="taller">{html.escape(above)}</p>
<h1>{html.escape(about['titulo'])}</h1><p class="sub">{html.escape(about.get('subtitulo', ''))}</p></div></header>
<main>{to_html(body)}</main></body></html>"""
    footer = f"{above} · {about['titulo']} · {about.get('pie', facts['aviso'])}"
    return Document(path.name, about["salida"], about["titulo"], about.get("paginas"), page, footer,
                    workshop.folder / about["dorso"] if "dorso" in about else None)


def read_all(workshop: Workshop) -> list[Document]:
    return [read(workshop, path) for path in sorted((workshop.folder / "documentos").glob("[!_]*.md"))]
