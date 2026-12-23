#!/usr/bin/env python3
"""Compare figure banks with the base commit.   check.py NAME...   Exit code 1 when something moved that must not."""
import sys
from pathlib import Path
import numpy as np
sys.path.insert(0, str(Path(__file__).resolve().parents[1]))
import sculpt_bank as sb

BASE = "100993e415ac7c24b0bcb293f658e2383b3de7c2"


def check(name):
    path = sb.SCULPT / (name + ".bytes")
    old, new = sb.parse(sb.base_bytes(BASE, path)), sb.load(path)
    a, b, n = old.body(), new.body(), len(old.body().pos)
    i, j = ({k: v for k, v in x.info.items() if k not in ("vertices", "indices")} for x in (old, new))
    held = [k for k, name in enumerate(old.info["nodes"]) if name.startswith(("Held", "Offered", "Suspended", "Folded"))]
    body = ~np.isin(a.bone, held)                      # what is held in the hand may be larger, the figure may not
    moved = np.linalg.norm(a.pos - b.pos[:n], axis=1)
    found = {"joints and clips": i == j, "animation bytes": old.keys == new.keys,
             "original vertices": len(b.pos) >= n and (moved[body] == 0).all() and moved.max() < .12 and (a.nrm == b.nrm[:n]).all() and (a.bone == b.bone[:n]).all() and (a.glow == b.glow[:n]).all(),
             "indices": b.tri.min() >= 0 and b.tri.max() < len(b.pos), "bones": b.bone.max() < len(old.info["nodes"]),
             "numbers": bool(np.isfinite(b.pos).all()), "16 bit": len(b.pos) <= 65535}
    P, Q = (sb.posed(x)[0][np.unique(x.body().tri)] for x in (old, new))
    print(f"{name}: vertices drawn {len(P)} -> {len(Q)}, triangles {len(a.tri)} -> {len(b.tri)}, "
          f"width/height/depth x{np.round(np.ptp(Q, 0) / np.ptp(P, 0), 2)}, " + (", ".join("BROKEN " + k for k, ok in found.items() if not ok) or "ok"))
    return all(found.values())


if __name__ == "__main__":
    sys.exit(not all([check(n) for n in sys.argv[1:]]))
