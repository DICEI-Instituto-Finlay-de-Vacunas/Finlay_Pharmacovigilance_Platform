"""Start a workshop from the model.

    python nuevo_taller.py ../Mi-taller --nombre "Taller de ..." --lema "..." \\
        --organizacion "..." --principal "#0D9488" --logo logo.svg

Only ``--nombre`` is needed. It never writes over a folder that has something.
"""

from __future__ import annotations

import argparse
import re
import shutil
import sys
import unicodedata
from pathlib import Path

HERE = Path(__file__).resolve().parent


def color(text: str) -> str:
    if not re.fullmatch(r"#[0-9A-Fa-f]{6}", text):
        raise argparse.ArgumentTypeError(f"«{text}» no es un color como #0D9488")
    return text.upper()


def main() -> None:
    parser = argparse.ArgumentParser(description="Crea la carpeta de un taller nuevo")
    parser.add_argument("carpeta", type=Path)
    parser.add_argument("--nombre", required=True)
    parser.add_argument("--lema", default="[[Una frase que diga la idea del taller]]")
    parser.add_argument("--organizacion", default="[[Quién lo organiza]]")
    parser.add_argument("--principal", type=color, default="#0D9488", help="el color de los títulos y los avisos")
    parser.add_argument("--claro", type=color, default="#2DD4BF", help="el mismo color, para fondos oscuros")
    parser.add_argument("--oscuro", type=color, default="#0F172A", help="el fondo de las portadas y el texto")
    parser.add_argument("--fondo", type=color, default="#0B1220", help="el fondo de las barras")
    parser.add_argument("--logo", type=Path, help="un SVG o un PNG; si no, uno de relleno")
    options = parser.parse_args()
    if options.carpeta.exists() and any(options.carpeta.iterdir()):
        sys.exit(f"{options.carpeta} ya tiene archivos: elija otra carpeta.")
    shutil.copytree(HERE / "modelo", options.carpeta, dirs_exist_ok=True)
    ascii_name = unicodedata.normalize("NFKD", options.nombre).encode("ascii", "ignore").decode()
    values = {
        "NOMBRE": options.nombre, "LEMA": options.lema, "ORGANIZACION": options.organizacion,
        "FICHERO": re.sub(r"[^A-Za-z0-9]+", "-", ascii_name).strip("-"),
        "OSCURO": options.oscuro, "FONDO": options.fondo, "PRINCIPAL": options.principal, "CLARO": options.claro,
    }
    data = options.carpeta / "taller.yaml"
    text = data.read_text(encoding="utf-8")
    for name, value in values.items():
        text = text.replace(f'"{name}"', '"' + value.replace("\\", "\\\\").replace('"', '\\"') + '"')
    if options.logo:
        (options.carpeta / "marca" / "logo.svg").unlink()
        shutil.copy(options.logo, options.carpeta / "marca" / f"logo{options.logo.suffix}")
        text = text.replace('"marca/logo.svg"', f'"marca/logo{options.logo.suffix}"')
    data.write_text(text, encoding="utf-8")
    print(f"Listo: {options.carpeta}. Escriba lo que está entre [[ ]] y ejecute «python generar.py {options.carpeta}».")


if __name__ == "__main__":
    main()
