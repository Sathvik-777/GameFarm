"""CLI entrypoint for Project GF Quota-Aware Development Supervisor."""

from __future__ import annotations

import argparse
import json
import sys
from pathlib import Path

from .queue_manager import QuotaAwareSupervisor, TaskQueueStore
from .quota import fetch_live_quota

DEFAULT_ROOT = Path(__file__).resolve().parents[2]
DEFAULT_STATE = DEFAULT_ROOT / "GameFactory" / "state" / "tasks.json"


def main(argv: list[str] | None = None) -> int:
    parser = argparse.ArgumentParser(description="Project GF Quota-Aware Task Supervisor")
    sub = parser.add_subparsers(dest="cmd", required=True)

    sub.add_parser("status", help="Inspect live `agy usage --json` quotas and queued tasks.")

    p_add = sub.add_parser("add", help="Enqueue a new checkpointed development task.")
    p_add.add_argument("--title", required=True)
    p_add.add_argument("--prompt", required=True)
    p_add.add_argument("--model", default="gemini-carbon-medium")
    p_add.add_argument("--group", default="gemini")

    p_step = sub.add_parser("step", help="Evaluate quota and run (or dry-run) the next task.")
    p_step.add_argument("--execute", action="store_true", help="Actually invoke `agy -p` (default is dry-run).")

    args = parser.parse_args(argv)
    store = TaskQueueStore(DEFAULT_STATE)

    if args.cmd == "status":
        try:
            snap = fetch_live_quota()
            print(f"Quota Status: {snap.status} (captured {snap.captured_utc.isoformat()})")
            for g in snap.groups:
                buckets = ", ".join(
                    f"{b.id}={b.remaining_percent:.1f}% (reset={b.reset_time.isoformat() if b.reset_time else 'n/a'})"
                    for b in g.buckets
                )
                print(f"  - [{g.id}] {g.description}: {buckets or 'no buckets'}")
        except Exception as exc:
            print(f"Quota Probe Unavailable: {exc}", file=sys.stderr)

        tasks = store.load()
        print(f"Queued Tasks: {len(tasks)}")
        for t in tasks:
            print(f"  - {t.id} [{t.status}] ({t.model_group}/{t.model}) {t.title}")
        return 0

    if args.cmd == "add":
        item = store.enqueue(
            title=args.title,
            prompt=args.prompt,
            model=args.model,
            model_group=args.group,
        )
        print(json.dumps({"enqueued": item.id, "title": item.title}, indent=2))
        return 0

    if args.cmd == "step":
        sup = QuotaAwareSupervisor(store=store, workspace_root=DEFAULT_ROOT)
        result = sup.step(dry_run=not args.execute)
        print(json.dumps(result, indent=2))
        return 0

    return 1


if __name__ == "__main__":
    raise SystemExit(main())
