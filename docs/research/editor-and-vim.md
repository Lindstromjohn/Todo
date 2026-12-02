# Markdown editor component and the path to Vim support
Date researched: 2026-12-02

Scope: brief sections 2.3, 2.5, 3 "Clients", 6.1, 6.2. The UI framework is not chosen, so editors are grouped by framework family.

## Summary and recommendation

- The editor decision is coupled to the UI-framework decision. If the desktop UI is **Avalonia**, the strongest fit is **AvaloniaEdit** (MIT, active, 12.0.0 on 2026-04) for v1. It has the extension points we need (element generators, colorizers, background renderers), and it stays native. The cost is that Vim must be built or embedded later, because no mature Vim layer exists for it.
- If the shell is a **webview** (Avalonia NativeWebView, Blazor Hybrid, or a web client), **CodeMirror 6** (MIT) is the best editor overall. It has first-class decorations and widgets, atomic ranges, incremental Lezer Markdown parsing, and a maintained Vim emulation (`@replit/codemirror-vim`, MIT). That makes it the lowest-effort route to both v1 and Vim, and it is also reusable in a future web app.
- For Vim, **emulation (a)** is cheap in CodeMirror and expensive in AvaloniaEdit. **Embedding Neovim (b)** is feasible licence-wise if we ship an unmodified Neovim binary with its licence texts. Technically it is a large project, and it fits our decoration needs poorly as a grid UI. Neovim as a buffer-synced backend is possible but risky. It also cannot work on mobile, and there is no mature .NET UI-protocol client.
- Suggested direction (decision for the main session and user): choose the editor with the framework. Keep an `IEditor`-style abstraction that is thin and expressed in text, offsets and decorations, not widgets. Consider a one-day spike of each of the top two candidates on the three hard needs: widget on a `%todo` line, hidden ID marker with atomic cursor behaviour, and a 50 KB note.

## Comparison table

| Candidate | Family | Version / date (verified) | Platforms | Licence | Inline widgets and hide marker | Large notes / incremental parse | Vim path | Adoption effort |
|---|---|---|---|---|---|---|---|---|
| **AvaloniaEdit** | Native, Avalonia | 12.0.0, updated 2026-04-08; needs Avalonia >= 12; net8.0, net10.0; 2.6M downloads; 1.2k stars | Win, macOS, Linux; Android/iOS follow Avalonia (editor on touch not verified) | MIT | Yes, via `VisualLineElementGenerator` + `InlineObjectElement` (port of AvalonEdit pattern, secondary source); colorizers and `IBackgroundRenderer` for styling. Hiding by zero-width or replacement element is doable but cursor and selection edge cases are on us | Virtualised line rendering, designed for code; hook `DocumentChanged` events and run our own debounced parse; TextMate grammars supported (per directory listing) | No existing Vim layer found. Build own modal layer on key input, or embed Neovim | Low for v1 in C#; high for Vim |
| **CodeMirror 6** | Web (webview or web app) | `@codemirror/view` 6.44.2, `lang-markdown` 6.5.3 (npm, current) | Anywhere with a webview: Win (WebView2), macOS/iOS (WKWebView), Linux (WebKit); Android unconfirmed for Avalonia WebView. Works in browser | MIT | Yes: mark, widget, replace and line decorations; `atomicRanges` makes cursor skip and backspace remove hidden ranges in one step | Viewport-limited decorations; Lezer incremental parser; tens of KB is trivial | `@replit/codemirror-vim` 6.4.0, MIT, 642 commits; plug-in extension | Medium: JS bundle, C#<->JS bridge, plus a JS build step |
| **Monaco** | Web | v0.58.0, 2026-11-23 | Same webview story; desktop-oriented, poor on touch/mobile (not verified here, widely documented) | MIT | Decorations, content widgets, view zones; hiding text is more awkward than CM6 | Fine for tens of KB, but heavy (several MB) | Community `monaco-vim` (not verified here) | Medium; heavier than CM6 and code-editor biased |
| **Neovim embedded** (not an editor in itself) | Native process | v0.12.7, 2026-12-01 | Win, macOS, Linux only; no iOS, practically none on Android | Apache-2.0 + Vim-licence parts + bundled libs (see licence check) | Not applicable; grid events carry cells, not our widgets | n/a | This is the Vim option (b) | High |
| **WinUI/Uno controls** (Uno.Monaco.Editor, RichEditBox variants) | Uno | Uno.Monaco.Editor 1.1.0 stable, 2.0.0-dev.60 | Wrapper around Monaco, WinUI/WASM oriented | Not verified | Only via Monaco | As Monaco | As Monaco | No native Uno code editor found; community and experimental only |
| **MAUI** | Native | No official Linux desktop support from Microsoft; Avalonia's MAUI backend was in preview (Preview 1, March 2026) | n/a | n/a | No MAUI code editor found; use webview + CM6 | | | MAUI does not meet the Linux desktop requirement without the preview backend |
| **Avalonia RichTextEditor** (new) | Native, Avalonia | Documented | | Paid: Avalonia Pro or higher | Custom inline elements | | | Fails or needs review under the licensing rule (commercial licence); not Markdown-text-first |
| **ProseMirror/Tiptap/Milkdown** (not in brief) | Web WYSIWYG | not checked | | Not verified | Strong node views | | Poor Vim story, and it hides the Markdown | Rejected: wrong model for line-oriented `%todo` commands |

## Candidate notes

### AvaloniaEdit
- Port of AvalonEdit (SharpDevelop) for Avalonia. Repo https://github.com/AvaloniaUI/AvaloniaEdit, MIT, 1.2k stars. NuGet `Avalonia.AvaloniaEdit` 12.0.0, 2.6M downloads.
- Fit: plain-text document model with offsets (`TextDocument`, anchors), so a stable `^t-xxxx` marker maps well. Per-line widget via `VisualLineElementGenerator` returning an `InlineObjectElement`. Styling via `DocumentColorizingTransformer` or a background renderer (the third-party search did not confirm names in the current repo; verify in the spike).
- Markdown highlighting: TextMate grammar support (TextMateSharp), or a custom colorizer driven by our parser.
- Risks: ties us to Avalonia; active but mostly single-purpose maintenance; touch/mobile use is not its target; accessibility and IME quality unverified.
- Vim: no AvaloniaEdit Vim project found in search. Avalonia-based **FVim** (MIT, F#) is a Neovim front end, not an AvaloniaEdit vim mode.

### CodeMirror 6 (and codemirror-vim)
- Modular, MIT, actively maintained. Decorations provided by state field or view plugin; decorations that change vertical layout (block widgets) must be provided directly, not via view plugins that depend on viewport.
- Hidden ID marker: a `Decoration.replace` plus `EditorView.atomicRanges`. Todo status chip: `Decoration.widget` at line end. Parse hook: `syntaxTree` change comparisons, plus a debounced `ViewPlugin`/`updateListener` that posts changed line ranges to C# (or to a Web Worker).
- Vim: `@replit/codemirror-vim` 6.4.0, MIT. The upstream CodeMirror docs say it does not strive to be a complete Vim. Covers the common modal editing; exotic ex commands, plugins and vimrc are limited (details not verified from README; spike it).
- Webview costs: JS toolchain in the build, bridge latency for keystroke-level events (keep parsing in JS or batch events), clipboard, IME, drag-and-drop and focus behaviour differ per engine. WebKitGTK on Linux is the weakest platform.
- Webview availability: official Avalonia WebView became open source with Avalonia 12 (earlier it was a paid Accelerate feature; sources conflict on whether 11.4 already had it; the blog says Avalonia 12). Engines: WebView2, WKWebView, WebKit on Linux. The page lists Windows, macOS, Linux, iOS; Android not confirmed.

### Monaco
- MIT, v0.58.0. Mature, but ~MBs of JS, desktop-first, and weaker for custom hide/atomic behaviour. Offers no advantage over CM6 for a Markdown notes app. Keep as fallback.

### Uno, MAUI
- No native Uno or MAUI Markdown/code editor of quality found; only community wrappers around Monaco. MAUI lacks official Linux desktop. So for those frameworks the editor is effectively a webview with CM6 anyway.

### Vim option (a): emulation
- CM6: ready-made, low effort (days). Cost: behaviour differences from real Vim.
- AvaloniaEdit: write our own modal layer (normal/insert/visual, motions, operators, text objects, registers, dot repeat, macros, ex subset). Realistic effort several weeks for a credible subset. No existing library found. Design implication: route all key input through an `IKeyHandler` chain on the editor adapter so a modal handler can be inserted later.

### Vim option (b): embedding Neovim
- Mechanism: `nvim --embed` (without `--headless`), msgpack-RPC over stdio; the UI calls `nvim_ui_attach` and handles `redraw` batches (`grid_line`, `grid_scroll`, `flush`, `hl_attr_define`, ...). Options `ext_linegrid`, `ext_multigrid`, `ext_cmdline`, `ext_popupmenu`, `ext_messages` externalise those elements. A UI must render the grid itself, monospace and terminal-like.
- Two integration shapes:
  1. **Full grid UI** (like FVim, Neovide): the editor surface is a Neovim-rendered grid. We would lose our rich editor (widgets, proportional fonts, Markdown styling). Not compatible with inline todo-status widgets without overlay hacks.
  2. **Neovim as headless modal engine**, our editor remains the view: sync buffer via `nvim_buf_attach` / `nvim_buf_set_lines`, forward keys with `nvim_input`, read cursor/mode. Possible in principle, but we found no documented prior art; correctness at the edge (undo, IME, selection mapping, latency, two sources of truth) is the risk. Spike required.
- .NET clients: `NeovimClient` (NuGet 1.0.9, msgpack-rpc, status unknown), `neovim.cs` (Pireax), `neovim/nvim.net` (no releases). None implements the UI protocol or looks mature; FVim (F#, MIT, 1.4k stars) is a reference implementation of a UI client.
- Platform: needs a native binary per OS/arch to ship and update; process management; not possible on iOS (no process spawning) and impractical on Android. Desktop only, matches "Vim comes later, desktop".
- Effort: high (weeks to months), ongoing protocol churn.

## Licence check

| Item | Licence | Verdict | Conditions / reason |
|---|---|---|---|
| AvaloniaEdit | MIT ([repo](https://github.com/AvaloniaUI/AvaloniaEdit)) | Pass | Keep copyright notice |
| Avalonia core, official WebView (Avalonia 12) | MIT (per Avalonia announcement; verify package licence file at adoption) | Pass | |
| CodeMirror 6 (`@codemirror/view` 6.44.2, `lang-markdown` 6.5.3) | MIT (npm metadata) | Pass | Keep notice; check transitive Lezer packages (expected MIT, not verified) |
| `@replit/codemirror-vim` 6.4.0 | MIT (npm metadata) | Pass | |
| Monaco | MIT (not re-verified at licence file level) | Pass (likely) | Confirm bundled fonts/codicons licences |
| Neovim (bundled unmodified binary) | Apache-2.0 for most; parts under the Vim licence; bundled libs: Luv Apache-2.0, LuaJIT/libtermkey/libmpack/tree-sitter MIT, libuv, **xdiff LGPL-2, unibilium LGPL-3 (deprecated)** ([LICENSE.txt](https://raw.githubusercontent.com/neovim/neovim/master/LICENSE.txt)) | Conditional | Shipping an **unmodified** build as a separate process with the licence texts is the low-risk case. LGPL parts: we do not modify them and our code does not link them (separate process), but we should provide notice and a way to obtain the corresponding source (link to upstream tag); have `license-auditor` and ideally a lawyer confirm for the exact binary build |
| Vim licence ([uganda.txt](https://raw.githubusercontent.com/vim/vim/master/runtime/doc/uganda.txt)) | Vim licence | Conditional | Unmodified redistribution needs only the licence text. **Modified** versions must meet (a)-(e): e.g. offer changes to the maintainer, or publish source, plus a `:version` modification notice. So: do not fork Neovim/Vim; ship upstream binaries. Charityware donation is encouraged, not required. Linking Vim with GPL libraries forces GPL, so never link, only spawn |
| Avalonia RichTextEditor | Commercial (Avalonia Pro+) | Fail under current rule unless the owner accepts a paid licence for distribution | Not recommended |
| Neovim UI clients (FVim MIT) | MIT | Pass if used as reference or code | |

## Open risks and unknowns

- Framework choice (separate research) drives the editor family. Avoid committing the editor before it.
- AvaloniaEdit: API names and hide-marker behaviour (cursor navigation over a hidden range, selection, copy/paste of the hidden ID) not verified in code; touch and IME quality; whether it works on Android/iOS at all (unverified).
- CM6 in Avalonia WebView: Android support of the official control unconfirmed; WebKitGTK performance and IME on Linux; keystroke bridge latency; offline bundling of the JS assets; sources conflict on which Avalonia version made WebView MIT.
- codemirror-vim completeness (ex commands, vimrc, macros) not verified from the README.
- Neovim-as-backend with a custom view has no known prior art; needs a spike if Vim fidelity is a hard requirement. Real Vim fidelity vs emulation is a product decision: ask the user how much Vim they need (motions only, or `:` commands, macros, plugins).
- Encryption (later): note parsing runs on the client, so the editor-side parser hook must be in the client, not on the server. A JS-side parser inside a webview would need to be shared or duplicated against any C# parser; prefer one parser (C#), fed with changed line ranges.
- Dates in some sources (Avalonia blog listings) looked inconsistent; versions above come from npm, NuGet and GitHub API at research time.
- Not covered: accessibility (screen readers), spellcheck, and RTL support per editor.

## Sources

- AvaloniaEdit repo: https://github.com/AvaloniaUI/AvaloniaEdit
- AvaloniaEdit releases (API): https://api.github.com/repos/AvaloniaUI/AvaloniaEdit/releases/latest
- Avalonia.AvaloniaEdit on NuGet: https://www.nuget.org/packages/Avalonia.AvaloniaEdit
- AvalonEdit VisualLineElementGenerator source (mirror): https://src.heuristiclab.com/svn/core/stable/HeuristicLab.ExtLibs/HeuristicLab.AvalonEdit/5.0.1/AvalonEdit-5.0.1/Rendering/VisualLineElementGenerator.cs
- AvaloniaEdit port commit (mirror): https://source-hub.etos-pro.ru/AvaloniaUI/AvaloniaEdit/commit/19dc0f3bcb2c2f2b7d27af93448740cfae52774c
- Avalonia WebView announcement: https://avaloniaui.net/accelerate/webview
- Avalonia.Controls.WebView on NuGet: https://packages.nuget.org/packages/Avalonia.Controls.WebView/11.4.1
- Avalonia RichTextEditor docs (paid tier): https://docs.avaloniaui.net/controls/input/text-input/richtexteditor/extension-patterns
- Avalonia MAUI backend news: https://avaloniaui.net/blog/maui-avalonia-preview-1 and https://theregister.com/2026/03/23/maui_linux_avalonia
- CodeMirror decoration example: https://codemirror.net/examples/decoration/
- CodeMirror vim demo: https://codemirror.net/demo/vim.html
- @codemirror/view: https://registry.npmjs.org/@codemirror/view/latest ; lang-markdown: https://registry.npmjs.org/@codemirror/lang-markdown/latest
- @replit/codemirror-vim: https://registry.npmjs.org/@replit/codemirror-vim/latest and https://github.com/replit/codemirror-vim
- Monaco release: https://api.github.com/repos/microsoft/monaco-editor/releases/latest
- Uno.Monaco.Editor: https://www.nuget.org/packages/Uno.Monaco.Editor
- Neovim release: https://api.github.com/repos/neovim/neovim/releases/latest
- Neovim LICENSE: https://raw.githubusercontent.com/neovim/neovim/master/LICENSE.txt
- Neovim UI events doc: https://neovim.io/doc/user/api-ui-events/
- Vim licence: https://raw.githubusercontent.com/vim/vim/master/runtime/doc/uganda.txt
- FVim (Avalonia Neovim UI): https://github.com/yatli/fvim
- NeovimClient NuGet: https://www.nuget.org/packages/NeovimClient ; neovim.cs: https://github.com/Pireax/neovim.cs
