# Forgotten Shore environment art plan

This is a preparation note. It does not replace greybox meshes. `ForgottenShore_Blockout` stays the playable scene. `Prototype_Arena` and Build Settings stay as they are. No second `GameBootstrap` is added.

The incoming art folder is `Assets/_Project/Art/Environment/ForgottenShore/`, split into `Rocks`, `Lighthouse`, `Ground`, `Water`, `Props`, `Materials`, and `Textures`. The greybox meshes and flat colours stay in `Assets/_Project/Art/ForgottenShore/`. Those two trees are not copies of each other.

## Direction

Realistic dark fantasy. A cold sea cliff, one stone lighthouse, low cloud, grey-blue light, fog on the water, a few old walls, a stone path, and the bonfire as the only strong warm light.

Cartoon, low-poly, and bright saturated fantasy packs are out. A free pack is not useful here if its silhouette or shader fights that direction.

## What the greybox is doing

Metres, Y up. The walkable ground is one heightfield, `Environment/MainCliff/CliffSurface`. `ForgottenShoreLayout` builds that surface. The path centres are `(0, 22, 2)`, `(0, 22, 8)`, `(7, 17.5, 14)`, `(3, 13, 22)`, `(12, 8.5, 30)`, `(20, 5, 34)`, and `(28, 3.2, 30)`. The corridor is about 5.6 m wide. Slopes on that line stay under the 45 degree controller limit. West of x = -16.75, east of x = 47, south of z = -16.5, and north of z = 68.5 the mesh is a lip: triangles that fall below y = 0.5 are omitted, so the body can walk off.

`PlayableWorldBuilder` bakes a NavMesh at play from the physics colliders under `Environment`. `ShoreObstacle` marks a collider Not Walkable. A mesh under `Environment` with no collider does not enter that bake.

| Object | Collider | NavMesh | Keep for gameplay |
| --- | --- | --- | --- |
| `CliffSurface` | Mesh, the floor | Walkable | Yes. This is the route, the lip, and the slopes. |
| `PathRibbon` | None | No | Visual only. Feet do not walk it. |
| `Sea` | None | No | Visual plane at y = -1.4. |
| `ArenaRing` | None | No | Visual disc on the combat floor. |
| Plinth, shaft, gallery | Mesh | Not Walkable | Yes. The tower blocks the body and the agent. |
| Cage, beacon, roof, windows | None | No | Visual. The lantern is the camera target. |
| Spires, outcrops | Mesh | Not Walkable | Yes, until a new rock has its own obstacle collider. |
| Ruin walls | Mesh | Not Walkable | Yes. They are the ruin collision. |
| Slabs | Mesh, 0.22 m tall | Walkable, under the 0.3 m step | Yes. They sit on the route. |
| Bonfire ring and logs | Mesh, under `Gameplay` | Not in the Environment bake | Yes. The ring is physics. The stand is 2.35 m south of the ring. |
| Flame | None | No | Visual, plus the warm point light. |
| `PlayerSpawn`, `EnemySpawn`, `BonfireMarker`, `FallZone` | Spawn points and one trigger | No | Do not move them. |

`FallZone` is a trigger on layer Ignore Raycast, centre `(14, -99.5, 27)`, size `(120, 201, 150)`. Its top is y = 1, under the combat floor. The camera at play orbits the player and looks toward the lantern with a pitch of -8 degrees. The plateau behind the spawn exists so that orbit has ground. The bonfire light is warm. The sun and fog are cold.

## How a later art pass attaches

Do not swap `CliffSurface` for a scanned cliff. The route, the lip, and the NavMesh are that mesh.

1. New materials use `Universal Render Pipeline/Lit` and go in `Environment/ForgottenShore/Materials`. The first pass only recolours the existing renderers.
2. A visual mesh is a child with a `MeshRenderer` and no collider. It can sit under `Environment` and still stay out of the NavMesh.
3. If a rock must block the player, add `ShoreObstacle` and a collider that matches the greybox volume it replaces. Do not leave both the old and the new collider in the same spot.
4. `PlayerSpawn`, `EnemySpawn`, `InteractionPoint`, and `FallZone` stay on their current transforms.
5. Greybox mesh assets stay on disk until a play session has walked the same route on the new look.

## Assets

Licenses were read from the publishers on 17 December 2026. Nothing was downloaded. Preview renders on Poly Haven are not part of the CC0 grant (site terms, section 4), so this note links to the asset pages instead of copying those images. The current greybox frames are already in `Documentation/World/Shots/`.

### Use

| Need | Asset | Source | License | Why it fits |
| --- | --- | --- | --- | --- |
| Cold sky | [Snow Field (Pure Sky)](https://polyhaven.com/a/snow_field_puresky) | Poly Haven | [CC0](https://polyhaven.com/license) | Layered cloud banks overhead. No ground in the HDR, so the sea horizon stays ours. |
| Foggy alternative | [Kloofendal Misty Morning (Pure Sky)](https://polyhaven.com/a/kloofendal_misty_morning_puresky) | Poly Haven | CC0 | Closer to sea fog. Check that the horizon stays cold. |
| Cliff and boulder colour | [Rock Boulder Dry](https://polyhaven.com/a/rock_boulder_dry) | Poly Haven | CC0 | Dry stone, about 1.8 m of texture. First material for the heightfield and the tower. |
| Cracked stone | [Rock Boulder Cracked](https://polyhaven.com/a/rock_boulder_cracked) | Poly Haven | CC0 | Breaks up the tower and the ruin faces. |
| Shore gravel | [Dry River Pebbles](https://polyhaven.com/a/dry_river_pebbles) | Poly Haven | CC0 | Path and combat-floor variation. 2 m tile. |
| Broad cliff colour | [Aerial Rocks 01](https://polyhaven.com/a/aerial_rocks_01) | Poly Haven | CC0 | Listed in the Poly Haven rock-texture API. Use only if the tile stays grey. The mossy neighbour Aerial Grass Rock is greener than this shore. |
| Second stone set | [Rock 035](https://ambientcg.com/a/Rock035) | ambientCG | [CC0 1.0](https://docs.ambientcg.com/license/) | PBR set, 1K–8K. Import 2K. Compare it with Rock Boulder Dry before keeping both. |
| Ground break-up | [Ground 035](https://ambientcg.com/a/Ground035) | ambientCG | CC0 1.0 | PBR ground. Reject it if the photo reads as woodland rather than a sea cliff. |
| Sparse leaves | [Foliage 006](https://ambientcg.com/a/Foliage006) | ambientCG | CC0 1.0 | A texture, not a tree. Cards only, off the 5.6 m path. |
| Hero stones, visual only | [Boulder 01](https://polyhaven.com/a/boulder_01), [Namaqualand Boulders 01](https://polyhaven.com/a/namaqualand_boulders_01) | Poly Haven | CC0 | 1.8 m / 124k tris and 1.1 m / 77k tris. Decimate before placing more than a few. No collider on the first import. |
| Silhouette reference, not a floor | [Coastal Cliff 01](https://polyhaven.com/a/coastal_cliff_01), [Coastal Cliff 04](https://polyhaven.com/a/coastal_cliff_04), [Coast Rocks 01](https://polyhaven.com/a/coast_rocks_01) | Poly Haven | CC0 | Photogrammetry, 866k to 3M triangles, 59–92 m wide. Useful as a shape reference beside the island. Too heavy, and the wrong collision, to replace `CliffSurface`. |

CC0 here means the publisher's own statement: commercial use, no attribution required, redistribution allowed. Poly Haven also says you cannot claim to be the original author. ambientCG's suggested credit line is optional.

### Asset Store, only after a look

These pages list the standard Unity Asset Store EULA, not a custom license. That EULA allows the asset inside a game that has substantial original work. It does not allow shipping the pack on its own. See the [Asset Store EULA](https://unity.com/legal/as-terms) and the [EULA FAQ](https://assetstore.unity.com/browse/eula-faq).

| Asset | Page | Note |
| --- | --- | --- |
| Free Sample - Realistic Rock Set (Limestone Rock Strata) | [Asset Store 429092](https://assetstore.unity.com/packages/3d/environments/free-sample-realistic-rock-set-limestone-rock-strata-429092) | One rock, about 9.9k tris, 4K, URP marked compatible on the 2022.3 page. Custom shader. Treat as a single visual boulder until that shader is checked on Unity 6.3 URP. |
| Blocky Cliff Formations | [Asset Store 294699](https://assetstore.unity.com/packages/3d/environments/blocky-cliff-formations-294699) | Free, URP marked compatible on Unity 6, about 2.5 GB, 11 forms. The name says blocky. Open the previews before any import. Skip it if the faces read as a kit rather than a cliff. |

### Do not use

| Asset | Why |
| --- | --- |
| [EmbersStorm – Free Nature Pack](https://assetstore.unity.com/packages/3d/environments/embersstorm-free-nature-pack-369910) | Low poly, one unlit atlas, 50–250 triangles. |
| [Environment Pack 2: Cliffs & Hills](https://assetstore.unity.com/packages/3d/environments/landscapes/environment-pack-2-cliffs-hills-377860) | 2–70 triangles and 512 px textures. |
| [Rocky Hills Environment - Mega Pack](https://assetstore.unity.com/packages/3d/environments/landscapes/rocky-hills-environment-mega-pack-srp-193150) | Paid. |
| [Lighthouse and Rocky Coast on 3DAssets.dev](https://3dassets.dev/packs/lighthouse-and-rocky-coast) | The publisher describes it as a stylised low-poly kit and as AI-assisted geometry. |
| Salt Rock Tidal Pool on Poly Haven | The page says it is released when a vault is unlocked. It is not a normal free download. |

No free realistic lighthouse model cleared this pass. The greybox shaft, plinth, and gallery stay the tower. A stone material on those colliders is the first lighthouse step. Windows, cage, beacon, and roof stay visual.

No free water-surface material cleared this pass. Poly Haven's water results are HDRIs, not a sea shader. `Sea` stays the existing quad with no collider. A later water material is a URP shader on that quad, not a new physics plane and not a stylised water pack.

## Replacement order

Each step is reversible. Greybox assets are not deleted.

1. **Materials.** Assign Rock Boulder Dry to `CliffSurface`, the tower colliders, and the ruin walls. Use Rock Boulder Cracked as a second slot on the shaft. Use Dry River Pebbles on `PathRibbon` and `ArenaRing`. UVs on the procedural meshes are whatever `ForgottenShoreMeshes` wrote. If the tile swims, fix UVs on a copy of the mesh asset. Do not rebuild the heightfield.
2. **Sky.** Try Kloofendal Overcast Pure Sky behind the existing fog. Keep `ShoreAtmosphere` density and the cold ambient. The bonfire and the lantern stay the warm lights.
3. **Dressing.** Place a decimated Boulder 01 or Namaqualand boulder where an outcrop already stands. No collider. Confirm the NavMesh bake is unchanged and the path corridor is clear.
4. **Tower read.** Same colliders, new stone material, darker windows. The lantern world position stays the camera aim.
5. **Sea.** Shader only, on the current quad, still at y = -1.4, still without a collider.
6. **Collision swap, later and only with a check.** Replace one outcrop's renderer, keep or retune its `ShoreObstacle` collider, walk past it, and rebake. Do this for spires and ruins one object at a time.
7. **Heightfield collision, last.** A pretty cliff mesh may sit beside `CliffSurface`. It does not become the floor until the path slopes, the four lips, both spawns, the bonfire stand, and a NavMesh path to the enemy have been checked in Play Mode.

## Risks

- Replacing `CliffSurface` moves the route, the 45 degree slopes, and the fall lip. The corner near (4.5, 22) was already steep enough to stop the controller before it was softened.
- A new collider under `Environment` joins the play-time NavMesh. A visual rock with a collider can block the agent or open a slope the controller cannot climb.
- A collider on `Sea` becomes a floor at y = -1.4 and can catch a fall before `FallZone`.
- Moving `PlayerSpawn`, `EnemySpawn`, or `InteractionPoint` breaks the rest stand, the enemy home, and the camera pitch.
- Scanned cliffs at hundreds of thousands of triangles will not run as the island mesh. Decimate, and keep the gameplay collider coarse.
- Asset Store shaders that are not URP Lit can be pink on this project. Convert or drop them before they are referenced by the scene.
- The 2.5 GB cliff pack and any 8K texture zip are the wrong first import. 2K is enough for a material test.
- `ForgottenShoreBlockoutBuilder.Build` still deletes and recreates the greybox meshes and the flat material assets. After it saves, it calls `Forgotten Shore Visuals`, so the open scene is not left on the flat colours. Do not run that full rebuild to refresh art. `ReplaceCliffMesh` only refreshes the heightfield asset and its collider. The visual menu is the one that is safe to run again.

## Applied on confirmation

The first visual pass is in the scene. Greybox mesh assets are still the colliders.

- Rock Boulder Dry, 2K, on `CliffSurface`, the plinth, the gallery, the ruins, the spires, the outcrops, the slabs, and the bonfire ring. Tile is 1.8 m, sampled in world space, so the old box UVs were left alone.
- Rock Boulder Cracked, 2K, on the lighthouse shaft. Tile is 1.4 m.
- Dry River Pebbles, 2K, on `PathRibbon` and `ArenaRing`. Tile is 2 m.
- Kloofendal Overcast Pure Sky, 2K HDR, on `ShoreAtmosphere`. Fog and the cold trilight stay. Exposure is 0.34 so the sky stays grey. The bonfire and the lantern are still the warm lights.
- `PlayerSpawn` is still `(0, 22.05, -1)`. The bonfire stand is still `(3.20, 22.05, 6.55)`. `FallZone` is still present. `Sea` still has no collider.

`The Last Beacon/Build Forgotten Shore Visuals` (the same method as `Apply Forgotten Shore Art`) assigns those materials, darkens the shaft, and replaces `ForgottenShore/Dressing`. Dressing is not under `Environment`. The boulders have no colliders. A second run deletes the previous dressing children and writes the same meshes again.

The shaft, gallery, and roof use Rock Boulder Cracked at 2.6 m per tile, tint `(0.42, 0.36, 0.31)`. That is warmer and slightly darker than the cool ground, so the masonry still reads as old stone up close. At the spawn distance the fog lifts the shaft toward the sky; the warm cage, slit windows, and lantern are what keep the tower identifiable there. Fog density is unchanged. Dressing boulders are squashed so they are not spheres.

`Water` sits beside `Environment`, centred on the island, at y = -1.15, 340 m across. Swells stay under the cliff lip. The old `Sea` renderer is off. The surface is `TheLastBeacon/ShoreWater`: two GPU swells, a soft overcast reflection, and a narrow foam band where the depth texture meets the rock. It has no collider. The shared URP asset still does not force a depth texture; `ShoreWater` asks only the shore camera.

The same visual menu writes the cold grade. Fog is exponential, colour `(0.50, 0.55, 0.62)`, density `0.0058`, so the near path stays sharp and the sea horizon sinks. Ambient is a colder trilight. The sun is `1.05` at pitch 36 with shadow strength `0.68`. A second directional fill at `0.42` keeps the shadows open. `Lighting/Grade` is one global URP volume: Neutral tonemap, exposure `+0.05`, contrast `8`, saturation `-12`, white balance `-8`, vignette `0.12`. No bloom. The bonfire point light is the warm pool (intensity `7`, range `12`). The lantern point light stays local (intensity `5.5`, range `16`); the cage emission is what reads at distance. SSAO is not on the shared renderer, so the arena is untouched.

Not done: a scanned boulder, and any collider swap.

Do not run `Build Forgotten Shore Blockout` to refresh the look. That menu recreates the gameplay geometry. If it is run, the visual pass follows it and the flat colours do not stay on the renderers.
