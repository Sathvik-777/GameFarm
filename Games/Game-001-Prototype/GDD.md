# Game-001 Prototype GDD — PRISM RICOCHET

**Genre:** Hybrid-Casual One-Thumb Trajectory Brick-Breaker × Roguelite Synergy Draft
**Target Platform:** Android (Portrait 9:16–20:9, Unity 6 LTS, API 36, ARM64)
**Prototype:** `Games/Game-001-Prototype/index.html` (HTML5 Canvas + Procedural WebAudio)

---

## 1. Core Loop
1. **Aim:** One-thumb drag anywhere on the arena projects a predictive multi-bounce laser line.
2. **Fire:** Release launches a staggered volley of kinetic plasma orbs (`N` orbs, `55ms` launch interval).
3. **Chain & Shatter:** Orbs bounce off walls, angled **Prism Splitters**, **Nova Bomb Cores**, and numbered **Crystal Blocks**. Consecutive hits escalate a pentatonic harmonic audio scale and build a Combo Multiplier.
4. **Collect & Draft:** Orbs collect `+1 Orb` rings. Every **4 waves**, the player drafts **1 of 3 stackable Roguelite Synergies** (*Chain Lightning*, *Nova Resonance*, *Plasma Core*, *Prism Volley*, *Cryo Field*, *Ricochet Split*).
5. **Descend & Survive:** Remaining blocks drop 1 row each turn; a new wave spawns at the top. Reaching the bottom danger row triggers **Emergency Push-Back Revive** (1× per run via optional Rewarded Ad) or **Game Over**.

## 2. Difficulty Curve & Fairness Rules
- **Grid:** 7 columns × 9 playable rows (Row 0 spawn buffer, Row 8 danger line).
- **Wave Block HP:** Scales smoothly as `baseHP = round(wave * (1.0 + 0.08 * floor(wave / 4)))` with occasional `2×` Elite Crystal blocks from Wave 5+.
- **Guaranteed Economy:** Every wave spawns at least one `+1 Orb` pickup node so orb count scales alongside block HP.
- **Anti-Frustration:**
  - Launch angle clamped `>= 10°` above horizontal to prevent infinite sideways bounce loops.
  - Instant **`2×` Speed / `RECALL`** button while orbs are airborne.
  - Hard 12-second safety recall if any lone orb bounces endlessly.

## 3. Monetisation & Telemetry Blueprint
- **Rewarded #1 (Revive):** Clears bottom 3 rows on first danger breach per run (high emotion, non-punishing).
- **Rewarded #2 (Reroll Perks):** Refreshes the 3-card Roguelite Synergy draft.
- **Interstitial:** Only on Game Over → Play Again after Wave 5+, capped at ≥120s cooldown and suppressed after any Rewarded Ad.
- **Events Logged:** `session_start`, `run_start`, `wave_reached`, `perk_selected`, `ad_offer_shown`, `ad_rewarded_completed`, `run_end`.
