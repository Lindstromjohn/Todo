using TodoApp.Tools.Licences.Notices;
using TodoApp.Tools.Licences.Reports;
using static TodoApp.Tools.Licences.Tests.NoticesTestData;

namespace TodoApp.Tools.Licences.Tests;

public sealed class NoticesComposerTests
{
    [Fact]
    public void Compose_ListsPackagesSortedByIdWithCopyright()
    {
        PackageLicence tmds = Package("Tmds.DBus.Protocol", "0.94.1", "MIT", "Copyright 2016 Tom Deseyn");
        PackageLicence avalonia = Package("Avalonia", "12.2.1", "MIT", "Copyright AvaloniaUI");

        string notices = NoticesComposer.Compose([tmds, avalonia], [], Texts("MIT"));

        int avaloniaAt = notices.IndexOf("Avalonia 12.2.1 (MIT)", StringComparison.Ordinal);
        int tmdsAt = notices.IndexOf("Tmds.DBus.Protocol 0.94.1 (MIT)", StringComparison.Ordinal);
        Assert.True(avaloniaAt >= 0 && tmdsAt > avaloniaAt, "Both packages listed, sorted by id.");
        Assert.Contains("Copyright 2016 Tom Deseyn", notices, StringComparison.Ordinal);
    }

    [Fact]
    public void Compose_IncludesEachUsedLicenceTextExactlyOnce()
    {
        PackageLicence first = Package("A", "1.0.0", "MIT", "Copyright A");
        PackageLicence second = Package("B", "1.0.0", "MIT", "Copyright B");
        BundledComponent freeType = Component("FreeType", "A", "1.0.0", "FTL");

        string notices = NoticesComposer.Compose([first, second], [freeType], Texts("MIT", "FTL", "Unused"));

        Assert.Equal(1, CountOf("Full text of MIT.", notices));
        Assert.Equal(1, CountOf("Full text of FTL.", notices));
        Assert.Equal(0, CountOf("Full text of Unused.", notices));
    }

    [Fact]
    public void Compose_ListsComponentWithItsPackageAndCopyright()
    {
        PackageLicence skia = Package("SkiaSharp.NativeAssets.Linux", "3.119.4", "MIT", "© Microsoft");
        BundledComponent freeType = Component("FreeType", "SkiaSharp.NativeAssets.Linux", "3.119.4", "FTL");

        string notices = NoticesComposer.Compose([skia], [freeType], Texts("MIT", "FTL"));

        Assert.Contains("FreeType (FTL), in SkiaSharp.NativeAssets.Linux 3.119.4", notices, StringComparison.Ordinal);
        Assert.Contains("Copyright FreeType authors", notices, StringComparison.Ordinal);
    }

    [Fact]
    public void Compose_ListsEveryCreditUnderAcknowledgements()
    {
        PackageLicence skia = Package("SkiaSharp.NativeAssets.Linux", "3.119.4", "MIT", "© Microsoft");
        BundledComponent freeType = Component(
            "FreeType", "SkiaSharp.NativeAssets.Linux", "3.119.4", "FTL", credit: "Portions copyright The FreeType Project.");

        string notices = NoticesComposer.Compose([skia], [freeType], Texts("MIT", "FTL"));

        int acknowledgementsAt = notices.IndexOf("== Acknowledgements ==", StringComparison.Ordinal);
        int creditAt = notices.IndexOf("Portions copyright The FreeType Project.", StringComparison.Ordinal);
        int packagesAt = notices.IndexOf("== Packages ==", StringComparison.Ordinal);
        Assert.True(acknowledgementsAt >= 0 && creditAt > acknowledgementsAt && creditAt < packagesAt,
            "The credit appears in the acknowledgements section, before the packages.");
    }

    private static int CountOf(string value, string text)
    {
        int count = 0;
        int index = text.IndexOf(value, StringComparison.Ordinal);
        while (index >= 0)
        {
            count++;
            index = text.IndexOf(value, index + value.Length, StringComparison.Ordinal);
        }

        return count;
    }
}
