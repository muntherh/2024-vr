# Setup

The repository holds the `Assets/` content of the Unity project only (no `Packages/`, `ProjectSettings/` or `.meta`
files). It is dropped into an existing Unity 6 VR-template project. Owner's project: Unity **6000.6.9f1**, Universal
Render Pipeline, OpenXR with the Meta Quest feature group, Input System, target **Meta Quest 2**.

## 1. Install into the project
1. Close Unity. In the project, delete the old `Assets/MajorsOrbit` folder completely.
2. Copy `Assets/MajorsOrbit` from this package into the project's `Assets` folder.
3. Open Unity and wait for the import. If the **CIS** menu is missing, there is a compile error: open
   **Window ▸ General ▸ Console** and fix or report the first red error.
4. **CIS ▸ Majors Orbit ▸ 1. Create Scene** (creates `Assets/MajorsOrbit/MajorsOrbit.unity` and puts it first in the
   build list). Make sure only this scene is ticked in **File ▸ Build Profiles ▸ Scene List**.
5. **CIS ▸ Majors Orbit ▸ 3. Enable Per-Pixel Lights**.
6. Press Play and try it with the mouse (see CONTROLS.md).

## 2. Quest 2 build (standalone)
1. Unity Hub ▸ Installs ▸ 6000.6.9f1 ▸ Add modules: **Android Build Support** with **OpenJDK** and **Android SDK & NDK**.
2. Headset: Developer Mode on (Meta Horizon app, after creating a developer organization at developers.meta.com),
   USB cable, accept **Allow USB debugging**.
3. **File ▸ Build Profiles ▸ Android ▸ Switch Platform**.
4. **Project Settings ▸ XR Plug-in Management ▸ Android tab**: OpenXR on, **Meta Quest feature group** on.
   Turn **Android XR feature group** and the **Android XR Support** features off.
5. **OpenXR (Android tab)**: Interaction Profiles must include **Oculus Touch Controller Profile**.
6. **CIS ▸ Majors Orbit ▸ 2. Apply Quest Player Settings** (IL2CPP, ARM64, min API 29, linear colour).
7. **CIS ▸ Majors Orbit ▸ 4. Enable Hand Tracking (Quest)**: installs XR Hands; when the import finishes run menu 4 again
   to switch on *Hand Tracking Subsystem* and *Meta Hand Tracking Aim*. In the headset: Settings ▸ Movement tracking ▸
   Hand and body tracking ▸ On.
8. **XR Plug-in Management ▸ Project Validation ▸ Fix All**.
9. **Build Profiles ▸ Android ▸ Run Device: Quest 2 ▸ Build And Run**. The game installs in the headset and runs without
   the laptop (Library ▸ Unknown Sources ▸ Majors Orbit).

## 3. Tests
**Window ▸ General ▸ Test Runner ▸ EditMode ▸ Run All** (`Tests/Editor/CoreTests`, `MissionTests`, `LabyrinthTests`).

## 4. Trailer capture (desktop, optional)
See `Cinematics/CAPTURE.md`. Requires the Unity Recorder package (Package Manager ▸ Unity Registry ▸ Recorder).
