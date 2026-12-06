# Known limitations

1. **Compiled, not yet played.** On 2026-11-17 the owner imported v8 into Unity 6000.6.9f1: 0 errors, 3 harmless
   warnings (an unused local in PatternBoard.cs, the AppDomain.GetAssemblies note in MOSetup.cs, an Account API timeout).
2. **Not played.** No Editor or headset playtest of the labyrinth, Cipher Partners, the reactor, the new hub panel, the
   intro or Arabic menus. Positions, sizes and timings are first estimates.
3. **No frame-rate data.** See PERFORMANCE_REPORT.md.
4. **No videos rendered from the game.** Unity scenes cannot be rendered here. `TrailerDirector` (F9 / F10) plays the
   trailer through the real worlds for capture with Unity Recorder on the owner's PC. Only the motion-design title and
   end cards in `Cinematics/Renders` were rendered (they use the official logos, not gameplay). The in-game opening is
   staged in the hub in real time and needs no video file.
5. **No student footage.** The promo does not include real event footage; none exists yet.
6. **Stack departures.** No XR Interaction Toolkit, NavMesh, Timeline or Cinemachine (see TECHNICAL_OVERVIEW.md).
7. **Two-person mode is local and asymmetric** (headset + printed codebook). No networked two-headset game.
8. **Packet Runner** has no explicit "choose a route" step yet (the network has a single router path); the routing
   simplification is explained in its panels.
9. **Arabic** covers the hub (menus, games, settings, credits, intro text). Content inside the worlds is English.
   Translations are the author's and need a native speaker's review.
10. **Educational sources** could not be opened from the build environment (see SOURCES.md); check them before the event
    and have the department review the challenge content.
11. **Art** is built from primitives with generated textures: stylised, not production models. The analyst, robot,
    enemies and pistol are original but simple.
12. **Seated mode** lifts the view by a fixed 45 cm; height calibration steps ±5 cm. A proper height measurement step is
    not implemented.
13. **Hand tracking** pinch control names come from general knowledge of XR Hands, not the source file (not found in the
    mirror); verify on the headset.
14. The weapon cannot be thrown or dropped physically; "holster" replaces dropping, so it can never be lost.
15. Repository contains `Assets` only: no `Packages/`, `ProjectSettings/`, `.meta` files or builds.
