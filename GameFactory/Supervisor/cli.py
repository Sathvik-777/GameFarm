"""CLI entrypoint for Project GF Quota-Aware Development Supervisor & Dynamic Model Router."""

from __future__ import annotations

import argparse
import json
import subprocess
import sys
from dataclasses import asdict
from pathlib import Path

from .queue_manager import QuotaAwareSupervisor, TaskQueueStore
from .quota import fetch_live_quota, resolve_agy_executable
from .router import route_prompt

DEFAULT_ROOT = Path(__file__).resolve().parents[2]
DEFAULT_STATE = DEFAULT_ROOT / "GameFactory" / "state" / "tasks.json"


def _try_fetch_quota():
    try:
        return fetch_live_quota()
    except Exception:
        return None


def main(argv: list[str] | None = None) -> int:
    parser = argparse.ArgumentParser(description="Project GF Quota-Aware Task Supervisor & Router")
    sub = parser.add_subparsers(dest="cmd", required=True)

    sub.add_parser("status", help="Inspect live `agy usage --json` quotas and queued tasks.")

    p_route = sub.add_parser("route", help="Choose the optimal verified model for a prompt.")
    p_route.add_argument("prompt", help="Prompt text to classify and route.")
    p_route.add_argument("--no-quota", action="store_true", help="Skip live `agy usage --json` check.")

    p_run = sub.add_parser("run", help="Dynamically pick the optimal model and execute via `agy`.")
    p_run.add_argument("prompt", help="Prompt text to send to `agy`.")
    p_run.add_argument("--interactive", action="store_true", help="Launch interactive `agy -i` session.")
    p_run.add_argument("--dry-run", action="store_true", help="Print the selected model and command without executing.")
    p_run.add_argument("--mode", default="auto", choices=["accept-edits", "auto", "plan"])

    p_add = sub.add_parser("add", help="Enqueue a new checkpointed development task.")
    p_add.add_argument("--title", required=True)
    p_add.add_argument("--prompt", required=True)
    p_add.add_argument("--model", default=None, help="Explicit model ID (omit to auto-route).")
    p_add.add_argument("--group", default=None, help="Explicit quota group (omit to auto-route).")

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

    if args.cmd == "route":
        snap = None if args.no_quota else _try_fetch_quota()
        decision = route_prompt(args.prompt, snapshot=snap)
        print(json.dumps(asdict(decision), indent=2))
        return 0 if decision.allowed else 2

    if args.cmd == "run":
        snap = _try_fetch_quota()
        decision = route_prompt(args.prompt, snapshot=snap)
        exe = resolve_agy_executable("agy")
        flag = "-i" if args.interactive else "-p"
        cmd = [exe, flag, args.prompt, "--model", decision.model_id, "--mode", args.mode]
        print(
            f"[GF Router] Tier={decision.tier} | Model={decision.model_id} | "
            f"Failover={decision.used_fallback}\n"
            f"[GF Router] Reason: {decision.reason}\n"
            f"[GF Router] Quota:  {decision.quota_note}"
        )
        if not decision.allowed:
            print("[GF Router] Execution paused: all eligible quota buckets are below reserve.", file=sys.stderr)
            return 2
        if args.dry_run:
            print(f"[GF Router] Dry-run command: {' '.join(cmd)}")
            return 0
        proc = subprocess.run(cmd, cwd=str(DEFAULT_ROOT), check=False)
        return proc.returncode

    if args.cmd == "add":
        if args.model and args.group:
            model_id, group_id = args.model, args.group
        else:
            decision = route_prompt(args.prompt, snapshot=_try_fetch_quota())
            model_id = args.model or decision.model_id
            group_id = args.group or decision.model_group
        item = store.enqueue(
            title=args.title,
            prompt=args.prompt,
            model=model_id,
            model_group=group_id,
        )
        print(json.dumps({"enqueued": item.id, "title": item.title, "model": item.model, "group": item.model_group}, indent=2))
        return 0

    if args.cmd == "step":
        sup = QuotaAwareSupervisor(store=store, workspace_root=DEFAULT_ROOT)
        result = sup.step(dry_run=not args.execute)
        print(json.dumps(result, indent=2))
        return 0

    return 1


if __name__ == "__main__":
    raise SystemExit(main())
