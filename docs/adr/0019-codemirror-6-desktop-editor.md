# 0019. Use CodeMirror 6 in Avalonia's NativeWebView as the desktop editor

- Status: Accepted
- Date: 2026-12-03
- Requirements: FR-31, FR-33, FR-34, FR-63, FR-68–FR-74, NFR-01, NFR-02, NFR-05
- Related: ADR-0006, ADR-0007 (process), ADR-0009, ADR-0010, docs/research/editor-spike.md, docs/research/editor-and-vim.md

## Context
ADR-0007 required a spike comparing CodeMirror 6 (in Avalonia's web view) against AvaloniaEdit on macOS, with an early Linux test in the walking skeleton. The spike ran on 2026-12-02/03, and a workbench extension tested the planned shell features: panes, tabs, shortcuts, drag and drop, and embedded todo lists.

## Options considered
### Option A: CodeMirror 6 in NativeWebView
- **Pro:**
  - Passed start-up (0.66 s), editor work per keystroke (p95 3 ms), bridge (1–2 ms) and all anchor checks.
  - The user preferred it on every point.
  - Undo is grouped by typing bursts out of the box.
  - Block widgets, hidden markers, fenced code blocks, autocomplete and Vim are standard patterns or plugins.
  - Reusable on Android, possibly iOS, and a future web client.
- **Con:**
  - Screen updates at ~60 Hz on 120 Hz displays (p95 19 ms keystroke-to-frame).
  - About +120 MB for the WebKit process, and ~42 MB per extra pane.
  - TypeScript in the client and a bridge protocol.
  - Needs WebKitGTK on Linux and the WebView2 Runtime on Windows.
  - Clicks and drops in a web view need bridge messages (focus, drop-open).
### Option B: AvaloniaEdit
- **Pro:** pure C#. One native UI tree. Lower memory. ~8 ms to frame.
- **Con:**
  - Undo is per character, and merging undo steps isn't public.
  - No block widgets.
  - No fenced code blocks in its Markdown highlighting.
  - Vim would be an own modal layer (weeks).

## Decision
Option A. The editor is a TypeScript package built on CodeMirror 6, running in one `NativeWebView` per visible editor pane, behind a versioned JSON bridge and the C# `IEditorSurface` wrapper. Tabs keep one hidden `EditorView` per open note inside a pane. AvaloniaEdit is the fallback if the walking skeleton's early Linux test (WebKitGTK via XWayland) fails.

## Consequences
- **Positive:** cheap path to the user's planned editor features and to Vim (OQ-14). One editor across platforms.
- **Negative / accepted trade-offs:**
  - TypeScript and an npm toolchain in the client (an NFR-05 exception).
  - Two styling systems (Avalonia themes + CSS).
  - Higher memory.
  - NFR-01 reworded to editor work time plus one web-view frame.
  - No self-contained Linux AppImage. Use Flatpak or distribution packages (WebKitGTK must not be bundled).
- **Follow-ups:**
  - Bridge protocol spec: editor messages plus app messages (focus, drop-open, shortcut fallback).
  - Web view hardening: local content only, no navigation or new windows, CSP, validated messages.
  - Never navigate to local file URLs with a `#fragment` (they fail silently on macOS).
  - Shared anchor-grammar test vectors (C# ↔ TypeScript).
  - JS test runner and lockfile licence scan in CI.
  - Verify on Windows (WebView2) and Linux (WebKitGTK) in M2b (OQ-18).
- **Revisit if:** the Linux or Windows test fails the NFR-01 editor-work threshold or the anchor checks, or web view memory becomes a problem with many panes.
