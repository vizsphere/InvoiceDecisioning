"""
Creates the sample PDF, scan and HTML documents in data/originals from the texts in data/documents.

The texts are the expected result: converting an original must give the same text again.
You only need this script if you want to change the samples. It needs Microsoft Edge or Chrome:

    pip install pillow pypdfium2
    python tools/create_sample_originals.py
"""
import html
import random
import re
import shutil
import subprocess
import tempfile
from concurrent.futures import ThreadPoolExecutor
from pathlib import Path

import pypdfium2
from PIL import Image, ImageChops, ImageFilter

ROOT = Path(__file__).resolve().parent.parent
TEXTS = ROOT / "data" / "documents"
ORIGINALS = ROOT / "data" / "originals"

# Extra scans of invoices that also exist as PDF, in three file types, to test the reading of scans.
EXTRA_SCANS = {
    "INV-01-clean-office-supplies": ".pdf",
    "INV-07-vendor-on-hold": ".png",
    "INV-15-over-po-amount": ".jpg",
}

BROWSERS = [
    r"C:\Program Files (x86)\Microsoft\Edge\Application\msedge.exe",
    r"C:\Program Files\Google\Chrome\Application\chrome.exe",
    "microsoft-edge", "google-chrome", "chromium",
]

STYLE = """
@page { size: A4; margin: 0 }
body { font-family: 'Segoe UI', Arial, sans-serif; color: #1f2937; margin: 0; font-size: 12pt }
.bar { height: 14mm; background: #1e3a5f }
.page { padding: 14mm 18mm }
p { margin: 0 0 2.2mm 0 }
table { width: 100%; border-collapse: collapse; margin: 9mm 0 }
th { text-align: left; border-bottom: 1.5pt solid #1e3a5f; padding: 2.5mm 2mm }
td { border-bottom: .5pt solid #cbd5e1; padding: 2.5mm 2mm }
th.n, td.n { text-align: right }
.totals { margin-left: 105mm }
.totals p:last-child { font-weight: 700; font-size: 14pt }
.note { margin-top: 14mm; font-size: 9pt; color: #64748b }
"""


def read_text(path):
    """Splits a text into its source and its blocks. Blank lines separate the blocks."""
    first, _, rest = path.read_text(encoding="utf-8").partition("\n")
    return first.removeprefix("Source:").strip(), [block.splitlines() for block in re.split(r"\n\s*\n", rest.strip())]


def lines_to_html(lines, css=""):
    return f'<div class="{css}">' + "".join(f"<p>{html.escape(line)}</p>" for line in lines) + "</div>"


def table_to_html(lines):
    rows = [re.split(r"\s{2,}", line.strip()) for line in lines]
    cell = lambda tag, i, value: f'<{tag}{" class=n" if i else ""}>{html.escape(value)}</{tag}>'
    head = "".join(cell("th", i, value) for i, value in enumerate(rows[0]))
    body = "".join("<tr>" + "".join(cell("td", i, value) for i, value in enumerate(row)) + "</tr>" for row in rows[1:])
    return f"<table><thead><tr>{head}</tr></thead><tbody>{body}</tbody></table>"


def to_html(blocks):
    parts = []
    for index, block in enumerate(blocks):
        if block[0].startswith("Description"):
            parts.append(table_to_html(block))
        elif block[0].startswith("Subtotal"):
            parts.append(lines_to_html(block, "totals"))
        else:
            parts.append(lines_to_html(block, "note" if index > 2 else ""))
    return (f'<!doctype html><html lang="en"><head><meta charset="utf-8"><title>Document</title><style>{STYLE}</style></head>'
            f'<body><div class="bar"></div><div class="page">{"".join(parts)}</div></body></html>')


def print_to_pdf(browser, page, target):
    with tempfile.TemporaryDirectory(ignore_cleanup_errors=True) as profile:
        source = Path(profile) / "page.html"
        source.write_text(page, encoding="utf-8")
        subprocess.run([browser, "--headless", "--disable-gpu", "--no-pdf-header-footer", f"--user-data-dir={profile}",
                        f"--print-to-pdf={target}", source.as_uri()], check=True, capture_output=True, timeout=60)


def scan(pdf, target):
    """Turns a PDF into a picture that looks like a poor office scan: tilted, blurred, grainy and pale."""
    chance = random.Random(target.name)  # the same file always gives the same scan
    document = pypdfium2.PdfDocument(pdf)
    image = document[0].render(scale=200 / 72).to_pil().convert("L")
    document.close()

    image = image.rotate(chance.uniform(-1.0, 1.0), resample=Image.Resampling.BICUBIC, fillcolor=255)
    image = image.filter(ImageFilter.GaussianBlur(0.9))
    image = image.point(lambda shade: 70 + shade * 170 // 255)  # pale ink on grey paper
    grain = Image.frombytes("L", image.size, chance.randbytes(image.width * image.height)).point(lambda value: value // 9)
    image = ImageChops.subtract(image, grain)

    image.save(target, **({"resolution": 200} if target.suffix == ".pdf" else {}))


def main():
    browser = next(path for path in BROWSERS if shutil.which(path) or Path(path).exists())
    (ORIGINALS / "extra-scans").mkdir(parents=True, exist_ok=True)

    def create(text_file):
        source, blocks = read_text(text_file)
        name, page = text_file.stem, to_html(blocks)
        if source == "feed":
            return f"{name}: a structured feed, so there is no document to convert"
        if source == "email":
            (ORIGINALS / f"{name}.html").write_text(page, encoding="utf-8")
            return f"{name}.html"

        with tempfile.TemporaryDirectory(ignore_cleanup_errors=True) as folder:
            pdf = Path(folder) / "clean.pdf"
            print_to_pdf(browser, page, pdf)
            if source == "scan":
                scan(pdf, ORIGINALS / f"{name}.pdf")
            else:
                shutil.copy(pdf, ORIGINALS / f"{name}.pdf")
            if name in EXTRA_SCANS:
                scan(pdf, ORIGINALS / "extra-scans" / f"{name}{EXTRA_SCANS[name]}")
        return f"{name}.pdf"

    with ThreadPoolExecutor(max_workers=4) as pool:
        for created in pool.map(create, sorted(TEXTS.glob("*.txt"))):
            print(created)


if __name__ == "__main__":
    main()
