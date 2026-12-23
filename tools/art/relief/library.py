"""Reads and writes Relief.bytes (RHG1): see RegionRelief.ReadLibrary in ReliefLibrary.cs."""
import struct

import numpy as np

MAGIC = b'RHG1'


def read(raw):
    """Name -> (first byte, end byte) of every record, in file order."""
    if raw[:4] != MAGIC:
        raise ValueError('not a relief library')
    count, p, out = struct.unpack_from('<i', raw, 4)[0], 8, {}
    for _ in range(count):
        start = p
        name = raw[p + 2:p + 2 + raw[p]].decode('ascii')
        p += 2 + raw[p]
        vertices, indices = struct.unpack_from('<II', raw, p + 24)
        p += 32 + 14 * vertices + 2 * indices
        out[name] = start, p
    if p != len(raw):
        raise ValueError('trailing bytes')
    return out


def decode(record):
    """(positions, normals, colours, brush and tag, triangles) of one record."""
    p = 2 + record[0]
    low, high = np.frombuffer(record, '<f4', 6, p).astype(float).reshape(2, 3)
    n, m = struct.unpack_from('<II', record, p + 24)
    rows = np.frombuffer(record, np.uint8, 14 * n, p + 32).reshape(n, 14)
    grid = rows[:, :6].copy().view('<u2').astype(float)
    return low + grid * (high - low) / 65535, rows[:, 6:9].copy().view(np.int8) / 127., rows[:, 9:12] / 255., \
        rows[:, 12:] / 255., np.frombuffer(record, '<u2', m, p + 32 + 14 * n).reshape(-1, 3).astype(int)


def encode(name, vertices, triangles, kind=0):
    """One record. vertices: position, normal, sRGB colour, brush weight, tag."""
    if not 3 <= len(vertices) < 65536:
        raise ValueError((name, len(vertices), 'vertices'))
    low, high = vertices[:, :3].min(0).astype('<f4'), vertices[:, :3].max(0).astype('<f4')
    size = np.maximum(high.astype(float) - low, 1e-9)
    rows = np.empty((len(vertices), 14), np.uint8)
    rows[:, :6] = np.clip(np.rint((vertices[:, :3] - low) / size * 65535), 0, 65535).astype('<u2').view(np.uint8).reshape(-1, 6)
    rows[:, 6:9] = np.rint(np.clip(vertices[:, 3:6], -1, 1) * 127).astype(np.int8).view(np.uint8)
    rows[:, 9:] = np.rint(np.clip(vertices[:, 6:11], 0, 1) * 255)
    head = bytes([len(name), kind]) + name.encode('ascii') + low.tobytes() + high.tobytes()
    return head + struct.pack('<II', len(vertices), 3 * len(triangles)) + rows.tobytes() + triangles.astype('<u2').tobytes()


def patch(raw, pieces):
    """The library with these records replaced in place, new ones after the last piece of their group."""
    old, records = read(raw), []
    left = dict(pieces)
    names = list(old)
    for i, name in enumerate(names):
        a, b = old[name]
        records.append(left.pop(name) if name in left else raw[a:b])
        group = name.split('/')[0]
        if not any(n.split('/')[0] == group for n in names[i + 1:]):
            records += [left.pop(n) for n in list(left) if n.split('/')[0] == group and n not in old]
    if left:
        raise ValueError(('no such group', list(left)))
    return MAGIC + struct.pack('<i', len(records)) + b''.join(records)
