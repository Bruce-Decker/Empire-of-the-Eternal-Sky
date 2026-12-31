# Architecture

## Layers

| Assembly | Folder | Responsibility | May depend on |
|---|---|---|---|
| `EternalSky.Simulation` | `Scripts/Simulation` | Authoritative battle state and rules | Unity maths types only |
| `EternalSky.Runtime` | `Scripts` (everything else) | Views, camera, input, UI, ScriptableObject data | Simulation |
| `EternalSky.Editor` | `Scripts/Editor` | Setup tools and placeholder generation | Both |
| `EternalSky.Tests.*` | `Tests` | EditMode and PlayMode tests | Both |

The compiler enforces the main rule: the simulation cannot reference rendering, input or UI code.
That is what later allows AI players, replays, networking and dedicated servers to share it.

## Decisions

1. **Soldiers are structs in one array; GameObjects are only views.** `SoldierView` has no `Update`.
   Movement and AI must iterate `BattlefieldSimulation` in batches. This leaves a direct route to
   Jobs/Burst or ECS if Phase 5 profiling justifies it.
2. **Civilizations are data.** `CivilizationDefinition` and `UnitDefinition` hold the differences.
   Shared code must never test for a particular civilization.
3. **Colours come from an 8-texel palette texture.** Each army shares one mesh and one material, and
   any team colour works with any civilization. Final models can use a normal texture instead.
4. **Swapping art:** change `View Prefab` on a unit definition. The prefab needs a `SoldierView` whose
   `Palette Renderers` lists the renderers that receive the army material.
   Leave that list empty for models that bring their own materials.
5. **The camera does not read input.** `RtsCameraInput` calls `RtsCameraController`'s public methods.
   Bindings live in `Data/Input/EternalSkyInput.inputactions`.
6. **The far clip plane follows the zoom.** URP limits shadow range to the far plane, so shadows stay
   sharp. The pipeline's own shadow distance must stay above the largest far plane (about 243 m).

## Common changes

- **Army size, formation, colour:** select a spawn point in the Battlefield scene.
- **Map size, seed, prop counts:** edit `Data/Battlefields/Battlefield_Steppe`, then run
  *Tools > Eternal Sky > Rebuild Generated Terrain*.
- **Missing objects:** run *Tools > Eternal Sky > Setup Battlefield*. It only adds what is missing.
