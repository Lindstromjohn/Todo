using NuGet.Versioning;

namespace TodoApp.Tools.Licences.DenyList;

/// <summary>A package we must never depend on in the given versions, and why (ADR-0025).</summary>
internal sealed record DeniedPackage(string Id, VersionRange Versions, string Reason);
