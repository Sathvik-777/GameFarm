# Project GF — Architecture Decision Records (ADRs)

---

## ADR-001: Implement Specialist Roles as Antigravity Skills Before Building Standalone Agent Daemons
* **Date:** 2026-12-19
* **Status:** Accepted
* **Context:** Project GF defines 7 conceptual roles (Game Designer, Developer, Asset, QA, Analytics, Marketing, Quota Supervisor). Building 7 custom Python LLM agents from scratch would add orchestration boilerplate and risk incurring external API costs.
* **Decision:** Implement specialist roles as progressive-disclosure **Antigravity Skills** under `.agents/skills/<role>/SKILL.md` paired with native Antigravity subagents and `AGENTS.md`. Only build a standalone Python service for the **Quota-Aware Task Supervisor** (`GameFactory/Supervisor/`).
* **Trade-offs:** Minimal maintenance and ₹0 LLM overhead on Google AI Pro; can still migrate specific automated pipelines to Python scripts later once proven.

---

## ADR-002: Use `agy` CLI (`agy usage --json` / `agy -p`) Instead of `google-antigravity` Python SDK
* **Date:** 2026-12-19
* **Status:** Accepted (Pending live `agy usage --json` schema verification)
* **Context:** The founder has 3 months of promotional Google AI Pro access inside Antigravity. Official documentation shows `pip install google-antigravity` authenticates via `GEMINI_API_KEY` or Vertex AI billing rather than consumer Google AI Pro quota.
* **Decision:** Build the Python Quota Supervisor around `agy usage --json` and headless `agy -p` / `agentapi` calls so all development automation runs on the included Google AI Pro quota with zero API billing.
* **Trade-offs:** Dependent on local `agy` CLI installation and live output schema; avoids unexpected API charges completely.

---

## ADR-003: Deferred Extraction to Local Unity Package Manager (`Shared/Packages/`)
* **Date:** 2026-12-19
* **Status:** Accepted
* **Context:** Sharing C# code across multiple Unity games via copy-paste causes drift, while OS symlinks can corrupt Unity `.meta` GUID references.
* **Decision:** Build `Game-001` cleanly as a self-contained Unity 6 LTS project first. After `Game-001` validates core infrastructure (AdMob, Firebase, Save/Audio, UI), extract proven code into local UPM packages under `Shared/Packages/com.projectgf.core/`.
* **Trade-offs:** Prevents premature abstraction while ensuring a clean, Unity-native reuse path for `Game-002+`.

---

## ADR-004: Zero-Install HTML5 9:16 Proof-of-Fun Prototype Before Unity Implementation
* **Date:** 2026-12-19
* **Status:** Accepted
* **Context:** Installing Unity + Android SDK + wiring a native project takes hours before a founder can feel whether a game loop is actually fun.
* **Decision:** Validate core gameplay loop, feel ("juice"), difficulty pacing, and retention hooks via a fast 60 FPS HTML5 Canvas + WebAudio mobile-aspect prototype (`Games/Game-001-Prototype/`) before porting the winning concept into Unity 6 LTS (`Games/Game-001/`).
* **Trade-offs:** Small upfront HTML5 investment (minutes) saves days of wasted Unity work on an un-fun concept.
