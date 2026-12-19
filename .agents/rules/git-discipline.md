---
description: Mandatory Git tracking, atomic commits, and remote sync discipline for all Project GF work.
---

# Mandatory Git Discipline Rule

1. **100% of Project GF Work Must Live in Git:** Every file created or modified for Project GF (code, prototypes, docs, skills, scripts, templates, tests, and `PROJECT_STATE.md`) must be placed inside `C:\Project-GF` and committed to Git—never left untracked or stranded only in temporary/scratch folders.
2. **Verify Clean Working Tree After Every Task:** Before finishing any development, documentation, or configuration milestone, run `git status` in `C:\Project-GF`, stage all intended changes, and create a clear atomic commit (`feat:`, `fix:`, `docs:`, `chore:`, `test:`).
3. **Sync With Remote When Configured:** Once the `origin` remote is configured, push committed milestones (`git push`) after verification—never force-push (`--force`) or rewrite shared history without explicit founder approval.
4. **Never Commit Secrets or Build Bloat:** Keep `.env`, keystores (`.keystore`, `.jks`), production API keys, `google-services.json`, Unity caches (`Library/`, `Temp/`), and `.apk`/`.aab` binaries excluded via `.gitignore`.
