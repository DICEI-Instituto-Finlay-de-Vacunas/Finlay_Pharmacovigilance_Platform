"""The practice copy of the platform: its exercises, its screens, its sheets and its videos.

    python aplicacion.py ejercicios [pareja] [--servidor]   # does the exercises on the screen and checks how they end
    python aplicacion.py capturas          # the screens of capturas.yaml, and which version they are of
    python aplicacion.py hojas             # the paper sheet, blank and filled in
    python aplicacion.py videos [nombre]   # the videos of videos.yaml
    python aplicacion.py version           # stops if the application changed after the screens were taken

The practice copy has to be running: docker compose -f compose.practica.yml up --build -d --wait
"""

from __future__ import annotations

import json
import os
import shutil
import subprocess
import sys
import tempfile
import urllib.request
from pathlib import Path

HERE = Path(__file__).resolve().parent
ROOT = HERE.parents[2]
sys.path.insert(0, str(HERE.parent / "plantilla"))

import generar  # noqa: E402, F401  (finds the Playwright installed for the whole computer)
from motor import pantallas, videos  # noqa: E402
from motor.datos import Workshop  # noqa: E402

SOURCES = ("frontend/src", "backend")


def git(*order: str) -> str:
    return subprocess.run(["git", "-C", str(ROOT), *order], capture_output=True, text=True, check=True).stdout.strip()


def version() -> dict[str, str]:
    """Which application this is: the identity git gives to its folders."""
    if changed := git("status", "--porcelain", "--", *SOURCES):
        sys.exit(f"La aplicación tiene cambios sin guardar en git:\n{changed}")
    return {"commit": git("log", "-1", "--format=%h", "--", *SOURCES), "fecha": git("log", "-1", "--format=%cs", "--", *SOURCES),
            **{path: git("rev-parse", f"HEAD:{path}") for path in SOURCES}}


def check_version() -> None:
    taken, now = json.loads((HERE / "capturas" / "version.json").read_text(encoding="utf-8")), version()
    if any(taken[path] != now[path] for path in SOURCES):
        sys.exit(f"Las capturas son de la versión {taken['commit']} y la aplicación va por la {now['commit']}: ejecute hacer_todo.py.")
    print(f"  las capturas y los vídeos son de la versión actual ({now['commit']}, {now['fecha']})")


def running(address: str) -> None:
    try:
        urllib.request.build_opener(urllib.request.ProxyHandler({})).open(f"{address}/health", timeout=5)
    except OSError:
        sys.exit(f"La práctica no responde en {address}. Póngala en marcha:\n"
                 "  docker compose -f compose.practica.yml up --build -d --wait")


def node(script: str, **data: object) -> None:
    with tempfile.NamedTemporaryFile("w", suffix=".json", encoding="utf-8") as written:
        json.dump(data, written, ensure_ascii=False)
        written.flush()
        if subprocess.run(["node", str(HERE / script), written.name]).returncode:
            sys.exit(1)


def municipality(workshop: Workshop, pair: int) -> str:
    wanted = workshop.data["casos"]["firstMunicipality"] + pair - 1
    return next(name for p in workshop.data["municipios"] for number, name in p["municipalities"] if number == wanted)


def sheets(workshop: Workshop, address: str) -> None:
    target = HERE / "capturas"
    target.mkdir(exist_ok=True)
    node("hojas.cjs", direccion=address, salida=str(target), rosa=workshop.data["fichas"]["rosa"])
    handed = workshop.kit / "5-para-participantes"
    handed.mkdir(parents=True, exist_ok=True)
    shutil.copy(target / "hoja-de-rosa.pdf", handed / "Hoja-de-Rosa-Ejemplo.pdf")


def main() -> None:
    workshop = Workshop(HERE)
    address = os.environ.get("PRACTICA_URL", workshop.data["practica"]["direccion"])
    workshop.data["practica"]["direccion"] = address
    match sys.argv[1:]:
        case ["version"]:
            return check_version()
        case [("ejercicios" | "capturas" | "hojas" | "videos"), *_]:
            running(address)
    match sys.argv[1:]:
        case ["ejercicios", *options]:
            pair = next((int(o) for o in options if o.isdigit()), 11)
            node("ejercicios.cjs", datos=workshop.data, pareja=pair, servidor="--servidor" in options,
                 compose=str(ROOT / "compose.practica.yml"), municipio=municipality(workshop, pair))
        case ["capturas"]:
            now = version()
            pantallas.captures(workshop, address, None)
            (HERE / "capturas" / "version.json").write_text(json.dumps(now, indent=1) + "\n", encoding="utf-8")
        case ["hojas"]:
            sheets(workshop, address)
        case ["videos", *names]:
            for film in workshop.yaml("videos.yaml")["videos"]:
                if not names or film["nombre"] in names:
                    videos.make(workshop, film, address, None)
        case _:
            sys.exit(__doc__)


if __name__ == "__main__":
    main()
