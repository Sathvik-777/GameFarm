# Project GF — First 30-Day Experiment Roadmap

**Objective:** Validate whether Project GF's AI-assisted pipeline can take **one genuinely enjoyable casual Android game (`Game-001`)** from concept to playable build, telemetry/AdMob readiness, and Google Play Closed Testing while proving reusable infrastructure.

---

## Week 1 — Foundation, Quota Supervisor & Concept Validation
- [x] Audit local environment, workspace root (`C:\Project-GF`), and Antigravity CLI/quota interfaces.
- [ ] Install Git, `agy` CLI, and Unity Hub (+ Unity 6 LTS with Android Build Support).
- [ ] Scaffold `C:\Project-GF`, `.agents/skills/`, foundational docs, and initialize Git.
- [ ] Verify live `agy usage --json` schema and build Phase-1 Python Quota Supervisor (`GameFactory/Supervisor/`).
- [ ] Research & score 3 high-retention casual Android game concepts.
- [ ] Build & playtest a 9:16 interactive Proof-of-Fun HTML5 prototype of Concept #1 before writing Unity code.
- [ ] *(Founder Decision Gate)* Approve Google Play Console registration (~₹2,100) early so identity verification & 14-day closed testing do not bottleneck Week 4.

## Week 2 — `Game-001` Native Unity Core Build
- [ ] Initialize `Games/Game-001/` in Unity 6 LTS (`Force Text`, `Visible Meta Files`, Portrait 9:16, IL2CPP ARM64, Target API 35+).
- [ ] Port validated prototype mechanics into clean C# runtime + Editor scene-bootstrapper scripts.
- [ ] Generate & integrate ₹0 visual assets (Nano Banana + Python sprite tooling) and procedural `.wav` SFX.
- [ ] Write automated Unity EditMode unit tests + headless Android `.apk` build script.
- [ ] Playtest native `.apk` on a physical Android phone; tune touch responsiveness and difficulty curve.

## Week 3 — Polish, Telemetry, AdMob & Store Prep
- [ ] Add juice & retention polish: onboarding tutorial (first 15 seconds), daily challenge / streak or milestone loop, haptics, pause/mute settings.
- [ ] Integrate Firebase Analytics (session duration, level/wave drop-off, ad impressions, Day-1/Day-7 cohorts).
- [ ] Integrate Google AdMob SDK using **official test Ad Unit IDs** first (Rewarded revive/bonus + natural interstitial pacing + UMP consent flow).
- [ ] Generate Play Store assets (512×512 icon, 1024×500 feature graphic, phone screenshots), Privacy Policy, and Data Safety draft.
- [ ] Begin Google Play **Closed Testing** (requires **12+ opted-in testers continuously for 14 days** for new personal developer accounts).

## Week 4 — Evaluation, Hardening & Reuse Assessment
- [ ] Collect real player feedback, crash logs, and retention drop-off data from Closed Testing.
- [ ] Run independent **Claude Sonnet 5.5** QA & mobile performance audit; fix top issues.
- [ ] Evaluate production-access readiness once the 14-day Closed Test requirement completes.
- [ ] Extract proven modules (AdMob wrapper, Analytics wrapper, Audio/Save managers, Build CLI) into `Shared/Packages/com.projectgf.core/` only if validated.
- [ ] Go / No-Go review: decide whether to invest initial marketing test budget (up to ₹15,000, founder-approved) or pivot to `Game-002`.
