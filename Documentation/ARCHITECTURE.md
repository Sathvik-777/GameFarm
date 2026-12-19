# Project GF — System Architecture

## 1. Design Philosophy
Project GF is engineered as a **lean, three-layer AI game production system** optimized for ₹0 AI operating overhead during the 3-month Google AI Pro window, maximum determinism, and seamless session recovery across quota windows.

```text
┌─────────────────────────────────────────────────────────────────────────┐
│ LAYER 1: ANTIGRAVITY SPECIALIST LAYER (Native Skills + Subagents)       │
│  • Root Rules: AGENTS.md (auto-loaded)                                  │
│  • Progressive Skills (.agents/skills/*): Game Designer, Unity Dev,     │
│    Asset Pipeline, QA Reviewer, Analytics/Monetisation, Marketing/UA    │
│  • Model Routing: Neon High / Carbon / Hydrogen / Claude Sonnet QA      │
└───────────────────────────────────┬─────────────────────────────────────┘
                                    │ Dispatches bounded tasks / verifies
┌───────────────────────────────────▼─────────────────────────────────────┐
│ LAYER 2: PYTHON QUOTA-AWARE SUPERVISOR (GameFactory/Supervisor/)        │
│  • Quota Probe: `agy usage --json` (5-hour & weekly buckets)            │
│  • Task Queue & Checkpoints: GameFactory/state/tasks.json + Git         │
│  • Safe Gate: Pauses below reserve fraction; sleeps until `reset_time`  │
│  • Recovery Ledger: PROJECT_STATE.md                                    │
└───────────────────────────────────┬─────────────────────────────────────┘
                                    │ Builds & tests games
┌───────────────────────────────────▼─────────────────────────────────────┐
│ LAYER 3: GAME PRODUCTION & SHARED PACKAGE LAYER                         │
│  • Rapid Validation: Games/Game-001-Prototype/ (HTML5 9:16 + WebAudio)  │
│  • Native Production: Games/Game-001/ (Unity 6 LTS + Android SDK/NDK)   │
│  • Headless CLI: Unity -batchmode (Scene build, EditMode tests, .aab)   │
│  • Deferred Reuse: Shared/Packages/com.projectgf.core (UPM local pkg)   │
└─────────────────────────────────────────────────────────────────────────┘
```

---

## 2. Layer Details

### Layer 1 — Specialist Roles as Antigravity Skills
Rather than building 7 heavy standalone Python LLM microservices (which would require separate paid API keys and complex IPC), each proposed studio role lives as a modular **Antigravity Skill** under `.agents/skills/<role>/SKILL.md`.
* **Progressive Disclosure:** Skills consume near-zero context tokens until activated.
* **Subagent Isolation:** Research, code reviews, and browser playtesting run in isolated subagents so the main session context stays clean.

### Layer 2 — Python Quota-Aware Supervisor (`GameFactory/Supervisor/`)
Antigravity does not expose an API to freeze an active mid-turn IDE conversation. Instead, our Python 3.11 Supervisor controls an **external checkpointed task queue**:
1. Queries `agy usage --json` to read each model group's `5-hour` and `weekly` `remaining_fraction` and `reset_time`.
2. Checks whether the target model group meets a configurable safety reserve (default `>= 0.15` so interactive founder quota is never starved).
3. If available, verifies Git status, launches the bounded task (`agy -p` / `agentapi`), runs deterministic verification (pytest / Unity CLI test runner), and commits the checkpoint.
4. If exhausted, persists queue state to `GameFactory/state/tasks.json` + `PROJECT_STATE.md` and waits cleanly until `reset_time`. Never enables paid overages.

### Layer 3 — Unity & Android Pipeline (For Python/Java Engineers)
* **GameObject + Component = Composition over Inheritance:** A `Scene` holds a tree of `GameObject` nodes. Each behavior is a C# class inheriting from `MonoBehaviour` (`Awake`, `Start`, `Update`, `FixedUpdate`). A `Prefab` is a serialized reusable template of GameObjects + Components.
* **Code-Driven Scene Generation:** `Assets/Scripts/Editor/` scripts construct Scenes, Canvas UI, Prefabs, and Android `PlayerSettings` via `UnityEditor` APIs so builds are 100% reproducible in Git and runnable headlessly via CLI.
* **Local UPM Shared Packages (`Shared/Packages/`):** Once `Game-001` proves out reusable systems (AdMob wrapper, Firebase analytics wrapper, audio manager, safe-area UI), we move them into `Shared/Packages/com.projectgf.core/` with a `package.json` and reference them from `Games/Game-002/Packages/manifest.json` via `"file:../../../Shared/Packages/com.projectgf.core"`.
