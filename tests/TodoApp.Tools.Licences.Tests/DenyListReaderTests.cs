using NuGet.Versioning;
using TodoApp.Tools.Licences.DenyList;

namespace TodoApp.Tools.Licences.Tests;

public sealed class DenyListReaderTests
{
    [Fact]
    public void Read_ParsesIdVersionRangeAndReason()
    {
        const string Json = """
            [ { "Id": "FluentAssertions", "Versions": "[8.0.0, )", "Reason": "Paid licence" } ]
            """;

        IReadOnlyList<DeniedPackage> entries = DenyListReader.Read(Json);

        DeniedPackage entry = Assert.Single(entries);
        Assert.Equal("FluentAssertions", entry.Id);
        Assert.Equal(VersionRange.Parse("[8.0.0, )"), entry.Versions);
        Assert.Equal("Paid licence", entry.Reason);
    }

    [Fact]
    public void Read_WhenRangeIsOpenOnBothEnds_DeniesEveryVersion()
    {
        // The deny-list uses "(, )" when the first affected version is unknown.
        const string Json = """
            [ { "Id": "JsonSchema.Net", "Versions": "(, )", "Reason": "Maintenance fee" } ]
            """;

        DeniedPackage entry = Assert.Single(DenyListReader.Read(Json));

        Assert.True(entry.Versions.Satisfies(NuGetVersion.Parse("0.0.1")));
        Assert.True(entry.Versions.Satisfies(NuGetVersion.Parse("99.0.0-preview.1")));
    }

    [Fact]
    public void Read_WhenVersionRangeInvalid_ThrowsWithPackageName()
    {
        const string Json = """
            [ { "Id": "FluentAssertions", "Versions": "not a range", "Reason": "Paid licence" } ]
            """;

        InvalidDataException exception = Assert.Throws<InvalidDataException>(() => DenyListReader.Read(Json));

        Assert.Contains("FluentAssertions", exception.Message, StringComparison.Ordinal);
    }
}
