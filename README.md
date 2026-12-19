# Project GF (Game Farm)

**Project GF** is an AI-assisted, agentic Android casual-game development and publishing studio built by a solo founder.

Its goal is not to build one expensive game or to spam low-effort clones, but to engineer a **repeatable, low-cost game-production pipeline**:

> **TEST CONCEPTS → PROTOTYPE → VALIDATE → DEVELOP → PUBLISH → MEASURE → SCALE**

---

## Directory Structure

```text
C:\Project-GF\
├── .agents/                # Antigravity workspace rules & on-demand specialist skills
│   ├── rules/
│   └── skills/
├── GameFactory/            # Python quota-aware task supervisor, workflows & evaluators
│   ├── Supervisor/
│   ├── Workflows/
│   ├── Evaluation/
│   └── state/
├── Games/                  # Self-contained game prototypes & Unity Android projects
│   ├── Game-001-Prototype/ # Fast HTML5/Canvas 9:16 proof-of-fun prototype
│   └── Game-001/           # Native Unity 6 LTS Android project (post-validation)
├── Shared/                 # Reusable UPM packages (extracted after Game-001), assets, tools
│   ├── Packages/
│   ├── Assets/
│   ├── Templates/
│   └── Tools/
├── Documentation/          # Architecture, 30-day roadmap, Architecture Decision Records
│   ├── ARCHITECTURE.md
│   ├── ROADMAP.md
│   └── DECISIONS.md
├── Tests/                  # Python automated tests for GameFactory tooling
├── AGENTS.md               # Auto-loaded Antigravity operational rules
├── PROJECT_STATE.md        # Live milestone & session-recovery ledger
└── .gitignore
```

---

## Core Documents

* **[AGENTS.md](AGENTS.md)** — Operational rules, safety gates, model routing, and Unity conventions (auto-loaded by Antigravity).
* **[PROJECT_STATE.md](PROJECT_STATE.md)** — Current milestone, active blockers, completed work, and next recommended action for seamless recovery after quota resets or model switches.
* **[Documentation/ARCHITECTURE.md](Documentation/ARCHITECTURE.md)** — Three-layer system architecture, quota supervisor design, and Unity-for-Python-engineers guide.
* **[Documentation/ROADMAP.md](Documentation/ROADMAP.md)** — First 30-day experiment schedule and Google Play release readiness plan.
* **[Documentation/DECISIONS.md](Documentation/DECISIONS.md)** — Architecture Decision Records (ADRs) documenting major technical trade-offs.

---

## Financial & Safety Guardrails

* **Experimental Budget Cap:** ₹25,000 total (AI access covered ₹0 for 3 months via Google AI Pro; AdMob/Unity Personal ₹0 upfront; Play Console ~₹2,100; marketing reserve ₹15,000).
* **Strict Human Approval:** Spending, publishing, account creation, paid APIs, marketing campaigns, and destructive deletions always require explicit founder approval.
