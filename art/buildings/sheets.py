"""Draws the choice sheets from the finished .glb files.

    python3 art/buildings/sheets.py [guardhouse] [forge] [burrow] [watchtower] [shrine] [quick]
"""
import sys
from pathlib import Path

HERE = Path(__file__).resolve().parent
sys.path.insert(0, str(HERE / 'kit'))
from sheet import sheet

DESIGNS = dict(
    guardhouse=([('Guard house 1', 'nave'), ('Guard house 2', 'tower')], dict(lift=2.95, ppu=62, size=(1000, 1060))),
    forge=([('Forge 1', 'smithy'), ('Forge 2', 'furnace')], dict(lift=2.7, ppu=62, size=(1000, 1060))),
    burrow=([('Burrow 1', 'reed'), ('Burrow 2', 'gallery')], dict(lift=2.0, ppu=68, size=(1000, 1000))),
    watchtower=([('Watchtower 1', 'keep'), ('Watchtower 2', 'logs')], dict(lift=2.9, ppu=66, size=(1000, 1080))),
    shrine=([('Shrine 1', 'court'), ('Shrine 2', 'garden')], dict(lift=1.7, ppu=74, size=(1000, 960))))

if __name__ == '__main__':
    names = [a for a in sys.argv[1:] if a in DESIGNS] or list(DESIGNS)
    for n in names:
        designs, look = DESIGNS[n]
        sheet(n, [(t, HERE / n / f'{f}.glb') for t, f in designs], HERE / n / 'sheet.webp', quick='quick' in sys.argv, **look)
