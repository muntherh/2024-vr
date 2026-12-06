# Capturing the promotional film (Unity, owner's PC)

The promotional film must show the real game, so it is captured from Unity on the PC. The build environment that
wrote this project cannot run Unity, so **no gameplay video has been rendered yet**.

## What exists
| Item | Where | Status |
|---|---|---|
| In-game opening (about 20 s) | `Assets/MajorsOrbit/Scripts/HubIntro.cs`, plays at launch, Replay Intro in the hub | Real-time in the headset; not a video file |
| Trailer director (about 44 s) | `Assets/MajorsOrbit/Scripts/Cinematics/TrailerDirector.cs` | Plays the shot list through the real worlds; capture it |
| Title and end cards | `Renders/MajorsOrbit_{title,end}_card_{16x9,9x16}.mp4` | **Rendered** (motion design with the game's planet art and the official logos; not gameplay) |
| Card source | `Sequences/motion_cards.html` (+ fonts and images from the posters project) | Editable |
| Shot list and storyboard | `Storyboards/STORYBOARD.md`, `Sequences/trailer_shots.md` | Done |
| Audio plan | `Audio/AUDIO_PLAN.md` | Done |
| Final promotional MP4 | — | **NOT RENDERED** (needs the capture below) |

## Capture steps
1. Unity Package Manager ▸ Unity Registry ▸ **Recorder** ▸ Install.
2. Open the scene, set the Game view to **1920 × 1080** (16:9) — or **1080 × 1920** for the portrait version.
3. Window ▸ General ▸ Recorder ▸ **Recorder Window** ▸ Add Recorder ▸ **Movie**: Source *Game View*, Output
   *MP4 (H.264)*, Quality *High*, Capture audio on, Frame rate **30, constant**, Recording mode *Manual*.
4. Press Play **without a headset connected** (the director is desktop-only), wait for the hub, click **Start
   Recording** in the Recorder, then press **F9** (16:9) or **F10** (9:16). The director first builds every world it
   needs (a few seconds), then plays the shots. Press **Stop Recording** when the end title fades. Esc aborts.
5. Edit: put `Renders/MajorsOrbit_title_card_*.mp4` first and `MajorsOrbit_end_card_*.mp4` last, add the soft music
   bed from the audio plan, keep cuts on the shot boundaries. Target length 35–45 s.

## Rules kept by the director
Only real geometry, props, logos and enemies from the game appear; staged moments use the game's own objects
(crate opening, enemies standing in the hall). No event dates, sponsors, awards or registration links. Text is a few
words per shot, fading in and out. No camera shake.

## Optional opening shot with a student
If original or licensed footage of a student putting on the headset is filmed at the event (with permission), place it
before the title card (0–5 s) and match-cut to the hub. Do not use stock footage presented as the event.
