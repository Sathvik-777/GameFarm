---
name: qa-reviewer
description: Perform adversarial code reviews, mobile performance audits, playtest verification, and Google Play compliance checks for Project GF games.
---

# Project GF — QA Reviewer Skill

Use this skill (ideally with **Claude Sonnet 5.5** for cross-model review) at milestone checkpoints before declaring a prototype or Unity build ready.

## Audit Checklist
1. **Gameplay & Edge Cases:** State transitions (Start → Playing → Perk Draft → Pause → Revive → Game Over → Restart), double-tap/rapid-input races, zero-division or infinite-bounce deadlocks.
2. **Mobile Performance:** Check for per-frame allocations, unbounded particle arrays, memory leaks on scene reload, and sub-60 FPS bottlenecks.
3. **Visual & Safe-Area Ergonomics:** Verify 9:16 and 20:9 aspect ratios, readable font sizes, contrast, no overlap between bottom banners and thumb controls.
4. **Monetization & Policy Compliance:** Test Ad Unit IDs only during dev; no forced mid-action interstitials; UMP consent flow present before `MobileAds.Initialize()`; no secrets in Git.
5. **Verification Evidence:** Run automated tests + visual playtest verification before signing off.
