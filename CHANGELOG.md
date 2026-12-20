# Changelog

Dates and subjects are the Git history from `82a236d` through `6586822`. The initial commit on `main` is `ae0db5e` and has no feature list. This file does not invent releases. There is no numbered public release.

## Unreleased

- Matched the shore collision mesh to the visible ground, added collision to seven major outcrops, and extended the fall recovery volume over the sea.
- Added an enterable lighthouse service room and two linked objectives. The guard milestone and collected lantern oil survive reloading.

- Finished the Forgotten Shore encounter loop with a lighthouse that calls after the Fallen Guard falls, then lights the shore and plays the ending.
- Added dynamic coastal weather, choppy water, timed surf, cliff spray, and sea mist.
- Updated the scout and the Fallen Guard, including a shoulder roll, softer landing, and distinct feedback for hits, blocks, and confirmed evades.
- Dressed the descent with lantern waymarkers, blended the arena floor into the surrounding rock, and added an arched lighthouse entrance and a staged ignition.

Shore work after `6586822` is recorded in [Documentation/World/TASK_026_Texture_Research.md](Documentation/World/TASK_026_Texture_Research.md) and [Documentation/World/TASK_027_Visual_Overhaul.md](Documentation/World/TASK_027_Visual_Overhaul.md): a CC0 texture library, thinner fog, Dark Rock on steep faces, and ruined-block walls. The walk mesh and the colliders were not replaced for that pass.

## 2026-12-18

- `6586822` Make the shore a surface you can walk and stand up on after death.
- `05b3a56` Make the bonfire climb walkable and give the shore rock and path a colder, less tiled look.

## 2026-12-17

- `3a1e055` Record the shore combat camera checks from the fallen-guard passes.
- `923e8f0` Look down into the shore bowl so a close fight stays readable.
- `826d76d` Lock the heavy attack window to the Active slice of the swing.
- `0c160ef` Seat the eastern cliff under the spire so the arena camera stays outside the mesh.
- `f342fb0` Put a fighting Fallen Guard on an open shore bowl.
- `89a0e94` Give the ranger a dark arming sword instead of the practice cube.
- `c9f4d07` Play the ranger's existing clips in step with combat.
- `fc63945` Give the ranger a visible body on Forgotten Shore.
- `a109394` Give Forgotten Shore a cold sea, stone, and overcast grade.
- `0394502` Add Forgotten Shore with bonfire rest, fall respawn, and enemy reset.
- `32fb14a` checkpoint: combat prototype before environment.
- `514b7bb` Save the empty Prototype_Arena scene.
- `c730e0a` Save the empty Prototype_Arena bootstrap scene.
- `b819282` Record the Play session in the docs.
- `68f1586` Let the roll play through the get-up.
- `00bd5d4` Keep the sword off the skeleton.
- `a0a518f` Seat the blade in the hand and fit the swing to the action.
- `89f9db3` Bring the enemy swing into sword reach.
- `6bbea64` Play the Quaternius clips on the original skeleton.
- `a1df0b7` Stand the posed rig after the animator.
- `971eb25` Stand the rig by its head and feet.
- `51b0ee1` Stand the mannequins up and build animators when the Editor loads.
- `236184a` Add a humanoid animation bridge and Quaternius mannequins.
- `2199a70` Add target lock-on, directional dodge, and enemy telegraph.

## 2026-12-16

- `82a236d` Add the Unity 6.3 arena prototype.
