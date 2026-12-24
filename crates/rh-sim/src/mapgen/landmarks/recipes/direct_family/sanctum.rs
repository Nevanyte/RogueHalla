//! Static hall estimate and ordered shrine slots; lights remain owned floor.
use super::super::TemplateDefinition;
use crate::map::TILE_FLOOR;
use crate::mapdata::{FeatureJob, TileRect};
use crate::mapgen::landmarks::{
    recipe_support::{dir_sep16, dist2, isqrt, js_round, RecipeInputs, DIR16},
    runtime::LandmarkRuntime,
    search::{LandmarkSearch, SearchDefinition, DEFAULT_DEFINITION as SEARCH},
    signature::front,
    templates::{parse_template, ParsedTemplate, TemplateError},
};
use crate::math::sqrt;
#[derive(Clone, Copy, Debug)]
pub struct Definition<'a> {
    pub template: TemplateDefinition<'a>,
    pub hall_pitch: i32,
    pub radius_ref: f64,
    pub radius_min: i32,
    pub radius_max: i32,
    pub min_piers: usize,
    pub pier_score: f64,
    pub shrine_gap: i32,
    pub extras: &'a [i32],
    pub turn_cost: i32,
    pub inward_cost: i32,
}
pub fn default_definition() -> Definition<'static> {
    Definition {
        template: TemplateDefinition {
            key: "shrine",
            rows: &[
                "#########",
                "#c.....c#",
                "#..lll..#",
                "#..lll..#",
                "#..lll..#",
                "##.....##",
                "###ddd###",
            ],
            jobs: &[FeatureJob::Landmark, FeatureJob::Rest],
        },
        hall_pitch: 6,
        radius_ref: 13.0,
        radius_min: 11,
        radius_max: 19,
        min_piers: 4,
        pier_score: 8.0,
        shrine_gap: 4,
        extras: &[0, 2, 4, 6, 8, 10, 12, 14, 16, 18, -2, -4, -6, -8, -10, -12],
        turn_cost: 3,
        inward_cost: 3,
    }
}
pub fn visit_content(d: &Definition<'_>, mut word: impl FnMut(u64)) {
    d.template.visit_content(&mut word);
    word(d.hall_pitch as u64);
    word(d.radius_ref.to_bits());
    word(d.radius_min as u64);
    word(d.radius_max as u64);
    word(d.min_piers as u64);
    word(d.pier_score.to_bits());
    word(d.shrine_gap as u64);
    word(d.extras.len() as u64);
    for &v in d.extras {
        word(v as u64);
    }
    word(d.turn_cost as u64);
    word(d.inward_cost as u64);
}
/// Where the natural maps' shrine stands beside the way from the arena to the temple's front. Generator only: no content
/// hash reads it. The weights are in the same unit, a tile's worth of ground.
struct Way {
    /// Tiles from the way to the middle of the shrine, and what each tile more or less costs.
    beside: f64,
    stray: f64,
    /// What each tile down the way from the temple's front costs, and how much more each tile behind the front.
    down: f64,
    behind: f64,
    /// What a door that looks straight at the way is worth.
    facing: f64,
    /// What a tile round its walls costs that is no open ground, or that is another camp's ground.
    crowd: f64,
    edge: f64,
    /// Places offered to the landmark runtime, the best first.
    tries: i32,
}
const WAY: Way = Way {
    beside: 9.0,
    stray: 1.5,
    down: 0.3,
    behind: 1.0,
    facing: 8.0,
    crowd: 3.0,
    edge: 0.5,
    tries: 200,
};
/// The side a temple opens on, as a unit vector: by the rule its drawing is turned with (`signature::front` at the middle
/// tile, then that bearing's longer axis, x on a tie), so a temple aslant of the arena opens where the drawing does.
pub fn front_side(temple: TileRect) -> (i32, i32) {
    let middle = (
        temple.x + temple.w as i32 / 2,
        temple.y + temple.h as i32 / 2,
    );
    let [x, y] = DIR16[usize::from(front(middle.0, middle.1))];
    if x.abs() >= y.abs() {
        (x.signum(), 0)
    } else {
        (0, y.signum())
    }
}
pub struct Recipe<'a> {
    definition: Definition<'a>,
    template: ParsedTemplate,
}
#[derive(Debug)]
pub(crate) struct Scan {
    pub x: i32,
    pub y: i32,
    pub k: usize,
    pub score: f64,
    pub bad: Vec<i32>,
    pub win: Vec<u8>,
}
pub(crate) fn piers(d: &Definition<'_>, r: i32) -> Vec<[i32; 2]> {
    let mut out = Vec::new();
    for i in -4..=3 {
        for j in -4..=3 {
            let u = d.hall_pitch * i + 2;
            let v = d.hall_pitch * j + 2;
            if (u + 1) * (u + 1) + (v + 1) * (v + 1) <= r * r {
                out.push([u, v]);
            }
        }
    }
    out.sort_by_key(|&[u, v]| ((u + 1) * (u + 1) + (v + 1) * (v + 1), u, v));
    out
}
fn slots(d: &Definition<'_>, want: i32, both: bool) -> Vec<[i32; 2]> {
    let mut out = Vec::new();
    for k in 0..16 {
        let sep = if both {
            dir_sep16(k, want).min(dir_sep16(k, (want + 8) & 15))
        } else {
            dir_sep16(k, want)
        };
        for &extra in d.extras {
            out.push((
                d.turn_cost * sep
                    + if extra >= 0 {
                        extra
                    } else {
                        -d.inward_cost * extra
                    },
                k,
                extra,
            ));
        }
    }
    out.sort_unstable();
    out.into_iter().map(|(_, k, e)| [k, e]).collect()
}
fn spot(cx: i32, cy: i32, k: i32, d: i32) -> (i32, i32, u8) {
    let sx = cx + ((DIR16[k as usize][0] as f64 * d as f64 + 512.0) / 1024.0).floor() as i32;
    let sy = cy + ((DIR16[k as usize][1] as f64 * d as f64 + 512.0) / 1024.0).floor() as i32;
    let vx = cx - sx;
    let vy = cy - sy;
    if vx.abs() >= vy.abs() {
        (sx - 3, sy - 4, if vx < 0 { 1 } else { 3 })
    } else {
        (sx - 4, sy - 3, if vy < 0 { 2 } else { 0 })
    }
}
/// Shared source scanCentre geometry, used by both landmark estimation and stage-six hall placement.
pub(crate) struct ScanInput<'a> {
    pub w: usize,
    pub h: usize,
    pub zone: &'a crate::mapgen::landmarks::runtime::ZoneInfo,
    pub mask: &'a [u8],
    pub tiles: &'a [u8],
    pub hard: &'a [u8],
}
pub(crate) fn hall_axis(zone: &crate::mapgen::landmarks::runtime::ZoneInfo) -> bool {
    zone.axis.x.abs() < zone.axis.y.abs()
}
pub(crate) fn hall_radius(
    d: &Definition<'_>,
    rules: &crate::mapgen::landmarks::recipe_support::RecipeSupportDefinition,
    painted: usize,
) -> i32 {
    (js_round(d.radius_ref * rules.len_scale(painted)) as i32).clamp(d.radius_min, d.radius_max)
}
pub(crate) struct ScanOptions {
    pub axis: bool,
    pub radius: i32,
    pub line: Option<[f64; 4]>,
    pub line_bonus: f64,
    pub line_width_squared: f64,
}
pub(crate) fn scan_centre(
    c: ScanInput<'_>,
    d: &Definition<'_>,
    options: ScanOptions,
    open: impl Fn(i32) -> bool,
    mut candidate: impl FnMut(i32, i32, usize, f64),
) -> Scan {
    let ScanOptions {
        axis,
        radius: r,
        line,
        line_bonus,
        line_width_squared,
    } = options;
    let bb = c.zone.bbox;
    let (w, h) = (c.w, c.h);
    let n = w * h;
    let (x0, y0, x1, y1) = (bb.x, bb.y, bb.x + bb.w as i32, bb.y + bb.h as i32);
    let mut ok = vec![0u8; n];
    let mut floor = vec![0u8; n];
    let bw = bb.w as usize + 1;
    let mut bad = vec![0; (bb.w as usize + 1) * (bb.h as usize + 1)];
    for y in y0..y1 {
        for x in x0..x1 {
            let i = y as usize * w + x as usize;
            let mut nf = 1;
            if c.mask[i] == 1 {
                if c.tiles[i] == TILE_FLOOR && c.hard[i] == 0 {
                    floor[i] = 1;
                    nf = 0;
                }
                if nf == 0 && open(i as i32) {
                    ok[i] = 1;
                }
            }
            let q = (y - y0 + 1) as usize * bw + (x - x0 + 1) as usize;
            bad[q] = bad[q - 1] + bad[q - bw] - bad[q - bw - 1] + nf;
        }
    }
    let mut win = vec![0u8; n];
    let mut cwin = vec![0u8; n];
    for y in y0..y1 - 2 {
        for x in x0..x1 - 2 {
            let i = y as usize * w + x as usize;
            let all = |a: &[u8]| (0..3).all(|dy| (0..3).all(|dx| a[i + dy * w + dx] != 0));
            if all(&ok) {
                win[i] = 1;
            }
            if all(&floor) {
                cwin[i] = 1;
            }
        }
    }
    let piers = piers(d, r);
    let px = c.zone.pole.x;
    let py = c.zone.pole.y;
    let mut best = Scan {
        x: px,
        y: py,
        k: 0,
        score: 0.0,
        bad,
        win: Vec::new(),
    };
    for y in (y0 + 2..y1 - 2).step_by(2) {
        for x in (x0 + 2..x1 - 2).step_by(2) {
            if cwin[(y - 1) as usize * w + (x - 1) as usize] == 0 {
                continue;
            }
            let mut k = 0;
            for &[u, v] in &piers {
                let tx = x + if axis { v } else { u };
                let ty = y + if axis { u } else { v };
                if tx >= 0 && ty >= 0 && tx < w as i32 && ty < h as i32 {
                    k += win[ty as usize * w + tx as usize] as usize;
                }
            }
            let mut score =
                d.pier_score * k as f64 - isqrt(dist2(x as f64, y as f64, px as f64, py as f64));
            if let Some([ax, ay, bx, by]) = line {
                let (bx, by) = (bx - ax, by - ay);
                let cross = (2.0 * x as f64 + 1.0 - ax) * by - (2.0 * y as f64 + 1.0 - ay) * bx;
                if cross * cross <= line_width_squared * (bx * bx + by * by) {
                    score += line_bonus;
                }
            }
            candidate(x, y, k, score);
            if k >= d.min_piers && (best.k == 0 || score > best.score) {
                best.x = x;
                best.y = y;
                best.k = k;
                best.score = score;
            }
        }
    }
    best.win = win;
    best
}
fn scan(rt: &LandmarkRuntime<'_>, d: &Definition<'_>, axis: bool, r: i32) -> Scan {
    scan_centre(
        ScanInput {
            w: rt.state().w,
            h: rt.state().h,
            zone: &rt.geometry().info,
            mask: &rt.geometry().mask,
            tiles: &rt.state().tiles,
            hard: rt.original_hard(),
        },
        d,
        ScanOptions {
            axis,
            radius: r,
            line: None,
            line_bonus: 0.0,
            line_width_squared: 0.0,
        },
        |i| rt.open(i),
        |x, y, k, score| {
            #[cfg(test)]
            super::plan(
                rt,
                serde_json::json!({"type":"sanctumCandidate","x":x,"y":y,"k":k,"score":score,"scoreBits":format!("{:016x}",score.to_bits())}),
            );
            #[cfg(not(test))]
            let _ = (x, y, k, score);
        },
    )
}
impl<'a> Recipe<'a> {
    pub fn from_definition(d: &Definition<'a>) -> Result<Self, TemplateError> {
        Ok(Self {
            definition: *d,
            template: parse_template(d.template.build())?,
        })
    }
    /// The one shrine of a natural map. `apply` tries a ring round the hall the legacy styler would build in the middle of
    /// the region; a natural map has the temple in its reserved site `temple` instead, which covers most of that ring. So
    /// the whole region is searched: open ground beside the way from the arena to the temple's front, the door to the way.
    pub fn apply_beside_way(&self, rt: &mut LandmarkRuntime<'_>, temple: TileRect) {
        let r = &WAY;
        let (w, h) = (rt.state().w as i32, rt.state().h as i32);
        // Twice the coordinates, so that a middle is whole.
        let (cx, cy) = (
            2 * temple.x + temple.w as i32,
            2 * temple.y + temple.h as i32,
        );
        let (ux, uy) = front_side(temple);
        let gate = (cx + ux * temple.w as i32, cy + uy * temple.h as i32);
        let way = (f64::from(w - gate.0), f64::from(h - gate.1));
        let length = sqrt(way.0 * way.0 + way.1 * way.1).max(1.0);
        let way = (way.0 / length, way.1 / length);
        let territory = rt.territory().map(<[u8]>::to_vec);
        let every = SearchDefinition {
            origin_stride: 1,
            ..SEARCH
        };
        LandmarkSearch::new(rt).with_definition(every).best(
            &self.template,
            |rt, s, _, _| {
                let b = s.bbox;
                let centre = (2 * b.x + b.w as i32, 2 * b.y + b.h as i32);
                let at = (
                    f64::from(centre.0 - gate.0) / 2.0,
                    f64::from(centre.1 - gate.1) / 2.0,
                );
                // `length` is in half tiles.
                let along = at.0 * way.0 + at.1 * way.1;
                let near = along.clamp(0.0, length / 2.0);
                let to = (near * way.0 - at.0, near * way.1 - at.1);
                let off = sqrt(to.0 * to.0 + to.1 * to.1);
                // The doors stand in the middle of one side.
                let faces = s.doors.get(s.doors.len() / 2).map_or(0.0, |d| {
                    let door = (
                        f64::from(2 * (d % w) + 1 - centre.0),
                        f64::from(2 * (d / w) + 1 - centre.1),
                    );
                    let out = sqrt(door.0 * door.0 + door.1 * door.1);
                    (to.0 * door.0 + to.1 * door.1) / (off * out).max(1.0)
                });
                // A wall across two camps' ground may cut one of them off, and the runtime refuses it.
                let of = |x: i32, y: i32| {
                    let i = (y.clamp(0, h - 1) * w + x.clamp(0, w - 1)) as usize;
                    let floor = rt.geometry().mask[i] != 0 && rt.state().tiles[i] == TILE_FLOOR;
                    (floor, territory.as_ref().map_or(1, |t| t[i]))
                };
                let home = of(b.x, b.y);
                let odd: f64 = (b.y - 1..=b.y + b.h as i32)
                    .flat_map(|y| (b.x - 1..=b.x + b.w as i32).map(move |x| (x, y)))
                    .map(|(x, y)| match of(x, y) {
                        (false, _) => r.crowd,
                        o if o != home => r.edge,
                        _ => 0.0,
                    })
                    .sum();
                r.facing * faces - r.stray * (off - r.beside).abs() - r.down * near
                    + r.behind * along.min(0.0)
                    - odd
            },
            r.tries,
            None,
        );
    }
    pub fn apply(&self, rt: &mut LandmarkRuntime<'_>, inputs: &RecipeInputs<'_>) {
        let d = &self.definition;
        let g = rt.geometry();
        let axis = hall_axis(&g.info);
        let r = hall_radius(d, inputs.rules, g.info.painted);
        let est = scan(rt, d, axis, r);
        #[cfg(test)]
        super::plan(
            rt,
            serde_json::json!({"type":"sanctumScan","axis":u8::from(axis),"r":r,"est":{"x":est.x,"y":est.y,"k":est.k,"score":est.score,"win":est.win,"bad":est.bad},"piers":piers(d,r)}),
        );
        let bb = rt.geometry().info.bbox;
        let bw = bb.w as usize + 1;
        let want = inputs
            .rules
            .landmark_limit(rt.geometry().info.painted)
            .max(1.0) as usize;
        let mut first = -1;
        for n in 0..want {
            let slots = slots(
                d,
                if n == 0 {
                    if axis {
                        4
                    } else {
                        0
                    }
                } else {
                    (first + 8) & 15
                },
                n == 0,
            );
            #[cfg(test)]
            super::plan(
                rt,
                serde_json::json!({"type":"sanctumSlots","n":n,"first":first,"slots":slots}),
            );
            for [k, extra] in slots {
                let (x, y, rot) = spot(est.x, est.y, k, r + d.shrine_gap + extra);
                #[cfg(test)]
                super::plan(
                    rt,
                    serde_json::json!({"type":"sanctumSpot","n":n,"k":k,"extra":extra,"spot":{"x0":x,"y0":y,"rot":rot}}),
                );
                let (sw, sh) = if rot & 1 != 0 { (7, 9) } else { (9, 7) };
                let rx = x - bb.x;
                let ry = y - bb.y;
                if rx < 0 || ry < 0 || rx + sw > bb.w as i32 || ry + sh > bb.h as i32 {
                    continue;
                }
                let (rx, ry, sw, sh) = (rx as usize, ry as usize, sw as usize, sh as usize);
                if est.bad[(ry + sh) * bw + rx + sw]
                    - est.bad[ry * bw + rx + sw]
                    - est.bad[(ry + sh) * bw + rx]
                    + est.bad[ry * bw + rx]
                    != 0
                {
                    continue;
                }
                let Some(s) =
                    super::stamp(&self.template, x, y, rot, false, rt.state().w, rt.state().h)
                else {
                    continue;
                };
                if !super::fits(rt, &s)
                    || super::place(rt, &self.template, &s, rot, false).is_none()
                {
                    continue;
                }
                if n == 0 {
                    first = k;
                }
                break;
            }
        }
    }
}
