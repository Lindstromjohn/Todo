using TodoApp.Tools.Licences.Notices;
using TodoApp.Tools.Licences.Reports;
using static TodoApp.Tools.Licences.Tests.NoticesTestData;

namespace TodoApp.Tools.Licences.Tests;

public sealed class NoticesCheckTests
{
    private readonly PackageLicence _skiaNatives = Package("SkiaSharp.NativeAssets.Linux", "3.119.4", "MIT", "© Microsoft");

    [Fact]
    public void FindProblems_WhenEverythingPresent_ReturnsNothing()
    {
        BundledComponent freeType = Component("FreeType", "SkiaSharp.NativeAssets.Linux", "3.119.4", "FTL");

        IReadOnlyList<string> problems = NoticesCheck.FindProblems([_skiaNatives], [freeType], Texts("MIT", "FTL"));

        Assert.Empty(problems);
    }

    [Fact]
    public void FindProblems_WhenPackageLicenceTextMissing_NamesLicenceAndPackage()
    {
        IReadOnlyList<string> problems = NoticesCheck.FindProblems([_skiaNatives], [], Texts());

        string problem = Assert.Single(problems);
        Assert.Contains("MIT", problem, StringComparison.Ordinal);
        Assert.Contains("SkiaSharp.NativeAssets.Linux", problem, StringComparison.Ordinal);
    }

    [Fact]
    public void FindProblems_WhenComponentLicenceTextMissing_NamesLicenceAndComponent()
    {
        BundledComponent freeType = Component("FreeType", "SkiaSharp.NativeAssets.Linux", "3.119.4", "FTL");

        IReadOnlyList<string> problems = NoticesCheck.FindProblems([_skiaNatives], [freeType], Texts("MIT"));

        string problem = Assert.Single(problems);
        Assert.Contains("FTL", problem, StringComparison.Ordinal);
        Assert.Contains("FreeType", problem, StringComparison.Ordinal);
    }

    [Fact]
    public void FindProblems_WhenPackageHasNoCopyright_NamesPackage()
    {
        PackageLicence withoutCopyright = Package("Tmds.DBus.Protocol", "0.94.1", "MIT", copyright: " ");

        IReadOnlyList<string> problems = NoticesCheck.FindProblems([withoutCopyright], [], Texts("MIT"));

        string problem = Assert.Single(problems);
        Assert.Contains("Tmds.DBus.Protocol", problem, StringComparison.Ordinal);
    }

    [Fact]
    public void FindProblems_WhenShippedVersionDiffersFromAudited_AsksForReaudit()
    {
        PackageLicence bumped = Package("SkiaSharp.NativeAssets.Linux", "3.120.0", "MIT", "© Microsoft");
        BundledComponent freeType = Component("FreeType", "SkiaSharp.NativeAssets.Linux", "3.119.4", "FTL");

        IReadOnlyList<string> problems = NoticesCheck.FindProblems([bumped], [freeType], Texts("MIT", "FTL"));

        string problem = Assert.Single(problems);
        Assert.Contains("3.119.4", problem, StringComparison.Ordinal);
        Assert.Contains("3.120.0", problem, StringComparison.Ordinal);
    }

    [Fact]
    public void FindProblems_WhenComponentNamesPackageThatIsNotShipped_ReportsStaleEntry()
    {
        BundledComponent orphan = Component("Old codec", "Some.Removed.Package", "1.0.0", "MIT");

        IReadOnlyList<string> problems = NoticesCheck.FindProblems([_skiaNatives], [orphan], Texts("MIT"));

        string problem = Assert.Single(problems);
        Assert.Contains("Some.Removed.Package", problem, StringComparison.Ordinal);
    }
}
