using TodoApp.Tools.Licences.Reports;

namespace TodoApp.Tools.Licences.Notices;

/// <summary>Finds everything that would make the third-party notices incomplete or out of date.</summary>
internal static class NoticesCheck
{
    public static IReadOnlyList<string> FindProblems(
        IReadOnlyList<PackageLicence> packages,
        IReadOnlyList<BundledComponent> components,
        IReadOnlyDictionary<string, string> licenceTexts)
    {
        List<string> problems = [];

        foreach (PackageLicence package in packages)
        {
            string packageName = $"{package.Id} {package.Version}";

            if (!licenceTexts.ContainsKey(package.Licence))
            {
                problems.Add($"No licence text for {package.Licence} (used by {packageName}): add licences/texts/{package.Licence}.txt.");
            }

            if (string.IsNullOrWhiteSpace(package.Copyright))
            {
                problems.Add($"{packageName} has no copyright line: add one to licences/overrides.json.");
            }
        }

        foreach (BundledComponent component in components)
        {
            foreach (string licence in component.Licences)
            {
                if (!licenceTexts.ContainsKey(licence))
                {
                    problems.Add($"No licence text for {licence} (used by bundled component {component.Component}): add licences/texts/{licence}.txt.");
                }
            }

            foreach (PackageReference audited in component.BundledIn)
            {
                problems.AddRange(CheckAuditedPackageIsShipped(component, audited, packages));
            }
        }

        return problems;
    }

    // A component was audited inside an exact package version. If that package is gone, the entry is stale;
    // if a different version ships, the native contents may have changed and must be audited again.
    private static IEnumerable<string> CheckAuditedPackageIsShipped(
        BundledComponent component, PackageReference audited, IReadOnlyList<PackageLicence> packages)
    {
        PackageLicence? shipped = packages.FirstOrDefault(
            package => string.Equals(package.Id, audited.Id, StringComparison.OrdinalIgnoreCase));

        if (shipped is null)
        {
            yield return $"Bundled component {component.Component} names {audited.Id}, which is not shipped: update licences/bundled-components.json.";
        }
        else if (shipped.Version != audited.Version)
        {
            yield return $"Bundled component {component.Component} was audited in {audited.Id} {audited.Version}, but {shipped.Version} ships: "
                + "re-audit the native contents and update licences/bundled-components.json.";
        }
    }
}
