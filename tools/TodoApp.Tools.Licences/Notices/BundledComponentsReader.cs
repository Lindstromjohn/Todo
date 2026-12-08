using System.Text.Json;
using NuGet.Versioning;

namespace TodoApp.Tools.Licences.Notices;

/// <summary>Reads <c>licences/bundled-components.json</c>.</summary>
internal static class BundledComponentsReader
{
    public static IReadOnlyList<BundledComponent> Read(string json)
    {
        List<ComponentEntry> entries = JsonSerializer.Deserialize<List<ComponentEntry>>(json)
            ?? throw new InvalidDataException("The bundled-components file is empty.");

        List<BundledComponent> components = [];
        foreach (ComponentEntry entry in entries)
        {
            List<PackageReference> bundledIn = [];
            foreach (PackageEntry package in entry.BundledIn)
            {
                if (!NuGetVersion.TryParse(package.Version, out NuGetVersion? version))
                {
                    throw new InvalidDataException(
                        $"Bundled component {entry.Component} names {package.Id} with an invalid version: \"{package.Version}\".");
                }

                bundledIn.Add(new PackageReference(package.Id, version));
            }

            components.Add(new BundledComponent(entry.Component, bundledIn, entry.Licences, entry.Copyright, entry.Credit));
        }

        return components;
    }

    // One entry of the file as written in JSON; "Credit" is optional.
    private sealed record ComponentEntry(
        string Component, List<PackageEntry> BundledIn, List<string> Licences, List<string> Copyright, string? Credit);

    private sealed record PackageEntry(string Id, string Version);
}
