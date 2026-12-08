using System.Text.Json;
using TodoApp.Tools.Licences.Notices;
using TodoApp.Tools.Licences.Reports;

namespace TodoApp.Tools.Licences.Commands;

/// <summary><c>notices</c>: writes THIRD-PARTY-NOTICES for the shipped client, or fails if it would be incomplete (ADR-0025).</summary>
internal static class NoticesCommand
{
    public const string Usage = "notices <shipped-licence-report.json> <bundled-components.json> <licence-texts-dir> <output-file>";

    public static int Run(string reportPath, string componentsPath, string textsDirectory, string outputPath)
    {
        IReadOnlyList<PackageLicence> packages;
        IReadOnlyList<BundledComponent> components;
        Dictionary<string, string> licenceTexts;
        try
        {
            packages = LicenceReportReader.Read(File.ReadAllText(reportPath));
            components = BundledComponentsReader.Read(File.ReadAllText(componentsPath));
            licenceTexts = ReadLicenceTexts(textsDirectory);
        }
        catch (Exception exception) when (exception is IOException or JsonException or InvalidDataException)
        {
            Console.Error.WriteLine($"Cannot read the input files: {exception.Message}");
            return ExitCodes.UsageOrInputError;
        }

        IReadOnlyList<string> problems = NoticesCheck.FindProblems(packages, components, licenceTexts);
        if (problems.Count > 0)
        {
            foreach (string problem in problems)
            {
                Console.Error.WriteLine($"NOTICES: {problem}");
            }

            return ExitCodes.ProblemsFound;
        }

        string notices = NoticesComposer.Compose(packages, components, licenceTexts);
        string? outputDirectory = Path.GetDirectoryName(outputPath);
        if (!string.IsNullOrEmpty(outputDirectory))
        {
            Directory.CreateDirectory(outputDirectory);
        }

        File.WriteAllText(outputPath, notices);
        Console.WriteLine(
            $"Notices written to {outputPath}: {packages.Count} packages, {components.Count} bundled components, {licenceTexts.Count} licence texts available.");
        return ExitCodes.Passed;
    }

    // licences/texts/MIT.txt → "MIT"; the file name is the licence identifier.
    private static Dictionary<string, string> ReadLicenceTexts(string textsDirectory)
    {
        Dictionary<string, string> licenceTexts = new(StringComparer.Ordinal);
        foreach (string path in Directory.GetFiles(textsDirectory, "*.txt"))
        {
            licenceTexts[Path.GetFileNameWithoutExtension(path)] = File.ReadAllText(path);
        }

        return licenceTexts;
    }
}
