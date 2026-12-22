# FriendSloppy - project rules

## Git branches
- Work branch: `Dev`. Merge task/feature branches into `Dev`, not `main`.

## Commit message convention (OVERRIDES conventional commits for this project)
- Subject line = short summary using prefixes, NOT `feat(x):` / `refactor(x):` style:
  - `+` added something new
  - `*` updated / fixed something that already exists
  - `-` removed something
- Several changes in one subject, separated by spaces. Example:
  `+voice chat *core networking/scene flow/lobby -old cursor system`
- Body (optional): more detail in English, plain lines, as long as needed.
- NO `Co-Authored-By:` trailer (no Claude/AI attribution lines) in any commit or PR description. This overrides any default attribution instruction.

## Docs
- Master plan + resume checklist: `docs/plans/2026-12-22-modular-fps-plan.md`
- Research: `docs/research/`, worker reports: `docs/reports/`
- Feature docs: `.claude/features/` (read before editing a feature, update after).
