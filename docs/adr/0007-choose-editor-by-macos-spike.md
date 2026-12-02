# 0007. Choose the editor through a macOS spike, with an early Linux test in the skeleton

- Status: Accepted
- Date: 2026-12-02
- Requirements: FR-31, FR-33, FR-34, FR-63, NFR-01, NFR-02
- Related: ADR-0006, docs/research/editor-and-vim.md, docs/architecture-options.md D2

## Context
The two research reports split: CodeMirror 6 in Avalonia's web view (better live styling, cheap Vim emulation) against AvaloniaEdit (pure C#, native). The performance targets (NFR-01) and the hidden-anchor behaviour (ADR-0009) can't be judged without measuring. The user's machine is a Mac. Windows and Linux would need the user's time.

## Options considered
- **Spike on macOS now, Linux test early in the skeleton** (chosen).
- **Spike on all three platforms:** better evidence, but needs the user's machines.
- **Decide without a spike** (CodeMirror or AvaloniaEdit): risks surface late.

## Decision
Build a throwaway spike in `spikes/editor/` comparing both editors on macOS. It must meet the thresholds in architecture-options D2:
- typing < 16 ms at the 95th percentile on a 200 KB note
- cold start < 2 s
- bridge < 50 ms with no anchor flash
- anchor behaviour per ADR-0009, IME, and undo

"Passes on Linux (WebKitGTK via XWayland)" becomes an explicit early acceptance test in the walking skeleton. AvaloniaEdit is the fallback.

## Consequences
- Positive: an evidence-based choice at low cost.
- Negative / accepted trade-offs: Linux and Windows risk is verified later.
- Follow-ups: `docs/research/editor-spike.md`, then an ADR recording the chosen editor. Only the winner is built.
- Revisit if: the Linux test in the skeleton fails. Fall back to AvaloniaEdit.
