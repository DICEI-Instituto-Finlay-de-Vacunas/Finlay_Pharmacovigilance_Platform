"""The presentation as PowerPoint, with real text that can be edited.

It is made from the same ``presentacion.yaml``, with the fonts any Office has.
What PowerPoint cannot do goes in another way: a tour is its screens with the
places numbered, and a question is two slides, without and with its answer.
"""

from __future__ import annotations

import io
import re
from pathlib import Path
from typing import Any

from lxml import etree
from PIL import Image
from pptx import Presentation
from pptx.dml.color import RGBColor
from pptx.enum.shapes import MSO_SHAPE
from pptx.enum.text import MSO_ANCHOR, PP_ALIGN
from pptx.oxml.ns import qn
from pptx.util import Emu, Pt

from .presentacion import Deck, joined, plain

FONT = "Calibri"
W, H = 1920, 1080  # the page of the HTML; a pixel here is 6350 EMU


def px(value: float) -> Emu:
    return Emu(round(value * 6350))


def rgb(color: str) -> RGBColor:
    return RGBColor.from_string(color.lstrip("#"))


class Slides:
    def __init__(self, deck: Deck) -> None:
        self.deck, self.colors = deck, deck.workshop.colors
        self.file = Presentation()
        self.file.slide_width, self.file.slide_height = px(W), px(H)
        self.file.core_properties.title = deck.workshop.name
        self.file.core_properties.author = deck.workshop.data["taller"]["organizacion"]
        self.dark = self.colors["oscuro"]

    def slide(self, notes: str, *, dark: bool = False) -> Any:
        made = self.file.slides.add_slide(self.file.slide_layouts[5])  # title only: its title is what a reader hears
        made.background.fill.solid()
        made.background.fill.fore_color.rgb = rgb(self.dark if dark else "#FFFFFF")
        made.notes_slide.notes_text_frame.text = plain(notes)
        return made

    def write(self, frame: Any, paragraphs: list[str], size: float, color: str, *, bold: bool = False,
              after: float = 0, bullets: str = "", align: Any = None) -> None:
        frame.word_wrap = True
        frame.margin_left = frame.margin_right = frame.margin_top = frame.margin_bottom = 0
        for n, text in enumerate(paragraphs):
            p = frame.paragraphs[0] if n == 0 else frame.add_paragraph()
            p.space_after = Pt(after)
            if align is not None:
                p.alignment = align
            if bullets:
                indent = round(size * 1.25 * 12700)
                properties = p._p.get_or_add_pPr()
                properties.set("marL", str(indent))
                properties.set("indent", str(-indent))
                mark = etree.SubElement(properties, qn("a:buAutoNum" if bullets == "1" else "a:buChar"))
                mark.set(*(("type", "arabicPeriod") if bullets == "1" else ("char", bullets)))
            for part in re.split(r"(\*\*.+?\*\*)", joined(text)):
                if not part:
                    continue
                run = p.add_run()
                strong = part.startswith("**")
                run.text = part.strip("*") if strong else part
                run.font.size, run.font.name, run.font.bold = Pt(size), FONT, bold or strong
                run.font.color.rgb = rgb(self.colors["texto"] if strong and color == self.dark else color)

    def text(self, slide: Any, box: tuple[float, float, float, float], paragraphs: list[str], size: float,
             color: str | None = None, *, anchor: Any = MSO_ANCHOR.TOP, **how: Any) -> Any:
        made = slide.shapes.add_textbox(*map(px, box))
        made.text_frame.vertical_anchor = anchor
        self.write(made.text_frame, paragraphs, size, color or self.dark, **how)
        return made

    def title(self, slide: Any, text: str, box: tuple[float, float, float, float], size: float, color: str | None = None) -> None:
        holder = slide.shapes.title
        holder.left, holder.top, holder.width, holder.height = map(px, box)
        holder.text_frame.vertical_anchor = MSO_ANCHOR.MIDDLE
        self.write(holder.text_frame, [text], size, color or self.dark, bold=True, align=PP_ALIGN.LEFT)

    def block(self, slide: Any, box: tuple[float, float, float, float], fill: str, line: str | None = None, width: float = 3,
              shape: Any = MSO_SHAPE.RECTANGLE) -> Any:
        made = slide.shapes.add_shape(shape, *map(px, box))
        made.shadow.inherit = False
        if made._element.find(qn("p:style")) is not None:
            made._element.remove(made._element.find(qn("p:style")))  # the effects of the theme
        made.fill.solid()
        made.fill.fore_color.rgb = rgb(fill)
        if line:
            made.line.color.rgb, made.line.width = rgb(line), Pt(width)
        else:
            made.line.fill.background()
        return made

    def key(self, slide: Any, text: str, top: float) -> None:
        self.block(slide, (110, top, 1700, 118), "#EEF2F6")
        self.block(slide, (110, top, 14, 118), self.colors["texto"])
        self.text(slide, (152, top, 1630, 118), [text], 25, anchor=MSO_ANCHOR.MIDDLE, bold=True)

    def picture(self, slide: Any, path: Path, box: tuple[float, float, float, float]) -> None:
        data = io.BytesIO()
        Image.open(path).convert("RGB").resize((1600, 900), Image.Resampling.LANCZOS).save(data, "JPEG", quality=86)
        data.seek(0)
        made = slide.shapes.add_picture(data, *map(px, box))
        made.line.color.rgb, made.line.width = rgb("#475569"), Pt(2)
        made._element.nvPicPr.cNvPr.set("descr", f"Pantalla «{path.stem}»")

    # --- each kind ------------------------------------------------------------------------------

    def portada(self, s: dict[str, Any]) -> None:
        slide = self.slide(s["notas"], dark=True)
        facts = self.deck.workshop.data["taller"]
        self.title(slide, s["titulo"], (110, 300, 1700, 170), 66, "#FFFFFF")
        self.text(slide, (110, 490, 1700, 180), [s["texto"]], 32, self.colors["claro_sobre_oscuro"])
        self.text(slide, (110, 900, 1700, 110), [facts["organizacion"], facts["aviso_largo"]], 17, "#CBD5E1")

    def seccion(self, s: dict[str, Any]) -> None:
        slide = self.slide(s["notas"], dark=True)
        self.text(slide, (110, 330, 1700, 80), [s["numero"]], 36, self.colors["claro_sobre_oscuro"], bold=True)
        self.title(slide, s["titulo"], (110, 420, 1700, 160), 60, "#FFFFFF")
        self.text(slide, (110, 610, 1700, 100), [s.get("texto", "")], 32, self.colors["claro_sobre_oscuro"])

    def puntos(self, s: dict[str, Any]) -> None:
        slide = self.slide(s["notas"])
        self.title(slide, s["titulo"], (110, 90, 1700, 130), 44)
        self.text(slide, (110, 280, 1700, 540), s["puntos"], 31, bullets="•", after=17)
        if s.get("clave"):
            self.key(slide, s["clave"], 860)

    cierre = puntos

    def comparacion(self, s: dict[str, Any]) -> None:
        slide = self.slide(s["notas"])
        self.title(slide, s["titulo"], (110, 90, 1700, 130), 44)
        for left, side in ((110, s["izquierda"]), (984, s["derecha"])):
            self.block(slide, (left, 270, 826, 520), "#FFFFFF", "#94A3B8")
            self.text(slide, (left + 42, 306, 742, 70), [side["titulo"]], 27, bold=True)
            self.text(slide, (left + 42, 400, 742, 370), side["puntos"], 26, bullets="•", after=11)
        if s.get("clave"):
            self.key(slide, s["clave"], 860)

    def ejercicio(self, s: dict[str, Any]) -> None:
        slide = self.slide(s["notas"])
        self.text(slide, (110, 80, 900, 60), [f"Ejercicio {s['numero']}"], 26, self.colors["texto"], bold=True)
        self.title(slide, s["titulo"], (110, 145, 1240, 120), 44)
        self.text(slide, (1400, 90, 410, 160), [f"{s['minutos']} min"], 56, bold=True, align=PP_ALIGN.RIGHT)
        self.text(slide, (110, 320, 1700, 500), s["pasos"], 29, bullets="1", after=15)
        self.key(slide, s["resultado"], 860)

    def pregunta(self, s: dict[str, Any]) -> None:
        for answered in (False, True):
            slide = self.slide(s["notas"])
            self.title(slide, s["pregunta"], (110, 70, 1700, 190), 38)
            left, width = 110, 1700
            if d := s.get("documento"):
                self.block(slide, (110, 300, 700, 480), "#FAFAF5", "#64748B")
                self.text(slide, (146, 330, 630, 60), [d["titulo"]], 25, bold=True)
                self.text(slide, (146, 410, 630, 350), d["lineas"], 22, after=9)
                left, width = 860, 950
            for n, option in enumerate(s["opciones"]):
                right = answered and n + 1 == s["correcta"]
                top = 300 + n * 146
                self.block(slide, (left, top, width, 122), "#ECFDF3" if right else "#FFFFFF",
                           "#166534" if right else "#64748B", 6 if right else 3)
                self.text(slide, (left + 34, top, 70, 122), ["ABCD"[n]], 30, anchor=MSO_ANCHOR.MIDDLE, bold=True)
                self.text(slide, (left + 104, top, width - (340 if right else 130), 122), [option], 25, anchor=MSO_ANCHOR.MIDDLE)
                if right:
                    self.text(slide, (left + width - 220, top, 196, 122), ["✓ Correcta"], 21, "#166534", anchor=MSO_ANCHOR.MIDDLE,
                              bold=True, align=PP_ALIGN.RIGHT)
            if answered:
                self.key(slide, s["porque"], 880)

    def recorrido(self, s: dict[str, Any]) -> None:
        slide = self.slide(s["notas"])
        self.title(slide, s["titulo"], (60, 40, 1800, 100), 36)
        left, top, width, height = 60, 170, 1330, 748
        self.picture(slide, self.deck.capture(s["captura"]), (left, top, width, height))
        for step in s["pasos"]:
            z = self.deck.zones[s["captura"]][step["zona"]]
            x, y, w, h = left + z["x"] * width, top + z["y"] * height, z["w"] * width, z["h"] * height
            frame = self.block(slide, (x - 5, y - 5, w + 10, h + 10), "#FFFFFF", "#B91C1C", 4)
            frame.fill.background()
            mark = self.block(slide, (x - 58, y - 44, 50, 50), "#B91C1C", "#FFFFFF", 1.5, MSO_SHAPE.OVAL)
            mark.text_frame.vertical_anchor = MSO_ANCHOR.MIDDLE
            self.write(mark.text_frame, [str(step["n"])], 17, "#FFFFFF", bold=True, align=PP_ALIGN.CENTER)
        told = [line for step in s["pasos"] for line in (f"**{step['n']}. {plain(step['pide'])}**", plain(step["explica"]))]
        self.text(slide, (1430, 170, 440, 800), told, 20 if len(told) <= 4 else 17, after=8)

    def save(self, path: Path) -> None:
        for s in self.deck.pages():
            getattr(self, s["tipo"])(s)
        path.parent.mkdir(parents=True, exist_ok=True)
        self.file.save(str(path))
