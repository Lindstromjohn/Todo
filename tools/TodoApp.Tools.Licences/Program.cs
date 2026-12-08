using TodoApp.Tools.Licences.Commands;

// In-house licence tooling for CI (ADR-0025). Picks the command; each command class does the rest.

switch (args)
{
    case ["check-denied", string reportPath, string denyListPath]:
        return CheckDeniedCommand.Run(reportPath, denyListPath);

    case ["notices", string reportPath, string componentsPath, string textsDirectory, string outputPath]:
        return NoticesCommand.Run(reportPath, componentsPath, textsDirectory, outputPath);

    default:
        Console.Error.WriteLine("Usage:");
        Console.Error.WriteLine($"  {CheckDeniedCommand.Usage}");
        Console.Error.WriteLine($"  {NoticesCommand.Usage}");
        return ExitCodes.UsageOrInputError;
}
