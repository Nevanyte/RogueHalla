# RogueHalla • 3D concept library

Five heroes, five regional landmarks, the Coliseum and the shared reward coffer. Open a **Blender** link to download the editable scene or a **GLB** link for interchange. [Art discussion](Design/README.md) · [Final direction](Design/ART-DIRECTION.md) · [Production plan](Design/Production-plan.md) · [Asset register](Design/Planning/Asset-register.csv)

![Moss, Varr, Eldra, Torven and Solvi at the same scale](Review/Cast/Cast.png)

| Hero | Faction | Editable scene | Exchange |
| --- | --- | --- | --- |
| Eldra | Fire | [Blender](Blender/Eldra.blend) | [GLB](GLB/Eldra.glb) |
| Varr | Haunted / Sentenced | [Blender](Blender/Varr.blend) | [GLB](GLB/Varr.glb) |
| Moss | Plague | [Blender](Blender/Moss.blend) | [GLB](GLB/Moss.glb) |
| Torven | Frost | [Blender](Blender/Torven.blend) | [GLB](GLB/Torven.glb) |
| Solvi | Holy | [Blender](Blender/Solvi.blend) | [GLB](GLB/Solvi.glb) |

[Grayscale](Review/Cast/Grayscale.png) · [Silhouettes](Review/Cast/Silhouettes.png) · [Palette comparison](Review/Cast/Comparison.png) · [Arena view](Review/Cast/Arena.png) · [Hero construction](Source/Characters/README.md)

![Seven environmental studies and proposed names](Review/World/Environments.jpg)

| Location | Proposed title | Editable scene | Exchange | Unity test |
| --- | --- | --- | --- | --- |
| Warren | Lantern Willow | [Blender](Blender/Warren.blend) | [GLB](GLB/Warren.glb) | [FBX](Unity/Models/Warren.fbx) |
| Scorch | Three Mouths | [Blender](Blender/Scorch.blend) | [GLB](GLB/Scorch.glb) | [FBX](Unity/Models/Scorch.fbx) |
| Gallows | The Last Appeal | [Blender](Blender/Gallows.blend) | [GLB](GLB/Gallows.glb) | [FBX](Unity/Models/Gallows.fbx) |
| Rime | The White Vault | [Blender](Blender/Rime.blend) | [GLB](GLB/Rime.glb) | [FBX](Unity/Models/Rime.fbx) |
| Sanctum | The Borrowed Sun | [Blender](Blender/Sanctum.blend) | [GLB](GLB/Sanctum.glb) | [FBX](Unity/Models/Sanctum.fbx) |
| Coliseum | The Last Hour | [Blender](Blender/Coliseum.blend) | [GLB](GLB/Coliseum.glb) | [FBX](Unity/Models/Coliseum.fbx) |
| Reward coffer | The Third Share | [Blender](Blender/Coffer.blend) | [GLB](GLB/Coffer.glb) | [FBX](Unity/Models/Coffer.fbx) |

[Field guide PDF](Review/World/RogueHalla-Field-Guide.pdf) · [Detail sheet](Review/World/Details.jpg) · [Regional readability](Review/World/Readability.jpg) · [Environment construction](Source/Environments/README.md) · [Review notes](Source/Environments/REVIEW.md)

## Working locally

To get the library without switching branches in an existing checkout, run these commands from the repository root. Pick an unused destination for the second working directory.

```sh
git fetch origin refs/heads/art/3d-concepts
git worktree add --detach ../RogueHalla-Concepts FETCH_HEAD
cd ../RogueHalla-Concepts/art/3d-concepts
shasum -a 256 -c SHA256SUMS
```

Open the [Blender directory](Blender) in Blender 4.3.2 or a compatible later release. The original studies use vertex colors. For Krita, see the [cast palette](Review/Cast/RogueHalla.gpl) and [environment palette](Review/World/Palette.gpl). Layered production paintings are planned.

The [Unity materials](Unity/Materials) and FBXs are for an isolated import test. Keep the material metadata with the files. The environment README describes the settings. Unity compilation and in-game behavior still need verification. The characters have display poses, with a few special motions. Full gameplay rigs, optimized levels of detail and bindings to live events remain production work.

The [index](Index.csv) lists native scene checksums and triangle counts. [Source](Source) preserves the original authoring scripts and both local viewers, including their export copies. The original READMEs also describe the separate downloadable archives. Here the 12 canonical models live in [Blender](Blender) and [GLB](GLB). Work in a copy when rebuilding. The source scripts replace their exports.

All geometry and markings were hand-authored. The viewers bundle Three.js under its [MIT license](Source/Characters/site/THREE-LICENSE.txt). Keep these studies outside the playable client's import tree. The [first scene](Design/Production-plan.md#first-playable-camera-study) will use freshly authored production assets.
