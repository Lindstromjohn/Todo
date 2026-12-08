using NuGet.Versioning;
using TodoApp.Tools.Licences.Reports;

namespace TodoApp.Tools.Licences.Tests;

public sealed class LicenceReportReaderTests
{
    // Shape of the real nuget-license 4.0.19 report, trimmed to the fields we read plus one we ignore.
    private const string TwoPackageReport = """
        [
          {
            "PackageId": "Avalonia",
            "PackageVersion": "12.2.1",
            "License": "MIT",
            "Copyright": "Copyright 2013-2026 © The AvaloniaUI Project",
            "LicenseInformationOrigin": 0
          },
          {
            "PackageId": "Tmds.DBus.Protocol",
            "PackageVersion": "0.94.1",
            "License": "MIT"
          }
        ]
        """;

    [Fact]
    public void Read_ParsesIdVersionLicenceAndCopyright()
    {
        IReadOnlyList<PackageLicence> packages = LicenceReportReader.Read(TwoPackageReport);

        Assert.Equal(2, packages.Count);
        Assert.Equal(
            new PackageLicence("Avalonia", NuGetVersion.Parse("12.2.1"), "MIT", "Copyright 2013-2026 © The AvaloniaUI Project"),
            packages[0]);
    }

    [Fact]
    public void Read_WhenCopyrightMissing_ReturnsNullCopyright()
    {
        IReadOnlyList<PackageLicence> packages = LicenceReportReader.Read(TwoPackageReport);

        Assert.Null(packages[1].Copyright);
    }

    [Fact]
    public void Read_WhenLicenceMissing_ThrowsWithPackageName()
    {
        const string ReportWithoutLicence = """[ { "PackageId": "Mystery", "PackageVersion": "1.0.0" } ]""";

        InvalidDataException exception =
            Assert.Throws<InvalidDataException>(() => LicenceReportReader.Read(ReportWithoutLicence));

        Assert.Contains("Mystery", exception.Message, StringComparison.Ordinal);
    }
}
