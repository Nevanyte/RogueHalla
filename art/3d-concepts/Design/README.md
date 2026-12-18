# Art discussion and decisions

This is the creative history behind the twelve studies. It records what changed during review and why. The [art direction sheet](ART-DIRECTION.md) summarizes the final brief. The [production plan](Production-plan.md) turns it into work for Blender, Krita and Unity. Regional stories and names are proposals. Gameplay behavior comes from the game.

## What should the world feel like?

A cold, bright landscape painted with pools of translucent color. From the fixed camera, a player should see a traversable path, a hero and the next threat before noticing the brushwork. In a close view, wear on a clasp or the way a cloak hangs can tell a small story. The cast shares a visual language across sharply different regions.

The animation reference was *Fog Hill of Five Elements*. The useful qualities are the rhythm of the ink, abrupt changes of value on contact, confident large color masses and strokes that trail a movement. *The Legend of Zelda: Breath of the Wild* informed the soft light, watercolor distance, readable low-poly terrain and moving vegetation. Design original forms, costumes, scenery and effects specific to RogueHalla.

The first brief called for thick black contours. The preferred comparison was the softer version **without permanent dark lines**. That later decision governs the game. Keep the ink in the paint and in brief confirmed impact frames. Under reduced flash, the hit must still read through pose, shape and timing. Reserve most of the dramatic brush treatment for the environment and impacts. Let the heroes carry a subtler mineral palette.

**Everything is constructed by hand.** Author mesh profiles, skin weights, motion, textures, particles and interface artwork. Hand-directed modeling code is acceptable. No image generation for any asset. Use Blender for geometry, rigging and clips, and Krita for the layered paint sources. Prior work, including this collection, is a visual reference for the production rebuild. Preserve the existing client for comparison.

## What changed in the cast?

The first requirement was that each adult hero could be described by a shape. Test the descriptions with weapons and effects hidden. The Chinese influence belongs to the brushwork and movement. Use clothing appropriate to each hero’s job and region. Torven’s later, explicit white bun is a practical way to secure his long hair.

### Eldra • a flame leaning into the wind

The fire heroine set the direction for the other four. In an early comparison, she and Varr shared too much of the same taper. Eldra now moves sideways through the frame. Sweep her hair, scarf and short, split riding cape along one arc. Keep the legs clear to sell a fast step. The forward lean and lifting fabric belong to a roaming fighter. Break the red into vermilion, amber and blue-ink shadow so her outline survives the Scorch. Blaze needs a readable origin and destination even when the flame is hidden.

### Varr • a hood pulled down over a fallen knight

The first idea had floating white hair, a giant crystal cathedral on one shoulder, ceremonial gold, a short cape and two permanent reaching hands. Too many elements competed with the face. The chosen revision is a sad, cursed reaper. Drape a deep hood and long, worn mourning cloth over the armor he kept. A bowed gray face, pale pupil-free eyes, one quiet amethyst shoulder and an old service sash carry the history. Let a little white hair escape the hood. His hands hang open.

The torn hem and weighted vertical folds distinguish him from Eldra. Keep the four marks on the sash as an echo of Marked, and the broken clasp as an echo of Trial. Reserve the two large, smoke-like violet hands for an explicit curse moment. Keep the quiet pose readable with those effects off. Use Sentenced for the game faction where the code uses that name.

### Moss • an owl under a rain shelter

Keep Moss nonbinary and fully anonymous from every angle. The mask has opaque round emerald lenses with acid reflections and a heavy ivory beak repaired with visible brass staples. Its damage suggests a tool worth keeping. Carry the mask and oversized hood through the same sharp, curious head tilts. Hold still between glances so the movement has a bird’s timing.

The poncho was lengthened to the boots to make a compact triangle. Its front then opened to show the specimen belt, covered hands, gaiters and sturdy boots. The opening must allow a stride through bog water. A short, lighter rain flap sits over deep pine folds, with teal reflected light, varied leaf greens and a little aubergine lining. The former flat purple layers lost depth. Separate layers in grayscale before adding green. Keep exactly three acidic yellow mushroom caps on one shoulder. Let small spore marks and sealed vials hint at Swarm and the Warren.

### Torven • a mountain of fur over two low fists

The frost veteran became broader and rounder in each review. Give him dense muscle through the back, neck, forearms and thighs. His bear mantle follows the shoulders. Avoid an inflated belly or an arms-out modeling pose. The hands hang low with room for heavy squared iron gauntlets. Overlap quilted sleeves and weathered leather at the cuffs. Glacial fractures catch light across broad knuckle plates.

The original dark hair and short salt-and-pepper beard gave way to long white hair secured in a bun and a large white beard. Keep the stoic face of a man in his late fifties, one frost-coated eyebrow and weather lines. Grow the beard in uneven sections from cheeks and jaw. Let the tips settle against the lowered front of the mantle. Bright frost catches on dark bear fur. The small six-spoke clasp belongs at the belt, leaving the chest clear. [Portrait study](../Review/Cast/Torven-portrait.png)

### Solvi • a blessing that draws life inward

She is an ancient predator worshipped as a goddess. Play that secret completely straight. She seems kind at rest. Her scale, upright posture, broad four-ray gold halo and floating diamonds should give her a little more height and presence than Torven. Keep deep brown skin, luminous gold eyes, loose waist-length ivory curls, turquoise gown, ivory bell sleeves and strong warm gold hems. The short scalloped sun cape has to read from behind. Let the hair flow behind the sleeves so the hands stay clear.

Start with arms spread in welcome. Only a confirmed gain through lifesteal brings out fine blood-red veins under the fabric and a subtle inward curl of the fingers. On release, return to the blessing. A potion, a healing surface and an ordinary heal must keep the same calm appearance. The reviewed public heal message cannot establish the cause. Until that changes, keep the reveal on a separate preview control. Avoid enlarging hit areas or guessing from nearby victims.

## How the world tells the same stories

![The seven sites in a common review view](../Review/World/Environments.jpg)

| Region | What the eye should find | Movement and weather |
| --- | --- | --- |
| Warren | The Lantern Willow’s roots follow solid banks. Warm lanterns and yellow fungi pick out three dry crossings. The ferrymen have gone, their lights remain. | Leaves and grasses share a wind field. Spores hover briefly above bog water. |
| Scorch | Three Mouths rises in basalt steps. Warning bells hang in the lee of the lava outlets. Use a different shape and value for hot, walkable embers. | Ash curls upward and the flow catches light along broken edges. |
| Gallows | The Last Appeal’s belfry and burial markers repeat Varr’s four marks. A repaired rail looks delicate and still reads as a barrier. Keep the rear door usable. | Lantern dust drifts through cold violet air. Weathered cloth moves sparingly. |
| Rime | The White Vault’s compressed blue bands frame a dry approach and a three-tile entrance. Torven’s belt emblem reappears on stone, worn smooth by passing hands. | Snow drifts across weighted pines. Mist sits between mountain layers. |
| Sanctum | The Borrowed Sun uses a broad nave, 32 piers, turquoise accents and a sunwheel. The aisle and pale healing floor remain readable. The resting sanctuary gives no red warning. | Pale pollen and occasional cherry petals move through sheltered parts of the grove. |
| Coliseum | The Last Hour uses four hourglass seals to focus attention on gates. Build both supported layouts. | Animate open, closing and locked states only when the corresponding state is known. |
| Shared reward | The Third Share carries five enamel seals and three choice slots. Its profile should stand apart from ordinary loot. | Lift the lid to present the supplied choices. Show availability, collection and disappearance from confirmed state. |

Add watercolor river currents, flowing waterfalls, mountain mist and floating magic where the actual map supports them. Moving brush strokes can imply depth without adding physical barriers. Use current regional atmosphere settings and reduced-motion options. A decorative current must never promise a route the ground data blocks.

## What still needs a decision?

- Judge the cast under the production camera against each region before locking scale or triangle budgets. Review Solvi and Torven together with the actual body and chest overlays.
- Confirm gameplay support for the supernatural reveals. The concept toggles demonstrate the intended motion. They supply no gameplay information.
- Test whether the base, shadow and lighting keep a hero legible before changing costume colors. Preserve the outline-free direction.
- Review the first two environments at game speed before rolling their material and animation choices across the remaining assets.

Use the [field guide](../Review/World/RogueHalla-Field-Guide.pdf), [regional value checks](../Review/World/Readability.jpg) and [cast comparison](../Review/Cast/Comparison.png) alongside the [first production study](Production-plan.md#first-playable-camera-study).
