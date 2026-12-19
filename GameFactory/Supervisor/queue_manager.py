"""Atomic JSON task queue and checkpoint-safe supervisor runner."""

from __future__ import annotations

import json
import os
import subprocess
import uuid
from dataclasses import asdict, dataclass
from datetime import datetime, timezone
from pathlib import Path
from typing import Callable, Optional

from .quota import QuotaDecision, QuotaSnapshot, check_model_group_ready, fetch_live_quota


def _utc_now_iso() -> str:
    return datetime.now(timezone.utc).replace(microsecond=0).isoformat().replace("+00:00", "Z")


@dataclass
class TaskItem:
    id: str
    title: str
    prompt: str
    model: str
    model_group: str
    status: str = "PENDING"  # PENDING | RUNNING | PAUSED_QUOTA | DONE | FAILED
    retries: int = 0
    max_retries: int = 2
    checkpoint_commit: Optional[str] = None
    last_error: Optional[str] = None
    wait_until_utc: Optional[str] = None
    created_utc: str = ""
    updated_utc: str = ""

    def __post_init__(self) -> None:
        now = _utc_now_iso()
        if not self.created_utc:
            self.created_utc = now
        if not self.updated_utc:
            self.updated_utc = now


class TaskQueueStore:
    """Crash-safe JSON store for Project GF queued development tasks."""

    def __init__(self, state_file: Path) -> None:
        self.state_file = state_file

    def load(self) -> list[TaskItem]:
        if not self.state_file.exists():
            return []
        data = json.loads(self.state_file.read_text(encoding="utf-8"))
        tasks = data.get("tasks", [])
        return [TaskItem(**item) for item in tasks]

    def save(self, tasks: list[TaskItem]) -> None:
        self.state_file.parent.mkdir(parents=True, exist_ok=True)
        payload = {
            "schema_version": 1,
            "updated_utc": _utc_now_iso(),
            "tasks": [asdict(t) for t in tasks],
        }
        tmp_path = self.state_file.with_suffix(".json.tmp")
        tmp_path.write_text(json.dumps(payload, indent=2) + "\n", encoding="utf-8")
        os.replace(tmp_path, self.state_file)

    def enqueue(
        self,
        title: str,
        prompt: str,
        model: str = "gemini-carbon-medium",
        model_group: str = "gemini",
        max_retries: int = 2,
    ) -> TaskItem:
        tasks = self.load()
        item = TaskItem(
            id=f"task-{uuid.uuid4().hex[:8]}",
            title=title,
            prompt=prompt,
            model=model,
            model_group=model_group,
            max_retries=max_retries,
        )
        tasks.append(item)
        self.save(tasks)
        return item


class QuotaAwareSupervisor:
    """Dispatches checkpointed tasks only when Antigravity quota reserves are healthy."""

    def __init__(
        self,
        store: TaskQueueStore,
        workspace_root: Path,
        agy_executable: str = "agy",
        min_5h_fraction: float = 0.15,
        min_weekly_fraction: float = 0.10,
        quota_provider: Optional[Callable[[], QuotaSnapshot]] = None,
    ) -> None:
        self.store = store
        self.workspace_root = workspace_root
        self.agy_executable = agy_executable
        self.min_5h_fraction = min_5h_fraction
        self.min_weekly_fraction = min_weekly_fraction
        self._quota_provider = quota_provider or (lambda: fetch_live_quota(agy_executable))

    def _get_git_head(self) -> Optional[str]:
        try:
            proc = subprocess.run(
                ["git", "rev-parse", "--short", "HEAD"],
                cwd=str(self.workspace_root),
                capture_output=True,
                text=True,
                timeout=10,
                check=False,
            )
            if proc.returncode == 0:
                return proc.stdout.strip()
        except OSError:
            return None
        return None

    def step(self, dry_run: bool = True) -> dict[str, object]:
        """Evaluate the next eligible task against live quota; run only if allowed."""
        tasks = self.store.load()
        target = next((t for t in tasks if t.status in ("PENDING", "PAUSED_QUOTA")), None)
        if target is None:
            return {"action": "IDLE", "message": "No pending tasks in queue."}

        snapshot = self._quota_provider()
        decision: QuotaDecision = check_model_group_ready(
            snapshot=snapshot,
            group_id=target.model_group,
            min_5h_fraction=self.min_5h_fraction,
            min_weekly_fraction=self.min_weekly_fraction,
        )

        if not decision.allowed:
            target.status = "PAUSED_QUOTA"
            target.last_error = decision.reason
            target.wait_until_utc = (
                decision.earliest_reset_utc.isoformat().replace("+00:00", "Z")
                if decision.earliest_reset_utc
                else None
            )
            target.updated_utc = _utc_now_iso()
            self.store.save(tasks)
            return {
                "action": "PAUSED_QUOTA",
                "task_id": target.id,
                "reason": decision.reason,
                "wait_until_utc": target.wait_until_utc,
            }

        if dry_run:
            return {
                "action": "DRY_RUN_READY",
                "task_id": target.id,
                "title": target.title,
                "model": target.model,
                "reason": decision.reason,
            }

        target.status = "RUNNING"
        target.checkpoint_commit = self._get_git_head()
        target.wait_until_utc = None
        target.updated_utc = _utc_now_iso()
        self.store.save(tasks)

        proc = subprocess.run(
            [self.agy_executable, "-p", target.prompt, "--model", target.model],
            cwd=str(self.workspace_root),
            capture_output=True,
            text=True,
            check=False,
        )
        if proc.returncode == 0:
            target.status = "DONE"
            target.last_error = None
        else:
            target.retries += 1
            target.last_error = (proc.stderr or proc.stdout or f"Exit code {proc.returncode}").strip()[:500]
            target.status = "FAILED" if target.retries > target.max_retries else "PENDING"

        target.updated_utc = _utc_now_iso()
        self.store.save(tasks)
        return {
            "action": target.status,
            "task_id": target.id,
            "checkpoint_commit": target.checkpoint_commit,
            "last_error": target.last_error,
        }
