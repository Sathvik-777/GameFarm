# Project GF — Live Project State (`PROJECT_STATE.md`)

*Last Updated: 2026-12-19 | Purpose: Enables seamless session recovery across quota resets, restarts, or model switches.*

---

## 1. Current Phase
**Week 1 — Foundation, Quota Supervisor & Concept Validation** *(Ahead of schedule)*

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

## 3. Pending Tasks
1. **Founder Playtest of *Prism Ricochet* Prototype:** Confirm whether the core mechanic feels fun enough to promote to native Unity 6 (`Games/Game-001/`) or adjust feel/mechanics first.
2. **Unity 6 LTS Editor + Android Build Support Setup (One-Time Founder Login):** Open **Unity Hub** from Start Menu, sign in with free Unity Personal account, and install **Unity 6 LTS** with the **Android Build Support** (OpenJDK + Android SDK & NDK Tools) module checked.
3. **Add `agy` & `git` to New Terminals:** Restart terminal sessions (or add `C:\Users\HP\AppData\Local\agy\bin` to User `PATH` if not added automatically).
4. **Build Native `Games/Game-001/` in Unity 6 LTS:** Port *Prism Ricochet* using code-first `Editor/` scene bootstrappers, headless EditMode tests, and CLI `.apk` build.
5. **Google Play Console Registration (Founder Spending Gate — ~₹2,100):** Approve when ready to start identity verification and line up 12 closed testers.

## 4. Known Issues / Caveats
- None blocking. `agy.exe` auto-resolution is built into `GameFactory/Supervisor/quota.py` even when `C:\Users\HP\AppData\Local\agy\bin` is not yet in `PATH`.

## 5. Next Recommended Action
Playtest **Prism Ricochet** (via the standalone Antigravity side-pane preview or `Games/Game-001-Prototype/index.html`) and share thumb-feel feedback, while installing **Unity 6 LTS + Android Build Support** inside Unity Hub so we can immediately build the native Android `.apk`.
