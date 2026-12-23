"""Pictures of figure banks under the game's own figure shading. shots([dict(...)]) -> PIL images."""
import base64, json, subprocess, tempfile, sys
from pathlib import Path
import numpy as np
from PIL import Image
sys.path.insert(0, str(Path(__file__).resolve().parents[1]))
import sculpt_bank as sb
HERE = Path(__file__).resolve().parent
GAME = float(np.degrees(np.arcsin(.78)))
hexlin = lambda h: sb.srgb_to_linear([int(h[k:k + 2], 16) for k in (0, 2, 4)])
#            grounds                 bearing reach  sun hue            sky hue           strength
REGION = dict(
    Frost=("E3F1F8", "7CB9E1", 30, 1.50, (1.10, 1.00, .86), (.78, .97, 1.28), .80),
    Holy=("E3BE7B", "F6F2E7", 45, .86, (1.13, 1.00, .78), (.92, .96, 1.18), 1.0),
    Plague=("557A45", "B98E68", 41, .92, (1.08, 1.05, .74), (.84, 1.03, 1.10), .55),
    PlagueTeal=("557A45", "7CC2A4", 41, .92, (1.08, 1.05, .74), (.84, 1.03, 1.10), .55),
    Fire=("566472", "2F4058", 27, 1.22, (1.22, .93, .70), (1.00, .90, 1.14), .20),
    Sentenced=("B39C66", "7B6448", 22, 1.45, (1.00, .95, 1.12), (.88, .92, 1.26), .24),
    Coliseum=("C2AA8C", "A08D75", 34, 1.0, (1.06, 1.00, .89), (.92, .98, 1.13), .5),
    None_=("9A9A98", "8C8C8A", 34, 1.0, (1.06, 1.00, .89), (.92, .98, 1.13), .5))
b64 = lambda a, t: base64.b64encode(np.ascontiguousarray(a, t).tobytes()).decode()


def job(bank, region="None_", yaw=0, pitch=GAME, w=400, h=480, scale=None, clip="Idle", at=0., flat=False, nofig=False, focus=None, ss=3):
    """yaw 0 faces the viewer, positive turns the figure to its own left. scale = pixels per world unit."""
    p = bank.body()
    P, N = sb.posed(bank, p, clip, at)
    yaw = yaw + 180
    a, q = np.radians(yaw), np.radians(pitch)
    R = np.array([[1, 0, 0], [0, np.cos(q), np.sin(q)], [0, -np.sin(q), np.cos(q)]]) @ np.array([[np.cos(a), 0, np.sin(a)], [0, 1, 0], [-np.sin(a), 0, np.cos(a)]])
    V = P[np.unique(p.tri)] @ R.T
    lo, hi = V.min(0), V.max(0)
    if scale is None:
        scale = min(w * .82 / (hi[0] - lo[0]), h * .86 / (hi[1] - lo[1]))
    c = (lo + hi) / 2 if focus is None else np.asarray(focus, float) @ R.T
    ga, gb, bearing, reach, sun, sky, strength = REGION[region]
    r = np.radians(bearing)
    way = np.array([-np.cos(r) * reach, -np.sin(r) * reach, 1.])
    way /= np.linalg.norm(way)
    return dict(P=b64(P, "<f4"), N=b64(N, "<f4"), C=b64(p.linear(), "<f4"), G=b64((p.glow / 255.) ** 2 * 4, "<f4"), T=b64(p.tri, "<u4"),
                yaw=yaw, pitch=pitch, w=w, h=h, ss=ss, scale=float(scale), cx=float(c[0]), cy=float(c[1]), ga=list(hexlin(ga)), gb=list(hexlin(gb)),
                sun=sun, sky=sky, way=list(way), strength=strength, flat=flat, nofig=nofig)


def shots(jobs):
    with tempfile.TemporaryDirectory() as d:
        for i, j in enumerate(jobs):
            j["out"] = f"{d}/{i}.png"
        Path(d, "jobs.json").write_text(json.dumps(jobs))
        subprocess.run(["node", str(HERE / "look.cjs"), f"{d}/jobs.json"], check=True)
        return [Image.open(j["out"]).convert("RGB").copy() for j in jobs]


def row(images, gap=6, bg=(255, 255, 255)):
    im = Image.new("RGB", (sum(i.width for i in images) + gap * (len(images) - 1), max(i.height for i in images)), bg)
    x = 0
    for i in images:
        im.paste(i, (x, 0)); x += i.width + gap
    return im


def col(images, gap=6, bg=(255, 255, 255)):
    im = Image.new("RGB", (max(i.width for i in images), sum(i.height for i in images) + gap * (len(images) - 1)), bg)
    y = 0
    for i in images:
        im.paste(i, (0, y)); y += i.height + gap
    return im
