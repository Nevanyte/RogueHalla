"""Writes and reads one .glb with a mesh per piece. No textures: the colour is in the vertices."""
import json
import struct

import numpy as np


def linear(c):
    c = np.clip(c, 0, 1)
    return np.where(c <= .04045, c / 12.92, ((c + .055) / 1.055) ** 2.4)


def write(path, name, pieces, step=6.):
    """pieces: finished Piece objects. Every mesh is built round its own origin; the nodes stand in two rows so that all can be seen at once."""
    blob, views, acc, nodes, meshes = bytearray(), [], [], [], []

    def accessor(a, kind, comp, target, **more):
        blob.extend(b'\0' * (-len(blob) % 4))
        b = a.tobytes()
        views.append(dict(buffer=0, byteOffset=len(blob), byteLength=len(b), target=target))
        blob.extend(b)
        acc.append(dict(bufferView=len(views) - 1, componentType=comp, count=len(a), type=kind, **more))
        return len(acc) - 1

    for i, p in enumerate(pieces):
        v, n, c, f = p.mesh
        v, n = v.astype('<f4'), n.astype('<f4')
        rgba = np.round(np.column_stack([linear(c), np.ones(len(c))]) * 65535).astype('<u2')
        meshes.append(dict(name=p.name, primitives=[dict(material=0, attributes=dict(
            POSITION=accessor(v, 'VEC3', 5126, 34962, min=v.min(0).astype(float).tolist(), max=v.max(0).astype(float).tolist()),
            NORMAL=accessor(n, 'VEC3', 5126, 34962), COLOR_0=accessor(rgba, 'VEC4', 5123, 34962, normalized=True)),
            indices=accessor(f.astype('<u2').ravel(), 'SCALAR', 5123, 34963))]))
        half = (len(pieces) + 1) // 2
        nodes.append(dict(name=p.name, mesh=i, translation=[(i % half - (half - 1) / 2) * step, 0., (i // half) * step * .6], extras=dict(atWallsOnly=bool(p.tall))))
    nodes.append(dict(name=name, children=list(range(len(nodes)))))
    blob.extend(b'\0' * (-len(blob) % 4))
    doc = dict(asset=dict(version='2.0', generator='RogueHalla art/scenery'), extensionsUsed=['KHR_materials_unlit'], scene=0, scenes=[dict(nodes=[len(nodes) - 1])],
               nodes=nodes, meshes=meshes, accessors=acc, bufferViews=views, buffers=[dict(byteLength=len(blob))],
               materials=[dict(name='Painted', doubleSided=True, pbrMetallicRoughness=dict(metallicFactor=0., roughnessFactor=1.), extensions=dict(KHR_materials_unlit={}))])
    js = json.dumps(doc, separators=(',', ':')).encode()
    js += b' ' * (-len(js) % 4)
    path.write_bytes(struct.pack('<4sII', b'glTF', 2, 28 + len(js) + len(blob)) + struct.pack('<I4s', len(js), b'JSON') + js + struct.pack('<I4s', len(blob), b'BIN\0') + bytes(blob))


def read(path):
    """[(name, at walls only, points, normals, colours, triangles), ...]"""
    raw = path.read_bytes()
    magic, version, size = struct.unpack_from('<4sII', raw)
    assert (magic, version, size) == (b'glTF', 2, len(raw)), path
    k = struct.unpack_from('<I', raw, 12)[0]
    doc, blob = json.loads(raw[20:20 + k]), raw[28 + k:]

    def get(i):
        a = doc['accessors'][i]
        wide = {'SCALAR': 1, 'VEC3': 3, 'VEC4': 4}[a['type']]
        q = np.frombuffer(blob, {5126: '<f4', 5123: '<u2'}[a['componentType']], a['count'] * wide, doc['bufferViews'][a['bufferView']]['byteOffset'])
        return q.reshape(-1, wide)
    out = []
    for node in doc['nodes']:
        if 'mesh' in node:
            m = doc['meshes'][node['mesh']]['primitives'][0]
            at = m['attributes']
            out.append((node['name'], node['extras']['atWallsOnly'], get(at['POSITION']), get(at['NORMAL']), get(at['COLOR_0']) / 65535, get(m['indices']).reshape(-1, 3)))
    return out
