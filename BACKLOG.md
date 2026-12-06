# MAJORS ORBIT — backlog (requested by the owner, not started)

Recorded after the first run on the Quest 2 (v7). The owner asked to **record these and wait**: nothing here is
to be started until they say so. Then the project gets a restructure that covers all of it.

## Bugs seen in the headset

1. **Black, unclear view at the near anchors.** Standing on the MOVE HERE ring right in front of a display or
   mission panel, the view is black and unclear; from a farther ring (e.g. in the Security Lab) the content shows.
   To investigate first: the camera ending up inside geometry (desk, stand, bezel, the merged static mesh) at
   that standing height, the near clip plane, the travel fade sphere staying partly on, the 1.9 m stand-point
   clamp added in v6. Need from the owner: which world and which ring.

## Content

2. **A quiz in every world: 15 questions per major**, from the fundamentals of each specialization, ordered easy →
   medium → a little above medium. (This reverses the earlier "no silly quiz system" brief for this part; the
   hands-on missions stay.) Questions must be correct and checkable: cite a source per question, no invented
   facts, and have them reviewed by the department before the event.
3. **Many things are still unclear** in the headset: make text larger and clearer everywhere (bigger fonts,
   more contrast, shorter lines, fewer small labels).

## Look

4. **Planets: higher quality** (texture resolution and detail, lighting, atmosphere).
5. **Gateway (transition world): remove the giant statues completely.** Keep everything else; the owner likes
   the world as it is.
6. **Scientific Club logo: larger, and in more places** (orbit, gateway, each world).
7. **UTAS Muscat logo top left (or top), without background** in the orbit view.
8. **UTAS emblem as a large translucent watermark behind the planets** in space: the emblem only, no text. The
   owner described its colours as green and blue; the official emblem is orange and blue — confirm which colours.

## Language

9. **Arabic option that switches the whole system to Arabic**, with a clear, beautiful Arabic font. Needs real
   Arabic shaping and right-to-left layout (legacy `TextMesh` cannot shape Arabic): move UI text to TextMeshPro
   with an Arabic shaping solution, and an OFL Arabic font (e.g. Noto Kufi/Naskh Arabic, IBM Plex Sans Arabic,
   Cairo, Tajawal). DIN Next LT Arabic (the official UTAS font) is licensed and must not go into this public repo.
   All mission, quiz and UI strings need translations reviewed by a native speaker.

## Security Lab

10. **The visitor sits in the analyst's seat**: looking down they see themselves seated at the desk (a seated
    body / legs and the chair), instead of the analyst figure being there.
11. **A usable keyboard and mouse on that desk**: the visitor can press keys and move/click the mouse on the
    desk to operate the console (world-space keyboard with pressable keys; mouse that moves the console cursor).

## Structure

12. **Restructure the project** to carry the above cleanly (localization layer, quiz framework, per-world
    layout constants, UI scale), taking inspiration from good VR games and places the owner will point to.

## New game idea (owner asked for ideas; see the conversation)

13. **A second, entertaining two-player VR game for two Quest 2 headsets on the same Wi-Fi** (Unity Netcode for
    GameObjects + Unity Transport over the LAN, one headset hosts). The owner mentioned bluffing games (like
    "Liar's Bar") and word-association team games (like "Codenames"). Build an **original** game with those kinds
    of mechanics: own name, theme, rules details, art and sound; do not reproduce either game's name, characters,
    art, look or exact rules.
