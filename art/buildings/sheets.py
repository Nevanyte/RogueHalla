"""Draws the choice sheets from the finished .glb files.

    python3 art/buildings/sheets.py [guardhouse] [quick]
"""
import sys
from pathlib import Path

HERE = Path(__file__).resolve().parent
sys.path.insert(0, str(HERE / 'kit'))
from sheet import sheet

DESIGNS = dict(
    guardhouse=([('The new guard house', 'nave')], dict(lift=2.45, ppu=68, size=(1000, 1060))))

if __name__ == '__main__':
    names = [a for a in sys.argv[1:] if a in DESIGNS] or list(DESIGNS)
    for n in names:
        designs, look = DESIGNS[n]
        sheet(n, [(t, HERE / n / f'{f}.glb') for t, f in designs], HERE / n / 'sheet.webp', quick='quick' in sys.argv, **look)
