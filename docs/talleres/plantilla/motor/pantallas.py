"""The screens and the videos of the application a workshop is about.

The workshop starts its own application, with fictional data, and calls
:func:`captures` and :func:`record` with its address; see ``pantallas.cjs``.
"""

from __future__ import annotations

import json
import subprocess
import tempfile
from pathlib import Path
from typing import Any

from PIL import Image

from .datos import ENGINE, Workshop


def run(workshop: Workshop, address: str, session: Path | None, out: Path, size: dict[str, Any], **job: Any) -> None:
    described = {
        "direccion": address, "sesion": str(session) if session else "", "salida": str(out), "tamano": size,
        "carpeta": str(workshop.folder), "idioma": "es-CU", "color": workshop.colors["principal"], **job,
    }
    with tempfile.NamedTemporaryFile("w", suffix=".json", encoding="utf-8") as written:
        json.dump(described, written, ensure_ascii=False)
        written.flush()
        subprocess.run(["node", str(ENGINE / "pantallas.cjs"), written.name], check=True)


def captures(workshop: Workshop, address: str, session: Path | None) -> None:
    """Take every screen of ``capturas.yaml`` into ``capturas/``, with ``zonas.json``."""
    plan = workshop.yaml("capturas.yaml")
    target = workshop.folder / "capturas"
    target.mkdir(exist_ok=True)
    with tempfile.TemporaryDirectory(prefix="taller-") as work:
        run(workshop, address, session, Path(work), plan["tamano"], capturas=plan["capturas"],
            avisos=plan.get("avisos", ""))
        for shot in plan["capturas"]:
            with Image.open(Path(work) / f"{shot['nombre']}.png") as image:
                image.convert("RGB").save(target / f"{shot['nombre']}.webp", quality=86, method=6)
        (target / "zonas.json").write_text((Path(work) / "zonas.json").read_text(encoding="utf-8"), encoding="utf-8")
