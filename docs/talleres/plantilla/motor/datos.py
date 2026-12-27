"""The data of a workshop: ``taller.yaml``, and the texts that name it.

Every text of a workshop (Markdown or YAML) goes through Jinja before it is
read, so figures, dates and names of screens are written once, in
``taller.yaml``. A name that is not there stops everything: a gap in a printed
page is worse than an error here.
"""

from __future__ import annotations

import base64
import io
import json
import mimetypes
from functools import cached_property
from pathlib import Path
from typing import Any

import jinja2
import segno
import yaml

ENGINE = Path(__file__).resolve().parent
FONTS = ENGINE.parent / "fuentes"
WEB = ENGINE / "web"


def _channels(color: str) -> list[float]:
    values = [int(color.lstrip("#")[i : i + 2], 16) / 255 for i in (0, 2, 4)]
    return [v / 12.92 if v <= 0.04045 else ((v + 0.055) / 1.055) ** 2.4 for v in values]


def contrast(a: str, b: str) -> float:
    """The contrast ratio of WCAG between two colours."""
    light, dark = sorted((sum(k * v for k, v in zip((0.2126, 0.7152, 0.0722), _channels(c), strict=True))
                          for c in (a, b)), reverse=True)
    return (light + 0.05) / (dark + 0.05)


def readable(color: str, background: str, ratio: float = 5.0) -> str:
    """*color*, taken towards black or white until it can be read on *background*."""
    towards = 0 if contrast("#000000", background) > contrast("#FFFFFF", background) else 255
    rgb = [int(color.lstrip("#")[i : i + 2], 16) for i in (0, 2, 4)]
    for step in range(101):
        mixed = "#" + "".join(f"{round(c + (towards - c) * step / 100):02X}" for c in rgb)
        if contrast(mixed, background) >= ratio:
            return mixed
    return mixed


def data_uri(path: Path) -> str:
    kind = "font/woff2" if path.suffix == ".woff2" else mimetypes.guess_type(path.name)[0]
    return f"data:{kind};base64,{base64.b64encode(path.read_bytes()).decode()}"


def qr(address: str) -> str:
    """An image with the code of *address*, to be read with the camera of a phone."""
    drawn = io.BytesIO()
    segno.make(address, error="m").save(drawn, kind="svg", border=2, xmldecl=False)
    return f"data:image/svg+xml;base64,{base64.b64encode(drawn.getvalue()).decode()}"


class Workshop:
    """A folder with a ``taller.yaml``."""

    def __init__(self, folder: Path) -> None:
        self.folder = folder.resolve()
        raw = yaml.safe_load((self.folder / "taller.yaml").read_text(encoding="utf-8"))
        included = raw.pop("incluir", {})
        self.data: dict[str, Any] = raw
        self.kit = self.folder / "kit"
        self._jinja = jinja2.Environment(
            undefined=jinja2.StrictUndefined, trim_blocks=True, lstrip_blocks=True,
            loader=jinja2.FileSystemLoader(self.folder), autoescape=False,
        )
        self._jinja.globals["qr"] = qr
        self._jinja.filters["coma"] = lambda number: str(number).replace(".", ",")
        for name, path in included.items():
            # A .json can be from outside, of the application itself, and is taken as it is.
            self.data[name] = (json.loads((self.folder / path).read_text(encoding="utf-8")) if path.endswith(".json")
                               else self.yaml(path))

    def text(self, path: str) -> str:
        """The text of a file of the workshop, with its data in place."""
        return self._jinja.get_template(path).render(self.data)

    def yaml(self, path: str) -> Any:
        return yaml.safe_load(self.text(path))

    def has(self, path: str) -> bool:
        return (self.folder / path).exists()

    @property
    def name(self) -> str:
        return self.data["taller"]["nombre"]

    @property
    def file_name(self) -> str:
        return self.data["taller"]["fichero"]

    @cached_property
    def colors(self) -> dict[str, str]:
        """The colours of the brand, and the ones derived from them so that text is read."""
        brand = self.data["marca"]["colores"]
        return {
            **brand,
            "texto": readable(brand["principal"], "#FFFFFF", 5.5),
            "sobre": "#FFFFFF" if contrast("#FFFFFF", readable(brand["principal"], "#FFFFFF", 5.5)) > 4.5 else "#000000",
            "claro_sobre_oscuro": readable(brand["claro"], brand["oscuro"], 7),
        }

    @cached_property
    def logo(self) -> str:
        return data_uri(self.folder / self.data["marca"]["logo"])

    def style(self, *sheets: str) -> str:
        """The stylesheets of a piece, with the fonts and the colours inside."""
        fonts = "".join(
            f"@font-face{{font-family:'{family}';src:url({data_uri(FONTS / file)}) format('woff2');"
            f"font-weight:{weights};font-display:block}}"
            for family, file, weights in (
                ("Inter", "inter-latin.woff2", "100 900"),
                ("Space Grotesk", "space-grotesk-latin.woff2", "300 700"),
                ("JetBrains Mono", "jetbrains-mono-latin.woff2", "100 800"),
            )
        )
        colors = "".join(f"--{name.replace('_', '-')}:{value};" for name, value in self.colors.items())
        return f"{fonts}:root{{{colors}}}" + "".join((WEB / s).read_text(encoding="utf-8") for s in sheets)
