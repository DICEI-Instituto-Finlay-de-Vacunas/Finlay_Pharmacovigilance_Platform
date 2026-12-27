"""What opens the kit: ``index.html`` and ``LEEME.txt``, made from the files that are there."""

from __future__ import annotations

import html
from pathlib import Path
from typing import Any
from urllib.parse import quote

from .datos import Workshop
from .documentos import read_all

HOW = {".html": "Se abre en el navegador", ".pdf": "Para leer o imprimir", ".pptx": "PowerPoint", ".mp4": "Vídeo",
       ".srt": "Subtítulos", ".vtt": "Subtítulos"}
SUBTITLES = (".srt", ".vtt")
READABLE_FIRST = [".html", ".mp4", ".pdf", ".pptx"]


def _files(folder: Path) -> list[Path]:
    def order(path: Path) -> tuple[int, str]:
        kind = path.suffix.lower()
        return (READABLE_FIRST.index(kind) if kind in READABLE_FIRST else 9, path.name)
    return sorted((p for p in folder.iterdir() if p.is_file() and not p.name.startswith(".")), key=order)


def _titles(workshop: Workshop) -> dict[str, str]:
    """What each file is called, with its accents: the names of the files have none."""
    found = {d.output: d.title for d in read_all(workshop)}
    for kind in ("html", "pdf", "pptx"):
        found[f"2-presentacion/{workshop.file_name}-presentacion.{kind}"] = "Presentación"
    found[f"4-practica-interactiva/{workshop.file_name}-practica.html"] = "Práctica interactiva"
    if workshop.has("videos.yaml"):
        found |= {f"7-videos/{v['nombre']}.{kind}": v["titulo"] for v in workshop.yaml("videos.yaml")["videos"]
                  for kind in ("mp4", "srt", "vtt")}
    return found


def _goes_with(path: Path, files: list[Path]) -> bool:
    """Whether it is the subtitles of a video that is there: they are linked beside it."""
    return path.suffix in SUBTITLES and path.with_suffix(".mp4") in files


def _row(section: dict[str, Any], path: Path, name: str, files: list[Path]) -> str:
    folder, kind = quote(section["carpeta"]), path.suffix
    said = f"{HOW.get(kind.lower(), section.get('como', 'Archivo'))} · {kind[1:].upper()}"
    beside = [path.with_suffix(s) for s in SUBTITLES if kind == ".mp4" and path.with_suffix(s) in files]
    if beside:
        said += " · subtítulos: " + ", ".join(
            f'<a href="{folder}/{quote(f.name)}">{f.suffix[1:].upper()}</a>' for f in beside)
    return f'<li><a href="{folder}/{quote(path.name)}">{html.escape(name)}</a> <span>{said}</span></li>'


def write(workshop: Workshop) -> int:
    """Write both files; stop if a section has nothing in it or a folder is in no section."""
    titles = _titles(workshop)
    facts, kit = workshop.data["taller"], workshop.kit
    sections: list[dict[str, Any]] = workshop.data["kit"]
    named = {s["carpeta"] for s in sections}
    loose = {p.name for p in kit.iterdir() if p.is_dir()} - named
    if loose:
        raise SystemExit(f"taller.yaml: en «kit» falta la carpeta {', '.join(sorted(loose))}.")
    blocks, lines, count = [], [], 0
    for number, section in enumerate(sections, 1):
        files = _files(kit / section["carpeta"]) if (kit / section["carpeta"]).is_dir() else []
        if not files:
            raise SystemExit(f"El kit no tiene nada en «{section['carpeta']}».")
        count += len(files)
        own = section.get("nombres", {})
        rows = "".join(_row(section, f, own.get(f.name) or titles.get(f"{section['carpeta']}/{f.name}", f.stem.replace("-", " ")), files)
                       for f in files if not _goes_with(f, files))
        blocks.append(f'<section><h2><b>{number}</b> {html.escape(section["titulo"])}</h2><p>{html.escape(section["para"])}</p><ul>{rows}</ul></section>')
        lines += [f"{number}. {section['titulo']}", f"   Carpeta: {section['carpeta']}", f"   {section['para']}", ""]
    (kit / "index.html").write_text(
        f'<!DOCTYPE html><html lang="es"><head><meta charset="utf-8"><meta name="viewport" content="width=device-width,initial-scale=1">'
        f'<title>{html.escape(facts["nombre"])}</title><style>{workshop.style("indice.css")}</style></head><body><header>'
        f'<img src="{workshop.logo}" alt=""><div><h1>{html.escape(facts["nombre"])}</h1><p>{html.escape(facts["lema"])}</p></div></header>'
        f'<main><p class="aviso">Todo funciona sin internet. {html.escape(facts["aviso_largo"])}</p>{"".join(blocks)}</main>'
        f'<footer>{html.escape(facts["organizacion"])} · {html.escape(facts["fecha"])}</footer></body></html>', encoding="utf-8")
    readme = [facts["nombre"].upper(), facts["lema"], "", "Abra primero «index.html» con un doble clic: desde ahí se llega a todo.",
              "Nada de esta carpeta necesita internet. Cópiela entera, sin separar los archivos.", "", "QUÉ ABRIR, Y EN QUÉ ORDEN", "",
              *lines, facts["aviso_largo"], f"{facts['organizacion']} · {facts['fecha']}", ""]
    # The mark at the start and the line ends are for the Notepad of an old Windows.
    (kit / "LEEME.txt").write_bytes("\r\n".join(readme).encode("utf-8-sig"))
    return count
