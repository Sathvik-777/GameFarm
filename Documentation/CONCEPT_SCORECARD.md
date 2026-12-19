# Project GF — Game-001 Concept Research & Scorecard

*Generated from 2025–2026 Android casual / hybrid-casual retention, AdMob IAA eCPM, and Google Play compliance benchmarks.*

---

## 1. Market & Technical Constraints Summary

* **Retention Target (Commercial Casual / Hybrid-Casual):** 30–36%+ Day-1 | 10–15% Day-7 | 3–5% Day-30.
* **Monetization Economics (Android IAA):**
  * **Tier-1 (US/EU/UK/JP/KR):** Rewarded Video **$12–$25+ eCPM**, Interstitial **$6–$14 eCPM**, ARPDAU **$0.08–$0.20+**.
  * **India / Emerging:** Rewarded Video **$0.80–$2.00 eCPM**, Interstitial **$0.30–$0.80 eCPM**, ARPDAU **$0.005–$0.015**.
  * **Implication:** Games must be **visual-first and language-agnostic** (numbers, icons, tactile feedback) to capture Tier-1 organic revenue while staying lightweight (<50 MB APK, 60 FPS on budget Androids).
* **2026 Google Play Technical Mandates:**
  * Target **Android 16 (API 36)** (enforced Aug 31, 2026).
  * **64-bit ARM64 (IL2CPP)** `.aab` with **16 KB ELF memory page alignment** (Unity 6 LTS native).
  * **Edge-to-Edge Safe Area** (`Screen.safeArea` compliance for notches/gesture bars + AdMob banners).
  * **Closed Testing:** **12+ real testers continuously opted-in for 14 days** before applying for Production access.
  * **₹0 `app-ads.txt`:** Host via **Firebase Hosting (`*.web.app`)** rather than `github.io` (Public Suffix List issue).
  * **Google UMP SDK:** Mandatory consent flow before `MobileAds.Initialize()` in EEA/UK/CH/US states.

---

## 2. Candidate Concept Evaluation Matrix (Weighted 100-Point Rubric)

| Criterion (Weight) | Concept #1: **Prism Ricochet** *(Trajectory Brick-Breaker × Roguelite Perks)* | Concept #2: **Chroma Grid** *(8×8 Polyomino Block Clear + Color Chains)* | Concept #3: **Grav-Drop** *(2D Physics Merge + Kinetic Pulse)* |
| :--- | :---: | :---: | :---: |
| **D1/D7 Retention Potential (25)** | **23** *(30–36% D1 / 10–15% D7; roguelite build-crafting creates "one more run" pull)* | **22** *(30–35% D1 / 10–14% D7; proven evergreen loop, harder to out-market Block Blast)* | **20** *(28–34% D1 / 8–12% D7; strong emergent fun, shorter meta arc)* |
| **Differentiation vs Clones (15)** | **14** *(Mid-run 3-card synergy draft + angled prism deflectors + nova cores)* | **10** *(Color-chain blasts & Journey mode help, but crowded shelf)* | **12** *(Charged Gravity Shake + rotating daily bin geometries)* |
| **₹0 Procedural Art & Audio Fit (20)** | **19** *(Geometric neon prisms, procedural trails/sparks, harmonic bounce synth)* | **19** *(Crisp rounded tiles, color glow, clean ASMR pops)* | **17** *(Physics squash/stretch + glowing orbs; faces/themes need extra polish)* |
| **Natural AdMob Rewarded Fit (20)** | **19** *(Push-Back Revive, Reroll 3-Perk Draft, +5 Starting Orbs, 2× Shards)* | **18** *(3×3 Revive Clear, Reroll Tray, Rotate 1 Piece)* | **17** *(Clear Smallest Tier, Shake Bin, Undo Drop, Top-30% Revive)* |
| **Solo Unity 2D Build Velocity (20)** | **18** *(Clean 2D circle-cast/raycast physics, deterministic wave generator, 1 core scene)* | **19** *(Pure grid array math; zero physics quirks)* | **16** *(Physics2D settling/jitter edge cases need extra tuning)* |
| **TOTAL SCORE (/100)** | **93 / 100 — WINNER** | **88 / 100 — Strong #2** | **82 / 100 — Strong #3** |

---

## 3. Selected `Game-001` Prototype Concept: **PRISM RICOCHET**

* **Core One-Thumb Loop:** Drag anywhere to aim a predictive glowing bounce-line → release to fire a stream of kinetic orbs into descending geometric crystal blocks → chain bounces climb a pentatonic musical scale → collect `+1 Orb` nodes and shatter glowing **Prism Cores** to trigger a **3-Card Roguelite Synergy Draft** every 4 waves.
* **Differentiating Mechanics:**
  1. **Angled Deflector Prisms & Nova Cores:** Special blocks that split orbs, trigger radial explosions, or unlock instant synergy drafts.
  2. **Stackable Roguelite Synergies:** *Chain Lightning*, *Split Prism*, *Nova Blast*, *Piercing Rail*, *Cryo Slow*, *Volley Surge* — giving every 3-minute run a distinct tactical build.
  3. **Respectful UX:** Instant `2×` Speed / Recall button once orbs are airborne (eliminates waiting on slow horizontal loops), zero countdown timer, clean 9:16 portrait thumb ergonomics.
* **AdMob Monetization Blueprint (Zero Forced Friction):**
  * **Rewarded #1 (High Emotion):** *Emergency Push-Back Revive* (pushes all blocks up 3 rows when a block crosses the danger line — 1× per run).
  * **Rewarded #2 (Tactical):** *Reroll Perk Draft* (re-draw 3 new synergy cards).
  * **Interstitial:** Only on Game Over → Retry after Wave 5+ with ≥120s cooldown and never immediately after a Rewarded Ad.
