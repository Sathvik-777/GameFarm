"""Quota probing and decision logic for Antigravity CLI (`agy usage --json`).

Strictly read-only against provider quota endpoints: never enables AI credit
overages, never bypasses provider limits, and preserves a configurable safety
reserve so interactive founder sessions remain usable.
"""

from __future__ import annotations

import json
import os
import shutil
import subprocess
from dataclasses import dataclass, field
from datetime import datetime, timezone
from pathlib import Path
from typing import Any, Optional


def resolve_agy_executable(preferred: str = "agy") -> str:
    """Resolve `agy` on PATH or fall back to the default Windows install path."""
    found = shutil.which(preferred)
    if found:
        return found
    local_app_data = os.environ.get("LOCALAPPDATA")
    if local_app_data:
        candidate = Path(local_app_data) / "agy" / "bin" / "agy.exe"
        if candidate.exists():
            return str(candidate)
    return preferred


def _parse_iso_utc(value: Optional[str]) -> Optional[datetime]:
    """Parse an ISO-8601 timestamp into a timezone-aware UTC datetime."""
    if not value or not isinstance(value, str):
        return None
    text = value.strip()
    if not text:
        return None
    if text.endswith("Z"):
        text = text[:-1] + "+00:00"
    try:
        dt = datetime.fromisoformat(text)
    except ValueError:
        return None
    if dt.tzinfo is None:
        dt = dt.replace(tzinfo=timezone.utc)
    dt_utc = dt.astimezone(timezone.utc)
    # Treat epoch sentinel (uninitialized / untouched 100% bucket) as None.
    if dt_utc.year <= 1971:
        return None
    return dt_utc


@dataclass(frozen=True)
class QuotaBucket:
    id: str
    remaining_fraction: float
    window: str = ""
    reset_time: Optional[datetime] = None

    @property
    def remaining_percent(self) -> float:
        return round(max(0.0, min(1.0, self.remaining_fraction)) * 100.0, 2)


@dataclass(frozen=True)
class QuotaGroup:
    id: str
    description: str
    buckets: list[QuotaBucket] = field(default_factory=list)

    def get_bucket(self, bucket_id_substring: str) -> Optional[QuotaBucket]:
        needle = bucket_id_substring.lower()
        for bucket in self.buckets:
            if needle in bucket.id.lower():
                return bucket
        return None


@dataclass(frozen=True)
class QuotaSnapshot:
    captured_utc: datetime
    status: str
    groups: list[QuotaGroup] = field(default_factory=list)
    raw_payload: dict[str, Any] = field(default_factory=dict)

    def find_group(self, group_id: str) -> Optional[QuotaGroup]:
        target = group_id.lower()
        for group in self.groups:
            if group.id.lower() == target:
                return group
        for group in self.groups:
            if target in group.id.lower() or target in group.description.lower():
                return group
        return None


@dataclass(frozen=True)
class QuotaDecision:
    allowed: bool
    reason: str
    group_id: str
    blocking_bucket: Optional[str] = None
    earliest_reset_utc: Optional[datetime] = None


def _extract_groups_list(payload: dict[str, Any]) -> tuple[str, list[dict[str, Any]]]:
    """Extract (status, groups_list) across live `agy 1.6+` and documented envelopes."""
    top_status = payload.get("status")
    if isinstance(payload.get("command"), dict):
        cmd = payload["command"]
        status = str(top_status or cmd.get("status") or "UNKNOWN")
        data = cmd.get("data") or {}
        if isinstance(data, dict) and isinstance(data.get("groups"), list):
            return status, data["groups"]
        if isinstance(cmd.get("groups"), list):
            return status, cmd["groups"]
        return status, []

    status = str(top_status or "SUCCESS")
    if isinstance(payload.get("groups"), list):
        return status, payload["groups"]
    if isinstance(payload.get("data"), dict) and isinstance(payload["data"].get("groups"), list):
        return status, payload["data"]["groups"]
    return status, []


def parse_agy_usage_json(raw_text: str, now_utc: Optional[datetime] = None) -> QuotaSnapshot:
    """Parse stdout from `agy usage --json` into a structured QuotaSnapshot."""
    captured = now_utc or datetime.now(timezone.utc)
    # Some CLIs may emit non-JSON prefix lines; locate the outer JSON object safely.
    stripped = raw_text.strip()
    start = stripped.find("{")
    end = stripped.rfind("}")
    if start == -1 or end == -1 or end < start:
        raise ValueError("No JSON object found in `agy usage --json` output.")

    payload = json.loads(stripped[start : end + 1])
    if not isinstance(payload, dict):
        raise ValueError("Expected top-level JSON object from `agy usage --json`.")

    status, raw_groups = _extract_groups_list(payload)
    groups: list[QuotaGroup] = []
    for item in raw_groups:
        if not isinstance(item, dict):
            continue
        gid = str(item.get("id") or item.get("groupId") or item.get("name") or "unknown")
        desc = str(item.get("description") or item.get("label") or gid)
        raw_buckets = item.get("buckets") or item.get("windows") or []
        buckets: list[QuotaBucket] = []
        if isinstance(raw_buckets, list):
            for b in raw_buckets:
                if not isinstance(b, dict):
                    continue
                bid = str(b.get("id") or b.get("window") or b.get("type") or "default")
                bwin = str(b.get("window") or bid)
                frac_val = b.get("remaining_fraction")
                if frac_val is None:
                    frac_val = b.get("remainingFraction")
                if frac_val is None and b.get("remaining_percent") is not None:
                    frac_val = float(b["remaining_percent"]) / 100.0
                if frac_val is None:
                    continue
                reset_str = b.get("reset_time") or b.get("resetTime")
                buckets.append(
                    QuotaBucket(
                        id=bid,
                        window=bwin,
                        remaining_fraction=float(frac_val),
                        reset_time=_parse_iso_utc(reset_str),
                    )
                )
        groups.append(QuotaGroup(id=gid, description=desc, buckets=buckets))

    return QuotaSnapshot(
        captured_utc=captured,
        status=status,
        groups=groups,
        raw_payload=payload,
    )


def fetch_live_quota(agy_executable: str = "agy", timeout_sec: int = 20) -> QuotaSnapshot:
    """Invoke `agy usage --json` and return a parsed QuotaSnapshot."""
    exe = resolve_agy_executable(agy_executable)
    proc = subprocess.run(
        [exe, "usage", "--json"],
        capture_output=True,
        text=True,
        timeout=timeout_sec,
        check=False,
    )
    if proc.returncode != 0:
        err = (proc.stderr or proc.stdout or "").strip()
        raise RuntimeError(
            f"`{exe} usage --json` exited with code {proc.returncode}: {err}"
        )
    return parse_agy_usage_json(proc.stdout)


def check_model_group_ready(
    snapshot: QuotaSnapshot,
    group_id: str,
    min_5h_fraction: float = 0.15,
    min_weekly_fraction: float = 0.10,
    default_min_fraction: float = 0.15,
) -> QuotaDecision:
    """Determine whether a model group has sufficient quota above safety reserves."""
    if snapshot.status.upper() not in ("SUCCESS", "OK"):
        return QuotaDecision(
            allowed=False,
            reason=f"Quota probe returned non-success status: {snapshot.status}",
            group_id=group_id,
        )

    group = snapshot.find_group(group_id)
    if group is None:
        available = ", ".join(g.id for g in snapshot.groups) or "(none)"
        return QuotaDecision(
            allowed=False,
            reason=f"Model group '{group_id}' not found in snapshot. Available: {available}",
            group_id=group_id,
        )

    if not group.buckets:
        return QuotaDecision(
            allowed=False,
            reason=f"Model group '{group.id}' reported no quota buckets; failing closed for safety.",
            group_id=group.id,
        )

    blocking: list[tuple[str, float, float, Optional[datetime]]] = []
    for bucket in group.buckets:
        key_lower = f"{bucket.id} {bucket.window}".lower()
        if "week" in key_lower:
            threshold = min_weekly_fraction
        elif "5h" in key_lower or "5-hour" in key_lower or "hour" in key_lower:
            threshold = min_5h_fraction
        else:
            threshold = default_min_fraction

        if bucket.remaining_fraction < threshold:
            blocking.append((bucket.id, bucket.remaining_fraction, threshold, bucket.reset_time))

    if blocking:
        # Select the latest required reset time among blocking buckets so all blockers clear.
        reset_candidates = [item[3] for item in blocking if item[3] is not None]
        wait_until = max(reset_candidates) if reset_candidates else None
        details = "; ".join(
            f"{bid}={rem*100:.1f}% < reserve {thr*100:.0f}%"
            for bid, rem, thr, _ in blocking
        )
        return QuotaDecision(
            allowed=False,
            reason=f"Paused to protect quota reserve ({details}).",
            group_id=group.id,
            blocking_bucket=blocking[0][0],
            earliest_reset_utc=wait_until,
        )

    summary = ", ".join(f"{b.id}={b.remaining_percent:.1f}%" for b in group.buckets)
    return QuotaDecision(
        allowed=True,
        reason=f"Quota healthy for '{group.id}' ({summary}).",
        group_id=group.id,
    )
