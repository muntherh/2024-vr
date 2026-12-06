# Performance report

**No measurements exist.** Nothing in v8 has run in the Editor or on a headset, so no frame time, draw-call or memory
figure can be reported. Editor, PC (Link) and standalone Quest 2 results must be measured separately.

## Target
Meta Quest 2, standalone. Default refresh rate 72 Hz → about **13.9 ms per frame** (90 Hz would be 11.1 ms).

## Measures taken by design
- Static decoration is merged into one mesh per material per world (`MOFactory.Merge`); the labyrinth's walls, wall
  lights and floor marks are merged; wall light colour changes use shared material instances, so merging stays valid.
- Few real-time lights, no shadows: labyrinth 8 point lights (vault, hall, six stations) plus the key light; URP limit
  of 4 additional lights per object (menu 3).
- Post-processing off on Android; portal preview at 384 × 636 rendered every third frame on Android.
- Pools: 10 enemy projectiles, 8 pistol bolts, 8 impact sparks, 6 spatial audio voices; at most 5 live enemies.
- Enemy paths recomputed twice per second per enemy (81-cell breadth-first search).
- Dust particle systems capped; transparent surfaces kept few (beacons, glass, halos).
- Text: legacy TextMesh with dynamic font atlases (one per font); Arabic adds one more font.

## Risks to measure first
1. Labyrinth fill rate from transparent beacons and fog on Quest 2.
2. Number of separate (unmerged) objects in the run root: station panels, buttons and labels (each label is a draw call).
3. Per-frame `Physics.RaycastAll` calls (shots, projectiles, enemy line of sight).
4. Font atlas rebuilds when Arabic text first appears.

## How to measure
Development Build with Autoconnect Profiler, Quest connected by USB; Profiler ▸ CPU/GPU in the hub, each world, and the
labyrinth return with five enemies; also the Meta OVR Metrics Tool overlay in the headset.
