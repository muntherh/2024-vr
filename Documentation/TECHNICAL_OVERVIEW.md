# Technical overview

Unity 6000.6.9f1 · URP · OpenXR (Meta Quest feature group) · Input System · optional XR Hands. Everything is built from
code at run time in one scene with one `MOApp` object; there are no prefabs or scene assets to break.

## Stack decisions (and where this departs from the suggested stack)
| Suggested | Used | Why |
|---|---|---|
| XR Interaction Toolkit | Own rig `MORig` (Input System actions, laser, teleport, snap turn, smooth move, vignette) | The existing rig already works on the owner's Quest 2; replacing the XR stack was not necessary. |
| AI Navigation (NavMesh) | Breadth-first paths on the maze's own cell graph (`MazeLayout.Path`) | The maze is a grid; enemies can only go where corridors go, with no baking step that could drift from the geometry. Drones fly above the same graph. |
| Timeline / Cinemachine | Coroutine sequences (`HubIntro`, `TrailerDirector`) | No scene assets can be authored without the Editor; the sequences are code and run identically every time. |
| Unity Recorder | Used for capture on the owner's PC (`Cinematics/CAPTURE.md`) | Rendering Unity scenes is not possible in the build environment. |
| ScriptableObject data assets | Static C# data in `Scripts/Core` (stable ids) | Testable without the Editor (EditMode tests reference only the Core assembly). |

## Layout
| Area | Files |
|---|---|
| Pure logic (asmdef `CIS.MajorsOrbit.Core`, no engine) | `Core/Labyrinth.cs` (maze), `Core/LabyrinthGame.cs` (state machine, tokens, terminal, checkpoints, waves, results, weapon energy, enemy specs), `Core/CipherChallenges.cs` (six stations), `Core/PartnerPuzzle.cs` (Cipher Partners, Debug Reactor), `Core/GameCatalog.cs` (games, `Loc` strings), `Core/ArabicShaper.cs`, existing mission logic |
| Rig, session | `MORig.cs`, `MOApp.cs`, `MOSettings.cs`, `MOAudio.cs`, `HubIntro.cs` |
| Hub | `Observatory.cs` (panel: games, settings, credits, how to play, language), `Portal.cs` |
| Flagship | `Worlds/Labyrinth/CipherLabyrinth.cs` (world, flow, HUD, results), `LabStation.cs`, `LabTerminal.cs`, `EnergyPistol.cs`, `LabCombat.cs` (enemies, projectiles, waves, guardian) |
| Other games | `Worlds/CipherPartners.cs`, `Worlds/SoftwarePanels.cs` (`ReactorPanel`), `Worlds/SoftwareStudio.cs`, existing labs |
| Cinematics | `Cinematics/TrailerDirector.cs` |
| Editor | `Editor/MOSetup.cs` (menus 1–4), `Editor/MOHandManifest.cs` |
| Tests | `Tests/Editor/*.cs` |

## Progression state machine (flagship)
`Exploring → Reveal → Returning → Guardian → Extracted`. Guards: `TakeWeapon` only after a correct terminal and only
once; `CombatAllowed` only in Returning/Guardian (enemies idle and the player cannot be hurt otherwise); `EnterHall`
only when armed; `Extract` only after the guardian falls. Checkpoints store stable ids (token states, station rounds,
cleared waves, cell), never scene references. `StartRun` destroys the whole run root (panels, tokens, pistol, enemies,
projectiles) so a restart leaves nothing stale.

## Arabic
`ArabicShaper` maps letters to contextual presentation forms (Unicode Arabic Presentation Forms-B, lam-alef
ligatures) and orders each line with a reduced Unicode bidirectional algorithm (W7, N0 bracket pairs, N1/N2, L2).
Labels created while the interface is Arabic use IBM Plex Sans Arabic (OFL), which contains the presentation forms.
Hub menus, settings and credits are translated; content inside the worlds is English.
