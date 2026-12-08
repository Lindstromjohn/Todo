using NuGet.Versioning;

namespace TodoApp.Tools.Licences.Reports;

/// <summary>One package from the nuget-license report: its exact version, licence and copyright.</summary>
internal sealed record PackageLicence(string Id, NuGetVersion Version, string Licence, string? Copyright);
