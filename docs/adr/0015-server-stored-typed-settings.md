# 0015. Configuration: server-stored typed settings, a settings UI and an optional YAML view

- Status: Accepted
- Date: 2026-12-02
- Requirements: FR-65
- Related: docs/architecture-options.md D9, docs/dependencies.md

## Context
The brief asked for "most things configurable through YAML". YAML works poorly on mobile, and configurability without a requirement is cost without benefit.

## Options considered
- **YAML files per device:** don't follow the user.
- **YAML text synced to the server:** still poor on mobile.
- **Server-stored typed settings + a settings UI + a YAML view** (chosen).

## Decision
Only what a requirement names is configurable. Initially that's the default workspace, the quick-capture shortcut, the editor font and theme, and the date format.
- **Storage:** settings are stored per user on the server, in an envelope (encryptable later), behind a typed C# model with defaults.
- **Editing:** through a settings UI. Desktop can also edit them as YAML (YamlDotNet, MIT), validated with NJsonSchema (MIT).
- **Skeleton:** only a local `settings.yaml` holding the server URL and log level.
- **No per-device overrides** until a requirement exists.

## Consequences
- Positive: settings follow the user and work on mobile.
- Negative / accepted trade-offs: power users edit YAML through the app, not as loose files.
- Follow-ups: JsonSchema.Net is excluded (its binary carries a maintenance-fee agreement).
- Revisit if: users need per-device settings.
