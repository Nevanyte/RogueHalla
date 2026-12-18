"""Check that only glTF color data changed against a folder of earlier GLBs."""
import json
from pathlib import Path
import struct
import sys
import numpy as np


def get_glb(p):
    b = p.read_bytes()
    magic, version, size, length = struct.unpack_from('<4sIII', b)
    assert magic == b'glTF' and version == 2 and size == len(b)
    return json.loads(b[20:20 + length]), b[28 + length:]


def check(name, baseline):
    file = name + '.glb'
    earlier, old = get_glb(baseline / file)
    current, data = get_glb(Path('site') / file)
    colors = {}
    bounds = {}
    for m in current['meshes']:
        c = m['primitives'][0]['attributes']['COLOR_0']
        colors[c] = m['name']
        bounds[c] = [current['accessors'][c][k] for k in ('min','max')]
        for j in (earlier, current):
            attr = j['accessors'][c]
            attr.pop('min', None)
            attr.pop('max', None)
    assert earlier == current and len(data) == len(old), (name, 'glTF structure')
    baseline_bytes = bytearray(data)
    changed, total, surfaces = 0, 0, []
    for k, label in colors.items():
        a = current['accessors'][k]
        v = current['bufferViews'][a['bufferView']]
        off = v.get('byteOffset', 0) + a.get('byteOffset', 0)
        end = off + 12 * a['count']
        assert a['componentType'] == 5126 and a['type'] == 'VEC3'
        before, after = (np.frombuffer(b[off:end], '<f4').reshape((-1, 3)) for b in [old, data])
        assert np.all(np.isfinite(after)) and after.min() >= 0 and after.max() <= 1
        assert np.array_equal(bounds[k], [after.min(axis=0), after.max(axis=0)]), (name, label, 'bounds')
        count = np.count_nonzero(np.any(before != after, axis=1))
        if count:
            assert label not in {'Portrait','eyes','Amber eyes','Veins','Wraiths','Flame core','Brows','Hands'}, (name, label)
            changed += count
            surfaces.append(label)
        total += len(after)
        baseline_bytes[off:end] = old[off:end]
    assert changed > 0 and baseline_bytes == old, (name, 'non-color data changed')
    print(f'{name}   {changed} of {total} vertices    ' + ', '.join(surfaces))


if __name__ == '__main__':
    for n in ('Torven','Varr','Moss','Eldra','Solvi'):
        check(n, Path(sys.argv[1]))
