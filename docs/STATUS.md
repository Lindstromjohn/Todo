# Status (updated 2026-12-02)

## Phase and step
Phase 1 (plan). Brief step 4 is complete: options decided and recorded in ADR-0006–0018. Next is the editor spike (ADR-0007), then step 5 (write the plan).

## Done this session
- Step 3 (challenges, C1–C9) and step 4 (options D1–D13) written in `docs/architecture-options.md`.
- Architecture review: 2 blockers and 13 majors, all addressed in revision 2. The main change was anchor occurrence tracking.
- License audit: `docs/dependencies.md` created.
  - About 38 dependencies pass.
  - JsonSchema.Net and Devlooped.CredentialManager fail (maintenance-fee binaries).
  - The Avalonia web view must be ≥ 12.0.
  - Conditional: WebKitGTK, WebView2 Runtime, Neovim, SQLCipher, Zitadel.
- User decisions, recorded as ADRs:
  - Avalonia 12 (0006)
  - the editor is chosen by a macOS spike, with an early Linux test in the skeleton (0007)
  - PostgreSQL + EF Core 10 (0008)
  - anchor tokens with occurrence tracking (0009)
  - `%command` with sigils and a client-side C# parser (0010)
  - REST with idempotent writes (0011)
  - custom sync foundations and local drafts (0012)
  - per-item keys, which refines ADR-0003 (0013)
  - 30-day backups with a deletion journal (0014)
  - server-stored settings (0015)
  - a modular monolith with a host unit of work (0016)
  - two separate trees (0017)
  - minimal ops basics and a CI licence gate (0018)
- Smaller decisions: no note history in v1 (FR-66), no object-storage abstraction until attachments (FR-67), Avalonia build-time telemetry is acceptable.
- Updated `domain-model.md`, `requirements.md` (NFR-13–15, FR-65–67), `open-questions.md` and `CLAUDE.md`.

## Next steps (in order)
1. Editor spike in `spikes/editor/` on macOS (ADR-0007). The user keeps the Mac awake (on power, or `caffeinate -i`), and the timed runs happen with the screen unlocked. Output: `docs/research/editor-spike.md`, then an editor ADR.
2. Step 5: write `docs/architecture.md` and `docs/implementation-plan.md` (M2a, M2b, phase 3 milestones, feature milestone order, definition of done, risks).
3. Run `architecture-reviewer` on the full document set, fix blockers and majors, and present the plan.
4. `/checkpoint`.

## Blocked on / waiting for the user
- Nothing. The editor spike is scheduled to start on the morning of 2026-12-03, with the user present (the Mac stays awake; timed runs with the screen unlocked).
