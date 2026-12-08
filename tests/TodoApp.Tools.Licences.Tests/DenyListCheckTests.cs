using NuGet.Versioning;
using TodoApp.Tools.Licences.DenyList;
using TodoApp.Tools.Licences.Reports;

namespace TodoApp.Tools.Licences.Tests;

public sealed class DenyListCheckTests
{
    private static readonly DeniedPackage _fluentAssertionsFromVersion8 = new(
        "FluentAssertions", VersionRange.Parse("[8.0.0, )"), "Paid licence for commercial use");

    [Fact]
    public void FindViolations_WhenPackageInDeniedRange_ReturnsViolation()
    {
        PackageLicence package = Package("FluentAssertions", "8.11.0");

        IReadOnlyList<DenyListViolation> violations =
            DenyListCheck.FindViolations([package], [_fluentAssertionsFromVersion8]);

        DenyListViolation violation = Assert.Single(violations);
        Assert.Equal(package, violation.Package);
        Assert.Equal(_fluentAssertionsFromVersion8, violation.Entry);
    }

    [Fact]
    public void FindViolations_WhenVersionOutsideRange_ReturnsNothing()
    {
        PackageLicence package = Package("FluentAssertions", "7.2.0");

        IReadOnlyList<DenyListViolation> violations =
            DenyListCheck.FindViolations([package], [_fluentAssertionsFromVersion8]);

        Assert.Empty(violations);
    }

    [Fact]
    public void FindViolations_MatchesPackageIdCaseInsensitively()
    {
        PackageLicence package = Package("fluentassertions", "8.0.0");

        IReadOnlyList<DenyListViolation> violations =
            DenyListCheck.FindViolations([package], [_fluentAssertionsFromVersion8]);

        Assert.Single(violations);
    }

    [Fact]
    public void FindViolations_WhenNoPackageIsDenied_ReturnsNothing()
    {
        PackageLicence package = Package("Avalonia", "12.2.1");

        IReadOnlyList<DenyListViolation> violations =
            DenyListCheck.FindViolations([package], [_fluentAssertionsFromVersion8]);

        Assert.Empty(violations);
    }

    private static PackageLicence Package(string id, string version)
    {
        return new PackageLicence(id, NuGetVersion.Parse(version), "MIT", Copyright: null);
    }
}
