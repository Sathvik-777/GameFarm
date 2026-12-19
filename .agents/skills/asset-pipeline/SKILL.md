---
name: asset-pipeline
description: Generate ₹0 visual sprites, app icons, UI textures, and procedural PCM sound effects for Project GF using Nano Banana and deterministic Python scripts.
---

# Project GF — Asset Pipeline Skill

Use this skill when creating or optimizing visual assets, store graphics, or procedural sound effects without paid asset purchases.

## Standards
1. **₹0 First:** Use built-in `image-generator` (Nano Banana) for hero art/icons/feature graphics and Python scripts (`Pillow`/SVG/PCM `wave`) for pixel-crisp UI sprites, icons, and arcade SFX.
2. **Deterministic Export:** Store generator scripts under `Shared/Tools/` or game-local `Tools/` so assets can be regenerated cleanly at any resolution.
3. **Android Build Size Hygiene:** Optimize PNGs, avoid uncompressed multi-MB music loops, and target <50 MB total APK/AAB size.
4. **Play Store Deliverables:** 512×512 PNG App Icon (no transparency issues), 1024×500 Feature Graphic, and at least 4 crisp 9:16 gameplay screenshots.
