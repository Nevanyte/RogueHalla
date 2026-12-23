#!/usr/bin/env python3
"""How well a figure stands out at game size. For each ground tone: the share of its outline that differs clearly.

contrast.measure({label: (bank, region)}) -> {label: (brightness gap, clear outline by brightness, clear outline with colour)}
"""
import sys
from pathlib import Path
import numpy as np
sys.path.insert(0, str(Path(__file__).resolve().parent))
import look
import sculpt_bank as sb

SIZE, CLEAR, CLEAR_COLOUR = 70, .12, .15


def _lab(im):
    return sb.oklab(sb.srgb_to_linear(np.asarray(im, float)))


def measure(items, turns=(-20, 35)):
    jobs, order = [], []
    for name, (bank, region) in items.items():
        for tone in (0, 1):
            for yaw in turns:
                j = look.job(bank, region, yaw=yaw, w=110, h=120, scale=SIZE / 1.62, flat=True, ss=2)
                if tone:
                    j["ga"] = j["gb"]
                jobs += [j, dict(j, nofig=True)]
                order.append(name)
    im = look.shots(jobs)
    out = {}
    for k, name in enumerate(order):
        a, g = _lab(im[2 * k]), _lab(im[2 * k + 1])
        d = np.linalg.norm(a - g, axis=-1)
        mask = d > .02
        inner = mask.copy()
        for ax, s in ((0, 1), (0, -1), (1, 1), (1, -1)):
            inner &= np.roll(mask, s, ax)
        core = inner.copy()
        for _ in range(3):
            c = core.copy()
            for ax, s in ((0, 1), (0, -1), (1, 1), (1, -1)):
                c &= np.roll(core, s, ax)
            core = c
        rim = inner & ~core                            # a band three pixels wide just inside the outline
        gap = np.abs(a[..., 0] - g[..., 0])
        out.setdefault(name, []).append((gap[inner].mean(), (gap[rim] > CLEAR).mean(), (d[rim] > CLEAR_COLOUR).mean()))
    return {k: np.mean(v, 0) for k, v in out.items()} | {k + " worst": np.min(v, 0) for k, v in out.items()}
