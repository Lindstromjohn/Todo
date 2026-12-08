using NuGet.Versioning;
using TodoApp.Tools.Licences.Notices;

namespace TodoApp.Tools.Licences.Tests;

public sealed class BundledComponentsReaderTests
{
    [Fact]
    public void Read_ParsesComponentWithPackagesLicencesCopyrightAndCredit()
    {
        const string Json = """
            [
              {
                "Component": "FreeType 2.13.3",
                "BundledIn": [ { "Id": "SkiaSharp.NativeAssets.Linux", "Version": "3.119.4" } ],
                "Licences": [ "FTL" ],
                "Copyright": [ "Copyright (C) 1996-2024 David Turner" ],
                "Credit": "Portions of this software are copyright (C) 2024 The FreeType Project."
              }
            ]
            """;

        BundledComponent component = Assert.Single(BundledComponentsReader.Read(Json));

        Assert.Equal("FreeType 2.13.3", component.Component);
        PackageReference bundledIn = Assert.Single(component.BundledIn);
        Assert.Equal(new PackageReference("SkiaSharp.NativeAssets.Linux", NuGetVersion.Parse("3.119.4")), bundledIn);
        Assert.Equal(["FTL"], component.Licences);
        Assert.Equal(["Copyright (C) 1996-2024 David Turner"], component.Copyright);
        Assert.Equal("Portions of this software are copyright (C) 2024 The FreeType Project.", component.Credit);
    }

    [Fact]
    public void Read_WhenPackageVersionInvalid_ThrowsWithComponentName()
    {
        const string Json = """
            [ { "Component": "FreeType", "BundledIn": [ { "Id": "X", "Version": "nope" } ], "Licences": [ "FTL" ], "Copyright": [] } ]
            """;

        InvalidDataException exception = Assert.Throws<InvalidDataException>(() => BundledComponentsReader.Read(Json));

        Assert.Contains("FreeType", exception.Message, StringComparison.Ordinal);
    }
}
