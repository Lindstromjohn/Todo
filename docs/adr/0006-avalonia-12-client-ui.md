# 0006. Use Avalonia 12 as the client UI framework

- Status: Accepted
- Date: 2026-12-02
- Requirements: FR-26, FR-30, NFR-01, NFR-03, NFR-04, NFR-05
- Related: docs/research/client-ui-framework.md, docs/architecture-options.md D1, docs/dependencies.md

## Context
We need one C# UI stack for desktop (Windows, macOS, Linux) and later Android and iOS. MAUI has no supported Linux desktop. Blazor Hybrid and Photino have no mobile path.

## Options considered
### Option A: Avalonia 12 (MIT core)
- Pro: covers every target platform. Mature on Linux. Stable APIs. Active releases.
- Con: native Wayland is new. Its web view needs WebKitGTK on Linux. Build tooling sends anonymous telemetry.
### Option B: Uno Platform 7 (Apache-2.0)
- Pro: similar platform coverage.
- Con: weaker Linux/Wayland evidence. More API churn between major versions.
### Option C: Avalonia on desktop + MAUI on mobile
- Con: two UI stacks.

## Decision
Option A. Pin `Avalonia.Controls.WebView` to ≥ 12.0, because 11.3.x requires a paid licence. The user accepts Avalonia's anonymous build-time telemetry (it affects developer machines and CI, not end users).

## Consequences
- Positive: one UI framework across all clients. The mobile UI gets its own screens over shared view models (NFR-04).
- Negative / accepted trade-offs: Linux runs via XWayland until native Wayland is stable (NFR-03). Build-time telemetry.
- Follow-ups: verify the SkiaSharp/HarfBuzz native notices and the web view's iOS support when mobile starts.
- Revisit if: Avalonia's licensing of core features changes, or Linux support regresses.
