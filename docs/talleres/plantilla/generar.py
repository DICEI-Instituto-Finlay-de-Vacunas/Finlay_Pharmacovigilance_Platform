"""Make every piece of a workshop from its folder.

    python generar.py <carpeta del taller>                      # everything
    python generar.py <carpeta del taller> documentos practica  # only these

Pieces: ``documentos`` (printed), ``presentacion`` (HTML, PDF and PPTX),
``practica`` (HTML), ``indice`` (index and LEEME of the kit) and ``comprobar``
(walks through the presentation and the practice with the network cut). The
screens and the videos need the application running, so each workshop asks for
them itself; see ``motor/pantallas.py`` and ``motor/videos.py``.
The result goes to ``kit/`` in the folder of the workshop, ready for a USB
memory. ``README.md`` says what each file of a workshop is.
"""

from __future__ import annotations

import argparse
import json
import os
import subprocess
import sys
import tempfile
from pathlib import Path

HERE = Path(__file__).resolve().parent
sys.path.insert(0, str(HERE))

from motor import documentos, indice, paginas, practica  # noqa: E402
from motor.datos import Workshop  # noqa: E402
from motor.powerpoint import Slides  # noqa: E402
from motor.presentacion import Deck  # noqa: E402


# A Playwright installed for the whole computer is also found.
if "NODE_PATH" not in os.environ:
    os.environ["NODE_PATH"] = subprocess.run(["npm", "root", "-g"], capture_output=True, text=True, check=True).stdout.strip()


def browser(tasks: list[dict]) -> None:
    """Do *tasks* with the browser; see ``motor/navegador.cjs``."""
    with tempfile.NamedTemporaryFile("w", suffix=".json", encoding="utf-8") as listed:
        json.dump(tasks, listed, ensure_ascii=False)
        listed.flush()
        subprocess.run(["node", str(HERE / "motor" / "navegador.cjs"), listed.name], check=True)


def check_times(workshop: Workshop) -> None:
    for name, session in workshop.data["sesiones"].items():
        total = sum(block["minutos"] for block in session["bloques"])
        if total != session["minutos"]:
            sys.exit(f"taller.yaml: los bloques de la sesión «{name}» suman {total} minutos, y son {session['minutos']}.")


def make_documents(workshop: Workshop, work: Path) -> None:
    documents = documentos.read_all(workshop)
    tasks = []
    for document in documents:
        source = work / f"{document.source}.html"
        source.write_text(document.html, encoding="utf-8")
        tasks.append({"tipo": "pdf", "html": str(source), "salida": str(workshop.kit / document.output),
                      "pie": document.footer})
    browser(tasks)
    for document in documents:
        found = paginas.count(workshop.kit / document.output)
        if document.pages and found != document.pages:
            sys.exit(f"{document.output}: tiene {found} páginas y tiene que tener {document.pages}.")
        if document.back:
            paginas.append(workshop.kit / document.output, document.back)
            found = paginas.count(workshop.kit / document.output)
        print(f"  {document.output} ({found} pág.)")


def make_presentation(workshop: Workshop, work: Path) -> None:
    deck = Deck(workshop)
    target = workshop.kit / "2-presentacion"
    target.mkdir(parents=True, exist_ok=True)
    name = f"{workshop.file_name}-presentacion"
    (target / f"{name}.html").write_text(deck.html(), encoding="utf-8")
    printed = work / "presentacion.html"
    printed.write_text(deck.html(printed=True), encoding="utf-8")
    browser([{"tipo": "lamina", "html": str(printed), "salida": str(target / f"{name}.pdf"), "ancho": 1920, "alto": 1080}])
    found, expected = paginas.count(target / f"{name}.pdf"), len(deck.pages())
    if found != expected:
        sys.exit(f"El PDF de la presentación tiene {found} páginas y son {expected} láminas: alguna no cabe.")
    Slides(deck).save(target / f"{name}.pptx")
    print(f"  {len(deck.slides)} diapositivas; {found} páginas en PDF")


def make_practice(workshop: Workshop, _work: Path) -> None:
    target = workshop.kit / "4-practica-interactiva" / f"{workshop.file_name}-practica.html"
    target.parent.mkdir(parents=True, exist_ok=True)
    target.write_text(practica.page(workshop), encoding="utf-8")
    print(f"  {target.relative_to(workshop.kit)}")


def make_index(workshop: Workshop, _work: Path) -> None:
    print(f"  index.html y LEEME.txt, con {indice.write(workshop)} archivos")


def check(workshop: Workshop, _work: Path) -> None:
    deck = workshop.kit / "2-presentacion" / f"{workshop.file_name}-presentacion.html"
    exercises = workshop.kit / "4-practica-interactiva" / f"{workshop.file_name}-practica.html"
    if subprocess.run(["node", str(HERE / "motor" / "comprobar.cjs"), str(deck), str(exercises)]).returncode:
        sys.exit("La presentación o la práctica tienen fallos.")


def pending(workshop: Workshop) -> int:
    """How many texts of the model are still to be written, marked with ``[[ ]]``."""
    sources = [*workshop.folder.glob("*.yaml"), *workshop.folder.glob("documentos/*.md")]
    return sum(source.read_text(encoding="utf-8").count("[[") for source in sources)


PIECES = {"documentos": make_documents, "presentacion": make_presentation, "practica": make_practice,
          "indice": make_index, "comprobar": check}


def main() -> None:
    parser = argparse.ArgumentParser(description="Hace las piezas de un taller")
    parser.add_argument("taller", type=Path, help="la carpeta con el taller.yaml")
    parser.add_argument("piezas", nargs="*", choices=[*PIECES, []], help="solo estas piezas")
    options = parser.parse_args()
    workshop = Workshop(options.taller)
    check_times(workshop)
    with tempfile.TemporaryDirectory(prefix="taller-") as work:
        for name in options.piezas or PIECES:
            print(name)
            PIECES[name](workshop, Path(work))
    if left := pending(workshop):
        print(f"Quedan {left} textos por escribir, entre [[ ]].")


if __name__ == "__main__":
    main()
