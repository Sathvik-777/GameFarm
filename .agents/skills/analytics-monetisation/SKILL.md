---
name: analytics-monetisation
description: Design Firebase Analytics event schemas, Google AdMob placement/cooldown pacing, UMP GDPR consent flows, and retention/ARPDAU/LTV evaluation scripts.
---

# Project GF — Analytics & Monetisation Skill

Use this skill when designing telemetry schemas, AdMob integration, or analyzing player retention and unit economics.

## Core Standards
1. **Minimum Telemetry Event Set:** `session_start`, `run_start`, `wave_reached` (with `wave`, `orb_count`, `active_perks`), `perk_selected`, `ad_offer_shown`, `ad_rewarded_completed`, `ad_interstitial_shown`, `run_end` (`score`, `duration_sec`, `revived`).
2. **Retention-Safe Ad Pacing:**
   - Suppress Interstitials during first 2 runs / first 5 minutes.
   - Interstitials only on natural run-end transitions; enforce ≥90–120s cooldown and max 3–4/day initially.
   - Never fire an Interstitial right after a Rewarded Video.
3. **Compliance Gates:** Use official Google Test Ad Unit IDs in dev. Require founder approval before inserting production AdMob IDs, configuring Firebase Billing, or enabling paid UA.
4. **Honest Economics:** Evaluate `CPI vs LTV` using real Day-1/Day-7 retention and actual ARPDAU—never extrapolate from vanity install counts.
