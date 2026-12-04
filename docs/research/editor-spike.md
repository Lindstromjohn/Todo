# Editor spike: CodeMirror 6 in NativeWebView vs AvaloniaEdit
Dates: 2026-12-02 – 2026-12-03. Status: **complete**, awaiting the user's decision (ADR-0019).
Decision rule and thresholds: ADR-0007, `docs/architecture-options.md` D2. Code: `spikes/editor/` (throwaway).

## Setup
- **Machine:** the user's Mac (arm64, macOS 27.2.1, 120 Hz display). .NET SDK 10.0.102, Release build.
- **Packages:** Avalonia 12.2.1, Avalonia.AvaloniaEdit 12.0.0, Avalonia.Controls.WebView 12.1.2. CodeMirror (`@codemirror/view` 6.44.2, `state` 6.7.6, `commands` 6.11.2, `language` 6.13.1, `lang-markdown` 6.5.3) bundled with esbuild 0.28.2. All 24 npm packages are MIT.
- **Data:** a generated 197 KB meeting-notes document with 210 `%todo` lines with anchors (`^` + 10 base32 characters). Some todos are done, and some are "renamed" so the title differs from the line. Note B, beside it, is a paste target.
- **Both editors implement:**
  - hidden anchor + status chip (click toggles a fake todo)
  - light Markdown styling (headings larger, bold/italic, dimmed markers)
  - pending `%todo` highlight
  - commit (anchor insertion + fake todo creation) when the cursor leaves the line
  - paired undo/redo
  - duplicate anchors shown as references

## Automated results

| Test | Threshold | AvaloniaEdit | CodeMirror 6 in WebView | Result |
|---|---|---|---|---|
| Cold start to editor ready with the 200 KB note (median of 5) | < 2 s | 598 ms (586–604) | 657 ms (641–672) | Both pass |
| Keystroke handling: input → model + layout updated (1,000 keys, mid-document) | < 16 ms p95 | median 1.4, **p95 2.4**, max 10.8 ms | median 2, **p95 3**, max 14 ms | Both pass |
| Keystroke → next frame drawn (includes waiting for the display's next refresh) | (see note) | median 8.3, **p95 10.3**, max 42.7 ms | median 17, **p95 19**, max 23 ms | AE within 16 ms. CM about 1 frame at 60 Hz |
| Bridge round trip C# ↔ JS (200 pings) | < 50 ms | n/a | median ≈ 0, p95 1, max 5 ms | Pass |
| Anchor-set sync → statuses back in the editor | < 50 ms, no flash | n/a | 2 ms. Anchors are hidden synchronously in JS, so they never flash | Pass |
| Memory with the note open | report only | 210–252 MB | 196–201 MB app + 166 MB WebKit content process ≈ 370 MB | AE lower |

**Notes on the measurements:**
- **CodeMirror's "next frame" is about one 60 Hz frame (16.7 ms).** AvaloniaEdit's is about one 120 Hz frame (8.3 ms). The web view appears to render at 60 Hz even on a 120 Hz display (WebKit's default frame-rate cap; unverified). Both editors finish their own work in about 3 ms. The difference is the display pipeline, not the editor.
- **NFR-01's "keystroke-to-screen < 16 ms":** read strictly, CodeMirror misses it on this 120 Hz display (p95 19 ms). Its median of 17 ms is the 60 Hz floor. On a 60 Hz display both editors would show about one frame. **Whether this is perceptible is part of the user's impression test.**
- **Timer precision:** WebKit's `performance.now()` is rounded to 1 ms, so the CodeMirror figures are whole milliseconds.
- **What the timings cover:** both are in-app timings. They exclude keyboard and display hardware latency, which is the same for both.

## Findings during implementation
- **Bridge API:** `NativeWebView` provides `InvokeScript` (C# → JS) and the `WebMessageReceived` event fed by `invokeCSharpAction(...)` in JS. Simple and fast. On Linux it loads `libwebkit2gtk-4.1` (seen in the DLL), which partly answers OQ-18.
- **Undo grouping:**
  - Neither editor offers a public way to merge the anchor insertion into the user's last undo step.
  - AvaloniaEdit 12 doesn't expose `StartContinueUndoGroup`.
  - CodeMirror's history only joins typing/delete events.
  - Both spikes use the same workaround: a custom undo that undoes twice when the last step was an anchor commit.
  - A line that is still a valid `%todo` after undo is **re-committed with the same anchor** on leaving it, so no duplicate todo is created. ADR-0009 should state this rule.
- **AvaloniaEdit:**
  - The built-in `MarkDownWithFontSize` highlighting gives headings and bold for free.
  - Hiding the anchor works with an `InlineObjectElement`.
  - Pure C#, no extra runtime.
- **CodeMirror:**
  - Anchor hiding and atomic cursor behaviour come from `Decoration.replace` + `atomicRanges`.
  - Styling comes from the Lezer Markdown tree.
  - The bundle is 500 KB minified, because `lang-markdown` pulls in HTML/CSS/JS grammars for code blocks. It can be trimmed.
- **Tooling:** the .NET SDK 10.0.102 flagged a known high-severity advisory for `Microsoft.DotNet.ILCompiler` 10.0.2 (seen in a scratch project). Update the SDK before the skeleton.

## Automated self-test of the anchor logic (`--bench selftest`)

Three defects were found while reviewing the spike code before the manual checks, and fixed:
- **Cross-note references:** duplicate detection was per note. Now all notes are scanned (A before B), standing in for the server's `AnchorOccurrence` table.
- **Undo then re-commit:** both editors looked up the wrong line when re-linking after undo, so they would have created a duplicate todo. Commit markers now carry the anchor and line.
- **AvaloniaEdit's paired undo** chose its line heuristically. Fixed by the same change.

After the fixes:

| Check | AvaloniaEdit | CodeMirror |
|---|---|---|
| Commit appends the anchor when the cursor leaves the line | Pass | Pass |
| Undo removes anchor and edit together; redo restores the same anchor | Pass | Pass |
| Re-commit after undo reuses the anchor (no duplicate todo) | Pass | Pass |
| Copy into note B shows as a reference | Pass | Pass |
| Cut from A: B becomes primary | Pass | Pass |
| Cursor skips the hidden anchor | Pass (a Right-arrow key event jumps to line end) | **Not verifiable by code** (programmatic selection bypasses `atomicRanges`). Manual check |

**Limitation:** the self-test inserts a whole `%todo` line in one edit. With real typing, an undo step is a group of keystrokes, so Cmd+Z removes the chip **plus the last group typed**, not necessarily the whole line. If the line is still a valid `%todo`, leaving it re-commits with the same anchor. This is consistent with ADR-0009.

The typing benchmark ran before these fixes. They don't touch the per-keystroke path (anchor scanning is debounced), so the timings still apply.

## Manual checklist (pending, with the user)

| Check | AvaloniaEdit | CodeMirror |
|---|---|---|
| Cursor skips the hidden anchor (arrow keys, click near the chip) | | |
| Copy/paste of a `%todo` line keeps the anchor, within note A and into note B (shows as a reference while the original exists) | | |
| Cut from A and paste into B: the link moves (chip stays, not a reference) | | |
| Type a new `%todo …` line, leave it: anchor and chip appear. Cmd+Z removes both. Cmd+Shift+Z restores | | |
| Clicking a chip toggles open/done | | |
| Light styling looks right (headings, bold, italic, dimmed markers) | | |
| Accents via dead keys (e.g. Option+E, E → é) and an input method (e.g. Japanese) | | |
| Scrolling the 200 KB note is smooth | | |
| User's impression of typing feel | | |

### User notes: AvaloniaEdit (2026-12-03)
- **Checks 1–8:** all work.
- **Hide `###` heading markers unless the cursor is on the line:** a requirement candidate beyond FR-31's "dimmed markers". CodeMirror: a standard pattern (replace decorations outside the cursor line). AvaloniaEdit: possible via element generators plus a redraw on cursor move, but custom work.
- **Sublists (nested bullets):** out of the spike's scope. This covers editing comfort (Tab/Shift+Tab, list continuation on Enter) and a design question: does an indented `%todo` under a `%todo` create a child todo (FR-24)? Added as an open question.
- **Cmd+Z undoes one character at a time (finding against AvaloniaEdit):** AvaloniaEdit 12 doesn't group typing, and `StartContinueUndoGroup` isn't public, so we would have to build undo grouping. The paired undo therefore removes the chip plus one character. CodeMirror groups typing by pauses (`newGroupDelay` 500 ms) by default.
- **Fenced code blocks (```` ``` ````) not highlighted:** AvaloniaEdit's built-in Markdown definition lacks fenced blocks, so its definition would need extending. CodeMirror's Lezer Markdown parses fenced blocks and supports nested language highlighting. The spike doesn't style them yet.

### User notes: CodeMirror (2026-12-03)
The user preferred CodeMirror on every checklist point, including typing feel. The ~60 Hz screen update wasn't experienced as a problem.

## Extension: CodeMirror inside an Avalonia workbench (`--editor wb`, 2026-12-03)
The user wants tabs, several editors at once, a note tree, and todo views (global and per note). These are mostly app-shell features built in Avalonia. The extension tested CodeMirror's fit at the boundary.

| Test | Result |
|---|---|
| Avalonia element drawn over the web view (airspace) | **Works.** An overlay toast is visible on top of the editor text |
| App shortcuts (Cmd+W, Ctrl+Tab, Cmd+P) while the editor has focus | **Works natively.** Avalonia's window-level key handler receives all three even when the web view has focus (macOS). The web bridge also delivers Cmd+W and Cmd+P as a fallback, but not Ctrl+Tab. The native menu fires when focus is outside the web view |
| Panes: one `NativeWebView` per pane, tabs swap hidden editors inside a pane | Works. Each extra pane is ready in **~60 ms** and adds **~42 MB** of WebKit memory. 3 panes: app 263 MB + WebKit 243 MB |
| Tabs keep cursor, scroll and undo history | Works (one `EditorView` per open note, hidden when inactive) |
| Drag a note from the Avalonia list into the editor (`[[note]]` text) | Works into an open editor (CodeMirror's built-in drop). **An empty pane needed a JS drop handler + bridge message.** Fixed and confirmed |
| Active-pane tracking | **Clicks inside a web view never reach Avalonia**, so a pane looked unresponsive. Fixed by the page posting `focus` over the bridge. Confirmed |
| Live todo list embedded in the text (a `%todos` line → block widget) | Works. Toggling in the list updates the chips |
| Navigating to a local file URL with a `#fragment` | **Fails silently** (page never loads). Use a plain URL and configure via the bridge |

## Windows check (2026-12-03, manual)
- **Machine:** a friend's x64 Windows laptop (real hardware, not a VM). Self-contained `win-x64` build, cross-published from the Mac. The WebView2 runtime was already installed.
- **Finding:** the first build crashed on start for `cm`/`wb` (`InvalidOperationException: Unable to create child window for native control host. Application manifest with supported OS list might be required`). Avalonia's `NativeControlHost`, which `NativeWebView` uses on Windows, needs an **application manifest declaring Windows 10/11 support** (`supportedOS {8e0f7a12-…}`). AvaloniaEdit didn't need it. Fixed by adding `app.manifest` to the spike; the production desktop project must include it from the start (task 2a.1).
- **Result:** with the manifest, CodeMirror and the workbench work fine on Windows. **The user approved the Windows behaviour.** No automated benchmark numbers were collected on Windows; 2a.0 (CI runners) and 2b.9 still cover that.
- **Linux:** see the Linux check below.

## Linux check (2026-12-03, Docker container on the Mac)
- **Setup:** Ubuntu 24.04 arm64 container with WebKitGTK 4.1 on a virtual X11 screen (Xvfb, software rendering, no GPU), viewed in the browser through noVNC. Files: `spikes/editor/linux/` (`Dockerfile`, `entrypoint.sh`, `run.sh`). WebKit's sandbox is disabled inside the container (`WEBKIT_DISABLE_SANDBOX_THIS_IS_DANGEROUS=1`); not relevant to a real desktop.
- **Automated results (CodeMirror):** self-test all pass. Cold start 1.35 s (< 2 s). Keystroke handling p95 3 ms. Keystroke → next frame p95 19 ms. Bridge round trip p95 1 ms. Anchor sync 36 ms (< 50 ms; 2 ms on the Mac; software rendering). Memory ~300 MB.
- **Manual (user):** text editing works. The note list felt sluggish, expected with software rendering streamed over VNC; not representative. (The spike's list has no hover styling on any platform.)
- **Finding: drag and drop from the Avalonia note list into the web view doesn't work on Linux/X11.** Every drag ended with `DragDropEffects.None`: on X11, Avalonia's drag stays within Avalonia's own controls and never reaches the embedded WebKitGTK window. **Fix (verified by the user):** accept the drop at the Avalonia level on the pane and pass it to the editor over the bridge (`wbInsert`, or open the note in an empty pane). This works independently of each web engine's drag support.
- **Still open:** Wayland session (the container is X11 only), real x64 hardware for feel and performance, desktop shortcuts (browser-intercepted in noVNC), input methods, display scaling.


**Conclusion:** the boundary costs are real but small and solvable. The bridge needs a few app-level messages beyond the editor ones: focus, drop-open and shortcuts. No airspace limitation was found on macOS. Windows was checked manually and approved; Linux was checked in a container, with one finding (drag and drop must be handled in Avalonia). See both sections above (OQ-18).

## .NET 11 re-run (2026-12-04, macOS)
Rebuilt for `net11.0` (SDK 11.0.100) before adopting .NET 11 (ADR-0022). CodeMirror: self-test 7/7, cold start 680 ms, keystroke p95 3 ms, frame p95 18 ms, bridge p95 1 ms. AvaloniaEdit: all pass. The first CodeMirror self-test and typing runs timed out once; all reruns passed and it didn't reproduce (likely first launch of a fresh build). `anchorSync` comes back empty on both .NET 10 and 11 today: a quirk of the spike's benchmark.

## Effort estimate (production editor, CodeMirror)
| Item | Estimate (agent-assisted) |
|---|---|
| TypeScript editor package: anchors/chips, styling, commit + paired undo, autocomplete hooks | Medium |
| Versioned C#↔JS bridge protocol + `IEditorSurface` wrapper + message validation | Medium |
| Workbench integration (panes, focus, drop, shortcuts) | Small–medium |
| Shared anchor-grammar test vectors (C# parser + TS recognizer), TS test runner in CI | Small |
| Linux (WebKitGTK) and Windows (WebView2) verification | Small, plus possible fixes |
| Later: hidden markers, code-block highlighting, Vim mode | Small each (standard CodeMirror patterns/plugins) |

## Recommendation
**CodeMirror 6 in Avalonia's `NativeWebView`.** It meets every threshold except strict NFR-01 on 120 Hz displays (the web view draws at ~60 Hz; the editor's own work is ~3 ms). The user preferred it on every point. It's the more extensible editor for what the user plans inside the text: block widgets, hidden markers, code blocks, autocomplete and Vim. The workbench extension showed that its integration costs in an Avalonia shell are manageable. AvaloniaEdit remains the fallback if the early Linux test in the walking skeleton fails (ADR-0007).
