# Status (updated 2026-12-03)

## Phase and step
Phase 1 (plan). The editor spike is done and the editor is decided (ADR-0019). Next is brief step 5: write the plan.

## Done this session
- Editor spike (`spikes/editor/`, throwaway). Report: `docs/research/editor-spike.md`.
  - **Automated results:** both editors start in < 0.7 s. Editor work per keystroke p95 is 2.4 ms (AvaloniaEdit) and 3 ms (CodeMirror). Bridge 1–2 ms. The anchor-logic self-tests pass in both.
  - **Your evaluation:** AvaloniaEdit passed 1–8, but undo is per character and there are no code blocks. You preferred CodeMirror on every point.
  - **Workbench extension (CodeMirror):**
    - overlays over the web view work
    - app shortcuts reach Avalonia natively
    - ~42 MB and ~60 ms per extra pane
    - embedded `%todos` block works
    - focus tracking and empty-pane drop needed bridge messages (fixed and confirmed)
- ADR-0019: CodeMirror 6 in NativeWebView, TypeScript editor package, AvaloniaEdit as fallback.
- Requirements:
  - NFR-01 reworded (editor work < 16 ms p95 + one web-view frame)
  - NFR-05 TypeScript exception
  - FR-31 hidden markers (Next)
  - new FR-68–FR-74 (Next): tabs, split panes, note tree, per-note and global todo views, sublists, code blocks
- Open questions: OQ-05 resolved. OQ-18 is now the Windows/Linux verification. New OQ-23 (does an indented `%todo` create a child todo?).
- Added `spikes/.gitignore` (bin, obj, node_modules, dist, results).

## Next steps (in order)
1. License-auditor update for the editor dependencies (running).
2. Step 5: write `docs/architecture.md` and `docs/implementation-plan.md`:
   - M2a: login, workspaces, quick capture, change log, CI, ops basics
   - M2b: notes, CodeMirror editor and bridge, `%todo`, anchors, conflict path, local drafts, Linux/Windows editor test
   - phase 3 milestones
   - feature milestone order (including FR-68–74)
   - definition of done, risks
3. Run `architecture-reviewer` on the full document set, fix blockers and majors, present the plan.
4. `/checkpoint`.

## Blocked on / waiting for the user
- Nothing.
