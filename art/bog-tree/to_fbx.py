"""Writes a finished tree as FBX for Unity, with its two textures beside it, and reads the file back to compare it.

    python3 art/bog-tree/to_fbx.py [court/open/open.glb ...]

The shapes, painted colours and texture places are those of the .glb. The same .glb always gives the same bytes.
"""
import contextlib
import io
import json
import struct
import sys
from pathlib import Path

HERE = Path(__file__).resolve().parent
sys.path.insert(0, str(HERE / 'kit'))
import bpy
import numpy as np

import look

sys.path.append(str(Path(bpy.utils.resource_path('LOCAL')) / 'scripts' / 'addons_core'))
from io_scene_fbx import encode_bin

DEFAULT = ('court/open/open.glb',)
KINDS = {bool: 'add_bool', int: 'add_int32', float: 'add_float64'}


def node(up, name, *values, **kids):
    """One FBX record. Plain values become its properties, keywords become records below it."""
    e = encode_bin.FBXElem(name.encode())
    for v in values:
        if isinstance(v, np.ndarray):
            (e.add_float64_array if v.dtype.kind == 'f' else e.add_int32_array)(v)
        elif isinstance(v, Id):
            e.add_int64(v)
        elif isinstance(v, bytes):
            e.add_bytes(v)
        elif isinstance(v, str):
            e.add_string(v.encode())
        else:
            getattr(e, KINDS[type(v)])(v)
    if up is not None:
        up.elems.append(e)
    for k, v in kids.items():
        node(e, k, *(v if isinstance(v, tuple) else (v,)))
    return e


class Id(int):
    pass


def props(up, *rows):
    p = node(up, 'Properties70')
    for name, kind, sub, flag, *v in rows:
        node(p, 'P', name, kind, sub, flag, *v)


def called(name, kind):
    return f'{name}\0\1{kind}'


def layer(geo, kind, title, how, ref, **data):
    e = node(geo, 'LayerElement' + kind, 0, Version=101, Name=title, MappingInformationType=how, ReferenceInformationType=ref)
    for k, v in data.items():
        node(e, k, v)


def geometry(up, uid, name, parts, slots):
    """Triangles with normal, colour and texture place given per corner, the way Maya and Blender write them."""
    first = np.cumsum([0] + [len(p['v']) for p in parts])
    f = np.concatenate([p['f'] + o for p, o in zip(parts, first)])
    get = lambda k: np.concatenate([p[k] for p in parts])
    g = node(up, 'Geometry', uid, called(name, 'Geometry'), 'Mesh')
    ends = f.copy()
    ends[:, 2] = -ends[:, 2] - 1
    node(g, 'Vertices', get('v').astype('f8').ravel())
    node(g, 'PolygonVertexIndex', ends.astype('i4').ravel())
    node(g, 'GeometryVersion', 124)
    corner = f.astype('i4').ravel()
    layer(g, 'Normal', '', 'ByPolygonVertex', 'Direct', Normals=get('n')[corner].astype('f8').ravel())
    layer(g, 'Color', 'Paint', 'ByPolygonVertex', 'IndexToDirect', Colors=np.column_stack([get('c'), get('a')]).astype('f8').ravel(), ColorIndex=corner)
    uv = get('uv') * [1, -1] + [0, 1]                    # glTF counts v from the top, FBX from the bottom
    layer(g, 'UV', 'UVMap', 'ByPolygonVertex', 'IndexToDirect', UV=uv.astype('f8').ravel(), UVIndex=corner)
    layer(g, 'Material', '', 'ByPolygon', 'IndexToDirect', Materials=np.concatenate([np.full(len(p['f']), s, 'i4') for p, s in zip(parts, slots)]))
    top = node(g, 'Layer', 0, Version=100)
    for k in ('Normal', 'Color', 'UV', 'Material'):
        node(top, 'LayerElement', Type='LayerElement' + k, TypedIndex=0)


def write(path, tree, names, files):
    root = node(None, '')
    stamp = dict(Version=1000, Year=1970, Month=1, Day=1, Hour=10, Minute=0, Second=0, Millisecond=0)
    head = node(root, 'FBXHeaderExtension', FBXHeaderVersion=1003, FBXVersion=7400, EncryptionType=0)
    node(head, 'CreationTimeStamp', **stamp)
    node(head, 'Creator', 'RogueHalla art/bog-tree')
    node(root, 'FileId', encode_bin._FILE_ID)
    node(root, 'CreationTime', encode_bin._TIME_ID.decode())
    node(root, 'Creator', 'RogueHalla art/bog-tree')
    # Y up, +Z front, right-handed, and one unit is a metre: Unity then reads one unit as one unit.
    props(node(root, 'GlobalSettings', Version=1000),
          *[(k, 'int', 'Integer', '', v) for k, v in (('UpAxis', 1), ('UpAxisSign', 1), ('FrontAxis', 2), ('FrontAxisSign', 1), ('CoordAxis', 0),
                                                     ('CoordAxisSign', 1), ('OriginalUpAxis', 1), ('OriginalUpAxisSign', 1))],
          *[(k, 'double', 'Number', '', 100.) for k in ('UnitScaleFactor', 'OriginalUnitScaleFactor')])
    doc = node(node(root, 'Documents', Count=1), 'Document', Id(1), 'Scene', 'Scene')
    node(doc, 'RootNode', Id(0))
    node(root, 'References')
    meshes = list(dict.fromkeys(p['mesh'] for p in tree['parts']))
    counts = dict(GlobalSettings=1, Model=1 + len(meshes), Geometry=len(meshes), Material=len(names), Texture=len(names), Video=len(names))
    defs = node(root, 'Definitions', Version=100, Count=sum(counts.values()))
    for k, n in counts.items():
        node(defs, 'ObjectType', k, Count=n)
    obj, links = node(root, 'Objects'), []

    def model(uid, name, kind, up):
        m = node(obj, 'Model', uid, called(name, 'Model'), kind, Version=232)
        props(m, ('InheritType', 'enum', '', '', 1), ('DefaultAttributeIndex', 'int', 'Integer', '', 0),
              *[(f'Lcl {k}', f'Lcl {k}', '', 'A', v, v, v) for k, v in (('Translation', 0.), ('Rotation', 0.), ('Scaling', 1.))])
        node(m, 'Shading', True)
        node(m, 'Culling', 'CullingOff')
        links.append(('OO', uid, up))
    model(Id(100), tree['name'], 'Null', Id(0))
    for i, name in enumerate(meshes):
        parts = [p for p in tree['parts'] if p['mesh'] == name]
        used = [p['tex'] for p in parts]
        geometry(obj, Id(200 + i), name, parts, range(len(parts)))
        model(Id(300 + i), name, 'Mesh', Id(100))
        links += [('OO', Id(200 + i), Id(300 + i))] + [('OO', Id(400 + t), Id(300 + i)) for t in used]
    for i, (name, file) in enumerate(zip(names, files)):
        m = node(obj, 'Material', Id(400 + i), called(name, 'Material'), '', Version=102, ShadingModel='lambert', MultiLayer=0)
        props(m, ('DiffuseColor', 'Color', '', 'A', 1., 1., 1.), ('DiffuseFactor', 'Number', '', 'A', 1.))
        t = node(obj, 'Texture', Id(500 + i), called(name, 'Texture'), '', Type='TextureVideoClip', Version=202, TextureName=called(name, 'Texture'))
        props(t, ('UVSet', 'KString', '', '', 'UVMap'), ('UseMaterial', 'bool', '', '', 1))
        node(t, 'Media', called(name, 'Video'))
        v = node(obj, 'Video', Id(600 + i), called(name, 'Video'), 'Clip', Type='Clip')
        for e in (t, v):
            node(e, 'FileName' if e is t else 'Filename', file)
            node(e, 'RelativeFilename', file)
        links += [('OO', Id(600 + i), Id(500 + i)), ('OP', Id(500 + i), Id(400 + i), 'DiffuseColor')]
    con = node(root, 'Connections')
    for row in links:
        node(con, 'C', *row)
    encode_bin.write(str(path), root, 7400)


def read(path, way):
    """The file as Blender sees it. way 0: the importer written in Python, 1: the newer one built on ufbx."""
    bpy.ops.wm.read_factory_settings(use_empty=True)
    with contextlib.redirect_stdout(io.StringIO()):
        if way:
            bpy.ops.wm.fbx_import(filepath=str(path), import_colors='LINEAR')
        else:
            bpy.ops.import_scene.fbx(filepath=str(path), colors_type='LINEAR')
    out = {}
    for o in bpy.data.objects:
        if o.type != 'MESH':
            continue
        m = o.data
        get = lambda seq, k, n, t='f4': (lambda a: (seq.foreach_get(k, a), a.reshape(-1, n))[1])(np.zeros(len(seq) * n, t))
        at = get(m.loops, 'vertex_index', 1, 'i4')[:, 0]
        world = np.array(o.matrix_world)
        v = get(m.vertices, 'co', 3) @ world[:3, :3].T + world[:3, 3]
        c = m.color_attributes[0]
        c = get(c.data, 'color', 4)
        images = []
        for s in m.materials:
            images.append(next(Path(bpy.path.abspath(n.image.filepath)).name for n in s.node_tree.nodes if n.type == 'TEX_IMAGE'))
        out[o.name] = dict(v=v[at][:, [0, 2, 1]] * [1, 1, -1], n=get(m.corner_normals, 'vector', 3), c=c if len(c) == len(at) else c[at],
                           uv=get(m.uv_layers[0].data, 'uv', 2), tex=np.array(images)[get(m.polygons, 'material_index', 1, 'i4')[:, 0]],
                           parent=o.parent.name if o.parent else '')
    return out


def once(f):
    """Blender keeps one of two faces that lie back to back on the same three points; the file has both."""
    return np.sort(np.unique(np.sort(f, 1), axis=0, return_index=True)[1])


def compare(path, tree, files):
    good = True
    for way in (0, 1):
        got, worst = read(path, way), {}
        same = set(got) == {p['mesh'] for p in tree['parts']}
        for name, g in got.items():
            parts = [dict(p, f=p['f'][once(p['f'])]) for p in tree['parts'] if p['mesh'] == name]
            want = {k: np.concatenate([p[k][p['f']].reshape(-1, p[k].shape[1]) for p in parts]) for k in ('v', 'n', 'uv', 'c')}
            want['uv'] = want['uv'] * [1, -1] + [0, 1]
            if len(want['v']) != len(g['v']) or g['parent'] != tree['name']:
                sys.exit(f'  FAIL {name}: {len(g["v"]) // 3} faces came back, {len(want["v"]) // 3} expected, below "{g["parent"]}"')
            same &= bool((g['tex'] == np.concatenate([np.full(len(p['f']), files[p['tex']]) for p in parts])).all())
            for k in ('v', 'uv', 'c'):
                worst[k] = max(worst.get(k, 0), np.abs(g[k][:, :want[k].shape[1]] - want[k]).max())
        fits = same and worst['v'] < 1e-4 and worst['uv'] < 1e-5 and worst['c'] < 1e-4
        good &= fits
        print(f'  {"ok  " if fits else "FAIL"} read back {("with the Python importer", "with the ufbx importer")[way]}: '
              f'places off by {worst["v"]:.1e}, colours {worst["c"]:.1e}, texture places {worst["uv"]:.1e}')
    return good


def pictures(glb):
    raw = glb.read_bytes()
    n = struct.unpack_from('<I', raw, 12)[0]
    doc = json.loads(raw[20:20 + n])
    views = [doc['bufferViews'][i['bufferView']] for i in doc['images']]
    return [raw[28 + n + v['byteOffset']:][:v['byteLength']] for v in views]


def convert(glb):
    tree = look.load(glb)
    stem, names = glb.stem, ('Bark', 'Brush')
    files = [f'{stem}-{n.lower()}.png' for n in names]
    for file, image in zip(files, pictures(glb)):
        glb.with_name(file).write_bytes(image)
    out = glb.with_suffix('.fbx')
    write(out, tree, names, files)
    print(f'{out.name}: {sum(len(p["f"]) for p in tree["parts"]):,} triangles, {out.stat().st_size / 1e6:.1f} MB, with {" and ".join(files)}')
    return compare(out, tree, files)


if __name__ == '__main__':
    sys.exit(0 if all([convert((HERE / a) if (HERE / a).exists() else Path(a).resolve()) for a in sys.argv[1:] or DEFAULT]) else 1)
