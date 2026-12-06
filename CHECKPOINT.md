# MAJORS ORBIT — checkpoint and handoff

## v8 (The Cipher Protocol) — read Documentation/ first
The flagship Cipher Labyrinth, Cipher Partners, the Debug Reactor, the hub's game list / settings / credits / Arabic
menus, the in-hub opening and the trailer director were added. **None of v8 has been compiled.** Status, design,
architecture, sources and limits are in `Documentation/` (README.md there indexes them). The sections below describe
v7 and earlier and remain accurate for those parts.


Written for the next person or model that continues the work. Read "Verification status" before trusting anything.

## Status in one paragraph

All five specializations now have a walk-in world with a briefing board, three hands-on missions (hints, feedback,
retry, reset), a completion summary and a return to the orbit. The mission rules are pure C# in `Scripts/Core` with
EditMode tests. **None of the mission work in this checkpoint has been imported, compiled or run in Unity.** It was
written without the Editor and without a C# compiler; it was checked for syntax (tree-sitter, 48 files, 0 errors),
for call signatures and undeclared names inside the project (scripted), and read through once by hand. Expect
compile errors on first import. There are no screenshots, no build, no headset test and no performance numbers.

## Update — first headset run (v7)

The owner imported v7 with **no compile errors**, built for Android and ran it standalone on a **Quest 2**
(Build And Run, IL2CPP/ARM64, OpenXR + Meta Quest feature group, hand tracking features on). Reported: text is
readable; at the anchor right in front of a display/panel the view is black and unclear, while from a farther
anchor (for example in the Security Lab) the content shows. Not yet reported: which missions were played, pinch,
frame rate. Open requests are collected in `BACKLOG.md` (not started, by the owner's instruction).

## Verification status

Categories: **Implemented** = code written. **Imported** = compiled in the Unity Editor. **Play-tested** = played in
the Editor. **Build-tested** = a player build was made and run. **Headset-tested** = run on a Quest.
"User" means the project owner did it on their machine (Unity 6000.6.9f1) and reported the result; the author of
this code has never run any of it.

| Part | Implemented | Imported | Play-tested | Build-tested | Headset-tested |
|---|---|---|---|---|---|
| Orbit hub (observatory, 5 planets, info panel, portal) | Yes | User, v2 | User, v2 ("works") | User, v7 (Quest 2) | User, v7 (runs; text readable) |
| Orbit: mission progress line, New Visitor button | Yes | No | No | No | No |
| Gateway transition world | Yes | User, v3 | User, v3 ("works") | No | No |
| Cinematic pass (post-processing, power-up arrival, fog, dust) | Yes | Not confirmed | Not confirmed | No | No |
| Network Lab — room and bench | Yes | User, v2 | User, v2 | No | No |
| Network Lab — 3 missions on the rewritten topology table | Yes | No | No | No | No |
| Security Lab — room, analyst, cipher console | Yes | User, v2 | User, v2 | No | No |
| Security Lab — widened room, 3 mission stations, wall tiles | Yes | No | No | No | No |
| AI Lab — hall, core, counters, data wall | Yes | Not confirmed | Not confirmed | No | No |
| AI Lab — 3 missions | Yes | No | No | No | No |
| Software Studio — room and 3 missions | Yes | No | No | No | No |
| Loan Centre (Information Systems) — room and 3 missions | Yes | No | No | No | No |
| Bare-hand pointing and pinch (Meta hand tracking aim), menu 4, manifest entries | Yes | No | No | No | No |
| Whole v7 project | Yes | User, v7 (no errors) | Partly | User, v7 (Android) | User, v7 (Quest 2, standalone; black view at near anchors) |
| EditMode tests (`CoreTests`, `MissionTests`) | Yes | User, v7 (compiled) | Never run | — | — |

What stands in for a test run: every expected number in `MissionTests.cs` (kNN accuracies, data-quality scores,
incident consequences, release-suite passes, network results) was recomputed independently in Python from the same
data and rules. That checks the arithmetic, not the C#.

## The experience

Hub → select a planet → portal preview → Explore → Gateway → world. In every world:

1. Arrival: the room powers up, a welcome title names the world and where to start.
2. Briefing board near the arrival point: what the specialist does (`MajorDefinition.Role`), the three missions
   with their state, where the next one is, **Return to Orbit** and **Reset All Missions**.
3. A floating **NEXT MISSION** sign over the station of the first unfinished mission.
4. Each mission: objective, the activity, a status line, **Hint** (three hints, each more specific), **Reset**,
   and a COMPLETE mark with the takeaway.
5. When all three are done the board shows what the learner experienced (`MajorDefinition.Experienced`).
6. Return gate or the board's button → orbit. The orbit panel shows "n of 3 missions" for the selected major.

Mission progress now lasts for the whole session (worlds no longer reset on exit). **New Visitor** on the orbit
panel, or F5, resets every mission in every world.

## Missions

All data is fictional and local. Nothing is sent anywhere. Addresses are documentation ranges
(192.0.2.0/24, 198.51.100.0/24, 203.0.113.0/24).

### Network Computing — Network Lab (`TopologyScreen`, `Core/NetMissions.cs`, `Core/NetworkSim.cs`)

One topology table with three tabs. Palette (PC, Switch, Router, Server), empty places, ports that are cabled by
selecting both ends, up to two settings with a short list of values, **Run Connectivity Check** with an animated
packet. The result always comes from `NetworkSim.Ping`.

1. *Connect two computers*: put a switch on the empty place and cable both PCs to it. A direct PC-to-PC cable is
   reported as reachable but does not complete the mission; a router in the middle fails (both PCs are on one
   network).
2. *Join two networks*: the router's second port has no cable; plug it into Switch B.
3. *Find and repair the fault*: one of three faults (wrong gateway on PC-A, server address on no known network,
   server cable unplugged). The failed check names the device where the packet stopped. Reset brings the next fault.

### Cyber and Information Security — Security Lab (`CyberPanels.cs`, `Core/CyberMissions.cs`)

1. *Phishing investigation*: five fictional messages (sender, subject, body, link, attachment). Safe or phishing;
   the clues are explained after each answer; answers can be changed. Completes when all five are judged correctly.
2. *Access control*: a 4 × 4 grid (Student, Lab Technician, Lecturer, IT Administrator × Course materials, Grade
   records, Lab booking system, Server settings). It starts allow-all. The access test runs eight attempts (four
   people doing their work, four misuses) and shows which misuse was not stopped or which work was blocked.
   Completes only on least privilege (no issue and no unused permission).
3. *Incident response*: simulated alerts, six workstations, Isolate / Scan & Clean / Reconnect. Isolating the wrong
   machine cuts a user off; cleaning before isolating lets the infection spread. Six tiles above the operations
   wall follow the state. The scenario changes on reset.

The earlier cipher console (Decode the Message) is still at the analyst's seat as a bonus activity.

### Data Science and AI — AI Lab (`PatternBoard.cs`, `AIPanels.cs`, `Core/AIMissions.cs`, `Core/PatternModel.cs`)

1. *Discover the pattern* (data wall): four rounds. The learner predicts normal or spam first; only then the
   k-nearest-neighbour model shows its answer, its neighbours and the vote. After the rounds the board is free to
   explore (clues, k = 1 / 3 / 5, test run).
2. *Train a tiny classifier*: the learner labels 12 emails; a real kNN is trained on those labels and tested on a
   fixed set of 8 unseen emails. Needs 6 of 8. Changing a label discards the model; relabel and retrain.
3. *Data quality experiment*: 14 training rows with wrong labels, missing values and too few spam examples. Flip a
   label, look up a missing value, collect four more spam examples, then compare before and after. Scores are
   measured, not staged: baseline 6/8; fixing the labels 7/8; filling the missing values alone stays 6/8 and the
   panel says so.

### Software Engineering — Software Studio (`SoftwareStudio.cs`, `SoftwarePanels.cs`, `Core/SoftwareMissions.cs`)

One door-controller program shared by all three missions, built from predefined blocks that are interpreted
(`DoorProgram.Run`), never free text. A test chamber with a sliding door plays each case.

1. *Build a feature*: WHEN / IF / THEN / ELSE blocks for "open for a valid card, otherwise show Access denied".
2. *Find and fix a bug*: opening hours were added with an off-by-one (`hour > 8`); a valid card is refused at
   exactly 8:00. Reproduce with four cases, change a comparison block, rerun. The fix goes into the shared program.
3. *Test and release*: six release tests run against the learner's own program. Release is refused until all pass;
   editing the program afterwards invalidates the test run. The wall pipeline lights only on a real release.

### Information Systems — Loan Centre (`OrgCentre.cs`, `OrgPanels.cs`, `Core/OrgMissions.cs`)

A university equipment-loan centre: request kiosk, approval desk, shelves, service counter, records cabinets.
Users, items, loans and last month's requests live in one `LoanCentre`; the dashboard, the shelf tags and the
panels are all counted from it.

1. *Design the workflow*: order five steps (Submit, Approve, Check stock, Hand over, Record). Running it sends a
   request token through the hall in that order and lists what went wrong.
2. *Connect the information*: seven loan records against their paper forms; a duplicate, an unknown equipment code
   and an unknown borrower. Stock counts beside them are recounted after every change.
3. *Improve a decision*: four reports over the same records (refused requests, loans, average days, an
   alphabetical list). The centre can buy two more units of one item; the answer is the item most often refused,
   not the most borrowed.

## How it is built

Everything is created from code at run time; there are no prefabs and one scene, created by the menu
**CIS ▸ Majors Orbit ▸ 1. Create Scene** (one GameObject with `MOApp`). The repository holds `Assets/` only
(no `ProjectSettings`, no `Packages`, no `.meta` files); it is dropped into a Unity 6 VR-template project
(URP, OpenXR, Input System).

| Area | Files |
|---|---|
| Pure logic, no engine references (asmdef `CIS.MajorsOrbit.Core`) | `Scripts/Core/`: `MajorCatalog`, `OrbitSelection`, `TravelMachine`, `ShiftCipher`, `ConsoleInterpreter`, `NetworkSim`, `PatternModel`, `Mission` (+ `WorldProgress`), `NetMissions`, `CyberMissions`, `AIMissions`, `SoftwareMissions`, `OrgMissions` |
| Session, rig, travel | `MOApp`, `MORig`, `MOSpectator`, `MOAudio`, `MOTween`, `Post/MOPost` (own asmdef, compiled only with URP via the `MO_URP` version define) |
| Building blocks | `MOMesh`, `MOMat`, `MOFactory`, `MOUI`, `MOTarget` |
| Orbit | `Observatory`, `Planet` (+ `PlanetFactory`), `Portal` |
| Worlds | `Worlds/WorldBase` (anchors, return gate, welcome, inspect cards, missions, briefing), `Worlds/MissionPanel` (shared mission frame), `Worlds/Kit`, `Worlds/Gateway`, `NetworkLab` + `TopologyScreen`, `CyberLab` + `SecurityConsole` + `CyberPanels`, `AILab` + `PatternBoard` + `AgentCounters` + `AIPanels`, `SoftwareStudio` + `SoftwarePanels`, `OrgCentre` + `OrgPanels` |
| Editor | `Editor/MOSetup` (scene, three materials, texture import, Quest settings, per-pixel lights, hand tracking setup), `Editor/MOHandManifest` (Android manifest entries for hand tracking) |
| Tests | `Tests/Editor/CoreTests`, `Tests/Editor/MissionTests` (EditMode, NUnit) |
| Shader | `Resources/MOText3D.shader` (depth-tested 3D text) |
| Generated art | `Tools/gen_planets.py`, `gen_kit.py`, `gen_gateway.py`, `gen_ai.py` → `Resources/Tex/` |

Adding a mission: subclass `Mission` in Core (state, `Completed`, hints, `OnReset`), subclass `MissionPanel`
(`BuildContent`, `Refresh`; call `Changed()` after every learner action), and call
`AddMission<TPanel>(mission, stationName, panelPosition, standPoint)` in the world's `BuildSteps`. A mission that
lives on an existing display registers with `AddMission(mission, anchorIndex)` and calls `World.MissionChanged()`.

Worlds live far from the orbit (Network (400, 0, 0), Cyber (−400, 0, 0), AI (0, 0, −400), Software (400, 0, −400),
Information Systems (−400, 0, −400), Gateway (0, 0, 1500)) and are active only while previewed or visited.

Conventions: quads, text and panels are visible from their local −Z side; `WorldBase.Facing(direction)` is the yaw
that turns that side toward a direction; rig yaw 0 looks along +Z; UI layers are `MOUI.Z` (6 mm) apart; objects
whose name starts with `~` are not merged by `MOFactory.Merge`; never parent to a rotated, non-uniformly scaled node.

## Controls

| | Headset | Desktop |
|---|---|---|
| Select | Trigger, or pinch (thumb to index finger) with bare hands | Left mouse button |
| Turn | Thumbstick left / right (30° snap) | Arrow keys, or drag with the right button |
| Move | Select a MOVE HERE ring | Same |
| Recenter | B or Y | R |
| Audience screen | — | F1 |
| Reset for the next visitor | New Visitor (orbit panel) | F5, or New Visitor |

## Hand tracking

Added after the owner received a Quest 2 and asked for controller-free use.

- `MORig`: per hand, the controller is used while it is tracked (`<XRController>{Hand}/isTracked`); otherwise the
  bare hand's Meta aim pose (`<MetaAimHand>{Hand}/devicePosition`, `deviceRotation`, `isTracked`). A pinch
  (`<MetaAimHand>{Hand}/indexPressed`) is bound to the same select action as the trigger. With a bare hand the
  controller stand-in is replaced by a small glowing dot and haptics are skipped. The laser and hovering are off
  while neither hand nor controller is tracked. All bindings are strings, so nothing fails to compile without
  XR Hands; with controllers only, behaviour is unchanged.
- `Editor/MOSetup` menu **4. Enable Hand Tracking (Quest)**: installs `com.unity.xr.hands` through the Package
  Manager, and on a second run enables the OpenXR features `UnityEngine.XR.Hands.OpenXR.HandTracking`
  ("Hand Tracking Subsystem") and `MetaHandTrackingAim` for Android and Standalone, by reflection.
- `Editor/MOHandManifest` (compiled only when the build target is Android): adds
  `com.oculus.permission.HAND_TRACKING` and `<uses-feature oculus.software.handtracking required=false>` to the
  generated manifest if they are not already there.
- Source of the names: the XR Hands package source (1.10.0) read from a public GitHub mirror
  (needle-mirror/com.unity.xr.hands: `Runtime/OpenXR/MetaHandTrackingAim.cs`, `Runtime/OpenXR/HandTracking.cs`,
  `CHANGELOG.md`). The `MetaAimHand` device source itself was not found there; its `indexPressed` and `isTracked`
  control names and the `{LeftHand}`/`{RightHand}` usages come from general knowledge of the package and XRI's
  default bindings, unverified. Unity's documentation site could not be reached.
- Not handled: Meta's system gesture (palm toward the face) is not filtered; no rendered hand model (only the laser
  and the dot); no free teleport or turning by hand.

## Deliberate departures and limits

- One scene with world roots; `MajorCatalog` is a static C# catalog, not ScriptableObjects.
- Text is legacy `TextMesh` with bundled OFL fonts and a depth-tested shader, not TextMeshPro. The interface is
  English only: `TextMesh` cannot shape Arabic.
- Movement is anchor-to-anchor with a short fade; no free teleport arc, no continuous movement.
- The portal preview is a mono render texture, not a stereo-correct portal.
- Rooms are built from primitives with generated textures. There are no imported 3D models; the security analyst
  and the AI guide robot are stylised figures, not rigged characters.
- Devices are selected and placed, not grabbed and dragged with physics.
- The classifier is a k-nearest-neighbour model on two hand-made features with a few dozen fictional emails. It is
  a demonstration of the idea, not a production spam filter. AI Lab wall counters are labelled as simulated.
- Mission panels are 3.2 m wide and read from at most 1.9 m. Smallest text is about 2 cm tall. Legibility in a
  Quest 2 has not been checked.
- The Software Studio and the Loan Centre reuse existing screen textures (`screen_*_net`) on their desk monitors.
- No baked lighting, LODs, quality profiles or Play Mode tests.

## Sources

No external source was opened while writing the missions. The Cisco hardware page, the Behance and ArtStation
links and the UTAS site supplied by the owner could not be reached from the build environment (network policy).
Content rests on general knowledge: RFC 5737 documentation address ranges, the least-privilege principle,
contain–clean–restore incident handling, k-nearest-neighbour classification, off-by-one boundary defects. The
owner's reference images (server rooms, operations room with a hooded analyst, planets, portals, gateway, AI core)
were used for mood only and are not in the repository. Major names follow the owner's brief; Arabic names in the
catalog still need confirming with the department.

## Assets and licences

- Fonts: Inter, Montserrat, JetBrains Mono — SIL Open Font License 1.1 (licence texts in `Resources/Fonts`).
- All textures were generated by the scripts in `Tools/`. No third-party images.
- `Resources/Tex/club.png`: the CIS Scientific Club emblem supplied by the owner.
- Audio is synthesized at run time.

## Known risks to check first in the Editor

1. Compile errors in the mission code (never compiled). Open the Console; the CIS menu is missing while any error
   remains.
2. `Post/MOPost` under the project's URP version (not confirmed since it moved to its own assembly).
3. Mission panel layout: overlapping or clipped text, buttons too small for the laser, panels placed inside
   furniture or columns. All positions are constants in each world's `BuildSteps` and each panel's `BuildContent`.
4. Glyphs: ✓ and ✗ exist in Inter but not in Montserrat or JetBrains Mono; they are only used on Inter labels.
5. Depth precision on Quest (UI layers 6 mm apart), draw calls on standalone Quest (nothing profiled).
6. Dynamic font atlas growth now that much more text exists.

## Next actions

1. Import, fix compile errors, run **Window ▸ General ▸ Test Runner ▸ EditMode ▸ Run All**.
2. Play every world with the mouse: complete, fail, hint and reset each mission; check Reset All Missions,
   New Visitor and the return to orbit.
3. Tune panel positions and text sizes in the Editor.
4. Decide the target (PC VR through Link, or standalone Quest) and test in the headset.
5. Replace primitive figures and equipment with licensed models if any become available.
