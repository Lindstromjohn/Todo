using System.Text.Json;
using TodoApp.Tools.Licences.DenyList;
using TodoApp.Tools.Licences.Reports;

// In-house licence tooling for CI (ADR-0025). The shell: arguments, files, console and exit codes.
// All decisions are made by the static functions it calls.

const int Passed = 0;
const int Violations = 1;
const int UsageOrInputError = 2;

if (args is not ["check-denied", string reportPath, string denyListPath])
{
    Console.Error.WriteLine("Usage: check-denied <licence-report.json> <denied-packages.json>");
    return UsageOrInputError;
}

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
    return UsageOrInputError;
}

IReadOnlyList<DenyListViolation> violations = DenyListCheck.FindViolations(packages, deniedPackages);
if (violations.Count == 0)
{
    Console.WriteLine($"Deny-list check passed: {packages.Count} packages, {deniedPackages.Count} deny-list entries.");
    return Passed;
}

foreach (DenyListViolation violation in violations)
{
    Console.Error.WriteLine(
        $"DENIED: {violation.Package.Id} {violation.Package.Version} is in {violation.Entry.Versions}. {violation.Entry.Reason}");
}

return Violations;
