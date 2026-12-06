# Test report

Status words used here: **Written** (code exists) · **Compiled** (Unity Editor compiled it) · **Editor-tested**
(played in the Editor) · **Built** (Android build made) · **Headset-tested** (run on a physical Quest 2).
"Owner" means the project owner did it on their machine and reported the result.

## What has been verified, and where
| Part | Written | Compiled | Editor-tested | Built | Headset-tested |
|---|---|---|---|---|---|
| v7 (hub, gateway, five labs, 15 missions, hand pinch) | Yes | Owner, no errors | Partly (owner) | Owner | Owner: runs; text readable; black view at near anchors (fixed in v8, unverified) |
| v8 additions (this delivery): labyrinth, partners, reactor, hub games/settings/credits/language, intro, trailer director | Yes | **No** | **No** | **No** | **No** |

Nothing in v8 has been compiled. The build environment has no Unity Editor and no C# compiler (installing one was not
permitted). Expect compile errors on first import; fix them from the Console before testing.

## Checks performed in the build environment
- Syntax: tree-sitter C# parse of all 64 source files — 0 errors.
- Call signatures and member names inside the project — scripted check; remaining reports are known false positives
  (optional parameters, `params`, Unity members of `MonoBehaviour` subclasses, event fields).
- Undeclared identifiers — scripted scan; only Unity/BCL members remain.
- Maze: layout checked in Python (all 81 cells reachable with doors shut; 11 dead ends; six stations in dead ends
  across all four sectors; doors shorten the way back from 18 to 16 cells; every spawn at least 2 walking cells from
  its trigger). Encounter spawn distances recomputed.
- Arabic shaping: a line-for-line Python port of `ArabicShaper` rendered with the bundled font in plain glyph order,
  compared with HarfBuzz/raqm output for seven menu strings: identical letter forms and ligatures; number ranges,
  Latin words and bracket pairs ordered as the Unicode algorithm does.
- Expected values in the EditMode tests (token letters, binary codes, cable rules, reactor runs, weapon energy) were
  worked out by hand or in Python.

## Automated tests (EditMode, NUnit) — written, never run
`Tests/Editor/LabyrinthTests.cs`: maze reachability, stations in dead ends over four sectors, doors shorten the return,
spawn distances; SECURE with two separate E tokens; incomplete answer refused; either E in either slot; the crate opens
once and combat waits for the weapon; wrong arrangement recoverable, tokens never lost, hints grow; moving a token keeps
one copy; Full mode needs both words; tokens locked until solved; reboot restores the checkpoint and restarts only
uncleared waves; guardian and extraction order; no damage before the weapon; weapon energy; binary codes; logic gates;
phishing evidence; hint counting; Arabic forms, lam-alef, non-joining letters, Latin and number ordering, English
untouched, every menu string translated; partner vault solvable, strikes re-roll, cable rules; reactor fault, success
with loop and condition, overheating without the condition.
Plus the earlier `CoreTests.cs` and `MissionTests.cs`.

## Required play checks (to do in the Editor, then on the Quest 2)
Launch → intro or skip → hub → each game → results → replay / return. Flagship: every station reachable and solvable;
duplicate E; wrong answers recoverable; incomplete answer refused; crate opens once; pistol held in either hand,
holstered and taken again; enemies never hit through walls; spawns fair; reboot restores a consistent state; extraction
shows results; restart leaves no enemies; skipping the intro or reveal never blocks progress. Language toggle layout;
volumes; seated mode; left-handed mode; smooth movement collisions.


## First import in Unity (2026-11-17, owner's PC)

Unity 6000.6.9f1, Android target: the v8 scripts compiled with **0 errors** and 3 warnings (unused local `z4` in
`PatternBoard.cs`, UAC0005 about `AppDomain.GetAssemblies()` in `MOSetup.cs`, an Account API timeout from the Editor).
Not yet played or built at the time of writing. v8 now uses its own package (`om.cis.majorsorbit.v8`, "Majors Orbit v8")
so it installs next to v7 on the headset.
