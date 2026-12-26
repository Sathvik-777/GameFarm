# Project GF — Live Project State (`PROJECT_STATE.md`)

*Last Updated: 2026-12-26 | Purpose: Enables seamless session recovery across quota resets, restarts, or model switches.*

---

## 1. Current Phase
**Week 2/3 — `Game-001` On-Device Playtest & `Game-002` (*Lanternbound*) Story Prototype** *(Playable HTML5 vertical slice ready for founder playtest before Unity 6 port)*

## 2. Completed Work
- [x] **Workspace & Environment Audit:** Verified Windows 11 (`C:\` 365.6 GB free), Python `3.11.9`, VS Code, Antigravity Desktop App + `agentapi.bat`.
- [x] **Core Tooling Installed (Founder-Approved):**
  - **Git for Windows** `2.56.1.windows.2` (`C:\Program Files\Git\cmd\git.exe`)
  - **Antigravity CLI (`agy.exe`)** `1.6.1` (`C:\Users\HP\AppData\Local\agy\bin\agy.exe`)
  - **Unity Hub** `4.0.3` (`C:\Users\HP\AppData\Local\Microsoft\WindowsApps\unityhub.exe`)
- [x] **Live Quota Verification (`agy usage --json`):**
  - Verified live `agy 1.6.1` schema (`status` at root, `groups[].name`, `buckets[].window`).
  - Observed active groups on Google AI Pro account: **`Gemini Models`** (`gemini-5h`, `gemini-weekly`) and **`Claude and GPT models`** (`3p-5h`, `3p-weekly`).
- [x] **Workspace & Architecture Scaffolded (`C:\Project-GF`):**
  - Core docs: `README.md`, `AGENTS.md`, `PROJECT_STATE.md`, `.gitignore`, `Documentation/{ARCHITECTURE,ROADMAP,DECISIONS,CONCEPT_SCORECARD}.md`.
  - Antigravity progressive-disclosure specialist skills under `.agents/skills/` (6 roles: `game-designer`, `unity-developer`, `qa-reviewer`, `analytics-monetisation`, `asset-pipeline`, `marketing-ua`).
- [x] **Phase-1 Python Quota-Aware Supervisor & Dynamic Model Router (`GameFactory/Supervisor/`):**
  - Implemented `quota.py`, `queue_manager.py`, `router.py`, `cli.py`, and `gf-ask.cmd` + `Tests/test_supervisor.py` (7/7 unit tests passing; verified live against `agy usage --json` and `agy models`).
- [x] **Mandatory Git Tracking Rule Enforced & GitHub Remote Live:** Added `.agents/rules/git-discipline.md`, updated `AGENTS.md`, linked `origin` to `https://github.com/Sathvik-777/GameFarm.git`, and verified browser-authenticated push to `origin/main` via Windows Credential Manager.
- [x] **Market Research & `Game-001` Concept Selection:**
  - Researched 2025–2026 Android casual retention, AdMob IAA eCPM/ARPDAU, and 2026 Google Play rules (API 36, 16 KB page alignment, 12-tester/14-day Closed Test, Firebase Hosting `app-ads.txt`, UMP consent).
  - Scored 3 concepts; selected **Concept #1: *PRISM RICOCHET*** (93/100 — One-Thumb Trajectory Brick-Breaker × Roguelite Synergy Draft).
- [x] **Playable 9:16 Proof-of-Fun Prototype (`Games/Game-001-Prototype/`):**
  - Built self-contained 60 FPS HTML5 Canvas + procedural pentatonic WebAudio prototype with predictive multi-bounce aiming, Nova/Splitter crystals, 6 stackable Roguelite perks, simulated AdMob Rewarded UX (Revive + Reroll), and live Firebase/AdMob mock telemetry drawer.
- [x] **Unity 6 (`6000.7.1f1`) Android Build Support Installed (Founder-Approved):** All 11 modules via Unity CLI (`Shared/Tools/install-android-support.ps1`): Android Build Support, OpenJDK 17, NDK r27c, CMake 3.22.1, SDK Build Tools 36.0.0, Platform Tools 37.0.1, SDK Platforms 34/36/37, Command Line Tools 21.0.
  - Unity CLI lives at `C:\Users\HP\AppData\Local\Packages\UnityTechnologies.UnityHub_2vrhnee42bhxm\LocalCache\Local\Unity\bin\unity.exe` (Hub `-- --headless` commands are deprecated).
- [x] **Native `Games/Game-001/` (Prism Ricochet) Scaffolded & Built:**
  - Pure C# zero-allocation `ArenaSimulation` (pooled blocks/orbs/FX, sub-stepped physics, 6 synergies, revive, draft) + `PrismGameController` presentation, procedural sprites & PCM audio, `SafeAreaFitter`, `IAdService` (Google test IDs only) / `IAnalyticsService` mocks.
  - Code-first `PrismRicochetSceneBootstrapper` generates `MainScene.unity` + PlayerSettings (Force Text, Visible Meta, portrait, `com.projectgf.prismricochet`, Min API 26 / Target API 36, IL2CPP ARM64).
  - **EditMode tests: 8/8 passing** (headless). **Debug APK built:** `Games/Game-001/Builds/Android/PrismRicochet.apk` (~15.5 MB, git-ignored; rebuild with `Shared/Tools/build-game-001.ps1 -Action Apk`).
  - **Playtest Passed (V1):** Founder tested on device and approved V1 gameplay.
- [x] **Game-001 Playable Ad Created (`Games/Game-001/Marketing/PlayableAd/`):**
  - Built single-file, zero-external-request HTML5 Playable Ad (`prism-ricochet-playable-ad.html`) with 1-second animated tutorial hand, curated 3-shot Nova/Splitter chain-reaction board, 2-card Roguelite Power Draft, End Card CTA, and multi-network CTA bridge (`ExitApi.exit`, `mraid.open`, `FbPlayableAd.onCTAClick`, `dapi.openStoreUrl`).
- [x] **`Game-002` (*Lanternbound*) Concept Selection, Story Bible & Playable HTML5 Prototype (`Games/Game-002-Prototype/`):**
  - Pitched 3 original portrait Adventure RPG concepts (*Lanternbound* 94/100, *Clockwork Courier* 89/100, *Tidebreaker's Oath* 86/100); founder delegated selection → chose **Concept #1: *LANTERNBOUND***.
  - Wrote Story Bible & GDD (`Games/Game-002-Prototype/GDD.md`) covering Chapter I (*The Bottled Dawn*), 5 interconnected rooms, 3 branching NPCs, Flame-Stance combat, 5 Lenses, 3 Charms, 3 Endings, and AdMob/Firebase hooks.
  - Built self-contained 60 FPS HTML5 Canvas + procedural WebAudio vertical slice (`Games/Game-002-Prototype/index.html`) with dynamic lantern light-in-fog rendering, tap/drag/WASD exploration, branching dialogue with mechanical consequences, quests, inventory/gear, 2-phase Glass Warden boss fight, simulated Rewarded Ads, and live mock telemetry drawer.

## 3. Pending Tasks
1. **Founder Playtest of `Game-002` Prototype (`Games/Game-002-Prototype/index.html`):** Play through Chapter I (*Lanternbound*) in browser and approve (or request story/combat tweaks) before porting to native Unity 6 (`Games/Game-002/`).
2. **Founder On-Device Playtest of `PrismRicochet.apk`:** Sideload onto an Android phone (USB + `adb install`, or copy file and allow "Install unknown apps"); report touch feel, readability, orb speed, and difficulty.
2. **Tune & Polish (Week 2/3):** Adjust feel from playtest feedback; add onboarding, haptics, pause/settings; replace mock services with Firebase Analytics + AdMob SDK (test IDs) + UMP consent.
3. **Add `git` to PATH for agent terminals:** `git` is not on PATH in agent shells; use `C:\Program Files\Git\cmd\git.exe` until a terminal restart picks it up.
4. **Google Play Console Registration (Founder Spending Gate — ~₹2,100):** Approve when ready to start identity verification and line up 12 closed testers.

## 4. Known Issues / Caveats
- Only one Unity instance may open `Games/Game-001` at a time: close the Unity Editor before running `build-game-001.ps1` (headless runs hold the project lock).
- Unity warns that the Built-in Render Pipeline is deprecated in Unity 6.x; it still builds fine. Revisit URP migration only if needed (record in `DECISIONS.md` first).
- None blocking. `agy.exe` auto-resolution is built into `GameFactory/Supervisor/quota.py` even when `C:\Users\HP\AppData\Local\agy\bin` is not yet in `PATH`.

## 5. Next Recommended Action
Playtest `Games/Game-002-Prototype/index.html` (*Lanternbound* Chapter I) in your browser and approve it to trigger Step 3 (native Unity 6 Android port in `Games/Game-002/` with EditMode tests and headless APK build).
