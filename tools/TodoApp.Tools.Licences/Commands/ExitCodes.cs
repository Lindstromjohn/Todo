namespace TodoApp.Tools.Licences.Commands;

/// <summary>What the tool tells CI. Anything but <see cref="Passed"/> fails the step.</summary>
internal static class ExitCodes
{
    public const int Passed = 0;
    public const int ProblemsFound = 1;
    public const int UsageOrInputError = 2;
}
