# Sources

Every educational claim in the labyrinth names its source on the station panel ("Idea from: …. Simplified for a game").

**Verification status:** the build environment's network blocked cisa.gov, csrc.nist.gov, docs.python.org,
developers.google.com, rfc-editor.org and docs.unity3d.com. Pages marked *not opened* below were **not read** while
writing; the statements rest on general knowledge and must be checked against the page before the event.

| URL | Informed | Status |
|---|---|---|
| https://www.cisa.gov/secure-our-world/recognize-and-report-phishing | Station 1: phishing signs (sender, urgency, requests for secrets, mismatched links, attachments) | not opened |
| https://csrc.nist.gov/glossary/term/authentication | Station 2: authentication = verifying identity | not opened |
| https://csrc.nist.gov/glossary/term/authorization | Station 2: authorization = permission to access / act | not opened |
| https://csrc.nist.gov/pubs/sp/800/61/r3/final and https://csrc.nist.gov/pubs/sp/800/61/r2/final | Station 5: incident handling life cycle (detect/analyse, contain, eradicate, recover, post-incident). Rev. 3 (2025) reorganised the guide around CSF 2.0; check which wording to cite | not opened |
| https://csrc.nist.gov/pubs/fips/180-4/upd1/final | Station 6: SHA-256 is specified in FIPS 180-4 | not opened |
| https://docs.python.org/3/library/hashlib.html (source read at github.com/python/cpython, Doc/library/hashlib.rst, main branch) | Station 6: "SHA224, SHA256, SHA384, SHA512 (defined in the FIPS 180-4 standard)" | **read** |
| https://docs.python.org/3/library/functions.html#int | Station 3: binary place values (game rule A = 1 … Z = 26 is our own, taught on the panel) | not opened |
| https://docs.python.org/3/library/stdtypes.html#boolean-operations-and-or-not | Station 4: Boolean AND / OR | not opened |
| https://www.rfc-editor.org/rfc/rfc5737 | Network Lab: documentation address ranges | not opened |
| https://developers.google.com/machine-learning/crash-course | AI Lab: training vs evaluation data | not opened |
| github.com/needle-mirror/com.unity.xr.hands (mirror of the XR Hands 1.10.0 package): `Runtime/OpenXR/MetaHandTrackingAim.cs`, `Runtime/OpenXR/HandTracking.cs`, `CHANGELOG.md` | Hand tracking feature class names and ids, MetaAimHand namespace and aim pose controls | **read** |
| https://github.com/google/fonts/tree/main/ofl/ibmplexsansarabic | IBM Plex Sans Arabic font files and OFL licence | **downloaded** |
| Unity XR Interaction Toolkit examples, AI Navigation, Timeline, Cinemachine pages listed in the brief | Considered; not used (see TECHNICAL_OVERVIEW.md) | not opened (blocked) |

SHA-256 fingerprints at station 6 are real hashes of short fictional names, computed with Python's `hashlib`.
No code was copied from any example project.
