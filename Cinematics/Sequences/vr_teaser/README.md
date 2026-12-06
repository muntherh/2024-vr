# VR teaser (15 s) — source

`vr.html` is a three.js scene (r160) drawn frame by frame through `window.frame(t)`; `render.js` captures 450 frames at
30 fps with Playwright (`node render.js 16x9` / `9x16`, served over http from a folder that also holds three's
`package/`, the planet textures from `Resources/Tex`, the club emblem, the UTAS colour logo and the Montserrat fonts).
Audio is synthesized (numpy), then: `ffmpeg -framerate 30 -i frames/%04d.png -i teaser.wav -c:v libx264 -crf 18
-pix_fmt yuv420p -c:a aac -shortest -movflags +faststart`.

Beats: cipher hook "CAN YOU CRACK IT?" → original unbranded VR headset reveal → dive through the lens → five planets,
"FIVE WORLDS. / ONE CIPHER. / YOUR MOVE." → title slam → "ARE YOU READY?", "Built by Munther Al-Harasi", club and
UTAS logos (original colours) on a light plate.
