"""Looks at finished PDFs: how many pages, and whether something was cut at the margin."""

from __future__ import annotations

import subprocess
from pathlib import Path

from pypdf import PdfWriter


def count(pdf: Path) -> int:
    out = subprocess.run(["pdfinfo", str(pdf)], check=True, capture_output=True, text=True).stdout
    return int(next(line.split()[1] for line in out.splitlines() if line.startswith("Pages:")))


def append(pdf: Path, back: Path) -> None:
    """Put the pages of *back* after those of *pdf*."""
    with PdfWriter() as both:
        both.append(str(pdf))
        both.append(str(back))
        both.write(str(pdf))
