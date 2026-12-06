# Game design — Majors Orbit: The Cipher Protocol

## Player journey
Launch → opening (about 20 s, skippable) → **Discovery Hub** (the orbital observatory) → choose a specialization planet →
choose a game on the panel (title, place, time, level, players, objective; also shown above the portal) → Enter →
Gateway (sky platform) → the game → results → Return to Hub / Play Again.

Durations below are design targets, not measurements.

| Game | Specialization | Target time | Level | Players |
|---|---|---|---|---|
| **The Cipher Labyrinth** (flagship) | Cybersecurity | Quick Play 6–10 min, Full Adventure 15–20 min | Medium | Solo |
| **Cipher Partners** | Cybersecurity | 5–8 min | Medium | Two people (solo option) |
| Security Lab | Cybersecurity | 6–10 min | Easy | Solo |
| Packet Runner (Network Lab) | Networking | 4–8 min | Easy | Solo |
| Debug Reactor (Software Studio) | Software Engineering | 4–7 min | Medium | Solo |
| Signal Classifier (AI Lab) | Artificial Intelligence | 4–8 min | Medium | Solo |
| Operations Control (Loan Centre) | Information Systems | 4–6 min | Easy | Solo |

Exhibition sessions (3–5 min) fit one of the four-to-eight minute games or the first stations of the labyrinth;
extended sessions fit the labyrinth's Full Adventure.

## The Cipher Labyrinth
A research facility overtaken by a fictional digital corruption: a 9 × 9 cell maze (3 m cells) under an open, dark
hangar roof. Four colour-coded sectors (Archive violet, Relay blue, Gateway amber, Core mint), the Cipher Vault in the
north, the Extraction Hall in the south. Beacons of light rise over every unfinished station; the floor of each cell
carries its sector colour; plaques and a security monitor add story and clues.

1. **Explore** — branches and dead ends (designed layout, checked automatically for reachability). No enemies yet:
   tension only (flickering wall lights, distant sounds, a shape on the storage camera).
2. **Six stations** — each a meaningful interaction with instructions, hints (three levels), feedback, explanation,
   retry, and the source of its idea:
   1. Suspicious Message — mark the evidence of phishing (sender domain, pressure, password request, link target).
   2. Who Are You? What May You Do? — sort actions into authentication and authorization.
   3. Binary Lock — decode 5-bit binary with the rule A = 1 … Z = 26 taught on the panel.
   4. Logic Gate — choose the gate whose truth table meets the requirement.
   5. Incident Response — order five safe actions: identify, contain, remove, recover, review.
   6. Integrity Check — compare real SHA-256 fingerprints with the published one.
   Each solved round releases a letter token on a pedestal at a comfortable height; selecting it collects it (no
   crouching, works from anywhere in the alcove). Quick Play: S E C U R E (two separate E tokens). Full Adventure: a
   harder second round at every station adds V E R I F Y.
3. **Decoding terminal** — "______ THE SYSTEM" (Full: also "______ THE DATA"), clue: "Protect the system. Arrange the
   six recovered letters to complete the instruction." Select a token, then a socket; select a socket to take it
   back; Clear; Check. Incomplete answers are refused, wrong ones say how many letters are in place, hints grow after
   repeated mistakes. Tokens can never be lost.
4. **Weapon reveal** — the crate lights, clamps release, the lid opens, the club's energy pistol rises; through the
   vault window a large shape stirs in deep storage. The head is never moved; a select press shortens the animation
   but the pistol must still be taken by hand. The crate gives one pistol, once.
5. **Return** — doors open (new routes), wall lights shift toward red, encounters start as the player enters trigger
   cells. Enemies appear only out of sight and at least three cells away (two after a long wait).
6. **Guardian** — in the Extraction Hall: three amber nodes to destroy, then its core; it telegraphs a floor ring
   before each slam and calls two scouts at half health.
7. **Extraction and results** — time, puzzles solved at the first try (accuracy), hints, letters, terminal attempts,
   enemies defeated, reboots — kept separate, with a short explanation of cybersecurity.

Integrity falls when hit; at zero the system "reboots" to the last checkpoint (token collected, terminal solved,
weapon taken, encounter cleared, hall entered). Cleared encounters stay cleared; unfinished ones restart.

### Enemies (robotic, abstract, no gore)
| Enemy | Look | Behaviour | Counter |
|---|---|---|---|
| Glitch Scout | Small cluster of cubes on four legs, red eye | Fast; lunges after a visible wind-up | Two hits |
| Firewall Sentinel | Hexagonal pillar with a blue shield panel | Keeps distance, charges and fires a slow orb | Shoot the core while the shield is lifted after it fires; orbs can be shot down |
| Swarm Drone | Floating hull with four rotors | Flies above the corridors, glows, then dives at where you were | Two hits; move after the glow |
| Corruption Guardian | Large stepped tower, red band and eye | Nodes fire orbs; then ring slams with a floor warning; summons scouts | Nodes first, then core; step out of the ring |

Reduced intensity (Settings): half damage, slower enemies, longer wind-ups, fewer drones.

### The Scientific Club energy pistol
White shell, mint energy cell, sky-blue emitter rings, club emblem on both side plates, energy bar on the back.
Fictional recharging energy (12 % per shot, recharges after a short pause), hitscan bolt, soft haptics and sound.

## Cipher Partners (two people)
One player in the headset at a vault console, one outside VR with the printed codebook
(`Documentation/CipherPartners_Codebook.pdf`). Lock 1: four symbols and a status light → four digits. Lock 2: four or
five cables → which one to unplug (four ordered rules). Lock 3: a station code → four switches. Three strikes change
the lock (never game over). Solo: open the codebook on the lectern. No networking.

## Other games (existing worlds, kept and extended)
Packet Runner, Signal Classifier and Operations Control are the Network Lab, AI Lab and Loan Centre missions
(three each). Debug Reactor is the Software Studio: build a feature, fix a bug, test and release, and the new reactor
start-up program with sequence, an IF and a REPEAT loop, run step by step against a reactor model.
