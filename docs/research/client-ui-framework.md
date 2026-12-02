# Client UI framework for desktop (and later mobile / web)
Date researched: 2026-12-02

## Summary and recommendation

Avalonia 12 (MIT, 12.2.1 released 1 Dec 2026, .NET 10) is the only candidate that covers Windows, macOS, Linux, Android, iOS and WebAssembly from one C# codebase, with a free MIT core. It is also actively maintained, with a release roughly every 10 days. The weak spot is the editor. AvaloniaEdit is a code editor, not a Markdown/Vim-ready one, and Avalonia has no rich text control. The most promising way to meet the "Vim later" requirement is to host CodeMirror 6 (MIT) with `@replit/codemirror-vim` (MIT) in Avalonia's now-MIT `NativeWebView`, behind the editor abstraction. A pure-AvaloniaEdit editor is the fallback.

**Recommendation (for the main session to decide):** Avalonia 12 as the shell and UI for desktop and mobile. Run a short spike (in `spikes/`) to choose the editor between (a) CodeMirror 6 in `NativeWebView` and (b) AvaloniaEdit. The spike should measure keystroke latency, IME, and behaviour on Linux WebKitGTK and Wayland. Uno Platform is the credible runner-up. MAUI, Blazor Hybrid and Photino fail or are weak on Linux.

## Comparison table

| Criterion | Avalonia 12 | Uno Platform 7 | .NET MAUI (10 / 11) | Blazor Hybrid / Photino.Blazor | Web client (Blazor WASM / TS SPA) in a shell | Tauri 2 (not in brief) |
|---|---|---|---|---|---|---|
| What it is | Own-renderer (Skia) XAML UI, C# | WinUI/XAML API, Skia renderer on most heads | Native-controls UI, Microsoft | Web UI in a native webview, C# on the backend | Web app, wrapped as desktop | Rust shell plus any web frontend, with iOS/Android targets |
| Latest version | 12.2.1, 1 Dec 2026 | 7.0, Nov 2026 (6.7 before it) | .NET 11 MAUI, docs updated 27 Nov 2026 | PhotinoX 5.5.0 (fork); upstream last release Jan 2025 | n/a | Not verified |
| Windows / macOS | Yes / Yes (own native backend) | Yes / yes, but Mac Catalyst removed in 7.0 | Yes / yes (via Mac Catalyst) | Yes / yes | Via webview | Yes |
| Linux | X11 (Tier 1), native Wayland opt-in package since 12.1, XWayland by default | Skia heads on Linux, Vulkan by default; Wayland not confirmed | No official support. Microsoft GTK4 backend is a 0.1 preview, "early/experimental" | WebKitGTK; Photino needs WebKitGTK 4.1 | WebKitGTK | WebKitGTK |
| Android / iOS | Yes / yes, .NET 10 minimum, Tier 1 on current OS | Yes / yes | Yes / yes (best native fit) | MAUI BlazorWebView only; Photino has none | PWA or webview | Yes (v2) |
| Browser | WASM (Skia, CanvasKit, .NET 8+) | WASM (also experimental WebGPU) | No | Blazor WASM | Yes (that is the app) | Same web build |
| Current .NET | .NET 10 (LTS) for v12 | Defaults to .NET 10 (LTS); .NET 11 supported | .NET 10 / 11 | .NET 10 | .NET 10 | No .NET in the client |
| Editor options | AvaloniaEdit (code editor); CodeMirror or Monaco in NativeWebView | WebView2 and native webviews; no mature editor control | Platform entry controls; webview | CodeMirror or Monaco, native to the stack | CodeMirror or Monaco | CodeMirror or Monaco |
| Vim path | CodeMirror vim in webview; or custom Vim layer on AvaloniaEdit; Neovim via RPC | Same as Avalonia | Webview only | CodeMirror vim | CodeMirror vim | CodeMirror vim |
| Global hotkey / tray | Tray built in (`TrayIcon`); global hotkeys need a library (e.g. SharpHook, MIT) | Likewise needs libraries | Tray and hotkeys need platform code; none on Linux | Tray and hotkeys need own code (Photino has none built in; unverified) | Needs shell code | First-party tray and global-shortcut plugin (not verified for this report) |
| Mobile code sharing and widgets | Shared UI and logic; widgets need native Kotlin / Swift anyway | Same | Same | Poor | Poor | Same |
| Licence | MIT | Apache-2.0 | MIT | Photino Apache-2.0; Blazor MIT | MIT (Blazor, .NET) | MIT / Apache-2.0 (not verified) |
| Paid add-ons | Accelerate/XPF/Pro Components, not needed | Uno Studio (tooling, e.g. Hot Design), not needed | None | None | None | None |
| Adoption effort in C# | Medium: XAML plus MVVM, learn Skia rendering quirks | Medium: WinUI XAML knowledge transfers | Medium, but Linux is a blocker | Medium: Razor skills, two runtimes | High (JS bridge) or medium (Blazor) | High: Rust shell, TS UI, a second language |

## Candidate notes

### Avalonia 12 (recommended to evaluate in depth)
- Avalonia 12 was released 7 Apr 2026 and targets .NET 10. The latest release is 12.2.1 (1 Dec 2026), with about one release every 10 days across 12.x and a separate 11.3.x maintenance line. Breaking changes from 11: netstandard2.0, Direct2D1, Tizen and `Avalonia.Browser.Blazor` were dropped, and some APIs were renamed.
- Platform tiers (docs): Tier 1 for Windows 11, macOS 26, Ubuntu 25 / Fedora 43 / Debian 13 on X11, Android 16, iOS 26. Android and iOS need .NET 10. Browser is WASM with Skia and CanvasKit. Linux needs glibc (musl is Tier 3).
- Wayland: the docs' Linux guide says you can opt in to native Wayland from 12.1.0 with the `Avalonia.Wayland` package and `UseWayland()`. The default is XWayland. The supported-platforms page and the Avalonia 12 post still say "private preview", so the sources conflict and the status needs a hands-on check. No independent stability reports found.
- `NativeWebView` (`Avalonia.Controls.WebView`) became MIT in 11.4 and is open source in 12. It uses the platform webview (WebView2, WKWebView, Android WebView, and WPE or WebKitGTK on Linux). On Linux, WebKitGTK is the baseline, and offscreen rendering is only experimental there. Check how it mixes with Wayland and with overlaid Avalonia controls.
- AvaloniaEdit: a port of AvalonEdit with a 12.0.0 package and TextMate syntax support (`AvaloniaEdit.TextMate`). Licence is MIT (Eli Arbel). It supports syntax highlighting and folding, and is solid for code, but it has no built-in Markdown live-preview and no Vim mode. Vim would be a custom key-handling layer.
- Mobile: Android was rebuilt in 12 (reported 3x faster, NativeAOT startup 460 ms) and gained page-based navigation. A Register article in March 2026 mentions a developer reverting to .NET 9 because of .NET 10 mobile problems. That is an anecdote, and it concerns the .NET workloads rather than Avalonia.
- Avalonia's paid products (Accelerate/Pro Components, XPF) are not required. We would use only the MIT core. Avalonia is also developing a MAUI backend, which is a preview and irrelevant to us.
- Global hotkeys: not built in. SharpHook (MIT) has partial Wayland behaviour, and Wayland normally requires the XDG GlobalShortcuts portal (not verified here). Quick capture on Wayland is a risk for every candidate.

### Uno Platform
- Apache-2.0 open-source core. Uno Studio (paid tooling such as Hot Design and its agent) is a separate product, and nothing in it is required. Prices vary across sources and were not verified.
- Uno 7.0 (Nov 2026): one Skia pipeline (SkiaSharp 4), Vulkan by default on Android, Windows and Linux, and .NET 11 support. It defaults to .NET 10, which remains the LTS option. It removed native rendering and Mac Catalyst. Uno 6.7 added Android TV, Android Auto and Wear OS and removed the WPF targets, so target sets change between majors.
- Strengths: a WinUI/UWP XAML API, a large Microsoft-aligned ecosystem, WASM, and recently Native AOT on Linux. Weaknesses: faster API churn between majors, less mature Linux desktop than Avalonia (Wayland status unconfirmed), and no mature editor control. Webview hosting and the Vim path are the same as for Avalonia.
- Effort: similar to Avalonia, and better if the team knows WinUI.

### .NET MAUI
- Microsoft ships no Linux desktop support. As of 2026, Linux comes from third parties: Avalonia's MAUI backend (preview) and the MIT-licensed open-maui project (claim from a single article, unverified). A Microsoft-owned `Microsoft.Maui.Platforms.Linux.Gtk4` package exists (MIT, 0.1.0-preview.16, 26 Nov 2026), self-described "early / experimental", with about 7.3K total downloads. It is not something to build a core desktop client on yet.
- .NET 11 MAUI defaults to CoreCLR and focuses on quality, with no new platforms. Mac desktop runs through Mac Catalyst.
- Verdict: a good mobile framework, but it fails the "common Linux distributions" requirement for desktop, so it can only be a mobile-only choice (which would split the codebase).

### Blazor Hybrid and Photino
- Official `BlazorWebView` exists only in MAUI, WPF and WinForms, so it has no Linux path. Photino.Blazor is the community route. Upstream Photino.Native's last public release was 23 Jan 2025. PhotinoX (Apache-2.0 fork) is active (5.5.0, native 4.2.0, Apr 2026) and targets WebKitGTK 4.1, but it is a small-community fork and a single-maintainer risk.
- Pros: the editor is a web editor, with the best CodeMirror or Monaco experience. Cons: no mobile story (Photino has no Android or iOS), tray and global hotkeys are DIY, WebKitGTK quality varies, and it builds two UI stacks.

### Pure web client in a shell (Blazor WASM or TS SPA)
- Best editor ecosystem and a free web app. But Blazor WASM carries a large download and startup cost, and keystroke handling would cross JS interop. A TS SPA breaks the "mainly C#" rule. Desktop wrappers are Photino, Tauri, Electron or Electron.NET. Electron bundles Chromium (large, consistent) and has first-class tray and global shortcuts. I did not verify the current state of Electron.NET.
- A web client suits the "possibly a web app" item. It does not give native widgets, and mobile would be a PWA or a webview wrapper.

### Tauri 2 (candidate outside the brief)
- A Rust shell with a web frontend, with Android and iOS support in v2 and plugins for tray and global shortcuts. Webview-based, so the editor is CodeMirror. It fails the "mainly C#" preference: both Rust (shell) and TypeScript (UI) would be needed, so only the API and domain code would stay in C#. I could not verify current versions or licences from official sources in this pass.

### Hybrid pattern (not a separate framework): Avalonia shell plus CodeMirror in NativeWebView
- Keeps native UI, tray, hotkeys and mobile in C#, and uses the web only for the editor pane. The editor abstraction in the brief maps onto a message bridge (JS to C#) with the note text as the contract. This is the most direct way to get a modern Markdown editor and Vim (`@replit/codemirror-vim`, MIT). The cost is a JS toolchain for one bundle, webview quirks per OS, and a mobile decision (webview editor on Android and iOS is reasonable).

## Licence check

| Item | Licence | Result | Condition |
|---|---|---|---|
| Avalonia core | MIT (AvaloniaUI OÜ) | Pass | Keep copyright notice |
| Avalonia.Controls.WebView / NativeWebView | MIT since 11.4 | Pass | Keep notice; earlier 11.3.x builds required an Accelerate licence, so pin to a version at or above 11.4 |
| Avalonia XPF, Accelerate, Pro Components | Commercial | Not used | Do not depend on them |
| AvaloniaEdit | MIT (Eli Arbel) | Pass | Keep notice |
| Uno Platform core | Apache-2.0 (secondary sources) | Pass (conditional on a licence-file check) | Keep NOTICE and attribution; Uno Studio is paid and not needed |
| .NET MAUI, Blazor | MIT | Pass | Keep notice |
| MAUI GTK4 backend (Microsoft) | MIT | Pass | Preview quality |
| Photino / PhotinoX | Apache-2.0 | Pass | NOTICE retention; GTK/WebKitGTK are LGPL system libraries loaded dynamically (a condition to confirm: the app must not statically bundle them) |
| CodeMirror 6 | MIT (from memory, not re-verified) | Pass (verify) | Keep notice |
| @replit/codemirror-vim | MIT (from package indexes, not the licence file) | Pass (verify) | Keep notice |
| SharpHook | MIT (from package indexes) | Pass | SharpHotHook uses a non-standard "NIN" licence and must not be used without review |
| Tauri | not verified | Unknown | Check licence files |

## Open risks and unknowns

- Native Wayland in Avalonia: the docs conflict (opt-in from 12.1 vs "private preview"). Needs a hands-on test on GNOME and KDE. Global hotkeys on Wayland depend on the compositor and the portal, and may be impossible for some setups with any candidate.
- Editor choice needs a spike: keystroke latency, IME and dead-key input, selection and accessibility in `NativeWebView` against AvaloniaEdit, on Windows, macOS and Linux.
- Linux `NativeWebView` uses WebKitGTK and its offscreen mode is experimental, so web-editor behaviour on Linux needs checking, including the dependency users must install.
- .NET 10 is LTS. .NET 11 appears to be STS (Microsoft docs and the Uno post suggest .NET 10 is the LTS line, but I did not open the .NET support policy page). Verify before the ADR.
- Avalonia's Skia rendering is non-native: platform accessibility (screen readers), text rendering and native look can lag. Not assessed here.
- The Avalonia 12 migration is recent, so third-party libraries (MVVM toolkits, themes, AvaloniaEdit add-ons) may lag. Check each one when adopted.
- iOS from a non-Mac machine needs a Mac for builds (platform rule, not verified here). Home-screen widgets need native Kotlin and Swift code under every candidate.
- Avalonia's company changes (the Accelerate brand is "being reconsidered") could move features between free and paid tiers. The MIT core is the only thing to assume.
- No candidate benchmarks of keystroke latency or startup time were found from independent sources. Avalonia's own figures (Android startup 460 ms, 120 FPS scrolling) are vendor claims.

## Sources

- [Avalonia supported platforms](https://docs.avaloniaui.net/docs/supported-platforms)
- [Avalonia 12 announcement](https://avaloniaui.net/blog/avalonia-12)
- [What's new in Avalonia 12.1](https://avaloniaui.net/blog/release-12-1)
- [Avalonia on Linux (docs)](https://docs.avaloniaui.net/docs/platform-specific-guides/linux)
- [Avalonia.Wayland on NuGet](https://www.nuget.org/packages/avalonia.wayland/)
- [Avalonia releases (GitHub)](https://github.com/AvaloniaUI/Avalonia/releases)
- [Avalonia licence (MIT)](https://raw.githubusercontent.com/AvaloniaUI/Avalonia/master/licence.md)
- [NativeWebView docs](https://docs.avaloniaui.net/controls/web/nativewebview)
- [Avalonia.Controls.WebView on NuGet](https://packages.nuget.org/packages/Avalonia.Controls.WebView/)
- [AvaloniaEdit licence](https://raw.githubusercontent.com/AvaloniaUI/AvaloniaEdit/master/LICENSE)
- [Avalonia.AvaloniaEdit on NuGet](https://feed.nuget.org/packages/Avalonia.AvaloniaEdit)
- [Uno Platform 6.7 / 7.0 (InfoQ)](https://www.infoq.com/news/2026/11/uno-platform-6-7-targets)
- [Uno Platform 6.6 (InfoQ)](https://infoq.com/news/2026/08/uno-platform-6-6)
- [Uno Platform pricing](https://platform.uno/pricing)
- [Uno Platform 6.4 (InfoQ)](https://www.infoq.com/news/2025/11/uno-platform-6-4-agentic)
- [What's new in .NET MAUI for .NET 11](https://learn.microsoft.com/en-us/dotnet/maui/whats-new/dotnet-11)
- [Microsoft.Maui.Platforms.Linux.Gtk4 on NuGet](https://www.nuget.org/packages/Microsoft.Maui.Platforms.Linux.Gtk4/)
- [The Register, MAUI and Avalonia (Mar 2026)](https://theregister.com/2026/03/23/maui_linux_avalonia)
- [byteiota, MAUI Linux paths](https://byteiota.com/net-maui-linux-support-two-paths-forward-in-2026/)
- [PhotinoX on NuGet](https://packages.nuget.org/packages/PhotinoX)
- [Photino.Native (GitHub)](https://github.com/tryphotino/photino.Native)
- [@replit/codemirror-vim](https://www.github.com/replit/codemirror-vim)
- [SharpHook](https://github.com/TolikPylypchuk/SharpHook)
- [Tauri v2 beta announcement](https://v2.tauri.app/blog/tauri-2-0-0-beta/)
