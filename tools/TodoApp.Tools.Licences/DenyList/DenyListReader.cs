using System.Text.Json;
using NuGet.Versioning;

namespace TodoApp.Tools.Licences.DenyList;

/// <summary>Reads <c>licences/denied-packages.json</c>.</summary>
internal static class DenyListReader
{
    public static IReadOnlyList<DeniedPackage> Read(string json)
    {
        List<DenyListEntry> entries = JsonSerializer.Deserialize<List<DenyListEntry>>(json)
            ?? throw new InvalidDataException("The deny-list is empty.");

        List<DeniedPackage> deniedPackages = [];
        foreach (DenyListEntry entry in entries)
        {
            // NuGet range syntax: "[8.0.0, )" = 8.0.0 and later, "[11.3.11, 11.3.16]" = that span, "(, )" = every version.
            if (!VersionRange.TryParse(entry.Versions, out VersionRange? versions))
            {
                throw new InvalidDataException($"Deny-list entry {entry.Id} has an invalid version range: \"{entry.Versions}\".");
            }

            deniedPackages.Add(new DeniedPackage(entry.Id, versions, entry.Reason));
        }

        return deniedPackages;
    }

    // One entry of the deny-list file as written in JSON.
    private sealed record DenyListEntry(string Id, string Versions, string Reason);
}
