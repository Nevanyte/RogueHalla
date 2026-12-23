#!/usr/bin/env python3
"""Makes the church and temple pieces and puts them into Relief.bytes. Every other piece keeps its bytes.

  python3 tools/art/relief/build.py            build from the shipped library, check, write
  python3 tools/art/relief/build.py --check    build again and compare with the file in the tree
"""
import subprocess
import sys
from pathlib import Path

sys.dont_write_bytecode = True
import numpy as np

import check
import church
import library
import temple
import walls

ROOT = Path(__file__).resolve().parents[3]
FILE = 'client-unity/UnityProject/Assets/Resources/Relief/Relief.bytes'
# The library as it was before these scripts. Walls, light and piers are cut from its pieces, never from their own output.
BASE = '64ae1f3db'


def base():
    return subprocess.run(['git', '-C', str(ROOT), 'show', f'{BASE}:{FILE}'], check=True, capture_output=True).stdout


def build(raw):
    at = library.read(raw)
    old = lambda name: library.decode(raw[slice(*at[name])])
    pieces = {**church.make(), **walls.church(old('Gallows/Vestry'), old('Gallows/WidowsWalk')), **temple.make(old)}
    return library.patch(raw, {n: library.encode(n, v, t) for n, (v, t) in pieces.items()}), sorted(pieces)


if __name__ == '__main__':
    before = base()
    after, names = build(before)
    check.run(before, after, names)
    target = ROOT / FILE
    if '--check' in sys.argv:
        if target.read_bytes() != after:
            sys.exit('Relief.bytes is not what these scripts make')
    else:
        target.write_bytes(after)
        print('wrote', FILE, len(after), 'bytes')
