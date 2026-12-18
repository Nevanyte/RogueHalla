# Art direction • decisions from the owner

**Style** — Original low-poly forms with the rhythmic brushwork and cool mineral hues of *Fog Hill of Five Elements* and the soft painted light and watercolor distance of *Breath of the Wild*. Use these as stylistic references. No copied scenes, recognizable characters, extracted assets or image generation. Build everything by hand.

**Color** — Cool indigo shadow, desaturated local terrain, distinct vivid faction accents. See the two .gpl swatch files and Pigments.csv. Each region should be recognizable even without the hero. Preserve bright, readable focal shapes without permanent black outlines. Reserve hard ink contrast for confirmed impact frames only.

**Light** — Soft warm directional light with cool bounce, painted shadow planes, delicate atmospheric depth and grounded contact shadows. Test in motion from the fixed camera. Stay legible with particles disabled and in grayscale.

## Five silhouettes

Use adult proportions, believable weight, gravity and overlap. Aim for western medieval fantasy dress. The Chinese inspiration is in the painting and motion. Torven’s requested white bun is intentional. Keep visual identification independent of the equipped weapon and visible from behind. Use the public faction for identification since Fire and Sentenced share a legacy asset key.

| Hero | What the final design needs |
| --- | --- |
| Eldra · Fire | Woman. A quick asymmetric sweep of flame hair and scarf, amber ends, vermilion split riding cape, dark indigo lining and visible legs. Cut the fabric clear for Blaze. Her short horizontal sweep must read differently from Varr’s vertical cloak. |
| Varr · Haunted / Sentenced | Man. Quiet, tragic fallen knight in a deep grim-reaper hood. Bowed gray face with pale pupil-free eyes, hints of white hair. Heavy cloth over surviving armor, one restrained amethyst shoulder, broken ring clasp, tarnished edging and torn sash with four service marks. Keep the silhouette simple. The pair of reaching spectral hands belongs only to a supported curse cue or an explicitly labeled preview. |
| Moss · Plague | Nonbinary, completely concealed. Compact triangle with an open-front, ankle-length rain poncho over gaiters, gloves and vials. Vary pine, leaf, teal and blue-green over a little aubergine. Long chipped ivory beak repaired with brass staples, opaque emerald lenses with acid reflections, exactly three yellow fungi on one shoulder. Curious, sudden owl-like head turns. Hood, beak and lenses move together. |
| Torven · Frost | Man, late fifties. Extremely muscular and round through the shoulders, massive planted stance, arms naturally lowered. Dark bear mantle dusted with blue frost, quilted cold-weather sleeves, weathered leather, squared blackened iron fists with glacier cracks. Stoic lined face, one white-frosted eyebrow, long white hair in a bun, large layered white beard growing from the jaw. Six-spoke emblem on the belt. Keep the chest plain. |
| Solvi · Holy | Woman, slightly taller in presence than Torven. Deep brown skin, luminous gold eyes, waist-length loose ivory curls. Broad gold halo with four rays and orbiting diamonds. Scalloped sun cape, turquoise gown, ivory bell sleeves, generous gold borders. Spread arms in a welcoming blessing. An ancient predator worshipped as a goddess who looks entirely benevolent at rest. Only confirmed lifesteal brings out branching red veins beneath the sleeves and inward curling fingers. Generic heals are ambiguous. Keep this an isolated preview toggle until an authorized cue exists. Never resize gameplay bounds to fit. |

## Seven environmental anchors

1. **Gallows · The Last Appeal** — cold slate churchyard, violet windows, a mourning bell and repaired low rails. Preserve both entrances. Place Varr’s four marks on the bell housing.
2. **Warren · Lantern Willow** — a great tree whose flared roots follow the solids, warm bracket fungi and hanging lanterns guiding three dry crossings. Keep the ground quiet enough for Moss’s greens.
3. **Scorch · Three Mouths** — black basalt terraces with three hot outlets. Give traversable embers and blocked lava different shapes and values.
4. **Rime · The White Vault** — compression bands, pale blue ice, weighted pines and a six-spoke motif. Keep the three-tile mouth and lake route visible.
5. **Sanctum · The Borrowed Sun** — a luminous open hall with 32 piers, seven-wide nave, scalloped sun geometry and a jade floor accent. Keep the path open and the secret out of the resting scene.
6. **Coliseum · The Last Hour** — two modular scales, four gates with open, closing, locked and reopened states. Render authoritative transitions.
7. **Reward coffer · The Third Share** — strong lid and seal shapes. Show offered choices, taken, unavailable and disappearance only from the corresponding state. It is separate from ordinary loot chests.

Use site anchors and entrances from the current data. These names and small lore details are art proposals. Keep low collision bases readable, fade upper occluders and prevent decorative branches from looking like blocked paths.

## Atmosphere and testing

Sway grass and trees together. Animate watercolor river currents, waterfall ribbons and spray, distant mountain mist and sparse magic motes. Let sheltered cherry trees shed petals. Read current RegionAtmosphereTable and terrain rules for each zone. Use ash for Scorch, lantern dust for Gallows, spores for Warren, snow for Rime and warm pollen in Sanctum where supported. Honor reduced motion and flash settings. Never obscure hazards, cast tells or paths.

Use 6–10k triangles for the initial hero target and 2–5k for typical mobs as provisional budgets. Measure actual cost. Judge front, side and rear along with the arena view. Check cloth movement, elbow clearance, weapon attachment, beard and hood intersections, footing, age cues and grayscale figure separation. Capture equivalent views before and after a refinement. Use the acceptance targets in sections G03 and G04 of the Unity brief. Record unmeasured cases as pending.
