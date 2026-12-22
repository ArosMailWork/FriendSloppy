# FriendSloppy - project rules

## Git branches
- Work branch: `Dev`. Merge task/feature branches into `Dev`, not `main`.
- When a task/feature branch is done: merge it into `Dev`, then delete the leftover branch (local + worktree, and remote if pushed). Branches already folded into `Dev` (e.g. cherry-picked) must be deleted too. Keep only `main`, `Dev` and branches still in progress.
- Orchestrator panel "Approve" only commits on the task branch, it does NOT merge into `Dev`. Merging is done with git (script or a normal Claude session).
- `.claude/settings.json` allows git merge/commit/add/checkout/branch -d/-D for Claude and denies `git push`: Sếp pushes manually.
- Orchestrator Manager sessions are told by the app not to merge/delete; use a normal Claude Code session (or a worker) to merge, Sếp handles push.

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
