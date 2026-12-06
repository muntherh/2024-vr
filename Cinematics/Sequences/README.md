# Sequences

- `trailer_shots.md` — the promotional shot list as coded in `Assets/MajorsOrbit/Scripts/Cinematics/TrailerDirector.cs`.
- `motion_cards.html` — source of the title and end cards. Open `motion_cards.html?card=title&ar=16x9` (or `end`,
  `9x16`) in Chromium; `window.frame(t)` draws second `t`. The cards were rendered frame by frame with Playwright at
  30 fps and encoded with ffmpeg (H.264, CRF 18). Planet images are renders of the game's own planet textures;
  logos are the official files; Montserrat is OFL.
