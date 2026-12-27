"""Prove that the template makes a workshop about anything, with another name and other colours.

    python pruebas/probar.py [carpeta]     # keeps the result in «carpeta»; without it, deletes it

It makes a workshop about a small application that does not exist (one page,
served from here), with every piece: documents, slides with a tour over a
captured screen, practice, a video and the index. It takes under a minute.
"""

from __future__ import annotations

import functools
import http.server
import json
import subprocess
import sys
import tempfile
import threading
import zipfile
from pathlib import Path

TEMPLATE = Path(__file__).resolve().parent.parent
sys.path.insert(0, str(TEMPLATE))

from motor import pantallas, videos  # noqa: E402
from motor.datos import Workshop, contrast  # noqa: E402

NAME, COLOR = "Taller de Semáforo", "#C2410C"
APPLICATION = """<!DOCTYPE html><html lang="es"><meta charset="utf-8"><title>Semáforo</title>
<style>body{font:22px Arial;margin:60px}button{font:inherit;padding:10px 24px;margin-right:12px}#r{margin-top:40px;font-size:30px}</style>
<h1>Semáforo</h1><p>Aplicación de mentira para probar la plantilla.</p><p>Propuesta: la caja está <b>completa</b>.</p>
<button onclick="r.textContent='Aceptada'">Aceptar</button><button onclick="r.textContent='Rechazada: '+m.value">Rechazar</button>
<label>Motivo <input id="m"></label><p id="r"></p></html>"""
SCREENS = """tamano: {ancho: 1280, alto: 720, escala: 1.5}
capturas:
  - {nombre: caja, acciones: [{ir: /}], zonas: {aceptar: 'role=button[name="Aceptar"]', rechazar: 'role=button[name="Rechazar"]'}}
"""
TOUR = """
- tipo: recorrido
  titulo: "Decidir sobre la caja"
  captura: caja
  pasos: [{zona: rechazar, pide: "Falta una pieza. ¿Qué pulsa?", explica: "«Rechazar», con su motivo."}]
  notas: "Pregunte a la sala."
"""
FILM = {
    "nombre": "1-Rechazar", "titulo": "Rechazar una caja", "cierre": ["Primero se mira la caja"],
    "escenas": [
        {"dice": "La aplicación propone que la caja está completa.", "antes": [{"ir": "/"}]},
        {"dice": "Falta una pieza: se escribe el motivo y se rechaza.",
         "acciones": [{"escribe": {"en": "input", "texto": "Falta una pieza"}}, {"pulsa": 'role=button[name="Rechazar"]'}]},
    ],
}


def build(folder: Path, work: Path) -> Workshop:
    logo = work / "logo.svg"
    logo.write_text('<svg xmlns="http://www.w3.org/2000/svg" viewBox="0 0 30 64"><rect width="30" height="64" rx="8" fill="#222"/>'
                    '<circle cx="15" cy="13" r="8" fill="#DC2626"/><circle cx="15" cy="32" r="8" fill="#F59E0B"/>'
                    '<circle cx="15" cy="51" r="8" fill="#16A34A"/></svg>', encoding="utf-8")
    subprocess.run([sys.executable, str(TEMPLATE / "nuevo_taller.py"), str(folder), "--nombre", NAME, "--principal", COLOR,
                    "--claro", "#FDBA74", "--oscuro", "#1C1917", "--fondo", "#0C0A09", "--logo", str(logo)], check=True)
    (folder / "capturas.yaml").write_text(SCREENS, encoding="utf-8")
    slides = folder / "presentacion.yaml"
    slides.write_text(slides.read_text(encoding="utf-8") + TOUR, encoding="utf-8")
    data = folder / "taller.yaml"
    data.write_text(data.read_text(encoding="utf-8") + '  - {carpeta: 7-videos, titulo: "Vídeos", para: "Uno, de mentira."}\n', encoding="utf-8")
    return Workshop(folder)


def record(workshop: Workshop, work: Path) -> None:
    site = work / "sitio"
    site.mkdir()
    (site / "index.html").write_text(APPLICATION, encoding="utf-8")

    class Quiet(http.server.SimpleHTTPRequestHandler):
        def log_message(self, *_: object) -> None:
            """Say nothing."""

    with http.server.ThreadingHTTPServer(("127.0.0.1", 0), functools.partial(Quiet, directory=str(site))) as server:
        threading.Thread(target=server.serve_forever, daemon=True).start()
        address = f"http://127.0.0.1:{server.server_port}"
        pantallas.captures(workshop, address, None)
        videos.make(workshop, FILM, address, None)
        server.shutdown()


def problems(workshop: Workshop) -> list[str]:
    found = []
    kit = workshop.kit
    brand = "audit" + "soft"  # written apart, so that this file is not one of its own findings
    for path in TEMPLATE.rglob("*"):
        if path.suffix in {".py", ".cjs", ".js", ".css", ".yaml", ".md"} and brand in path.read_text(encoding="utf-8").lower():
            found.append(f"{path.relative_to(TEMPLATE)} nombra la aplicación de la que salió la plantilla")
    for made in ("index.html", "2-presentacion/Taller-de-Semaforo-presentacion.html", "4-practica-interactiva/Taller-de-Semaforo-practica.html"):
        text = (kit / made).read_text(encoding="utf-8")
        if NAME not in text or COLOR not in text:
            found.append(f"{made}: falta el nombre o el color del taller")
        if "#0D9488" in text:
            found.append(f"{made}: queda el color de fábrica")
    with zipfile.ZipFile(kit / "2-presentacion" / "Taller-de-Semaforo-presentacion.pptx") as deck:
        slides = "".join(deck.read(n).decode() for n in deck.namelist() if n.startswith("ppt/slides/slide"))
    if NAME not in slides or workshop.colors["texto"].lstrip("#") not in slides:
        found.append("PPTX: falta el nombre o el color del taller")
    if contrast(workshop.colors["texto"], "#FFFFFF") < 4.5:
        found.append("el color de los títulos no se lee sobre blanco")
    film = kit / "7-videos" / "1-Rechazar.mp4"
    probe = json.loads(subprocess.run(
        ["ffprobe", "-v", "error", "-show_entries", "stream=width,height:format=duration", "-of", "json", str(film)],
        capture_output=True, text=True, check=True).stdout)
    if (probe["streams"][0]["width"], probe["streams"][0]["height"]) != (1920, 1080) or float(probe["format"]["duration"]) < 12:
        found.append(f"vídeo: {probe}")
    for subtitle in (".srt", ".vtt"):
        if "Falta una pieza" not in film.with_suffix(subtitle).read_text(encoding="utf-8").replace("\n", " "):
            found.append(f"subtítulos {subtitle}: falta una frase")
    return found


def main() -> None:
    with tempfile.TemporaryDirectory(prefix="taller-prueba-") as temporary:
        work = Path(temporary)
        folder = Path(sys.argv[1]) if len(sys.argv) > 1 else work / "taller"
        workshop = build(folder, work)
        record(workshop, work)
        subprocess.run([sys.executable, str(TEMPLATE / "generar.py"), str(folder)], check=True)
        found = problems(workshop)
    for problem in found:
        print(f"  ✗ {problem}")
    if found:
        sys.exit(1)
    print("La plantilla sirve para otro taller.")


if __name__ == "__main__":
    main()
