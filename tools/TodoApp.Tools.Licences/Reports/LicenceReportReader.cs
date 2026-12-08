using System.Text.Json;
using NuGet.Versioning;

namespace TodoApp.Tools.Licences.Reports;

/// <summary>Reads the JSON report that nuget-license writes with <c>--output Json</c>.</summary>
internal static class LicenceReportReader
{
    public static IReadOnlyList<PackageLicence> Read(string json)
    {
        List<ReportEntry> entries = JsonSerializer.Deserialize<List<ReportEntry>>(json)
            ?? throw new InvalidDataException("The licence report is empty.");

        List<PackageLicence> packages = [];
        foreach (ReportEntry entry in entries)
        {
            // The gate has already required a known licence, so a missing one means the report is broken.
            string licence = entry.License
                ?? throw new InvalidDataException($"Package {entry.PackageId} {entry.PackageVersion} has no licence in the report.");

            packages.Add(new PackageLicence(entry.PackageId, NuGetVersion.Parse(entry.PackageVersion), licence, entry.Copyright));
        }

        return packages;
    }

    // The fields of a report entry that we use. Property names match nuget-license's JSON exactly;
    // fields we don't need (Authors, LicenseUrl, ...) are ignored by the deserializer.
    private sealed record ReportEntry(string PackageId, string PackageVersion, string? License, string? Copyright);
}
