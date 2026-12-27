"""Make the whole workshop again, from its sources to the kit.

    python hacer_todo.py              # everything
    python hacer_todo.py --sin-videos # without recording the videos, which is what takes longest

It starts the practice copy from an empty database; then, at the same time, does
the exercises on the screen, takes the screens and records the videos, each with
a pair of its own; and last makes the documents, the slides, the practice and
the index. It stops if anything is not as the texts say.
"""

from __future__ import annotations

import os
import re
import shutil
import subprocess
import sys
from pathlib import Path

HERE = Path(__file__).resolve().parent
COMPOSE = ["docker", "compose", "-f", str(HERE.parents[2] / "compose.practica.yml"), *os.environ.get("COMPOSE_EXTRA", "").split()]


def at_once(*orders: list[str]) -> None:
    """Run the orders three at a time: each starts a browser."""
    waiting, failed = list(orders), []
    while waiting:
        now, waiting = waiting[:3], waiting[3:]
        started = [(o, subprocess.Popen([sys.executable, *o], cwd=HERE, stdout=subprocess.PIPE, stderr=subprocess.STDOUT, text=True))
                   for o in now]
        for order, process in started:
            told, _ = process.communicate()
            print(f"\n== {' '.join(order)}\n{told}", flush=True)
            if process.returncode:
                failed.append(" ".join(order))
    if failed:
        sys.exit("Ha fallado: " + "; ".join(failed))


def main() -> None:
    subprocess.run([*COMPOSE, "down", "-v"], check=True)
    subprocess.run([*COMPOSE, "up", "--build", "-d", "--wait"], check=True)
    names = re.findall(r"^  - nombre: (\S+)", (HERE / "videos.yaml").read_text(encoding="utf-8"), re.M)
    if "--sin-videos" in sys.argv[1:]:
        names = []
    at_once(["aplicacion.py", "ejercicios"], ["aplicacion.py", "capturas"], ["aplicacion.py", "hojas"],
            *(["aplicacion.py", "videos", name] for name in names))
    at_once(["../plantilla/generar.py", "."])
    at_once(["aplicacion.py", "version"])
    size = sum(f.stat().st_size for f in (HERE / "kit").rglob("*") if f.is_file())
    print(f"El kit está en {HERE / 'kit'} y ocupa {size / 1e6:.0f} MB.")
    if not names and not (HERE / "kit" / "7-videos").exists():
        print("Faltan los vídeos: ejecute «python aplicacion.py videos».")
    packed = shutil.make_archive(str(HERE / "Taller-Farmacovigilancia-kit"), "zip", HERE, "kit")
    print(f"Para una memoria USB: {packed}")


if __name__ == "__main__":
    main()
