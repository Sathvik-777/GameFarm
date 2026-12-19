"""Unit tests for Project GF Quota-Aware Development Supervisor."""

from __future__ import annotations

import json
import tempfile
import unittest
from pathlib import Path

from GameFactory.Supervisor.queue_manager import QuotaAwareSupervisor, TaskQueueStore
from GameFactory.Supervisor.quota import check_model_group_ready, parse_agy_usage_json
from GameFactory.Supervisor.router import route_prompt

SAMPLE_AGY_USAGE_JSON = json.dumps(
    {
        "command": {
            "name": "usage",
            "status": "SUCCESS",
            "data": {
                "groups": [
                    {
                        "id": "gemini-flash-pro",
                        "description": "Gemini models group",
                        "buckets": [
                            {
                                "id": "5-hour",
                                "remaining_fraction": 0.85,
                                "reset_time": "2026-12-19T18:00:00Z",
                            },
                            {
                                "id": "weekly",
                                "remaining_fraction": 0.92,
                                "reset_time": "2026-12-23T00:00:00Z",
                            },
                        ],
                    },
                    {
                        "id": "claude-models",
                        "description": "Anthropic Claude models",
                        "buckets": [
                            {
                                "id": "5-hour",
                                "remaining_fraction": 0.04,
                                "reset_time": "2026-12-19T19:30:00Z",
                            },
                            {
                                "id": "weekly",
                                "remaining_fraction": 0.50,
                                "reset_time": "1970-01-01T00:00:00Z",
                            },
                        ],
                    },
                ]
            },
        },
        "duration_seconds": 0.42,
    }
)


SAMPLE_LIVE_AGY_161_JSON = json.dumps(
    {
        "conversation_id": "",
        "status": "SUCCESS",
        "command": {
            "name": "usage",
            "data": {
                "groups": [
                    {
                        "name": "Gemini Models",
                        "description": "Models within this group: Gemini Neon, Gemini Carbon, Gemini Helium, Gemini Hydrogen",
                        "buckets": [
                            {
                                "id": "gemini-weekly",
                                "window": "weekly",
                                "remaining_fraction": 0.9569,
                                "reset_time": "2026-12-26T17:04:34Z",
                            },
                            {
                                "id": "gemini-5h",
                                "window": "5h",
                                "remaining_fraction": 0.8278,
                                "reset_time": "2026-12-19T22:04:34Z",
                            },
                        ],
                    },
                    {
                        "name": "Claude and GPT models",
                        "description": "Models within this group: Claude Opus 5.5, Claude Sonnet 5.5",
                        "buckets": [
                            {"id": "3p-weekly", "window": "weekly", "remaining_fraction": 1},
                            {"id": "3p-5h", "window": "5h", "remaining_fraction": 1},
                        ],
                    },
                ]
            },
        },
    }
)


class TestQuotaSupervisor(unittest.TestCase):
    def test_parse_live_agy_161_payload(self) -> None:
        snap = parse_agy_usage_json(SAMPLE_LIVE_AGY_161_JSON)
        self.assertEqual(snap.status, "SUCCESS")
        self.assertEqual(len(snap.groups), 2)
        g_ok = check_model_group_ready(snap, "Gemini Models")
        self.assertTrue(g_ok.allowed)
        c_ok = check_model_group_ready(snap, "Claude")
        self.assertTrue(c_ok.allowed)
        claude = snap.find_group("Claude")
        assert claude is not None
        self.assertIsNone(claude.get_bucket("3p-5h").reset_time)
    def test_parse_agy_usage_json_extracts_groups_and_epoch_sentinel(self) -> None:
        snap = parse_agy_usage_json(SAMPLE_AGY_USAGE_JSON)
        self.assertEqual(snap.status, "SUCCESS")
        self.assertEqual(len(snap.groups), 2)

        gemini = snap.find_group("gemini")
        self.assertIsNotNone(gemini)
        assert gemini is not None
        self.assertEqual(gemini.get_bucket("5-hour").remaining_percent, 85.0)
        self.assertIsNotNone(gemini.get_bucket("5-hour").reset_time)

        claude = snap.find_group("claude")
        self.assertIsNotNone(claude)
        assert claude is not None
        # 1970-01-01 sentinel must normalize to None
        self.assertIsNone(claude.get_bucket("weekly").reset_time)

    def test_check_model_group_allows_healthy_and_pauses_low_reserve(self) -> None:
        snap = parse_agy_usage_json(SAMPLE_AGY_USAGE_JSON)
        ok = check_model_group_ready(snap, "gemini", min_5h_fraction=0.15, min_weekly_fraction=0.10)
        self.assertTrue(ok.allowed)

        blocked = check_model_group_ready(snap, "claude", min_5h_fraction=0.15, min_weekly_fraction=0.10)
        self.assertFalse(blocked.allowed)
        self.assertEqual(blocked.blocking_bucket, "5-hour")
        self.assertIsNotNone(blocked.earliest_reset_utc)

    def test_supervisor_pauses_task_on_exhausted_group_and_persists_state(self) -> None:
        snap = parse_agy_usage_json(SAMPLE_AGY_USAGE_JSON)
        with tempfile.TemporaryDirectory() as tmp:
            state_path = Path(tmp) / "tasks.json"
            store = TaskQueueStore(state_path)
            task = store.enqueue(
                title="Run Claude QA audit",
                prompt="Audit Game-001",
                model="claude-sonnet-5.5",
                model_group="claude",
            )
            sup = QuotaAwareSupervisor(
                store=store,
                workspace_root=Path(tmp),
                quota_provider=lambda: snap,
            )
            res = sup.step(dry_run=True)
            self.assertEqual(res["action"], "PAUSED_QUOTA")
            self.assertEqual(res["task_id"], task.id)
            self.assertEqual(res["wait_until_utc"], "2026-12-19T19:30:00Z")

            reloaded = store.load()
            self.assertEqual(reloaded[0].status, "PAUSED_QUOTA")

    def test_supervisor_dry_run_ready_for_healthy_group(self) -> None:
        snap = parse_agy_usage_json(SAMPLE_AGY_USAGE_JSON)
        with tempfile.TemporaryDirectory() as tmp:
            state_path = Path(tmp) / "tasks.json"
            store = TaskQueueStore(state_path)
            store.enqueue(
                title="Generate unit tests",
                prompt="Write C# tests",
                model="gemini-carbon-medium",
                model_group="gemini",
            )
            sup = QuotaAwareSupervisor(
                store=store,
                workspace_root=Path(tmp),
                quota_provider=lambda: snap,
            )
            res = sup.step(dry_run=True)
            self.assertEqual(res["action"], "DRY_RUN_READY")

    def test_dynamic_router_classifies_all_tiers(self) -> None:
        snap = parse_agy_usage_json(SAMPLE_LIVE_AGY_161_JSON)

        r_docs = route_prompt("Update README.md with setup instructions", snap)
        self.assertEqual(r_docs.model_id, "gemini-4-hydrogen-medium")

        r_code = route_prompt("Implement the BallSpawner MonoBehaviour in C#", snap)
        self.assertEqual(r_code.model_id, "gemini-4-carbon-medium")

        r_arch = route_prompt("Design the monetization strategy and GDD for Game-002", snap)
        self.assertEqual(r_arch.model_id, "gemini-4-neon-high")

        r_orch = route_prompt("Orchestrate the end-to-end build pipeline for Game-001", snap)
        self.assertEqual(r_orch.model_id, "gemini-pro-orchestrator-neon")

        r_qa = route_prompt("Audit Game-001 scripts for GC allocations and memory leaks", snap)
        self.assertEqual(r_qa.model_id, "claude-sonnet-5-5-medium")

        r_deadlock = route_prompt("Investigate this physics thread deadlock root cause", snap)
        self.assertEqual(r_deadlock.model_id, "claude-opus-5-5-high")

    def test_dynamic_router_fails_over_when_gemini_is_exhausted(self) -> None:
        low_gemini_json = json.dumps(
            {
                "status": "SUCCESS",
                "command": {
                    "name": "usage",
                    "data": {
                        "groups": [
                            {
                                "name": "Gemini Models",
                                "buckets": [
                                    {"id": "gemini-5h", "window": "5h", "remaining_fraction": 0.05},
                                    {"id": "gemini-weekly", "window": "weekly", "remaining_fraction": 0.80},
                                ],
                            },
                            {
                                "name": "Claude and GPT models",
                                "buckets": [
                                    {"id": "3p-5h", "window": "5h", "remaining_fraction": 1.0},
                                    {"id": "3p-weekly", "window": "weekly", "remaining_fraction": 1.0},
                                ],
                            },
                        ]
                    },
                },
            }
        )
        snap = parse_agy_usage_json(low_gemini_json)
        res = route_prompt("Implement the TouchAimController script in Unity C#", snap)
        self.assertTrue(res.allowed)
        self.assertTrue(res.used_fallback)
        self.assertEqual(res.model_id, "claude-sonnet-5-5-medium")


if __name__ == "__main__":
    unittest.main()
