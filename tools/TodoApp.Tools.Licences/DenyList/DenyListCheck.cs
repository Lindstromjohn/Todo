using TodoApp.Tools.Licences.Reports;

namespace TodoApp.Tools.Licences.DenyList;

/// <summary>Finds packages that are on the deny-list in a denied version.</summary>
internal static class DenyListCheck
{
    public static IReadOnlyList<DenyListViolation> FindViolations(
        IReadOnlyList<PackageLicence> packages,
        IReadOnlyList<DeniedPackage> deniedPackages)
    {
        List<DenyListViolation> violations = [];

        foreach (PackageLicence package in packages)
        {
            foreach (DeniedPackage entry in deniedPackages)
            {
                // NuGet package ids are case-insensitive: "FluentAssertions" and "fluentassertions" are the same package.
                bool isSamePackage = string.Equals(package.Id, entry.Id, StringComparison.OrdinalIgnoreCase);
                bool isDeniedVersion = entry.Versions.Satisfies(package.Version);

                if (isSamePackage && isDeniedVersion)
                {
                    violations.Add(new DenyListViolation(package, entry));
                }
            }
        }

        return violations;
    }
}
