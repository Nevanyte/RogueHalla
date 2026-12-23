"""The RHF2 field models under Resources/QuestArt: read, write, pose and picture them with the game's own enamel shading.

A quest object is two records, a stand and a token that moves on its pivot. File space: +x right, +y up, -z to the player.
"""
import base64, json, struct, subprocess, sys, tempfile
from pathlib import Path
import numpy as np
from PIL import Image
sys.path.insert(0, str(Path(__file__).resolve().parents[1]))
import sculpt_bank as sb
from kit import euler, unit
from look import REGION, hexlin
HERE = Path(__file__).resolve().parent
ART = HERE.parents[1] / "Assets/Resources/QuestArt"
READING = euler(-27, 13, 0)                            # FieldObjects.ReadingAngle
GAME = 60 * 1.1                                        # pixels for one unit of a sign on a 1080-line screen


class Form:
    """One record: position, face normal, outline normal, sRGB colour with glow in alpha, triangles, pivot."""

    def __init__(self, P, N, shell, C, T, pivot=(0, 0, 0)):
        self.P, self.N, self.shell, self.T = np.asarray(P, float), np.asarray(N, float), np.asarray(shell, float), np.asarray(T, int)
        self.C, self.pivot = np.asarray(C, np.uint8), np.asarray(pivot, float)


def read(data):
    """{name: Form}, in file order."""
    o, out = 0, {}

    def u(f):
        nonlocal o
        r = struct.unpack_from("<" + f, data, o)
        o += struct.calcsize("<" + f)
        return r
    magic, count = u("Ii")
    assert magic == 0x32464852
    for _ in range(count):
        n = data[o]; o += 1
        key = data[o:o + n].decode(); o += n
        (v,), (i,) = u("H"), u("i")
        low, step, pivot = (np.array(u("3f")) for _ in range(3))
        (frames,) = u("H"); o += 4 * frames
        rim = data[o]; o += 1
        shell = np.frombuffer(data, "i1", 3 * v, o).reshape(-1, 3) / 127 if rim else np.zeros((v, 3)); o += 3 * v * (rim > 0)
        q = np.frombuffer(data, np.dtype([("p", "<u2", 3), ("n", "i1", 3), ("c", "u1", 4)]), v, o); o += 13 * v
        T = np.frombuffer(data, "<u2", i, o).reshape(-1, 3); o += 2 * i
        out[key] = Form(low + q["p"] * step / 65535, q["n"] / 127, shell, q["c"], T, pivot)
    assert o == len(data)
    return out


def write(forms):
    b = [struct.pack("<Ii", 0x32464852, len(forms))]
    for key, f in forms.items():
        v, low = len(f.P), f.P.min(0)
        size = np.maximum(np.ptp(f.P, 0), 1e-4)
        assert 3 <= v <= 11000, (key, v)
        q = np.zeros(v, np.dtype([("p", "<u2", 3), ("n", "i1", 3), ("c", "u1", 4)]))
        q["p"], q["n"], q["c"] = np.round((f.P - low) / size * 65535), np.round(f.N * 127), f.C
        b += [bytes([len(key)]), key.encode(), struct.pack("<Hi", v, f.T.size), struct.pack("<9f", *low, *size, *f.pivot), struct.pack("<HB", 0, 1),
              np.round(f.shell * 127).astype("i1").tobytes(), q.tobytes(), f.T.astype("<u2").tobytes()]
    return b"".join(b)


# ---------------------------------------------------------------- the motions of FieldObjects.Carve
def motion(kind, t=0., progress=0., before=False):
    """roll, yaw, lift, growth at a time in seconds. progress: steps of the gate. before: as wide as it was in the base commit."""
    s = np.sin(3.2 * t)
    roll = yaw = lift = 0.
    grow = 1.
    if not before:
        if kind == "Rock": return 6 * s, 4 * s, 0., 1.
        if kind == "Wave": return 3 * s, 12 * s, 0., 1.
        if kind == "Balance": return 7 * np.sin(2.4 * t), 0., 0., 1.
        if kind == "Bell": return 9 * s, 0., 0., 1.
        if kind == "Flame": return 5 * np.sin(4 * t) + 3 * np.sin(9 * t), 0., 0., 1 + .06 * np.sin(6 * t)
        if kind == "Breathe": return 0., 0., .02 * s, 1 + .03 * s
    if kind == "Rock": roll, yaw = 16 * s, 8 * s
    elif kind == "Turn": yaw = 94 * t
    elif kind == "Orbit": roll = 63 * t
    elif kind == "Wave": yaw, roll = 22 * s, 4 * s
    elif kind == "Balance": roll = 15 * np.sin(2.4 * t)
    elif kind == "Bell": roll, lift = 18 * s, .028 * s
    elif kind == "Breathe": grow, lift = 1 + .11 * s, .075 * s
    elif kind == "Flame": grow, roll, yaw = 1 + .1 * np.sin(6 * t), 11 * np.sin(4 * t) + 4 * np.sin(9 * t), 19 * s
    elif kind == "Gate": lift = .102 * progress + .018 * s
    else: yaw, lift = 22 * s, .095 * s
    return roll, yaw, lift, grow


def placed(stand, token=None, kind="Rock", t=0., progress=0., rise=0., root=READING, size=1., before=False):
    """Lists of (form, rotation, scale, offset, light, glow) as the game places them."""
    out = [(stand, root, size, np.zeros(3), 1.06, .10)]
    if token is not None:
        roll, yaw, lift, grow = motion(kind, t, progress, before)
        at = root @ (token.pivot + [0, lift + rise, 0]) * size
        out.append((token, root @ euler(0, yaw, roll), size * grow, at, *((1.12, .31 + .07 * np.sin(3.2 * t)) if before else (1.06, .12))))
    return out


b64 = lambda a, t: base64.b64encode(np.ascontiguousarray(a, t).tobytes()).decode()


def job(parts, region="None_", w=240, h=240, scale=None, focus=None, flat=False, clear=False, ss=4, line=None):
    """scale: pixels per unit; the outline keeps its share of the figure, as in the game."""
    P, N, S, L, C, M, T, base = [], [], [], [], [], [], [], 0
    for f, R, k, at, light, glow in parts:
        P.append(f.P @ R.T * k + at); N.append(f.N @ R.T); S.append(f.shell @ R.T); L.append(f.P)
        C.append(np.c_[sb.srgb_to_linear(f.C[:, :3]), f.C[:, 3] / 255]); M.append(np.tile([light, glow], (len(f.P), 1)))
        T.append(f.T + base); base += len(f.P)
    P, N, S, L, C, M, T = (np.concatenate(a) for a in (P, N, S, L, C, M, T))
    lo, hi = P[:, :2].min(0), P[:, :2].max(0)
    if scale is None:
        scale = min(w * .84 / (hi[0] - lo[0]), h * .86 / (hi[1] - lo[1]))
    c = (lo + hi) / 2 if focus is None else np.asarray(focus, float)
    ga, gb = REGION[region][:2]
    return dict(P=b64(P, "<f4"), N=b64(N, "<f4"), S=b64(S, "<f4"), L=b64(L, "<f4"), C=b64(C, "<f4"), M=b64(M, "<f4"), T=b64(T, "<u4"), w=w, h=h, ss=ss, scale=float(scale),
                cx=float(c[0]), cy=float(c[1]), line=float(max(.91, .034 * scale) if line is None else line), ga=list(hexlin(ga)), gb=list(hexlin(gb)), flat=flat, clear=clear)


def shots(jobs):
    """PIL images; RGBA for jobs with clear=True."""
    with tempfile.TemporaryDirectory() as d:
        for i, j in enumerate(jobs):
            j["out"] = f"{d}/{i}.png"
        Path(d, "jobs.json").write_text(json.dumps(jobs))
        subprocess.run(["node", str(HERE / "fieldform.cjs"), f"{d}/jobs.json"], check=True)
        return [Image.open(j["out"]).convert("RGBA" if j["clear"] else "RGB").copy() for j in jobs]
