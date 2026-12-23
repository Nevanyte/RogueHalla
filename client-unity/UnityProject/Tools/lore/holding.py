"""A hero with the parcel in both hands, posed as SculptedActor.Hands does it. Only for looking: it reads the hero banks (HC01) and changes nothing."""
import json
import struct
import numpy as np
import look
import sculpt_bank as sb

LARGER = {"Torven": 1.29, "Moss": .93}                 # as in SculptedActor.Hands.cs


class Hero:
    def __init__(self, name):
        d = (sb.SCULPT / (name + ".bytes")).read_bytes()
        size, = struct.unpack_from("<i", d, 4)
        self.info, o = json.loads(d[8:8 + size]), 8 + size
        joints = len(self.info["names"])

        def rd(dtype, *shape):
            nonlocal o
            a = np.frombuffer(d, dtype, int(np.prod(shape)), o).reshape(shape)
            o += a.nbytes
            return a

        for _ in range(self.info["sections"]):
            key = bytes(rd("u1", rd("u1", 1)[0])).decode()
            socket = rd("<i4", 1)[0]
            rd("<f4", 3)
            n, m = rd("<i4", 2)
            P, N, C, _tag, T = rd("<f4", n, 3), rd("i1", n, 3) / 127, rd("u1", n, 3), rd("u1", n, 4), rd("<u2", m // 3, 3)
            if socket == -1:
                skin = rd(np.dtype([("bone", "u1", 4), ("weight", "<u2", 4)]), n)
                bind = rd("<f4", joints, 4, 4).transpose(0, 2, 1)
                if key == "Body":
                    w = skin["weight"].astype(float)
                    self.P, self.N, self.C, self.T = P, N, C, T.astype(int)
                    self.bone, self.weight, self.bind = skin["bone"].astype(int), w / w.sum(1, keepdims=True), bind
        self.keys = np.frombuffer(d, "<f4", (len(d) - o) // 4, o)

    def key(self, move, frame, j):
        o, n = move["start"] // 4, len(self.info["names"])
        p = self.keys[o + (frame * n + j) * 3:][:3]
        q = self.keys[o + (move["n"] + 1) * n * 3 + (frame * n + j) * 4:][:4]
        return place(p * [-1, 1, 1], turn(q * [1, -1, -1, 1]))

    def stand(self):
        """The joints while a parcel is held: arms from PickCarry, legs from Idle."""
        moves, upper, out = {m["name"]: m for m in self.info["moves"]}, set(self.info["upper"]), []
        for j, parent in enumerate(self.info["parents"]):
            m = self.key(moves["PickCarry"], moves["PickCarry"]["mark"], j) if j in upper else self.key(moves["Idle"], 0, j)
            out.append(m if parent < 0 else out[parent] @ m)
        return out


def turn(q):
    x, y, z, w = q / np.linalg.norm(q)
    return np.array([[1 - 2 * (y * y + z * z), 2 * (x * y - z * w), 2 * (x * z + y * w)], [2 * (x * y + z * w), 1 - 2 * (x * x + z * z), 2 * (y * z - x * w)],
                     [2 * (x * z - y * w), 2 * (y * z + x * w), 1 - 2 * (x * x + y * y)]])


def place(p, R, size=1):
    m = np.eye(4)
    m[:3, :3], m[:3, 3] = R * size, p
    return m


def scene(name, parcel):
    """Hero and parcel (a bank of Details/CarryParcel) as one mesh: P, N, C (linear), T, glow."""
    h = Hero(name)
    W = h.stand()
    S = np.stack([W[j] @ h.bind[j] for j in range(len(W))])
    P = sum(h.weight[:, k, None] * (np.einsum("nij,nj->ni", S[h.bone[:, k], :3, :3], h.P) + S[h.bone[:, k], :3, 3]) for k in range(4))
    N = sum(h.weight[:, k, None] * np.einsum("nij,nj->ni", S[h.bone[:, k], :3, :3], h.N) for k in range(4))
    fit = next(p for p in h.info["props"] if p["key"] == "CarryParcel")
    at, joint = np.array([fit["pos"][c] for c in "xyz"], float), W[fit["joint"]]
    grips = [W[h.info["names"].index(g)][:3, 3] for g in ("Grip.R", "Grip.L")]
    way = (np.linalg.inv(joint) @ np.r_[(grips[0] + grips[1]) / 2, 1])[:3] - at
    at = at + way * min(1, .034 / max(np.linalg.norm(way), 1e-9))
    m = joint @ place(at, turn(np.array([fit["turn"][c] for c in "xyzw"], float)) @ np.diag([-1., 1, -1]), 1.71 * LARGER.get(name, 1))
    q = parcel.body()
    n = q.nrm @ m[:3, :3].T
    return (np.r_[P, q.pos @ m[:3, :3].T + m[:3, 3]], np.r_[N, n / np.linalg.norm(n, axis=1, keepdims=True)],
            np.r_[sb.srgb_to_linear(h.C.astype(float)), q.linear()], np.r_[h.T, q.tri + len(P)], np.r_[np.zeros((len(P), 3)), q.glow])


def job(mesh, region, **k):
    """A picture of that mesh. look.job asks a bank for its pose, so it gets one that already stands."""
    class Still:
        pass
    p, bank, posed = Still(), Still(), sb.posed
    p.tri, p.glow, p.linear = mesh[3], mesh[4], lambda: mesh[2]
    bank.body = lambda: p
    sb.posed = lambda *a, **q: mesh[:2]
    try:
        return look.job(bank, region, **k)
    finally:
        sb.posed = posed
