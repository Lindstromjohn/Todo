using System.Text.Json;
using TodoApp.Tools.Licences.DenyList;
using TodoApp.Tools.Licences.Reports;

namespace TodoApp.Tools.Licences.Commands;

/// <summary><c>check-denied</c>: fails if any package is on the deny-list in a denied version (ADR-0025).</summary>
internal static class CheckDeniedCommand
{
    public const string Usage = "check-denied <licence-report.json> <denied-packages.json>";

    public static int Run(string reportPath, string denyListPath)
    {
        IReadOnlyList<PackageLicence> packages;
        IReadOnlyList<DeniedPackage> deniedPackages;
        try
        {
            packages = LicenceReportReader.Read(File.ReadAllText(reportPath));
            deniedPackages = DenyListReader.Read(File.ReadAllText(denyListPath));
        }
        catch (Exception exception) when (exception is IOException or JsonException or InvalidDataException)
        {
            Console.Error.WriteLine($"Cannot read the input files: {exception.Message}");
            return ExitCodes.UsageOrInputError;
        }

        IReadOnlyList<DenyListViolation> violations = DenyListCheck.FindViolations(packages, deniedPackages);
        if (violations.Count == 0)
        {
            Console.WriteLine($"Deny-list check passed: {packages.Count} packages, {deniedPackages.Count} deny-list entries.");
            return ExitCodes.Passed;
        }

        foreach (DenyListViolation violation in violations)
        {
            Console.Error.WriteLine(
                $"DENIED: {violation.Package.Id} {violation.Package.Version} is in {violation.Entry.Versions}. {violation.Entry.Reason}");
        }

        return ExitCodes.ProblemsFound;
    }
}
