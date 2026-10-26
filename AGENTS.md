# Project Instructions

This is a Unity 6 multiplayer game prototype.

Before making any changes, read:

- `Docs/CODEX_SPEC.md`

`Docs/CODEX_SPEC.md` is the source of truth for game design and implementation requirements.

## Workflow

Work milestone by milestone.

Do not begin the next milestone until the current milestone is implemented,
tested, and reported to the user.

Before implementing a milestone:

1. Inspect the current repository.
2. Read the relevant requirements in `Docs/CODEX_SPEC.md`.
3. Create an implementation plan.
4. Reuse existing systems where possible.

If implementation details are missing:

1. Inspect the existing project.
2. Prefer current official Unity/package documentation.
3. Use the simplest stable solution.
4. Report assumptions and decisions after finishing.

Do not silently change major game-design requirements.

## Networking

- Game state/results: Server Authority
- Shared timing: Server Time
- Player movement/camera: Local or Owner Authority
- Reconnect-critical data: persistent server-side state
- One-shot requests/effects: RPC/Event

Do not implement unnecessary anti-cheat or host migration.

## Asset Policy

- Prioritize functionality over art quality.
- Use Unity primitives/placeholders when sufficient.
- Asset Store or external assets may be used when useful.
- Do not purchase paid assets without user approval.
- Avoid unnecessarily large packages.
- Prefer direct construction for illusion objects.
- Report any external assets used and why.
- Keep gameplay logic independent from specific art assets.

## Scope

This is a 7-day demo.

Prefer simple working implementations over unnecessary abstraction.
