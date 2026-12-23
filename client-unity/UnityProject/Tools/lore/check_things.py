#!/usr/bin/env python3
"""Read the written objects back and hold them against the limits of the game's own tests.

check_things.py [--ground]   with --ground also: how clearly each one stands out at game size, before and now. Exit code 1 when a limit is broken."""
import subprocess
import sys
from concurrent.futures import ThreadPoolExecutor
from pathlib import Path
import numpy as np
sys.path.insert(0, str(Path(__file__).resolve().parent))
import contrast
import fieldform as F
import things as T

REV = "100993e415ac7c24b0bcb293f658e2383b3de7c2"
GROUND = T.GROUND



def before(name):
    path = (F.ART / name).resolve()
    root = subprocess.check_output(["git", "rev-parse", "--show-toplevel"], cwd=path.parent, text=True).strip()
    return subprocess.check_output(["git", "show", f"{REV}:{path.relative_to(root)}"], cwd=path.parent)


def limits(name, award=False):
    data = (F.ART / (name + ".bytes")).read_bytes()
    bad = [] if len(data) < 220000 else ["size of the file"]
    found = F.read(data)
    want = ["Quest award " + T.AWARD[name][0]] if award else ["Quest stand " + name, "Quest token " + name]
    bad += [] if list(found) == want else ["names"]
    for key, f in found.items():
        size = np.ptp(f.P, 0)                          # the contour is drawn by the shader and is not part of the bounds
        rules = {"vertices": 16 <= 2 * len(f.P) <= 23000, "bounds": (.5 if award else .1) <= np.linalg.norm(size) <= (1.16 if award else 2.85), "depth": size[2] > (.07 if award else .02),
                 "room": size.prod() > .001, "indices": f.T.max() < len(f.P), "numbers": bool(np.isfinite(f.P).all()), "normals": bool((np.linalg.norm(f.N, axis=1) > .9).all())}
        bad += [f"{key}: {k}" for k, ok in rules.items() if not ok]
    print(f"{name:26}{len(data) // 1000:4} KB", *(f"{len(f.P):6} v {len(f.T):5} t" for f in found.values()), "BROKEN " + ", ".join(bad) if bad else "ok")
    return not bad


def free(stand, token):
    """Without the piece of ground below, which may well look like the ground."""
    stand.T = stand.T[(stand.P[stand.T, 1] > .10).any(1)]
    return stand, token


def measure(region):
    """The share of each thing, its drawn contour left out, that differs clearly from the worse of the two ground tones."""
    names, jobs = GROUND[region].split(), []
    for n in names:
        for k, data in enumerate((before(n + ".bytes"), (F.ART / (n + ".bytes")).read_bytes())):
            j = F.job(F.placed(*free(*F.read(data).values()), T.MOTION[n], .25, before=k == 0), region, 130, 130, scale=F.GAME, flat=True, ss=2)
            jobs += [j, dict(j, ga=j["gb"])]
    res = []
    for a in map(contrast._lab, F.shots(jobs)):
        d = np.linalg.norm(a - a[1, 1], axis=-1)
        core = d > .02
        for _ in range(2):
            core &= np.roll(core, 1, 0) & np.roll(core, -1, 0) & np.roll(core, 1, 1) & np.roll(core, -1, 1)
        res.append((np.abs(a[..., 0] - a[1, 1, 0])[core].mean(), (d[core] > contrast.CLEAR_COLOUR).mean()))
    res = np.array(res).reshape(-1, 2, 2, 2).min(2)
    return [f"{region:10}{n:26} brightness gap {o[0]:.2f} -> {w[0]:.2f}   clear {o[1]:.0%} -> {w[1]:.0%}" for n, (o, w) in zip(names, res)]


if __name__ == "__main__":
    good = [limits(n) for n in T.BUILD] + [limits(n, True) for n in T.AWARD]
    if "--ground" in sys.argv:
        with ThreadPoolExecutor(3) as pool:
            for lines in pool.map(measure, GROUND):
                print(*lines, sep="\n")
    sys.exit(not all(good))
