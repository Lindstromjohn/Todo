using NuGet.Versioning;
using TodoApp.Tools.Licences.Notices;
using TodoApp.Tools.Licences.Reports;

namespace TodoApp.Tools.Licences.Tests;

/// <summary>Small, complete inputs for the notices tests; each test changes one thing.</summary>
internal static class NoticesTestData
{
    public static PackageLicence Package(string id, string version, string licence, string? copyright)
    {
        return new PackageLicence(id, NuGetVersion.Parse(version), licence, copyright);
    }

    public static BundledComponent Component(
        string name, string packageId, string packageVersion, string licence, string? credit = null)
    {
        PackageReference bundledIn = new(packageId, NuGetVersion.Parse(packageVersion));
        return new BundledComponent(name, [bundledIn], [licence], [$"Copyright {name} authors"], credit);
    }

    public static Dictionary<string, string> Texts(params string[] licenceIds)
    {
        Dictionary<string, string> texts = [];
        foreach (string licenceId in licenceIds)
        {
            texts[licenceId] = $"Full text of {licenceId}.";
        }

        return texts;
    }
}
