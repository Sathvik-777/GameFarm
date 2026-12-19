"""Prompt- and quota-aware dynamic model router for Project GF (`agy` CLI).

Classifies an incoming prompt by task complexity and specialty, verifies live
quota health across the Gemini and Claude pools (via `agy usage --json`), and
selects the most cost-effective verified `agy` model ID — automatically failing
over to a healthy pool when a primary bucket falls below safety reserves.
"""

from __future__ import annotations

import re
from dataclasses import dataclass
from typing import Optional

from .quota import QuotaSnapshot, check_model_group_ready

# Verified `agy models` IDs from the founder's live Google AI Pro account.
MODEL_CATALOG: dict[str, dict[str, str]] = {
    "fast_docs": {
        "model_id": "gemini-4-hydrogen-medium",
        "display_name": "Gemini Hydrogen (Medium)",
        "group": "Gemini Models",
        "fallback_model_id": "claude-sonnet-5-5-low",
        "fallback_group": "Claude and GPT models",
    },
    "coding": {
        "model_id": "gemini-4-carbon-medium",
        "display_name": "Gemini Carbon (Medium)",
        "group": "Gemini Models",
        "fallback_model_id": "claude-sonnet-5-5-medium",
        "fallback_group": "Claude and GPT models",
    },
    "architecture": {
        "model_id": "gemini-4-neon-high",
        "display_name": "Gemini Neon (High)",
        "group": "Gemini Models",
        "fallback_model_id": "claude-sonnet-5-5-high",
        "fallback_group": "Claude and GPT models",
    },
    "orchestrate": {
        "model_id": "gemini-pro-orchestrator-neon",
        "display_name": "Orchestrator (Neon)",
        "group": "Gemini Models",
        "fallback_model_id": "gemini-4-carbon-medium",
        "fallback_group": "Gemini Models",
    },
    "qa_review": {
        "model_id": "claude-sonnet-5-5-medium",
        "display_name": "Claude Sonnet 5.5 (Medium)",
        "group": "Claude and GPT models",
        "fallback_model_id": "gemini-4-carbon-medium",
        "fallback_group": "Gemini Models",
    },
    "deep_deadlock": {
        "model_id": "claude-opus-5-5-high",
        "display_name": "Claude Opus 5.5 (High)",
        "group": "Claude and GPT models",
        "fallback_model_id": "gemini-4-neon-high",
        "fallback_group": "Gemini Models",
    },
}

_RULES: list[tuple[str, str, re.Pattern[str]]] = [
    (
        "deep_deadlock",
        "High-stakes root-cause deadlock / deep reasoning request",
        re.compile(
            r"\b(deadlock|race condition|memory corruption|deep root cause|stuck for hours|opus|unsolvable|prove mathematically)\b",
            re.IGNORECASE,
        ),
    ),
    (
        "qa_review",
        "Independent QA review, debugging, or mobile performance audit (separate Claude pool)",
        re.compile(
            r"\b(review|audit|qa|bug|debug|fix crash|null reference|gc alloc|memory leak|profile|code review|security check|test failure|stack trace)\b",
            re.IGNORECASE,
        ),
    ),
    (
        "orchestrate",
        "Multi-step end-to-end build or multi-agent pipeline orchestration",
        re.compile(
            r"\b(end[- ]to[- ]end|multi[- ]step|orchestrate|pipeline|build the entire|full workflow|automate everything|scaffold and test)\b",
            re.IGNORECASE,
        ),
    ),
    (
        "architecture",
        "System architecture, game design math, monetization strategy, or trade-off planning",
        re.compile(
            r"\b(architect|architecture|design doc|gdd|trade[- ]?off|roadmap|strategy|moneti[sz]ation|retention|economy|balance curve|state machine|adr|plan)\b",
            re.IGNORECASE,
        ),
    ),
    (
        "fast_docs",
        "Lightweight docs, summary, formatting, status check, or boilerplate task",
        re.compile(
            r"\b(readme|changelog|summarize|summary|format|rename|typo|docstring|comment|update project_state|gitignore|template|list files|status)\b",
            re.IGNORECASE,
        ),
    ),
]


@dataclass(frozen=True)
class RouteResult:
    tier: str
    model_id: str
    model_group: str
    reason: str
    used_fallback: bool = False
    quota_note: str = "Live quota not checked"
    allowed: bool = True


def classify_prompt(prompt: str) -> tuple[str, str]:
    """Classify a prompt into a Project GF routing tier and human-readable reason."""
    cleaned = prompt.strip()
    for tier, reason, pattern in _RULES:
        if pattern.search(cleaned):
            return tier, reason
    # Long multi-paragraph prompts default to architecture/planning; standard prompts to coding.
    if len(cleaned) > 700:
        return "architecture", "Long complex specification (>700 chars); routed to high-reasoning tier"
    return "coding", "General Python / Unity C# implementation task (cost-balanced default)"


def route_prompt(
    prompt: str,
    snapshot: Optional[QuotaSnapshot] = None,
    min_5h_fraction: float = 0.15,
    min_weekly_fraction: float = 0.10,
) -> RouteResult:
    """Select the best verified `agy` model ID for a prompt, respecting live quotas."""
    tier, reason = classify_prompt(prompt)
    entry = MODEL_CATALOG[tier]
    primary_model = entry["model_id"]
    primary_group = entry["group"]

    if snapshot is None:
        return RouteResult(
            tier=tier,
            model_id=primary_model,
            model_group=primary_group,
            reason=reason,
            used_fallback=False,
            quota_note="Static classification only (no live quota snapshot provided)",
            allowed=True,
        )

    primary_decision = check_model_group_ready(
        snapshot,
        primary_group,
        min_5h_fraction=min_5h_fraction,
        min_weekly_fraction=min_weekly_fraction,
    )
    if primary_decision.allowed:
        return RouteResult(
            tier=tier,
            model_id=primary_model,
            model_group=primary_group,
            reason=reason,
            used_fallback=False,
            quota_note=primary_decision.reason,
            allowed=True,
        )

    # Primary quota bucket is low: check cross-pool fallback!
    fb_model = entry["fallback_model_id"]
    fb_group = entry["fallback_group"]
    fb_decision = check_model_group_ready(
        snapshot,
        fb_group,
        min_5h_fraction=min_5h_fraction,
        min_weekly_fraction=min_weekly_fraction,
    )
    if fb_decision.allowed:
        return RouteResult(
            tier=tier,
            model_id=fb_model,
            model_group=fb_group,
            reason=f"{reason} -> auto-failover because primary pool is low",
            used_fallback=True,
            quota_note=f"Primary blocked ({primary_decision.reason}); fallback healthy ({fb_decision.reason})",
            allowed=True,
        )

    return RouteResult(
        tier=tier,
        model_id=primary_model,
        model_group=primary_group,
        reason=f"{reason} -> paused (both primary and fallback pools below reserve)",
        used_fallback=False,
        quota_note=f"Primary: {primary_decision.reason} | Fallback: {fb_decision.reason}",
        allowed=False,
    )
