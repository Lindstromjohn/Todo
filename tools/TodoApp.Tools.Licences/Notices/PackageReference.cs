using NuGet.Versioning;

namespace TodoApp.Tools.Licences.Notices;

/// <summary>An exact package version, as named in <c>licences/bundled-components.json</c>.</summary>
internal sealed record PackageReference(string Id, NuGetVersion Version);
