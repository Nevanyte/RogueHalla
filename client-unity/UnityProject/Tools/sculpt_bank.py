#!/usr/bin/env python3
"""Read, edit, write and preview the packed figure banks (Resources/Sculpture/*.bytes) without Unity.

RH01 = creature (FieldRig.cs): one rigid bone per vertex, square-root colour bytes, glow bytes.
CH01 = hero (ChampionRig.cs): sections, four weights per vertex, sRGB colour bytes, tag bytes.
load(path) -> Bank; Bank.save(path) is byte exact when nothing was edited.

    sculpt_bank.py render NAME OUT.png [--base REV]   # front, back, side and game-camera views
    sculpt_bank.py info NAME
"""
import io, json, struct, subprocess, sys
from pathlib import Path
import numpy as np

UNITY = Path(__file__).resolve().parents[1]
SCULPT = UNITY / "Assets/Resources/Sculpture"


def srgb_to_linear(c):
    c = np.asarray(c, float) / 255
    return np.where(c <= .04045, c / 12.92, ((c + .055) / 1.055) ** 2.4)


def linear_to_srgb(r):
    r = np.clip(r, 0, 1)
    return np.where(r <= .0031308, 12.92 * r, 1.055 * r ** (1 / 2.4) - .055) * 255


def oklab(linear):
    r = np.asarray(linear, float)
    l = np.cbrt(r @ [.4122214708, .5363325363, .0514459929])
    m = np.cbrt(r @ [.2119034982, .6806995451, .1073969566])
    s = np.cbrt(r @ [.0883024619, .2817188376, .6299787005])
    return np.stack([.2104542553 * l + .793617785 * m - .0040720468 * s,
                     1.9779984951 * l - 2.428592205 * m + .4505937099 * s,
                     .0259040371 * l + .7827717662 * m - .808675766 * s], -1)


def lch(linear):
    q = oklab(linear)
    return q[..., 0], np.hypot(q[..., 1], q[..., 2]), np.degrees(np.arctan2(q[..., 2], q[..., 1])) % 360


class Part:
    """One mesh. pos float32 (n,3), nrm int8 (n,3), tri int (m,3). RH01: bone, col, glow. CH01: key, socket, scale, col, tag, skin."""

    def linear(self):
        return (self.col / 255.) ** 2 if self.kind == "RH01" else srgb_to_linear(self.col)

    def set_linear(self, index, linear):
        v = np.sqrt(np.clip(linear, 0, 1)) * 255 if self.kind == "RH01" else linear_to_srgb(np.asarray(linear, float))
        self.col[index] = np.round(v).astype("u1")

    def set_hex(self, index, hex_colour, shade=1.0):
        """Paint an sRGB hex. shade (scalar or one per vertex) multiplies in linear light."""
        h = hex_colour.lstrip("#")
        c = srgb_to_linear([int(h[k:k + 2], 16) for k in (0, 2, 4)])
        shade = np.asarray(shade, float)
        self.set_linear(index, c * (shade[..., None] if shade.ndim else shade))


class Bank:
    def body(self):
        return self.parts[0]

    def add(self, pos, nrm, tri, bone, hex_colour, shade=1.0, glow=(0, 0, 0)):
        """RH01 only: append rigid geometry in the bone's LOCAL space (same space as Part.pos)."""
        assert self.kind == "RH01"
        p, n, base = self.parts[0], len(pos), len(self.parts[0].pos)
        nrm = np.asarray(nrm, float)
        nrm = nrm / np.maximum(np.linalg.norm(nrm, axis=1, keepdims=True), 1e-9)
        p.pos = np.concatenate([p.pos, np.asarray(pos, "<f4")])
        p.nrm = np.concatenate([p.nrm, np.round(nrm * 127).astype("i1")])
        p.bone = np.concatenate([p.bone, np.full(n, bone, "u1")])
        p.col = np.concatenate([p.col, np.zeros((n, 3), "u1")])
        p.glow = np.concatenate([p.glow, np.tile(np.asarray(glow, "u1"), (n, 1))])
        p.tri = np.concatenate([p.tri, np.asarray(tri, int) + base])
        index = np.arange(base, base + n)
        p.set_hex(index, hex_colour, shade)
        return index

    def tobytes(self):
        info = dict(self.info)
        if self.kind == "RH01":
            p = self.parts[0]
            info["vertices"], info["indices"] = len(p.pos), p.tri.size
            wide = "<i4" if len(p.pos) > 65535 else "<u2"
            data = [p.pos.astype("<f4"), p.nrm, p.bone, p.col, p.glow, p.tri.astype(wide)]
            body = b"".join(np.ascontiguousarray(a).tobytes() for a in data)
        else:
            out = []
            for p in self.parts:
                key = p.key.encode()
                out += [bytes([len(key)]), key, struct.pack("<i", p.socket), p.scale.tobytes(), struct.pack("<ii", len(p.pos), p.tri.size)]
                out += [np.ascontiguousarray(a).tobytes() for a in (p.pos.astype("<f4"), p.nrm, p.col, p.tag, p.tri.astype("<u2"))]
                if p.socket == -1:
                    out += [p.skin.tobytes(), p.bind.tobytes()]
            body = b"".join(out)
        head = self.head if info == self.info else json.dumps(info, separators=(",", ":"), ensure_ascii=False).encode()
        return self.kind.encode() + struct.pack("<i", len(head)) + head + body + self.keys

    def save(self, path):
        Path(path).write_bytes(self.tobytes())


def parse(b):
    k = Bank()
    k.kind = b[:4].decode()
    size, = struct.unpack_from("<i", b, 4)
    k.head = b[8:8 + size]
    k.info = json.loads(k.head)
    f = io.BytesIO(b)
    f.seek(8 + size)

    def rd(dtype, shape):
        d = np.dtype(dtype)
        return np.frombuffer(f.read(d.itemsize * int(np.prod(shape))), d).reshape(shape).copy()

    k.parts = []
    if k.kind == "RH01":
        n, m, p = k.info["vertices"], k.info["indices"], Part()
        p.kind, p.key = "RH01", "Body"
        p.pos, p.nrm, p.bone, p.col, p.glow = rd("<f4", (n, 3)), rd("i1", (n, 3)), rd("u1", (n,)), rd("u1", (n, 3)), rd("u1", (n, 3))
        p.tri = rd("<i4" if n > 65535 else "<u2", (m // 3, 3)).astype(int)
        k.parts.append(p)
    else:
        joints = len(k.info["names"])
        for _ in range(k.info["sections"]):
            p = Part()
            p.kind = "CH01"
            p.key = f.read(f.read(1)[0]).decode()
            p.socket, = struct.unpack("<i", f.read(4))
            p.scale = rd("<f4", (3,))
            n, m = struct.unpack("<ii", f.read(8))
            p.pos, p.nrm, p.col, p.tag = rd("<f4", (n, 3)), rd("i1", (n, 3)), rd("u1", (n, 3)), rd("u1", (n, 4))
            p.tri = rd("<u2", (m // 3, 3)).astype(int)
            if p.socket == -1:
                p.skin = rd([("b", "u1", 4), ("w", "<u2", 4)], (n,))
                p.bind = rd("<f4", (16 * joints,))
            k.parts.append(p)
    k.keys = f.read()
    return k


def load(path):
    return parse(Path(path).read_bytes())


def base_bytes(rev, path):
    rel = Path(path).resolve().relative_to(UNITY.parents[1])
    return subprocess.run(["git", "show", f"{rev}:{rel.as_posix()}"], cwd=UNITY, check=True, capture_output=True).stdout


def _rot(q):
    x, y, z, w = q / np.linalg.norm(q)
    return np.array([[1 - 2 * (y * y + z * z), 2 * (x * y - z * w), 2 * (x * z + y * w)],
                     [2 * (x * y + z * w), 1 - 2 * (x * x + z * z), 2 * (y * z - x * w)],
                     [2 * (x * z - y * w), 2 * (y * z + x * w), 1 - 2 * (x * x + y * y)]])


def _chain(p, q, s, parents):
    out = []
    for i, up in enumerate(parents):
        m = np.eye(4)
        m[:3, :3] = _rot(q[i]) * s[i][None]
        m[:3, 3] = p[i]
        out.append(out[up] @ m if up >= 0 else m)
    return np.array(out)


def joints(bank, clip="Idle", at=0.0):
    """World matrix of every joint. RH01 Part.pos is in joint space, so world = M[bone] @ pos."""
    keys = np.frombuffer(bank.keys, "<f4")
    if bank.kind == "RH01":
        c = next((c for c in bank.info["clips"] if c["key"] == clip), bank.info["clips"][0])
        n, fr = len(bank.info["nodes"]), c["first"] + int(at * (c["frames"] - 1))
        k = keys[fr * n * 10:(fr + 1) * n * 10].reshape(n, 10)
        return _chain(k[:, :3], k[:, 3:7], k[:, 7:], bank.info["parents"])
    n, mv = len(bank.info["names"]), next(m for m in bank.info["moves"] if m["name"] == clip)
    a, k = mv["start"] // 4, int(at * mv["n"])
    p = keys[a + k * n * 3:a + (k + 1) * n * 3].reshape(n, 3) * [-1, 1, 1]
    r = a + (mv["n"] + 1) * n * 3
    q = keys[r + k * n * 4:r + (k + 1) * n * 4].reshape(n, 4) * [1, -1, -1, 1]
    return _chain(p, q, np.ones((n, 3)), bank.info["parents"])


def posed(bank, part=None, clip="Idle", at=0.0):
    """World positions and normals. The figure faces +z, y is up."""
    p, M = part or bank.body(), joints(bank, clip, at)
    if bank.kind == "RH01":
        S = M[p.bone]
    else:
        w = p.skin["w"] / p.skin["w"].sum(1, keepdims=True)
        bind = p.bind.reshape(-1, 4, 4).transpose(0, 2, 1)
        S = np.einsum("nk,nkij->nij", w, (M @ bind)[p.skin["b"]])
    P = np.einsum("nij,nj->ni", S[:, :3, :3], p.pos) + S[:, :3, 3]
    N = np.einsum("nij,nj->ni", S[:, :3, :3], p.nrm.astype(float))
    return P, N / np.maximum(np.linalg.norm(N, axis=1, keepdims=True), 1e-9)


def draw(bank, yaw=-22, pitch=30, px=520, clip="Idle", at=0.0, ground=(150, 150, 150), scale=None):
    """Soft daylight preview as a PIL image. yaw 180 is the back; pitch 55 is close to the game camera."""
    from PIL import Image
    p, ss = bank.body(), 2
    P, N = posed(bank, p, clip, at)
    y, a = np.radians(yaw), np.radians(pitch)
    R = np.array([[1, 0, 0], [0, np.cos(a), -np.sin(a)], [0, np.sin(a), np.cos(a)]]) @ np.array([[np.cos(y), 0, np.sin(y)], [0, 1, 0], [-np.sin(y), 0, np.cos(y)]])
    V, Q = P @ R.T, N @ R.T
    mn, mx = V[np.unique(p.tri)].min(0), V[np.unique(p.tri)].max(0)
    S = scale * ss if scale else (px * ss - 16) / max(mx[0] - mn[0], mx[1] - mn[1])
    side = px * ss
    sx, sy, z = (V[:, 0] - (mn[0] + mx[0]) / 2) * S + side / 2, side / 2 - (V[:, 1] - (mn[1] + mx[1]) / 2) * S, V[:, 2] * S
    t0, t1, t2 = p.tri.T
    area = .5 * abs((sx[t1] - sx[t0]) * (sy[t2] - sy[t0]) - (sx[t2] - sx[t0]) * (sy[t1] - sy[t0]))
    count, rng = np.minimum(np.ceil(area * 5 + 4), 60000).astype(int), np.random.default_rng(1)
    ix = np.repeat(np.arange(len(p.tri)), count)
    u, v = rng.random(len(ix)), rng.random(len(ix))
    f = u + v > 1
    u[f], v[f] = 1 - u[f], 1 - v[f]
    w = 1 - u - v
    A, B, C = t0[ix], t1[ix], t2[ix]
    mix = lambda X: w[:, None] * X[A] + u[:, None] * X[B] + v[:, None] * X[C]
    X_, Y_ = (w * sx[A] + u * sx[B] + v * sx[C]).astype(int), (w * sy[A] + u * sy[B] + v * sy[C]).astype(int)
    ok = (X_ >= 0) & (X_ < side) & (Y_ >= 0) & (Y_ < side)
    order = np.argsort(np.where(ok, w * z[A] + u * z[B] + v * z[C], -1e18), kind="stable")
    win = np.full(side * side, -1)
    order = order[ok[order]]
    win[(Y_ * side + X_)[order]] = order
    n = mix(Q)
    n /= np.maximum(np.linalg.norm(n, axis=1, keepdims=True), 1e-9)
    d = np.clip(n @ (np.array([-.45, .62, .64]) / 1.0) * .65 + .35, 0, 1)
    d = np.clip((d - .18) / .55, 0, 1)
    d = (d * d * (3 - 2 * d))[:, None]
    lit = mix(p.linear()) * (np.array([.92, .97, 1.1]) * .52 * (1 - d) + np.array([1.06, 1., .92]) * 1.08 * d)
    if bank.kind == "RH01":
        lit = lit + np.minimum(mix((p.glow / 255.) ** 2 * 4), 1.5) * .35
    im = np.tile(srgb_to_linear(ground), (side * side, 1))
    hit = win >= 0
    im[hit] = lit[win[hit]]
    im = im.reshape(px, ss, px, ss, 3).mean((1, 3))
    return Image.fromarray(np.round(linear_to_srgb(im)).astype("u1"))


def sheet(bank, out, ground=(150, 150, 150), px=520):
    from PIL import Image
    views = [(-22, 25), (158, 25), (68, 25), (-22, 55)]
    im = Image.new("RGB", (px * 4, px + 110), ground)
    for i, (yaw, pitch) in enumerate(views):
        im.paste(draw(bank, yaw, pitch, px, ground=ground), (i * px, 0))
    small = draw(bank, -22, 55, 100, ground=ground)     # about the size a player sees
    for i in range(4):
        im.paste(small, (i * px + 20, px + 5))
    im.save(out)


if __name__ == "__main__":
    a = sys.argv[1:]
    path = SCULPT / (a[1] + ".bytes")
    if a[0] == "info":
        b = load(path)
        print(b.kind, {k: (v if not isinstance(v, list) else len(v)) for k, v in b.info.items()})
        for p in b.parts:
            print(p.key, getattr(p, "socket", ""), "vertices", len(p.pos), "triangles", len(p.tri))
        print(b.info.get("nodes") or b.info.get("names"))
    elif a[0] == "render":
        b = parse(base_bytes(a[a.index("--base") + 1], path)) if "--base" in a else load(path)
        sheet(b, a[2])
