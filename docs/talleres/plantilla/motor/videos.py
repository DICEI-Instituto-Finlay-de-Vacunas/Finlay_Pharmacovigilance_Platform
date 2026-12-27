"""The videos of a workshop: the application recorded, with its subtitles burnt in and in a file.

There is no voice. ``videos.yaml`` says what each scene does (see
``pantallas.cjs``) and the sentence that is read under the screen, so a video is
understood without sound. A scene lasts what its sentence needs to be read, or
what its actions take if that is longer.
"""

from __future__ import annotations

import html
import json
import subprocess
import tempfile
from dataclasses import dataclass
from pathlib import Path
from typing import Any

from .datos import WEB, Workshop
from .pantallas import run



@dataclass(frozen=True)
class Shape:
    width: int
    screen: int
    band: int
    size: dict[str, Any]
    longest: int  # the letters that fit in the band
    card: float  # seconds of the first card
    end: float  # and of the last one
    quality: int
    final: str  # the size of the file


SHAPES = {
    "horizontal": Shape(1920, 930, 150, {"ancho": 1280, "alto": 620, "escala": 1.5}, 130, 4, 6, 24, "1920:1080"),
    # To be sent by messaging and seen on a phone: the screen of a phone, and few megabytes.
    "vertical": Shape(1080, 1520, 400, {"ancho": 432, "alto": 608, "escala": 2.5}, 90, 3, 5, 27, "720:1280"),
}
LETTERS_PER_SECOND = 14  # an unhurried reader
LIMIT = 300  # a video lasts less than five minutes
FPS = 25


def reading_time(text: str) -> float:
    return max(2.5, len(text) / LETTERS_PER_SECOND + 0.8)


def two_lines(text: str) -> str:
    """The sentence in two lines of a similar length, for the subtitle file."""
    if len(text) <= 42:
        return text
    spaces = [i for i, c in enumerate(text) if c == " "]
    cut = min(spaces, key=lambda i: abs(i - len(text) / 2))
    return text[:cut] + "\n" + text[cut + 1 :]


def stamp(seconds: float, comma: str) -> str:
    total = round(seconds * 1000)
    return f"{total // 3600000:02}:{total // 60000 % 60:02}:{total // 1000 % 60:02}{comma}{total % 1000:03}"


def subtitles(path: Path, scenes: list[dict[str, Any]]) -> None:
    srt, vtt = [], ["WEBVTT\n"]
    for n, s in enumerate(scenes, 1):
        text = two_lines(s["dice"])
        srt.append(f"{n}\n{stamp(s['desde'], ',')} --> {stamp(s['hasta'], ',')}\n{text}\n")
        vtt.append(f"{stamp(s['desde'], '.')} --> {stamp(s['hasta'], '.')}\n{text}\n")
    path.with_suffix(".srt").write_text("\n".join(srt), encoding="utf-8")
    path.with_suffix(".vtt").write_text("\n".join(vtt), encoding="utf-8")


def _pictures(workshop: Workshop, film: dict[str, Any], shape: Shape, scenes: list[dict[str, Any]], work: Path) -> None:
    """The first and the last card, and the band of each scene, drawn by the browser."""
    from generar import browser

    facts = workshop.data["taller"]
    style = workshop.style("video.css")
    ending = "".join(f"<li>{html.escape(p)}</li>" for p in film["cierre"])
    look, tall = film.get("formato", ""), shape.screen + shape.band
    pages = {
        "inicio": (f'<img src="{workshop.logo}" alt=""><p class="taller">{html.escape(film.get("sobretitulo", facts["nombre"]))}</p><h1>{html.escape(film["titulo"])}</h1>'
                   f'<p class="aviso">{html.escape(facts["aviso_largo"])}</p>', "tarjeta", tall),
        "final": (f'<h1>{html.escape(film.get("despedida", "Para recordar"))}</h1><ul>{ending}</ul><p class="aviso">{html.escape(facts["organizacion"])}</p>', "tarjeta", tall),
    }
    for n, scene in enumerate(scenes):
        note = f'<small>{html.escape(film["rotulo"])}</small>' if film.get("rotulo") else ""
        pages[f"banda{n:03}"] = (f"<p>{html.escape(scene['dice'])}</p>{note}", "banda", shape.band)
    tasks = []
    for name, (body, kind, height) in pages.items():
        source = work / f"{name}.html"
        source.write_text(f'<!DOCTYPE html><html lang="es"><meta charset="utf-8"><style>{style}</style><body class="{kind} {look}">{body}</body></html>',
                          encoding="utf-8")
        tasks.append({"tipo": "imagen", "html": str(source), "salida": str(work / f"{name}.png"), "ancho": shape.width, "alto": height})
    browser(tasks)


def make(workshop: Workshop, film: dict[str, Any], address: str, session: Path | None, notices: str = "") -> Path:
    """Record *film* on the application at *address*; return the video.

    *notices* is the selector of the messages that come and go on their own.
    """
    shape, limit = SHAPES[film.get("formato", "horizontal")], film.get("limite", LIMIT)
    for scene in film["escenas"]:
        if len(scene["dice"]) > shape.longest:
            raise SystemExit(f"videos.yaml: «{scene['dice']}» no cabe debajo de la pantalla ({len(scene['dice'])} letras, máximo {shape.longest}).")
        scene["segundos"] = max(scene.get("segundos", 0), reading_time(scene["dice"]))
    target = workshop.kit / "7-videos" / f"{film['nombre']}.mp4"
    target.parent.mkdir(parents=True, exist_ok=True)
    with tempfile.TemporaryDirectory(prefix="taller-video-") as folder:
        work = Path(folder)
        run(workshop, address, session, work, shape.size, video=film, avisos=notices, oculta=film.get("oculta", ""))
        told = json.loads((work / film["nombre"] / "escenas.json").read_text(encoding="utf-8"))
        scenes = told["escenas"]
        _pictures(workshop, film, shape, scenes, work)
        bands = "".join(f"file '{work}/banda{n:03}.png'\nduration {s['hasta'] - s['desde']:.3f}\n" for n, s in enumerate(scenes))
        (work / "bandas.txt").write_text(f"{bands}file '{work}/banda{len(scenes) - 1:03}.png'\n", encoding="utf-8")
        total = shape.card + told["segundos"] + shape.end
        if total >= limit:
            raise SystemExit(f"{film['nombre']}: dura {total:.0f} s y tiene que durar menos de {limit}.")
        card = f"fps={FPS},format=yuv420p,setsar=1"
        graph = (
            f"[0:v]scale={shape.width}:{shape.screen}:flags=lanczos,{card},trim=duration={told['segundos']:.3f}[pantalla];"
            f"[1:v]{card},trim=duration={told['segundos']:.3f}[banda];[pantalla][banda]vstack=shortest=1[medio];"
            f"[2:v]{card}[inicio];[3:v]{card}[final];[inicio][medio][final]concat=n=3:v=1,scale={shape.final}:flags=lanczos[v]"
        )
        subprocess.run(
            ["ffmpeg", "-y", "-loglevel", "error", "-f", "concat", "-safe", "0", "-i", str(work / film["nombre"] / "lista.txt"),
             "-f", "concat", "-safe", "0", "-i", str(work / "bandas.txt"),
             "-loop", "1", "-t", str(shape.card), "-i", str(work / "inicio.png"),
             "-loop", "1", "-t", str(shape.end), "-i", str(work / "final.png"),
             "-filter_complex", graph, "-map", "[v]", "-c:v", "libx264", "-preset", "slow", "-crf", str(shape.quality), "-tune", "animation",
             "-movflags", "+faststart", "-metadata", f"title={film['titulo']}", str(target)], check=True)
        subtitles(target, [{**s, "desde": s["desde"] + shape.card, "hasta": s["hasta"] + shape.card} for s in scenes])
    print(f"  {target.name}: {int(total // 60)} min {round(total % 60)} s, {target.stat().st_size / 1e6:.1f} MB")
    return target
