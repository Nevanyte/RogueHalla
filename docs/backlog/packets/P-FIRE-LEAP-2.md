# P-FIRE-LEAP-2: the landing point of a leap on the wire (follow-up, not started)

- **Serves:** not in the plan: owner request 2026-12-23, after P-FIRE-LEAP-1
- **Implementer tier:** implementer-opus (wire) · **Reviewer:** reviewer-opus
- **Status:** coarse; no oracle yet. Needed only if her own flight looks wrong with P-FIRE-LEAP-1 alone.

## What the wire says today

- **That it is a leap:** yes. `Windup` (Fx 9: by, weapon, angle, ms) from a player with a melee weapon carries `ms > 0` only
  for a leap; a plain blow carries 0. No flag needed.
- **When it lands, and that it was broken off:** yes. `ms`; `Cancel` (Fx 10), `Stagger` (Fx 4), a stun status, death.
- **Where others fly:** yes, by positions, interpolated as any walk.

## What is missing

**The landing point.** Her own client draws herself ahead of the server. For any own melee `Windup` with `ms > 0`
`LocalMotion.NoteOwnWindup` stops the predicted walk, so she would stand and be pulled along by corrections. It cannot work
the point out: the server's speed at the press, a foe she cannot see and a wall that is just rising all change it.

Proposed: `Windup` gains an optional landing point (x, y in the position's own quantisation), present only for a leap; the
mirror then moves her evenly to it over `ms` and drops it on `Cancel`, `Stagger` or a displacement. It is told to whoever
sees her, like the rest of the event. This bumps `PROTOCOL_VERSION`, the vectors, and the Rust, C# and JS decoders in one
branch.

Without it the client can estimate: 1.5 tiles, or her own predicted speed, along the angle, stopped by the static map; a
foe in the way or a new wall then shows as one correction.
