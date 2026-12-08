namespace TodoApp.Tools.Licences.Notices;

/// <summary>
/// Third-party code compiled into a native library inside a package (e.g. FreeType inside libSkiaSharp).
/// Each entry is a reviewed audit result for exact package versions (ADR-0025, OQ-25).
/// </summary>
internal sealed record BundledComponent(
    string Component,
    IReadOnlyList<PackageReference> BundledIn,
    IReadOnlyList<string> Licences,
    IReadOnlyList<string> Copyright,
    string? Credit);
